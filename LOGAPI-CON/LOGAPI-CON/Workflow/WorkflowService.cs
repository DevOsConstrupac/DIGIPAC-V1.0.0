using LOGAPI_CON.Data;
using LOGAPI_CON.DTOs;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using LOGAPI_CON.Notifications;
using LOGAPI_CON.Security;
using LOGAPI_CON.Services;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Workflow;

/// <summary>
/// Bandeja de tareas por departamento e interfaz de trabajo de cada pedido.
/// </summary>
public sealed class WorkflowService(
    AppDbContext db,
    ICurrentUser currentUser,
    OrderTransitionService transitions,
    PartialDeliveryService partialDeliveries,
    INotificationService notifications,
    IUserScope scope)
{
    private const int PageSize = 25;

    public async Task<WorkflowInboxResponse> GetInboxAsync(
        string? department,
        string? search,
        bool onlyMine,
        int page,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var role = currentUser.Role;
        var supervisory = WorkflowDefinitions.IsSupervisory(role);

        // Departamento efectivo: un usuario operativo solo ve el suyo; los roles de supervisión pueden filtrar.
        string? effectiveDepartment = supervisory
            ? (string.IsNullOrWhiteSpace(department) ? null : department.Trim())
            : role;

        if (!supervisory && !WorkflowDefinitions.DepartmentLabels.ContainsKey(role ?? string.Empty))
        {
            return new WorkflowInboxResponse([], 1, PageSize, 0, 1, [], [], false, role);
        }

        var ownedStatuses = effectiveDepartment is null
            ? WorkflowDefinitions.All.Select(stage => stage.Status).ToList()
            : WorkflowDefinitions.StatusesOwnedBy(effectiveDepartment).ToList();

        var query = db.DeliveryOrders.AsNoTracking().Where(order => ownedStatuses.Contains(order.Status));

        // Sucursal: los roles operativos (y Supervisor) solo ven los pedidos de su almacén; los globales, todos.
        var warehouse = await scope.RequireAsync(cancellationToken);
        if (!warehouse.IsGlobal)
        {
            query = query.Where(order => order.SalesWarehouseId == null || order.SalesWarehouseId == warehouse.WarehouseId);
        }

        if (string.Equals(role, AppRoles.Driver, StringComparison.OrdinalIgnoreCase))
        {
            // Un chofer solo ve los pedidos de cargas sin chofer asignado o asignadas a él.
            query = query.Where(order => db.LoadOrders.Any(item =>
                item.OrderId == order.Id &&
                LoadLifecycleService.ActiveStatuses.Contains(item.Load.Status) &&
                (item.Load.DriverUserId == null || item.Load.DriverUserId == userId)));
        }

        if (onlyMine)
        {
            query = query.Where(order => order.AssignedToUserId == userId);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            var isNumber = int.TryParse(term, out var numericId);

            query = query.Where(order =>
                (isNumber && order.Id == numericId) ||
                order.Customer.Contains(term) ||
                order.DeliveryAddress.Contains(term) ||
                order.Sector.Contains(term) ||
                (order.ExternalFolio != null && order.ExternalFolio.Contains(term)));
        }

        var total = await query.CountAsync(cancellationToken);
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var rows = await query
            .OrderByDescending(order => order.IsPriority)
            .ThenBy(order => order.PriorityLevel)
            .ThenBy(order => order.StageEnteredAtUtc ?? order.CreatedAt)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(order => new
            {
                order.Id,
                order.ExternalFolio,
                order.Customer,
                order.DeliveryAddress,
                order.Sector,
                order.Weight,
                order.Status,
                order.AssignedToUserId,
                AssignedToUsername = db.AuthUsers.Where(user => user.Id == order.AssignedToUserId)
                    .Select(user => user.Username).FirstOrDefault(),
                StageEnteredAtUtc = order.StageEnteredAtUtc ?? order.CreatedAt,
                order.ScheduledDate,
                order.IsPriority,
                order.PriorityLevel
            })
            .ToListAsync(cancellationToken);

        var items = rows.Select(row =>
        {
            var stage = WorkflowDefinitions.GetStage(row.Status)!;
            return new WorkflowInboxItem(
                row.Id,
                row.ExternalFolio,
                row.Customer,
                row.DeliveryAddress,
                row.Sector,
                row.Weight,
                row.Status,
                WorkflowDefinitions.StatusLabel(row.Status),
                stage.Department,
                WorkflowDefinitions.DepartmentLabel(stage.Department),
                stage.TaskTitle,
                row.AssignedToUserId,
                row.AssignedToUsername,
                row.StageEnteredAtUtc,
                row.ScheduledDate,
                row.IsPriority,
                row.PriorityLevel,
                WorkflowDefinitions.CanAct(role, stage),
                row.AssignedToUserId == userId);
        }).ToList();

        var departments = await CountByDepartmentAsync(supervisory, role, cancellationToken);

        List<PendingReturnTask> pendingReturns = supervisory || string.Equals(role, AppRoles.Logistics, StringComparison.OrdinalIgnoreCase)
            ? await GetPendingReturnsAsync(cancellationToken)
            : [];

        return new WorkflowInboxResponse(items, page, PageSize, total, totalPages, departments, pendingReturns, supervisory, supervisory ? null : role);
    }

    private async Task<List<DepartmentCount>> CountByDepartmentAsync(bool supervisory, string? role, CancellationToken cancellationToken)
    {
        var allStatuses = WorkflowDefinitions.All.Select(stage => stage.Status).ToList();

        var counts = await db.DeliveryOrders.AsNoTracking()
            .Where(order => allStatuses.Contains(order.Status))
            .GroupBy(order => order.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);

        return WorkflowDefinitions.DepartmentLabels
            .Where(entry => supervisory || string.Equals(entry.Key, role, StringComparison.OrdinalIgnoreCase))
            .Select(entry =>
            {
                var owned = WorkflowDefinitions.StatusesOwnedBy(entry.Key);
                return new DepartmentCount(entry.Key, entry.Value, counts.Where(c => owned.Contains(c.Status)).Sum(c => c.Count));
            })
            .ToList();
    }

    private async Task<List<PendingReturnTask>> GetPendingReturnsAsync(CancellationToken cancellationToken)
    {
        return await db.Loads.AsNoTracking()
            .Where(load => load.Status == LoadStatus.Finished || load.Status == LoadStatus.InTransit)
            .OrderBy(load => load.Status == LoadStatus.Finished ? 0 : 1)
            .ThenBy(load => load.CompletedAtUtc)
            .Select(load => new PendingReturnTask(
                load.Id,
                load.VehicleId,
                db.Vehicles.Where(vehicle => vehicle.Id == load.VehicleId).Select(vehicle => vehicle.Name).FirstOrDefault() ?? "Unidad",
                db.Vehicles.Where(vehicle => vehicle.Id == load.VehicleId).Select(vehicle => vehicle.LicensePlate).FirstOrDefault() ?? string.Empty,
                load.RouteDate,
                load.ReturnWarehouseId,
                db.Warehouses.Where(item => item.Id == load.ReturnWarehouseId).Select(item => item.Name).FirstOrDefault(),
                db.Warehouses.Where(item => item.Id == load.ReturnWarehouseId).Select(item => item.Type).FirstOrDefault(),
                load.CompletedAtUtc,
                load.Orders.Count))
            .Take(50)
            .ToListAsync(cancellationToken);
    }

    public async Task<OrderWorkDetail> GetDetailAsync(int orderId, CancellationToken cancellationToken)
    {
        var order = await db.DeliveryOrders.AsNoTracking().FirstOrDefaultAsync(item => item.Id == orderId, cancellationToken)
            ?? throw new NotFoundException("No se encontró el pedido.", "order.not_found");
        await EnsureInScopeAsync(order, cancellationToken);

        var role = currentUser.Role;
        var stage = WorkflowDefinitions.GetStage(order.Status);
        var load = await GetLoadInfoAsync(order.Id, cancellationToken);
        var canAct = stage is not null && WorkflowDefinitions.CanAct(role, stage) && DriverOwnsLoad(load);

        var historyRows = await db.OrderStatusHistories.AsNoTracking()
            .Where(item => item.OrderId == orderId)
            .OrderBy(item => item.ChangedAt).ThenBy(item => item.Id)
            .Select(item => new
            {
                item.Id,
                item.PreviousStatus,
                item.NewStatus,
                item.ChangedAt,
                item.ChangedByUserId,
                Username = db.AuthUsers.Where(user => user.Id == item.ChangedByUserId).Select(user => user.Username).FirstOrDefault(),
                item.Reason,
                item.TicketReference
            })
            .ToListAsync(cancellationToken);

        var history = historyRows.Select(row => new OrderHistoryEntry(
            row.Id, row.PreviousStatus, WorkflowDefinitions.StatusLabel(row.PreviousStatus),
            row.NewStatus, WorkflowDefinitions.StatusLabel(row.NewStatus),
            row.ChangedAt, row.ChangedByUserId, row.Username, row.Reason, row.TicketReference)).ToList();

        var stageStart = order.StageEnteredAtUtc ?? order.CreatedAt;
        var evidenceCount = await db.DeliveryEvidences.CountAsync(item => item.OrderId == orderId, cancellationToken);
        var evidenceSinceStage = await db.DeliveryEvidences.CountAsync(
            item => item.OrderId == orderId && item.UploadedAtUtc >= stageStart, cancellationToken);

        var partials = await db.PartialDeliveries.AsNoTracking()
            .Where(item => item.OrderId == orderId)
            .OrderBy(item => item.RegisteredAtUtc)
            .ToListAsync(cancellationToken);

        var assignedUsername = order.AssignedToUserId is null
            ? null
            : await db.AuthUsers.AsNoTracking().Where(user => user.Id == order.AssignedToUserId)
                .Select(user => user.Username).FirstOrDefaultAsync(cancellationToken);

        return new OrderWorkDetail(
            order,
            WorkflowDefinitions.StatusLabel(order.Status),
            stage is null ? null : ToDto(stage),
            canAct,
            stage is null,
            order.AssignedToUserId,
            assignedUsername,
            load,
            history,
            evidenceCount,
            evidenceSinceStage,
            partials,
            order.Weight - partials.Sum(item => item.DeliveredWeight),
            Convert.ToBase64String(order.RowVersion));
    }

    public async Task ClaimAsync(int orderId, bool release, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var (order, _) = await LoadActionableAsync(orderId, cancellationToken);

        if (release)
        {
            if (order.AssignedToUserId != userId && !WorkflowDefinitions.IsSupervisory(currentUser.Role))
            {
                throw new ForbiddenException("Solo quien tomó la tarea puede liberarla.", "workflow.not_assignee");
            }

            order.AssignedToUserId = null;
            order.AssignedAtUtc = null;
        }
        else
        {
            if (order.AssignedToUserId is not null && order.AssignedToUserId != userId &&
                !WorkflowDefinitions.IsSupervisory(currentUser.Role))
            {
                throw new ConflictException("Otro usuario de tu departamento ya tomó esta tarea.", "workflow.already_claimed");
            }

            order.AssignedToUserId = userId;
            order.AssignedAtUtc = DateTime.UtcNow;
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Ejecuta una acción de la etapa actual identificada por su código (interfaz de trabajo).</summary>
    public Task<OrderWorkDetail> ExecuteAsync(
        int orderId,
        string actionCode,
        WorkflowActionRequest request,
        CancellationToken cancellationToken)
        => ExecuteCoreAsync(
            orderId,
            stage =>
            {
                var action = stage.Actions.FirstOrDefault(item => string.Equals(item.Code, actionCode, StringComparison.OrdinalIgnoreCase))
                    ?? throw new BadRequestException(
                        $"La acción '{actionCode}' no está disponible para la etapa \"{stage.TaskTitle}\".",
                        "workflow.action_not_available");

                return (action, action.Path);
            },
            request,
            ticketReference: null,
            cancellationToken);

    /// <summary>
    /// Cambio de estatus expresado como estatus destino (endpoint heredado PATCH /api/Orders/{id}/estatus).
    /// Solo se permite si el destino forma parte de una acción de la etapa actual: no hay saltos de etapa,
    /// ni reactivación de pedidos terminados, ni transiciones fuera del departamento responsable.
    /// </summary>
    public Task<OrderWorkDetail> ExecuteTransitionAsync(
        int orderId,
        OrderStatus targetStatus,
        bool isRollback,
        WorkflowActionRequest request,
        string? ticketReference,
        CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(targetStatus))
        {
            throw new BadRequestException("El estatus indicado no existe.", "workflow.invalid_status");
        }

        return ExecuteCoreAsync(
            orderId,
            stage => ResolveTransition(stage, targetStatus, isRollback),
            request,
            ticketReference,
            cancellationToken);
    }

    /// <summary>
    /// Busca la acción de la etapa cuyo recorrido incluye el estatus destino y devuelve el recorrido
    /// hasta ese estatus (los estatus intermedios también son etapas válidas del flujo).
    /// </summary>
    private static (WorkflowAction Action, IReadOnlyList<OrderStatus> Path) ResolveTransition(
        WorkflowStage stage,
        OrderStatus targetStatus,
        bool isRollback)
    {
        foreach (var action in stage.Actions)
        {
            if (action.Kind == WorkflowActionKind.Navigate)
            {
                continue;
            }

            var index = action.Path.ToList().IndexOf(targetStatus);

            if (index < 0)
            {
                continue;
            }

            if (isRollback && action.Kind != WorkflowActionKind.Return)
            {
                continue;
            }

            if (action.Kind == WorkflowActionKind.Partial)
            {
                throw new BusinessRuleException(
                    "La entrega parcial se registra en POST /api/orders/{id}/partial-deliveries (requiere peso entregado y nueva fecha).",
                    "workflow.partial_requires_dedicated_endpoint");
            }

            return (action, action.Path.Take(index + 1).ToList());
        }

        var navigation = stage.Actions.FirstOrDefault(action => action.Kind == WorkflowActionKind.Navigate);
        var hint = navigation is null
            ? string.Empty
            : $" Esta etapa se resuelve desde el módulo {navigation.NavigateTo}.";

        throw new ConflictException(
            $"El flujo no permite pasar de \"{WorkflowDefinitions.StatusLabel(stage.Status)}\" a " +
            $"\"{WorkflowDefinitions.StatusLabel(targetStatus)}\"{(isRollback ? " como devolución" : string.Empty)}.{hint}",
            "workflow.transition_not_allowed");
    }

    private async Task<OrderWorkDetail> ExecuteCoreAsync(
        int orderId,
        Func<WorkflowStage, (WorkflowAction Action, IReadOnlyList<OrderStatus> Path)> resolveAction,
        WorkflowActionRequest request,
        string? ticketReference,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var (order, stage) = await LoadActionableAsync(orderId, cancellationToken);

        if (!string.IsNullOrWhiteSpace(request.RowVersion))
        {
            try
            {
                db.Entry(order).Property(item => item.RowVersion).OriginalValue = Convert.FromBase64String(request.RowVersion);
            }
            catch (FormatException)
            {
                throw new BadRequestException("La versión del pedido no es válida. Recarga la página.", "workflow.invalid_row_version");
            }
        }

        var (action, path) = resolveAction(stage);

        var reason = request.Reason?.Trim();

        if (action.RequiresReason && (string.IsNullOrWhiteSpace(reason) || reason.Length < 3))
        {
            throw new BadRequestException("Esta acción requiere un motivo de al menos 3 caracteres.", "workflow.reason_required");
        }

        var finalReason = string.IsNullOrWhiteSpace(reason) ? action.Label : reason;

        if (!string.IsNullOrWhiteSpace(request.Comments))
        {
            finalReason = $"{finalReason} · {request.Comments.Trim()}";
        }

        switch (action.Kind)
        {
            case WorkflowActionKind.Navigate:
                throw new BusinessRuleException(
                    $"Esta tarea se resuelve desde el módulo {action.NavigateTo}.", "workflow.action_is_navigation");

            case WorkflowActionKind.Partial:
                await partialDeliveries.RegisterAsync(
                    order,
                    request.DeliveredWeight ?? 0m,
                    reason ?? string.Empty,
                    request.Comments,
                    request.RescheduledDate,
                    userId,
                    cancellationToken);
                break;

            case WorkflowActionKind.Deliver:
            {
                var stageStart = order.StageEnteredAtUtc ?? order.CreatedAt;
                var hasEvidence = await db.DeliveryEvidences.AnyAsync(
                    item => item.OrderId == order.Id && item.UploadedAtUtc >= stageStart, cancellationToken);

                if (!hasEvidence)
                {
                    throw new BusinessRuleException(
                        "Antes de registrar la entrega sube al menos una fotografía de evidencia.",
                        "workflow.evidence_required");
                }

                await transitions.ApplyAsync(order, path, userId, finalReason, ticketReference, cancellationToken);
                break;
            }

            // Cancelar libera las reservas dentro de OrderTransitionService.ApplyAsync.
            default:
                await transitions.ApplyAsync(order, path, userId, finalReason, ticketReference, cancellationToken);
                break;
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await notifications.PublishPendingAsync(cancellationToken);

        db.ChangeTracker.Clear();
        return await GetDetailAsync(orderId, cancellationToken);
    }

    // ------------------------------------------------------------------ Acciones en masa

    /// <summary>Máximo de órdenes por acción en masa (una página del panel son 25).</summary>
    public const int BulkMaxOrders = 100;

    /// <summary>
    /// Estatus destino a los que pueden pasar TODAS las órdenes seleccionadas según su etapa actual.
    /// Se excluyen las acciones que se resuelven en otro módulo (ruteo, cargas) y la entrega parcial,
    /// que exige captura individual de peso y fecha.
    /// </summary>
    public async Task<BulkTransitionOptionsResponse> GetBulkOptionsAsync(
        IReadOnlyCollection<int> orderIds,
        CancellationToken cancellationToken)
    {
        RequireBulkRole();
        var ids = NormalizeBulkIds(orderIds);

        Dictionary<OrderStatus, BulkTransitionOption>? common = null;

        foreach (var id in ids)
        {
            var (_, stage) = await LoadActionableAsync(id, cancellationToken);
            var reachable = BulkTargets(stage);

            if (common is null)
            {
                common = reachable;
                continue;
            }

            foreach (var status in common.Keys.ToList())
            {
                if (!reachable.TryGetValue(status, out var other))
                {
                    common.Remove(status);
                }
                else if (other.RequiresReason && !common[status].RequiresReason)
                {
                    common[status] = common[status] with { RequiresReason = true };
                }
            }
        }

        db.ChangeTracker.Clear();
        return new BulkTransitionOptionsResponse(ids.Count, common?.Values.ToList() ?? []);
    }

    /// <summary>
    /// Mueve todas las órdenes seleccionadas al mismo estatus en una sola transacción: primero valida
    /// cada orden (etapa, permisos, motivo, evidencia) y solo si TODAS son válidas aplica los cambios.
    /// Si una falla no se modifica ninguna (todo o nada).
    /// </summary>
    public async Task<BulkTransitionResponse> BulkTransitionAsync(
        BulkTransitionRequest request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        RequireBulkRole();
        var ids = NormalizeBulkIds(request.OrderIds);

        if (!Enum.IsDefined(request.TargetStatus))
        {
            throw new BadRequestException("El estatus indicado no existe.", "workflow.invalid_status");
        }

        var reason = request.Reason?.Trim();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var plans = new List<(DeliveryOrder Order, IReadOnlyList<OrderStatus> Path, OrderStatus Previous, string Reason)>();
        var failures = new List<string>();

        foreach (var id in ids)
        {
            try
            {
                var (order, stage) = await LoadActionableAsync(id, cancellationToken);
                var (action, path) = ResolveTransition(stage, request.TargetStatus, isRollback: false);

                if (action.RequiresReason && (string.IsNullOrWhiteSpace(reason) || reason.Length < 3))
                {
                    throw new BadRequestException("requiere un motivo de al menos 3 caracteres.", "workflow.reason_required");
                }

                if (action.Kind == WorkflowActionKind.Deliver)
                {
                    var stageStart = order.StageEnteredAtUtc ?? order.CreatedAt;
                    var hasEvidence = await db.DeliveryEvidences.AnyAsync(
                        item => item.OrderId == order.Id && item.UploadedAtUtc >= stageStart, cancellationToken);

                    if (!hasEvidence)
                    {
                        throw new BusinessRuleException("no tiene evidencia fotográfica de entrega.", "workflow.evidence_required");
                    }
                }

                var finalReason = string.IsNullOrWhiteSpace(reason) ? $"{action.Label} (acción en masa)" : reason;
                plans.Add((order, path, order.Status, finalReason));
            }
            catch (AppException error)
            {
                failures.Add($"#{id}: {error.Message}");
            }
        }

        if (failures.Count > 0)
        {
            var detail = string.Join(" · ", failures.Take(5));
            var more = failures.Count > 5 ? $" (y {failures.Count - 5} más)" : string.Empty;
            throw new ConflictException(
                $"No se aplicó ningún cambio: {failures.Count} de {ids.Count} órdenes no pueden pasar a " +
                $"\"{WorkflowDefinitions.StatusLabel(request.TargetStatus)}\". {detail}{more}",
                "workflow.bulk_rejected");
        }

        foreach (var plan in plans)
        {
            await transitions.ApplyAsync(plan.Order, plan.Path, userId, plan.Reason, ticketReference: null, cancellationToken);
            // Cada orden se guarda dentro de la misma transacción para que los efectos sobre cargas e
            // inventario vean los cambios de las anteriores; el commit final confirma todo junto.
            await db.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        await notifications.PublishPendingAsync(cancellationToken);

        var items = plans
            .Select(plan => new BulkTransitionItem(
                plan.Order.Id, plan.Previous, plan.Order.Status, WorkflowDefinitions.StatusLabel(plan.Order.Status)))
            .ToList();

        db.ChangeTracker.Clear();
        return new BulkTransitionResponse(items.Count, items);
    }

    private void RequireBulkRole()
    {
        if (!WorkflowDefinitions.IsSupervisory(currentUser.Role))
        {
            throw new ForbiddenException(
                "Las acciones en masa solo están disponibles para Administración, Dirección e IT.",
                "workflow.bulk_forbidden");
        }
    }

    private static List<int> NormalizeBulkIds(IReadOnlyCollection<int>? orderIds)
    {
        var ids = (orderIds ?? []).Where(id => id > 0).Distinct().ToList();

        if (ids.Count == 0)
        {
            throw new BadRequestException("Selecciona al menos una orden.", "workflow.bulk_empty");
        }

        if (ids.Count > BulkMaxOrders)
        {
            throw new BadRequestException($"Selecciona como máximo {BulkMaxOrders} órdenes por acción.", "workflow.bulk_too_many");
        }

        return ids;
    }

    /// <summary>Destinos alcanzables desde una etapa con la misma resolución que <see cref="ResolveTransition"/>.</summary>
    private static Dictionary<OrderStatus, BulkTransitionOption> BulkTargets(WorkflowStage stage)
    {
        var targets = new Dictionary<OrderStatus, BulkTransitionOption>();

        foreach (var action in stage.Actions)
        {
            if (action.Kind is WorkflowActionKind.Navigate or WorkflowActionKind.Partial)
            {
                continue;
            }

            foreach (var status in action.Path)
            {
                if (status == stage.Status)
                {
                    continue;
                }

                targets.TryAdd(status, new BulkTransitionOption(
                    status,
                    WorkflowDefinitions.StatusLabel(status),
                    action.Kind.ToString(),
                    action.RequiresReason,
                    action.Style));
            }
        }

        return targets;
    }

    /// <summary>Un pedido de otra sucursal no existe para el usuario (404, no revela su existencia).</summary>
    private async Task EnsureInScopeAsync(DeliveryOrder order, CancellationToken cancellationToken)
    {
        var warehouse = await scope.RequireAsync(cancellationToken);
        if (!warehouse.Allows(order.SalesWarehouseId))
            throw new NotFoundException("No se encontró el pedido.", "order.not_found");
    }

    private async Task<(DeliveryOrder Order, WorkflowStage Stage)> LoadActionableAsync(int orderId, CancellationToken cancellationToken)
    {
        var order = await db.DeliveryOrders.FirstOrDefaultAsync(item => item.Id == orderId, cancellationToken)
            ?? throw new NotFoundException("No se encontró el pedido.", "order.not_found");
        await EnsureInScopeAsync(order, cancellationToken);

        var stage = WorkflowDefinitions.GetStage(order.Status)
            ?? throw new ConflictException(
                $"El pedido está {WorkflowDefinitions.StatusLabel(order.Status).ToLowerInvariant()} y ya no tiene tareas pendientes.",
                "workflow.no_pending_task");

        if (!WorkflowDefinitions.CanAct(currentUser.Role, stage))
        {
            throw new ForbiddenException(
                $"Esta tarea le corresponde a {WorkflowDefinitions.DepartmentLabel(stage.Department)}.",
                "workflow.not_your_department");
        }

        if (stage.Department == AppRoles.Driver)
        {
            var load = await GetLoadInfoAsync(order.Id, cancellationToken);

            if (!DriverOwnsLoad(load))
            {
                throw new ForbiddenException("Este pedido pertenece a la carga de otro chofer.", "workflow.not_your_load");
            }
        }

        return (order, stage);
    }

    private bool DriverOwnsLoad(OrderLoadInfo? load) =>
        !currentUser.IsInRole(AppRoles.Driver) ||
        load?.DriverUserId is null ||
        load.DriverUserId == currentUser.Id;

    private async Task<OrderLoadInfo?> GetLoadInfoAsync(int orderId, CancellationToken cancellationToken)
    {
        var row = await db.LoadOrders.AsNoTracking()
            .Where(item => item.OrderId == orderId && item.Load.Status != LoadStatus.Cancelled)
            .OrderByDescending(item => item.LoadId)
            .Select(item => new
            {
                item.LoadId,
                item.Load.Status,
                item.Load.VehicleId,
                item.Load.RouteDate,
                item.Load.DriverUserId,
                item.Load.OriginWarehouseId,
                item.Load.ReturnWarehouseId,
                item.Sequence,
                Stops = item.Load.Orders.Count,
                Vehicle = db.Vehicles.Where(vehicle => vehicle.Id == item.Load.VehicleId)
                    .Select(vehicle => new { vehicle.Name, vehicle.LicensePlate }).FirstOrDefault(),
                DriverUsername = db.AuthUsers.Where(user => user.Id == item.Load.DriverUserId)
                    .Select(user => user.Username).FirstOrDefault()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return null;
        }

        var warehouseIds = new[] { row.OriginWarehouseId, row.ReturnWarehouseId }.Where(id => id.HasValue).Select(id => id!.Value).ToList();
        var warehouses = await db.Warehouses.AsNoTracking()
            .Where(item => warehouseIds.Contains(item.Id))
            .Select(item => new WarehouseSummary(item.Id, item.Code, item.Name, item.Address, item.Type, item.Latitude, item.Longitude))
            .ToListAsync(cancellationToken);

        var returnDestination = warehouses.FirstOrDefault(item => item.Id == row.ReturnWarehouseId);
        var origin = warehouses.FirstOrDefault(item => item.Id == row.OriginWarehouseId) ?? returnDestination;

        return new OrderLoadInfo(
            row.LoadId,
            row.Status,
            row.VehicleId,
            row.Vehicle?.Name ?? "Unidad",
            row.Vehicle?.LicensePlate ?? string.Empty,
            row.RouteDate,
            row.DriverUserId,
            row.DriverUsername,
            row.Sequence,
            row.Stops,
            origin,
            returnDestination);
    }

    private static WorkflowStageDto ToDto(WorkflowStage stage) => new(
        stage.Status,
        WorkflowDefinitions.StatusLabel(stage.Status),
        stage.Department,
        WorkflowDefinitions.DepartmentLabel(stage.Department),
        stage.TaskTitle,
        stage.Instructions,
        stage.Actions.Select(action => new WorkflowActionDto(
            action.Code,
            action.Label,
            action.Kind.ToString(),
            action.RequiresReason,
            action.Style,
            action.NavigateTo,
            action.Help)).ToList());
}
