using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Notifications;
using Digipac.Security;
using Digipac.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services;

/// <summary>
/// Rutas extraordinarias y urgentes (Logística avanzada · Etapa 2): carga fuera de la programación regular con
/// justificación, prioridad, unidad y operador, aprobada por Supervisor o Logística con cuatro ojos. La extraordinaria
/// no sale sin aprobación (candado en <see cref="LoadLifecycleService"/>); la urgente sale y se aprueba después.
/// </summary>
public sealed class ExtraordinaryRouteService(
    AppDbContext db,
    LoadAssignmentService assignment,
    OrderTransitionService transitions,
    INotificationService notifications,
    ICurrentUser currentUser,
    IBusinessClock clock,
    IUserScope? scope = null)
{
    public const string Module = "Loads";
    public const string NotificationEntity = "ExtraordinaryRoute";
    public static readonly string[] Approvers = [AppRoles.Supervisor, AppRoles.Logistics];
    private static readonly string[] BranchRoles = [AppRoles.Warehouse, AppRoles.Supervisor, AppRoles.Logistics];

    private static readonly LoadStatus[] NotDispatched = [LoadStatus.Planned, LoadStatus.ReadyToLoad, LoadStatus.Loaded];
    private static readonly OrderStatus[] StillPreDispatch =
        [OrderStatus.Routed, OrderStatus.ReadyToLoad, OrderStatus.Loaded, OrderStatus.SupervisorValidated];

    // ------------------------------------------------------------------ Alta

    public async Task<ExtraordinaryRouteResponse> CreateAsync(CreateExtraordinaryRouteRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        if (!RouteKinds.IsSpecial(request.Kind)) throw new BadRequestException("El tipo de ruta debe ser Extraordinaria o Urgente.", "extraordinary.invalid_kind");
        if (!ExtraordinaryRouteReasons.All.Contains(request.Reason)) throw new BadRequestException("Motivo de ruta inválido.", "extraordinary.invalid_reason");
        var justification = request.Justification.Trim();
        if (justification.Length < 15) throw new BadRequestException("Explica la justificación (mínimo 15 caracteres).", "extraordinary.justification_required");
        if (string.IsNullOrWhiteSpace(request.DriverUserId)) throw new BadRequestException("Asigna al operador (chofer) de la ruta.", "extraordinary.driver_required");
        if (request.OrderIds.Count == 0) throw new BadRequestException("Elige al menos un pedido para la ruta.", "extraordinary.orders_required");

        var originId = await ResolveOriginAsync(request.OriginWarehouseId, cancellationToken);

        // Disponibilidad del operador: sin otra carga vigente (la unidad la valida la asignación).
        var driverBusy = await db.Loads.AsNoTracking()
            .Where(load => load.DriverUserId == request.DriverUserId && LoadLifecycleService.BlockingStatuses.Contains(load.Status))
            .Select(load => new { load.Id, load.FolioPrefix }).FirstOrDefaultAsync(cancellationToken);
        if (driverBusy is not null)
        {
            throw new ConflictException(
                $"El operador ya tiene la carga {Folios.Build(driverBusy.FolioPrefix, FolioTypes.Load, driverBusy.Id)} vigente; asigna otro operador.",
                "extraordinary.driver_busy");
        }

        var assign = new AssignLoadRequest
        {
            RouteDate = request.RouteDate ?? clock.UtcNow,
            VehicleId = request.VehicleId,
            ReturnWarehouseId = request.ReturnWarehouseId,
            OriginWarehouseId = originId,
            DriverUserId = request.DriverUserId,
            Orders = request.OrderIds.Select((orderId, index) => new ManualLoadOrderRequest { OrderId = orderId, Sequence = index + 1 }).ToList(),
        };

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var load = await assignment.AssignAsync(assign, userId, request.Kind, $"Ruta {RouteKinds.Label(request.Kind).ToLowerInvariant()}", cancellationToken);

        var route = new ExtraordinaryRoute
        {
            LoadId = load.Id,
            Kind = request.Kind,
            Reason = request.Reason,
            Justification = justification,
            Priority = request.Priority,
            WarehouseId = originId ?? request.ReturnWarehouseId,
            RequestedByUserId = userId,
            RequestedAtUtc = clock.UtcNow,
            ApprovalStatus = ExtraordinaryApproval.Pending,
            ApprovalDueDate = load.RouteDate.Date,
            EstimatedKm = await EstimateKmAsync(load, cancellationToken),
        };
        db.ExtraordinaryRoutes.Add(route);
        await db.SaveChangesAsync(cancellationToken);

        var vehicle = await db.Vehicles.AsNoTracking().Where(item => item.Id == load.VehicleId).Select(item => item.Name).FirstAsync(cancellationToken);
        var label = RouteKinds.Label(route.Kind);
        var departure = route.Kind == RouteKinds.Urgent
            ? "Puede salir de inmediato; requiere aprobación posterior el mismo día."
            : "No puede salir hasta que la apruebe Supervisión o Logística.";
        await notifications.QueueUserNotificationAsync(request.DriverUserId, Module, NotificationEntity, route.Id,
            $"Ruta {label.ToLowerInvariant()} {route.Folio} asignada",
            $"{vehicle} · {load.RouteDate:dd/MM/yyyy} · {load.Orders.Count} parada(s). {departure}", Link(route.Id), null, cancellationToken);
        await notifications.QueueWarehouseNotificationAsync(route.WarehouseId!.Value, BranchRoles, Module, NotificationEntity, route.Id,
            $"Ruta {label.ToLowerInvariant()} {route.Folio} por aprobar",
            $"{ExtraordinaryRouteReasons.Label(route.Reason)} · prioridad {route.Priority}: {Shorten(justification, 160)} {departure}",
            Link(route.Id), userId, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await notifications.PublishPendingAsync(cancellationToken);

        db.ChangeTracker.Clear();
        return await GetAsync(route.Id, cancellationToken);
    }

    // ------------------------------------------------------------------ Aprobación (cuatro ojos)

    public async Task<ExtraordinaryRouteResponse> ApproveAsync(int id, ApproveExtraordinaryRouteRequest request, CancellationToken cancellationToken)
    {
        var (route, userId) = await DecidableAsync(id, cancellationToken);
        route.ApprovalStatus = ExtraordinaryApproval.Approved;
        Stamp(route, userId, string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim());

        await NotifyDecisionAsync(route, $"Ruta {route.Folio} aprobada",
            route.DecidedAfterDispatch ? "Aprobación posterior registrada." : "La unidad ya puede salir a ruta.", cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await notifications.PublishPendingAsync(cancellationToken);
        db.ChangeTracker.Clear();
        return await GetAsync(id, cancellationToken);
    }

    /// <summary>
    /// Rechazo. Si la unidad no ha salido, sus pedidos vuelven a ruteo y la carga se cancela (la unidad queda libre).
    /// Una urgente que ya salió no se puede recoger: el rechazo queda registrado para revisión.
    /// </summary>
    public async Task<ExtraordinaryRouteResponse> RejectAsync(int id, RejectExtraordinaryRouteRequest request, CancellationToken cancellationToken)
    {
        var reason = request.Reason.Trim();
        if (reason.Length < 5) throw new BadRequestException("Explica el motivo del rechazo (mínimo 5 caracteres).", "extraordinary.reason_required");

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var (route, userId) = await DecidableAsync(id, cancellationToken);
        route.ApprovalStatus = ExtraordinaryApproval.Rejected;
        Stamp(route, userId, reason);

        if (!route.DecidedAfterDispatch)
        {
            var orderIds = route.Load!.Orders.Select(item => item.OrderId).ToList();
            var orders = await db.DeliveryOrders.Where(order => orderIds.Contains(order.Id) && StillPreDispatch.Contains(order.Status))
                .ToListAsync(cancellationToken);
            foreach (var order in orders)
            {
                await transitions.ApplyAsync(order, OrderStatus.PendingRouting, userId,
                    $"Ruta {route.Folio} rechazada: {reason}. El pedido vuelve a la bolsa de ruteo.", cancellationToken);
            }
        }

        await NotifyDecisionAsync(route, $"Ruta {route.Folio} rechazada",
            route.DecidedAfterDispatch
                ? $"La unidad ya estaba en ruta; el rechazo queda registrado para revisión. Motivo: {reason}"
                : $"La carga se canceló y sus pedidos regresaron a ruteo. Motivo: {reason}", cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await notifications.PublishPendingAsync(cancellationToken);
        db.ChangeTracker.Clear();
        return await GetAsync(id, cancellationToken);
    }

    private async Task<(ExtraordinaryRoute Route, string UserId)> DecidableAsync(int id, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var route = await db.ExtraordinaryRoutes.Include(item => item.Load).ThenInclude(load => load!.Orders)
                        .FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
                    ?? throw new NotFoundException("La ruta extraordinaria no existe.", "extraordinary.not_found");
        await EnsureInScopeAsync(route.WarehouseId, cancellationToken);

        if (!currentUser.IsInAnyRole(Approvers))
        {
            throw new ForbiddenException("Solo Supervisión o Logística aprueban o rechazan rutas extraordinarias.", "extraordinary.approver_role");
        }

        if (route.RequestedByUserId == userId)
        {
            throw new ForbiddenException("Cuatro ojos: quien solicitó la ruta no puede aprobarla ni rechazarla.", "extraordinary.four_eyes");
        }

        if (route.ApprovalStatus != ExtraordinaryApproval.Pending)
        {
            throw new ConflictException($"La ruta {route.Folio} ya fue {ExtraordinaryApproval.Label(route.ApprovalStatus).ToLowerInvariant()}.",
                "extraordinary.already_decided");
        }

        if (route.Load!.Status == LoadStatus.Cancelled)
        {
            throw new ConflictException($"La carga de la ruta {route.Folio} ya se canceló.", "extraordinary.load_cancelled");
        }

        return (route, userId);
    }

    private void Stamp(ExtraordinaryRoute route, string userId, string? notes)
    {
        route.DecidedByUserId = userId;
        route.DecidedAtUtc = clock.UtcNow;
        route.DecisionNotes = notes is null ? null : Shorten(notes, 500);
        route.DecidedAfterDispatch = !NotDispatched.Contains(route.Load!.Status);
    }

    private async Task NotifyDecisionAsync(ExtraordinaryRoute route, string title, string message, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        if (route.Load!.DriverUserId is { } driver)
        {
            await notifications.QueueUserNotificationAsync(driver, Module, NotificationEntity, route.Id, title, message, Link(route.Id), null, cancellationToken);
        }

        await notifications.QueueUserNotificationAsync(route.RequestedByUserId, Module, NotificationEntity, route.Id, title, message, Link(route.Id), null, cancellationToken);
        if (route.WarehouseId is { } warehouseId)
        {
            await notifications.QueueWarehouseNotificationAsync(warehouseId, [AppRoles.Warehouse], Module, NotificationEntity, route.Id,
                title, message, Link(route.Id), userId, cancellationToken);
        }
    }

    // ------------------------------------------------------------------ Consulta y reporte

    public async Task<IReadOnlyList<ExtraordinaryRouteResponse>> ListAsync(
        DateTime? from, DateTime? to, bool pendingOnly, CancellationToken cancellationToken)
    {
        var query = await ScopedAsync(cancellationToken);
        if (from is { } start) { var day = clock.ToBusinessDate(start).Date; query = query.Where(item => item.Load!.RouteDate >= day); }
        if (to is { } end) { var day = clock.ToBusinessDate(end).Date.AddDays(1); query = query.Where(item => item.Load!.RouteDate < day); }
        if (pendingOnly) query = query.Where(item => item.ApprovalStatus == ExtraordinaryApproval.Pending && item.Load!.Status != LoadStatus.Cancelled);

        var items = await query.OrderByDescending(item => item.RequestedAtUtc).Take(200).ToListAsync(cancellationToken);
        return await ToResponsesAsync(items, cancellationToken);
    }

    public async Task<ExtraordinaryRouteResponse> GetAsync(int id, CancellationToken cancellationToken)
    {
        var item = await db.ExtraordinaryRoutes.AsNoTracking().Include(x => x.Load).ThenInclude(load => load!.Orders)
                       .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
                   ?? throw new NotFoundException("La ruta extraordinaria no existe.", "extraordinary.not_found");
        await EnsureInScopeAsync(item.WarehouseId, cancellationToken);
        return (await ToResponsesAsync([item], cancellationToken))[0];
    }

    public async Task<ExtraordinaryRouteReport> ReportAsync(DateTime? from, DateTime? to, CancellationToken cancellationToken)
    {
        var end = clock.ToBusinessDate(to ?? clock.UtcNow).Date;
        var start = from is { } value ? clock.ToBusinessDate(value).Date : end.AddDays(-30);
        var routes = await ListAsync(start, end, pendingOnly: false, cancellationToken);
        var rows = routes.GroupBy(item => item.Reason)
            .Select(group => new ExtraordinaryReasonRow(group.Key, ExtraordinaryRouteReasons.Label(group.Key), group.Count(),
                group.Count(item => item.Kind == RouteKinds.Urgent), group.Count(item => item.ApprovalStatus == ExtraordinaryApproval.Rejected),
                group.Sum(item => item.EstimatedKm ?? 0), group.Sum(item => item.TrackedKm ?? 0)))
            .OrderByDescending(row => row.Routes).ThenBy(row => row.Label).ToList();
        return new ExtraordinaryRouteReport(start, end, routes.Count, routes.Count(item => item.Kind == RouteKinds.Extraordinary),
            routes.Count(item => item.Kind == RouteKinds.Urgent),
            routes.Count(item => item.ApprovalStatus == ExtraordinaryApproval.Pending && item.Stage != ExtraordinaryRouteStages.Cancelled),
            routes.Count(item => item.ApprovalOverdue), routes.Count(item => item.ApprovalStatus == ExtraordinaryApproval.Rejected),
            routes.Sum(item => item.EstimatedKm ?? 0), routes.Sum(item => item.TrackedKm ?? 0), rows);
    }

    private async Task<List<ExtraordinaryRouteResponse>> ToResponsesAsync(IReadOnlyList<ExtraordinaryRoute> items, CancellationToken cancellationToken)
    {
        if (items.Count == 0) return [];
        var orderIds = items.SelectMany(item => item.Load!.Orders.Select(stop => stop.OrderId)).Distinct().ToList();
        var orders = await db.DeliveryOrders.AsNoTracking().Where(order => orderIds.Contains(order.Id))
            .Select(order => new { order.Id, order.ExternalFolio, order.Customer, order.DeliveryAddress, order.Status })
            .ToDictionaryAsync(order => order.Id, cancellationToken);
        var vehicleIds = items.Select(item => item.Load!.VehicleId).Distinct().ToList();
        var vehicles = await db.Vehicles.AsNoTracking().Where(vehicle => vehicleIds.Contains(vehicle.Id))
            .ToDictionaryAsync(vehicle => vehicle.Id, vehicle => vehicle.Name, cancellationToken);
        var userIds = items.SelectMany(item => new[] { item.RequestedByUserId, item.DecidedByUserId, item.Load!.DriverUserId, item.Load.ReturnedByUserId })
            .Where(id => id is not null).Select(id => id!).Distinct().ToList();
        var users = await db.AuthUsers.AsNoTracking().Where(user => userIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.Username, cancellationToken);
        var loadIds = items.Select(item => item.LoadId).ToList();
        var positions = (await db.VehiclePositions.AsNoTracking().Where(position => position.LoadId != null && loadIds.Contains(position.LoadId.Value))
                .OrderBy(position => position.RecordedAtUtc)
                .Select(position => new { LoadId = position.LoadId!.Value, position.Latitude, position.Longitude })
                .ToListAsync(cancellationToken))
            .GroupBy(position => position.LoadId)
            .ToDictionary(group => group.Key, group => PathKm(group.Select(position => (position.Latitude, position.Longitude)).ToList()));

        var today = clock.Today;
        var isApprover = currentUser.IsInAnyRole(Approvers);
        return items.Select(item =>
        {
            var load = item.Load!;
            var stage = ExtraordinaryRouteStages.Of(item.ApprovalStatus, load.Status);
            var pending = item.ApprovalStatus == ExtraordinaryApproval.Pending && load.Status != LoadStatus.Cancelled;
            string? Name(string? id) => id is null ? null : users.GetValueOrDefault(id, id);
            string[] actions = pending && isApprover && item.RequestedByUserId != currentUser.Id ? ["approve", "reject"] : [];
            return new ExtraordinaryRouteResponse(item.Id, item.Folio, load.Id, load.Folio, item.Kind, RouteKinds.Label(item.Kind),
                item.Reason, ExtraordinaryRouteReasons.Label(item.Reason), item.Justification, item.Priority, item.WarehouseId, load.RouteDate,
                load.VehicleId, vehicles.GetValueOrDefault(load.VehicleId, "Unidad"), load.DriverUserId, Name(load.DriverUserId),
                item.RequestedByUserId, Name(item.RequestedByUserId), item.RequestedAtUtc, item.ApprovalStatus,
                ExtraordinaryApproval.Label(item.ApprovalStatus), item.ApprovalDueDate,
                RequiresPostApproval: pending && item.Kind == RouteKinds.Urgent && !NotDispatched.Contains(load.Status),
                ApprovalOverdue: pending && today > item.ApprovalDueDate.Date,
                Name(item.DecidedByUserId), item.DecidedAtUtc, item.DecisionNotes, item.DecidedAfterDispatch, stage,
                ExtraordinaryRouteStages.Label(stage), load.Status.ToString(), load.TotalWeight, item.EstimatedKm,
                positions.TryGetValue(load.Id, out var km) ? km : null,
                load.Orders.OrderBy(stop => stop.Sequence).Select(stop =>
                {
                    var order = orders.GetValueOrDefault(stop.OrderId);
                    return new ExtraordinaryRouteOrder(stop.OrderId, order?.ExternalFolio, order?.Customer ?? string.Empty,
                        order?.DeliveryAddress ?? string.Empty, stop.AssignedWeight,
                        order is null ? string.Empty : WorkflowDefinitions.StatusLabel(order.Status));
                }).ToList(),
                Timeline(item, load, Name), actions);
        }).ToList();
    }

    private static List<ExtraordinaryRouteEvent> Timeline(ExtraordinaryRoute item, Load load, Func<string?, string?> name)
    {
        var events = new List<ExtraordinaryRouteEvent>
        {
            new(ExtraordinaryRouteStages.Requested, "Solicitada", item.RequestedAtUtc, name(item.RequestedByUserId), item.Justification),
        };
        if (load.DispatchedAtUtc is { } dispatched) events.Add(new(ExtraordinaryRouteStages.InRoute, "En ruta", dispatched, name(load.DriverUserId), null));
        if (item.DecidedAtUtc is { } decided)
        {
            var approved = item.ApprovalStatus == ExtraordinaryApproval.Approved;
            events.Add(new(approved ? ExtraordinaryRouteStages.Approved : ExtraordinaryRouteStages.Rejected,
                (approved ? "Aprobada" : "Rechazada") + (item.DecidedAfterDispatch ? " (posterior a la salida)" : string.Empty),
                decided, name(item.DecidedByUserId), item.DecisionNotes));
        }

        if (load.Status is LoadStatus.Finished or LoadStatus.Returned && load.CompletedAtUtc is { } completed)
            events.Add(new(ExtraordinaryRouteStages.Closed, "Entregas cerradas", completed, null, null));
        if (load.ReturnedAtUtc is { } returned)
            events.Add(new(ExtraordinaryRouteStages.Closed, "Unidad de regreso", returned, name(load.ReturnedByUserId), load.ReturnLocation));
        if (load.Status == LoadStatus.Cancelled && item.ApprovalStatus != ExtraordinaryApproval.Rejected && load.CompletedAtUtc is { } cancelled)
            events.Add(new(ExtraordinaryRouteStages.Cancelled, "Carga cancelada", cancelled, null, null));
        return events.OrderBy(entry => entry.AtUtc).ToList();
    }

    // ------------------------------------------------------------------ Apoyo

    /// <summary>Kilómetros en línea recta: salida → paradas en secuencia → retorno (solo puntos con coordenadas válidas).</summary>
    private async Task<decimal?> EstimateKmAsync(Load load, CancellationToken cancellationToken)
    {
        var warehouseIds = new[] { load.OriginWarehouseId, load.ReturnWarehouseId }.Where(id => id is not null).Select(id => id!.Value).ToList();
        var warehouses = await db.Warehouses.AsNoTracking().Where(item => warehouseIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => (item.Latitude, item.Longitude), cancellationToken);
        var orderIds = load.Orders.Select(item => item.OrderId).ToList();
        var stops = await db.DeliveryOrders.AsNoTracking().Where(order => orderIds.Contains(order.Id))
            .ToDictionaryAsync(order => order.Id, order => (order.DeliveryLatitude, order.DeliveryLongitude), cancellationToken);

        var path = new List<(decimal? Latitude, decimal? Longitude)>();
        if ((load.OriginWarehouseId ?? load.ReturnWarehouseId) is { } origin && warehouses.TryGetValue(origin, out var start)) path.Add(start);
        path.AddRange(load.Orders.OrderBy(item => item.Sequence).Select(item => stops.GetValueOrDefault(item.OrderId)));
        if (load.ReturnWarehouseId is { } back && warehouses.TryGetValue(back, out var end)) path.Add(end);

        var usable = path.Where(point => GeoSanity.IsUsable(point.Latitude, point.Longitude))
            .Select(point => (point.Latitude!.Value, point.Longitude!.Value)).ToList();
        return usable.Count < 2 ? null : PathKm(usable);
    }

    private static decimal PathKm(IReadOnlyList<(decimal Latitude, decimal Longitude)> points)
    {
        double total = 0;
        for (var i = 1; i < points.Count; i++)
        {
            total += RouteOptimizer.HaversineKm(((double)points[i - 1].Latitude, (double)points[i - 1].Longitude),
                ((double)points[i].Latitude, (double)points[i].Longitude));
        }

        return Math.Round((decimal)total, 2);
    }

    private async Task<int?> ResolveOriginAsync(int? requested, CancellationToken cancellationToken)
    {
        var current = scope is null ? WarehouseScope.Global : await scope.RequireAsync(cancellationToken);
        if (current.IsGlobal) return requested;
        if (requested is { } id && id != current.WarehouseId)
        {
            throw new ForbiddenException("Solo puedes solicitar rutas que salgan de tu sucursal.", "scope.foreign_warehouse");
        }

        return current.WarehouseId;
    }

    private async Task<IQueryable<ExtraordinaryRoute>> ScopedAsync(CancellationToken cancellationToken)
    {
        var query = db.ExtraordinaryRoutes.AsNoTracking().Include(item => item.Load).ThenInclude(load => load!.Orders).AsQueryable();
        var current = scope is null ? WarehouseScope.Global : await scope.RequireAsync(cancellationToken);
        return current.IsGlobal ? query : query.Where(item => item.WarehouseId == null || item.WarehouseId == current.WarehouseId);
    }

    private async Task EnsureInScopeAsync(int? warehouseId, CancellationToken cancellationToken)
    {
        var current = scope is null ? WarehouseScope.Global : await scope.RequireAsync(cancellationToken);
        if (!current.Allows(warehouseId))
        {
            throw new ForbiddenException("La ruta extraordinaria es de otra sucursal.", "scope.foreign_warehouse");
        }
    }

    private static string Link(int id) => $"/routes?extraordinary={id}";

    private static string Shorten(string value, int max) => value.Length <= max ? value : value[..(max - 1)] + "…";
}
