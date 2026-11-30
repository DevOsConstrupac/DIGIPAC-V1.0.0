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
/// Retorno de unidades (Logística avanzada · Etapa 4): cierre previo y validación GPS antes de liberar la unidad.
/// <list type="bullet">
/// <item>Paradas resueltas: los pedidos que siguen a bordo deben confirmarse uno por uno (regresan a Logística).</item>
/// <item>Material no entregado declarado si quedan pedidos a bordo o hubo entregas parciales.</item>
/// <item>Lectura GPS reciente (≤ 10 min), con precisión ≤ 100 m y a ≤ 300 m de la sucursal o almacén de llegada.</item>
/// </list>
/// Sin GPS válido o fuera de rango solo el Supervisor cierra, con motivo, y se levanta una incidencia automática.
/// </summary>
public sealed class LoadReturnService(
    AppDbContext db,
    LoadLifecycleService loads,
    OrderTransitionService transitions,
    ICurrentUser currentUser,
    IBusinessClock clock,
    INotificationService notifications)
{
    public const int MaxDistanceMeters = 300;
    public const int MaxAccuracyMeters = 100;
    public const int MaxFixAgeMinutes = 10;
    private const int FutureToleranceMinutes = 2;
    private const int MinUndeliveredNotes = 10;
    private const int MinOverrideReason = 10;

    public async Task<ReturnChecklistResponse> EvaluateAsync(int loadId, ReturnVehicleRequest request, CancellationToken cancellationToken) =>
        (await BuildAsync(loadId, request, cancellationToken)).Response;

    /// <summary>Registra el retorno si la lista de verificación pasa (o con autorización del supervisor para el GPS).</summary>
    public async Task<Load> RegisterAsync(int loadId, ReturnVehicleRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireId();
        var evaluation = await BuildAsync(loadId, request, cancellationToken);
        var checklist = evaluation.Response;

        if (!checklist.Items.First(item => item.Code == "stops").Passed)
        {
            var pending = string.Join(", ", checklist.OnBoardOrders.Select(order => order.Folio ?? $"#{order.OrderId}"));
            throw new BadRequestException(
                $"Confirma los pedidos que regresan a bordo sin entregar: {pending}.", "load.return_stops_unconfirmed");
        }

        if (!checklist.Items.First(item => item.Code == "undelivered").Passed)
        {
            throw new BadRequestException(
                $"Declara el material que regresa sin entregar (mínimo {MinUndeliveredNotes} caracteres).", "load.return_undelivered_required");
        }

        LogisticsIncident? incident = null;
        string? overrideReason = null;

        if (checklist.RequiresOverride)
        {
            var detail = GpsDetail(checklist);
            overrideReason = request.OverrideReason?.Trim();

            if (string.IsNullOrEmpty(overrideReason))
            {
                throw new BusinessRuleException(
                    $"{detail} Solo el supervisor puede autorizar el retorno, con motivo.",
                    checklist.GpsStatus == ReturnGpsStatuses.OutOfRange ? "load.return_out_of_range" : "load.return_gps_required");
            }

            if (!currentUser.IsInRole(AppRoles.Supervisor))
            {
                throw new ForbiddenException("Solo el supervisor puede autorizar un retorno sin GPS válido o fuera de rango.", "load.return_override_role");
            }

            if (overrideReason.Length < MinOverrideReason)
            {
                throw new BadRequestException(
                    $"Explica por qué se autoriza el retorno (mínimo {MinOverrideReason} caracteres).", "load.return_override_reason_required");
            }

            var description = $"{overrideReason} · {detail}";
            incident = new LogisticsIncident
            {
                Type = checklist.GpsStatus == ReturnGpsStatuses.OutOfRange
                    ? LogisticsIncidentTypes.ReturnOutOfRange
                    : LogisticsIncidentTypes.ReturnWithoutGps,
                Status = LogisticsIncidentStatus.Open,
                LoadId = loadId,
                WarehouseId = checklist.ArrivalWarehouseId,
                Title = Truncate($"Retorno autorizado ({checklist.GpsStatusLabel.ToLowerInvariant()}) · {evaluation.LoadFolio}", 200),
                Description = Truncate(description, 1000),
                RaisedByUserId = userId,
                RaisedAtUtc = clock.UtcNow,
            };
            db.LogisticsIncidents.Add(incident);
        }

        var (load, onBoard) = await loads.RegisterReturnAsync(loadId, request, userId, cancellationToken);

        load.ReturnAccuracyMeters = request.AccuracyMeters is { } accuracy ? Math.Round(accuracy, 2) : null;
        load.ReturnDistanceMeters = checklist.DistanceMeters;
        load.ReturnGpsCapturedAtUtc = request.CapturedAt is { } captured ? ToUtc(captured) : null;
        load.ReturnGpsStatus = checklist.GpsStatus;
        load.ReturnValidation = incident is null ? ReturnValidations.Validated : ReturnValidations.Override;
        load.ReturnUndeliveredNotes = Normalize(request.UndeliveredNotes);
        load.ReturnOverrideByUserId = incident is null ? null : userId;
        load.ReturnOverrideReason = incident is null ? null : Truncate(overrideReason!, 1000);

        foreach (var order in onBoard)
        {
            await transitions.ApplyAsync(order, OrderStatus.Returned, userId,
                "La unidad regresó sin completar la entrega; el pedido vuelve a Logística para reprogramarse.", cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);

        if (incident is { WarehouseId: { } warehouseId })
        {
            await notifications.QueueWarehouseNotificationAsync(warehouseId, [AppRoles.Logistics, AppRoles.Supervisor],
                DeliveryEvidenceService.Module, DeliveryEvidenceService.NotificationEntity, incident.Id,
                $"Incidencia {incident.Folio}: retorno autorizado", $"{evaluation.LoadFolio}: {incident.Description}",
                $"/routes?incident={incident.Id}", userId, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
        }

        return load;
    }

    private sealed record Evaluation(ReturnChecklistResponse Response, string LoadFolio);

    private async Task<Evaluation> BuildAsync(int loadId, ReturnVehicleRequest request, CancellationToken cancellationToken)
    {
        var load = await db.Loads.AsNoTracking().Include(item => item.Orders)
                       .FirstOrDefaultAsync(item => item.Id == loadId, cancellationToken)
                   ?? throw new NotFoundException("La carga no existe.", "load.not_found");

        if (load.Status == LoadStatus.Returned)
        {
            throw new ConflictException("El retorno de esta carga ya fue registrado.", "load.already_returned");
        }

        if (load.Status is not (LoadStatus.InTransit or LoadStatus.Finished))
        {
            throw new BusinessRuleException(
                "Solo se puede registrar el retorno de una carga que ya salió a ruta. " +
                "Si la unidad no salió, saca los pedidos de la ruta para liberar la carga.",
                "load.not_dispatched");
        }

        var targetWarehouseId = request.ReturnWarehouseId ?? load.ReturnWarehouseId
            ?? throw new BadRequestException(
                "Esta carga no tiene destino de retorno planeado; indica la sucursal o almacén de llegada.",
                "load.return_destination_required");

        var warehouse = await db.Warehouses.AsNoTracking()
                            .FirstOrDefaultAsync(item => item.Id == targetWarehouseId && item.IsActive, cancellationToken)
                        ?? throw new BadRequestException("La sucursal o almacén de retorno no existe o está inactivo.", "warehouse.invalid");

        // ---- Paradas y material
        var sequences = load.Orders.ToDictionary(item => item.OrderId, item => item.Sequence);
        var orders = await db.DeliveryOrders.AsNoTracking()
            .Where(order => sequences.Keys.Contains(order.Id))
            .Select(order => new { order.Id, order.ExternalFolio, order.Customer, order.Status })
            .ToListAsync(cancellationToken);

        var onBoard = orders
            .Where(order => LoadLifecycleService.StillOnBoardStatuses.Contains(order.Status))
            .OrderBy(order => sequences[order.Id])
            .Select(order => new ReturnOnBoardOrder(order.Id, order.ExternalFolio, order.Customer, sequences[order.Id],
                WorkflowDefinitions.StatusLabel(order.Status)))
            .ToList();

        var declared = (request.DeclaredReturnOrderIds ?? []).ToHashSet();
        var stopsPassed = declared.SetEquals(onBoard.Select(order => order.OrderId));
        var partials = orders.Count(order => order.Status == OrderStatus.PartiallyDelivered);
        var delivered = orders.Count - onBoard.Count;

        var notesRequired = onBoard.Count > 0 || partials > 0;
        var notes = Normalize(request.UndeliveredNotes);
        var notesPassed = !notesRequired || (notes?.Length ?? 0) >= MinUndeliveredNotes;

        // ---- GPS
        var (gpsStatus, distance) = EvaluateGps(request, warehouse);
        var gpsRecent = gpsStatus is ReturnGpsStatuses.Valid or ReturnGpsStatuses.OutOfRange or ReturnGpsStatuses.NoWarehouseLocation;
        var accuracy = request.AccuracyMeters is { } value ? Math.Round(value, 2) : (decimal?)null;

        var items = new List<ReturnChecklistItem>
        {
            new("stops", "Paradas resueltas", stopsPassed,
                onBoard.Count == 0
                    ? $"Las {orders.Count} paradas quedaron atendidas."
                    : $"{delivered} de {orders.Count} atendidas; {onBoard.Count} regresan a bordo y deben confirmarse."),
            new("undelivered", "Material no entregado declarado", notesPassed,
                notesRequired
                    ? $"Obligatorio: {onBoard.Count} pedido(s) a bordo y {partials} entrega(s) parcial(es)."
                    : "No hay material pendiente."),
            new("gps", "Ubicación GPS reciente y precisa", gpsRecent,
                gpsRecent
                    ? $"Lectura con precisión ±{accuracy:0} m."
                    : ReturnGpsStatuses.Label(gpsStatus) + $" (máximo {MaxFixAgeMinutes} min y ±{MaxAccuracyMeters} m)."),
            new("range", $"A no más de {MaxDistanceMeters} m de la llegada", gpsStatus == ReturnGpsStatuses.Valid,
                distance is { } meters
                    ? $"A {meters:0} m de {warehouse.Name}."
                    : gpsStatus == ReturnGpsStatuses.NoWarehouseLocation
                        ? $"{warehouse.Name} no tiene coordenadas registradas."
                        : "Sin distancia: falta una lectura GPS válida."),
        };

        var requiresOverride = gpsStatus != ReturnGpsStatuses.Valid;
        var response = new ReturnChecklistResponse(
            load.Id, warehouse.Id, warehouse.Name, items, onBoard, notesRequired,
            gpsStatus, ReturnGpsStatuses.Label(gpsStatus), distance, accuracy, MaxDistanceMeters, MaxAccuracyMeters,
            requiresOverride, currentUser.IsInRole(AppRoles.Supervisor), stopsPassed && notesPassed && !requiresOverride);

        return new Evaluation(response, load.Folio);
    }

    private (string Status, decimal? DistanceMeters) EvaluateGps(ReturnVehicleRequest request, Warehouse warehouse)
    {
        if (request.ReturnLatitude is not { } latitude || request.ReturnLongitude is not { } longitude ||
            !GeoSanity.IsUsable(latitude, longitude))
        {
            return (ReturnGpsStatuses.Missing, null);
        }

        decimal? distance = null;
        if (GeoSanity.IsUsable(warehouse.Latitude, warehouse.Longitude))
        {
            var km = RouteOptimizer.HaversineKm(((double)latitude, (double)longitude),
                ((double)warehouse.Latitude!.Value, (double)warehouse.Longitude!.Value));
            distance = Math.Round((decimal)(km * 1000), 2);
        }

        var now = clock.UtcNow;
        if (request.CapturedAt is not { } captured ||
            ToUtc(captured) < now.AddMinutes(-MaxFixAgeMinutes) || ToUtc(captured) > now.AddMinutes(FutureToleranceMinutes))
        {
            return (ReturnGpsStatuses.Stale, distance);
        }

        if (request.AccuracyMeters is not { } accuracy || accuracy > MaxAccuracyMeters)
        {
            return (ReturnGpsStatuses.Inaccurate, distance);
        }

        if (distance is null) return (ReturnGpsStatuses.NoWarehouseLocation, null);
        return distance > MaxDistanceMeters ? (ReturnGpsStatuses.OutOfRange, distance) : (ReturnGpsStatuses.Valid, distance);
    }

    private static string GpsDetail(ReturnChecklistResponse checklist) => checklist.GpsStatus switch
    {
        ReturnGpsStatuses.OutOfRange =>
            $"La unidad está a {checklist.DistanceMeters:0} m de {checklist.ArrivalWarehouseName} (máximo {checklist.MaxDistanceMeters} m).",
        ReturnGpsStatuses.Inaccurate =>
            $"La ubicación del dispositivo es imprecisa ({(checklist.AccuracyMeters is { } a ? $"±{a:0} m" : "sin precisión")}; máximo ±{checklist.MaxAccuracyMeters} m).",
        ReturnGpsStatuses.Stale => $"La lectura GPS no es reciente (máximo {MaxFixAgeMinutes} minutos).",
        ReturnGpsStatuses.NoWarehouseLocation => $"{checklist.ArrivalWarehouseName} no tiene coordenadas para validar la llegada.",
        _ => "No hay ubicación GPS del dispositivo.",
    };

    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
    };

    private static string? Normalize(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private static string Truncate(string text, int max) => text.Length <= max ? text : text[..max];
}
