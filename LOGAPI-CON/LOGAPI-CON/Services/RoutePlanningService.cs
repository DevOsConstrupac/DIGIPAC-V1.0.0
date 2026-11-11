using LOGAPI_CON.Data;
using LOGAPI_CON.DTOs;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using LOGAPI_CON.Notifications;
using LOGAPI_CON.Security;
using LOGAPI_CON.Workflow;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Services;

/// <summary>
/// Planeación automática: agrupa pedidos pendientes de ruteo en cargas por capacidad de unidad,
/// optimiza el orden de paradas con Google Routes y fija el destino OBLIGATORIO de retorno.
/// <para>
/// Se ejecuta en tres fases para no retener bloqueos de SQL Server durante las llamadas HTTP:
/// (1) lectura sin transacción y armado de cargas tentativas, (2) cálculo de rutas en Google fuera
/// de la transacción, (3) transacción corta que revalida pedidos y unidades contra su RowVersion y
/// confirma todo o nada. Si algo cambió entre (1) y (3) la planeación se rechaza con 409 y no se
/// guarda nada; el usuario solo debe volver a generarla.
/// </para>
/// </summary>
public sealed class RoutePlanningService(
    AppDbContext db,
    IMapsService mapsService,
    LoadLifecycleService loads,
    OrderTransitionService transitions,
    INotificationService notifications,
    ICurrentUser currentUser,
    IBusinessClock clock,
    ILogger<RoutePlanningService> logger,
    MeridaZoning zoning)
{
    public async Task<PlanRouteResponse> CreatePlanAsync(PlanRouteRequest request, CancellationToken cancellationToken = default)
    {
        var userId = currentUser.RequireId();
        // Día operativo en la zona de negocio (America/Merida), no en la del servidor.
        var routeDate = clock.ToBusinessDate(request.Date);

        var returnWarehouse = await GetActiveWarehouseAsync(request.ReturnWarehouseId, "retorno", cancellationToken);
        var originWarehouse = request.OriginWarehouseId is { } originId && originId != returnWarehouse.Id
            ? await GetActiveWarehouseAsync(originId, "salida", cancellationToken)
            : returnWarehouse;

        var response = new PlanRouteResponse
        {
            InitialDate = routeDate,
            Origin = ToSummary(originWarehouse),
            ReturnDestination = ToSummary(returnWarehouse)
        };

        // ------------------------------------------------------------ Fase 1: lectura (sin transacción)
        var candidates = await db.DeliveryOrders.AsNoTracking()
            .Where(order => order.Status == OrderStatus.PendingRouting &&
                            (order.ScheduledDate == null || order.ScheduledDate.Value.Date <= routeDate))
            .ToListAsync(cancellationToken);

        if (candidates.Count == 0)
        {
            response.Message = "No hay pedidos pendientes de ruteo para la fecha indicada.";
            return response;
        }

        var candidateIds = candidates.Select(order => order.Id).ToList();
        var blocked = (await loads.FindOrdersInBlockingLoadsAsync(candidateIds, cancellationToken)).ToHashSet();
        var delivered = await DeliveredWeightsAsync(candidateIds, cancellationToken);

        decimal Remaining(DeliveryOrder order) => order.Weight - delivered.GetValueOrDefault(order.Id);

        // Prioridad primero; el sector agrupa geográficamente dentro de la misma prioridad.
        var pending = candidates
            .Where(order => !blocked.Contains(order.Id))
            .OrderByDescending(order => order.IsPriority)
            .ThenBy(order => order.PriorityLevel)
            .ThenBy(order => order.ScheduledDate ?? DateTime.MaxValue)
            .ThenBy(order => order.Sector)
            .ThenBy(order => order.CreatedAt)
            .ToList();

        var invalidWeight = pending.Where(order => Remaining(order) <= 0).ToList();
        pending.RemoveAll(order => Remaining(order) <= 0);

        var vehicles = await db.Vehicles.AsNoTracking()
            .Where(vehicle => vehicle.IsActive && vehicle.IsAvailable && vehicle.CurrentLoadId == null)
            .OrderByDescending(vehicle => vehicle.Capacity)
            .ThenBy(vehicle => vehicle.Id)
            .ToListAsync(cancellationToken);

        if (vehicles.Count == 0)
        {
            response.Message = "No hay vehículos disponibles para crear una carga.";
            response.UnassignedOrders = pending.Concat(invalidWeight).ToList();
            return response;
        }

        var drafts = new List<PlanDraft>();

        foreach (var vehicle in vehicles)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (pending.Count == 0)
            {
                break;
            }

            // Asignación por prioridad y sector: el pedido más urgente que cabe define el sector de la unidad;
            // dentro de cada nivel de prioridad se prefieren los pedidos de ese mismo sector.
            var seed = pending.FirstOrDefault(order => Remaining(order) <= vehicle.Capacity);

            if (seed is null)
            {
                continue;
            }

            var vehicleCandidates = pending
                .Select((order, index) => (Order: order, Index: index))
                .OrderBy(item => Tier(item.Order))
                .ThenByDescending(item => SameSector(item.Order, seed))
                .ThenBy(item => item.Index)
                .Select(item => item.Order)
                .ToList();

            var routeOrders = new List<DeliveryOrder>();
            decimal weight = 0;

            foreach (var order in vehicleCandidates)
            {
                if (routeOrders.Count >= MaxStopsPerRoute)
                {
                    break;
                }

                var orderWeight = Remaining(order);

                if (weight + orderWeight > vehicle.Capacity)
                {
                    continue;
                }

                routeOrders.Add(order);
                weight += orderWeight;
                pending.Remove(order);
            }

            if (routeOrders.Count == 0)
            {
                continue;
            }

            // ---------------------------------------------------- Fase 2: Google (fuera de la transacción)
            // 1) Orden de paradas: prioridad + sector + tiempo real de manejo (Route Matrix).
            var optimization = await OptimizeStopsAsync(originWarehouse, routeOrders, returnWarehouse, cancellationToken);
            routeOrders = optimization.Orders;

            // 2) Trazo de la ruta en ESE orden (Google ya no reordena: respetaría distancia pero no prioridad).
            var (routeResult, diagnostic) = await CalculateRouteSafeAsync(originWarehouse, routeOrders, returnWarehouse, cancellationToken);

            drafts.Add(new PlanDraft(
                vehicle,
                routeOrders,
                routeOrders.ToDictionary(order => order.Id, Remaining),
                weight,
                routeResult,
                diagnostic,
                optimization.Method,
                optimization.Note));
        }

        if (drafts.Count == 0)
        {
            response.Message = "Ningún pedido cabe en la capacidad de las unidades disponibles.";
            response.UnassignedOrders = pending.Concat(invalidWeight).ToList();
            return response;
        }

        // ------------------------------------------------------------ Fase 3: transacción corta
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var (trackedOrders, trackedVehicles) = await RevalidateAsync(drafts, cancellationToken);

        var created = new List<(PlanDraft Draft, Load Load, Vehicle Vehicle)>();

        foreach (var draft in drafts)
        {
            var load = new Load
            {
                VehicleId = draft.Vehicle.Id,
                RouteDate = routeDate,
                Status = LoadStatus.Planned,
                TotalWeight = draft.TotalWeight,
                CreatedByUserId = userId,
                OriginWarehouseId = originWarehouse.Id,
                ReturnWarehouseId = returnWarehouse.Id,
                PlannedPolyline = string.IsNullOrWhiteSpace(draft.Route.Polyline) ? null : draft.Route.Polyline,
                RouteMode = "Automatic",
                Orders = draft.Orders.Select((order, index) => new LoadOrder
                {
                    OrderId = order.Id,
                    Sequence = index + 1,
                    AssignedWeight = draft.Weights[order.Id]
                }).ToList()
            };

            db.Loads.Add(load);
            created.Add((draft, load, trackedVehicles[draft.Vehicle.Id]));
        }

        // Persistir las cargas para obtener sus Id.
        await db.SaveChangesAsync(cancellationToken);

        // Bloquear unidades y avanzar pedidos (historial, inventario y avisos) en la misma transacción.
        foreach (var (draft, load, vehicle) in created)
        {
            loads.LockVehicle(vehicle, load, userId);

            foreach (var snapshot in draft.Orders)
            {
                var order = trackedOrders[snapshot.Id];
                order.ScheduledDate = routeDate;
                await transitions.ApplyAsync(order, OrderStatus.Routed, userId,
                    $"Ruteo automático · carga #{load.Id} · {vehicle.Name}", cancellationToken);
                response.Orders.Add(order);
            }

            response.RoutePlans.Add(ToPlan(draft, load, originWarehouse, returnWarehouse));
        }

        // Los RowVersion originales siguen siendo los leídos en la fase 1: un cambio concurrente
        // posterior a la revalidación también se detecta aquí (DbUpdateConcurrencyException → 409).
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await notifications.PublishPendingAsync(cancellationToken);

        response.UnassignedOrders = pending.Concat(invalidWeight).ToList();
        response.Message = $"Se crearon {created.Count} carga(s) automática(s). " +
                           $"Todas las unidades deben regresar a {returnWarehouse.Name}." +
                           (response.UnassignedOrders.Count > 0
                               ? $" {response.UnassignedOrders.Count} pedido(s) quedaron sin asignar por capacidad."
                               : string.Empty);

        return response;
    }

    /// <summary>
    /// Relee con tracking los pedidos y unidades de la planeación y comprueba que sigan exactamente
    /// como se calcularon (RowVersion, estatus, sin carga activa). Fija como versión original la de
    /// la fase 1 para que SaveChanges detecte cualquier cambio posterior.
    /// </summary>
    private async Task<(Dictionary<int, DeliveryOrder> Orders, Dictionary<int, Vehicle> Vehicles)> RevalidateAsync(
        IReadOnlyList<PlanDraft> drafts,
        CancellationToken cancellationToken)
    {
        var snapshots = drafts.SelectMany(draft => draft.Orders).ToDictionary(order => order.Id);
        var orderIds = snapshots.Keys.ToList();
        var vehicleSnapshots = drafts.Select(draft => draft.Vehicle).ToDictionary(vehicle => vehicle.Id);
        var vehicleIds = vehicleSnapshots.Keys.ToList();

        var orders = await db.DeliveryOrders.Where(order => orderIds.Contains(order.Id)).ToDictionaryAsync(order => order.Id, cancellationToken);
        var vehicles = await db.Vehicles.Where(vehicle => vehicleIds.Contains(vehicle.Id)).ToDictionaryAsync(vehicle => vehicle.Id, cancellationToken);
        var nowBlocked = (await loads.FindOrdersInBlockingLoadsAsync(orderIds, cancellationToken)).ToHashSet();

        var changedOrders = orderIds
            .Where(id => !orders.TryGetValue(id, out var current) ||
                         current.Status != OrderStatus.PendingRouting ||
                         nowBlocked.Contains(id) ||
                         !current.RowVersion.AsSpan().SequenceEqual(snapshots[id].RowVersion))
            .ToList();

        var changedVehicles = vehicleIds
            .Where(id => !vehicles.TryGetValue(id, out var current) ||
                         !current.IsActive || !current.IsAvailable || current.CurrentLoadId is not null ||
                         !current.RowVersion.AsSpan().SequenceEqual(vehicleSnapshots[id].RowVersion))
            .ToList();

        if (changedOrders.Count > 0 || changedVehicles.Count > 0)
        {
            var details = new List<string>();

            if (changedOrders.Count > 0)
            {
                details.Add($"pedidos {string.Join(", ", changedOrders.Select(id => $"#{id}"))}");
            }

            if (changedVehicles.Count > 0)
            {
                details.Add($"unidades {string.Join(", ", changedVehicles.Select(id => vehicleSnapshots[id].Name))}");
            }

            throw new ConflictException(
                $"Mientras se calculaban las rutas cambiaron {string.Join(" y ", details)}. " +
                "No se guardó nada: vuelve a generar la planeación.",
                "route.plan_stale");
        }

        foreach (var order in orders.Values)
        {
            db.Entry(order).Property(item => item.RowVersion).OriginalValue = snapshots[order.Id].RowVersion;
        }

        foreach (var vehicle in vehicles.Values)
        {
            db.Entry(vehicle).Property(item => item.RowVersion).OriginalValue = vehicleSnapshots[vehicle.Id].RowVersion;
        }

        return (orders, vehicles);
    }

    private Task<Dictionary<int, decimal>> DeliveredWeightsAsync(IReadOnlyCollection<int> orderIds, CancellationToken cancellationToken) =>
        db.PartialDeliveries.AsNoTracking()
            .Where(item => orderIds.Contains(item.OrderId))
            .GroupBy(item => item.OrderId)
            .Select(group => new { OrderId = group.Key, Weight = group.Sum(item => item.DeliveredWeight) })
            .ToDictionaryAsync(item => item.OrderId, item => item.Weight, cancellationToken);

    private async Task<(RouteResult Result, string? Diagnostic)> CalculateRouteSafeAsync(
        Warehouse origin,
        IReadOnlyList<DeliveryOrder> orders,
        Warehouse destination,
        CancellationToken cancellationToken)
    {
        try
        {
            var stops = orders.Select(StopLocation).ToList();
            // Todas las entregas y la sucursal dentro del periférico: la ruta se resuelve por el interior de la ciudad.
            var points = orders.Select(order => order.DeliveryLatitude is { } lat && order.DeliveryLongitude is { } lng
                    ? new GeoPoint((double)lat, (double)lng) : (GeoPoint?)null)
                .Append(origin.Latitude is { } wl && origin.Longitude is { } wg ? new GeoPoint((double)wl, (double)wg) : null)
                .ToList();
            var interior = points.All(point => point is not null) && zoning.AllInside(points.Select(point => point!.Value));
            var result = await mapsService.CalculateRouteAsync(
                WarehouseLocation(origin), stops, WarehouseLocation(destination), optimizeOrder: false, preferInterior: interior, cancellationToken);
            return (result, null);
        }
        catch (ExternalServiceException exception) when (exception.ErrorCode == "maps.not_configured")
        {
            // Sin API key server-side el frontend traza la ruta con Maps JavaScript.
            return (new RouteResult(), null);
        }
        catch (Exception exception) when (exception is ExternalServiceException or HttpRequestException or TaskCanceledException
                                              && !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "No se pudo calcular la ruta en Google; se conserva la carga sin geometría.");
            return (new RouteResult(), exception is AppException app
                ? app.Message
                : "Google Routes no respondió; el mapa trazará la ruta en el navegador.");
        }
    }

    private static RoutePlan ToPlan(PlanDraft draft, Load load, Warehouse origin, Warehouse destination) => new()
    {
        LoadId = load.Id,
        VehicleId = draft.Vehicle.Id,
        VehicleName = draft.Vehicle.Name,
        VehicleCapacity = draft.Vehicle.Capacity,
        TotalWeight = draft.TotalWeight,
        RemainingCapacity = draft.Vehicle.Capacity - draft.TotalWeight,
        Distance = draft.Route.TotalDistance,
        Duration = draft.Route.Duration,
        Polyline = draft.Route.Polyline,
        MapDiagnostic = draft.Diagnostic,
        OptimizationMethod = draft.Method,
        OptimizationNote = draft.Note,
        OriginAddress = origin.Address,
        OriginLatitude = origin.Latitude,
        OriginLongitude = origin.Longitude,
        ReturnWarehouseId = destination.Id,
        ReturnName = destination.Name,
        ReturnAddress = destination.Address,
        ReturnLatitude = destination.Latitude,
        ReturnLongitude = destination.Longitude,
        Stops = draft.Orders.Select((order, index) => new RouteStop
        {
            Sequence = index + 1,
            OrderId = order.Id,
            Customer = order.Customer,
            DeliveryAddress = order.DeliveryAddress,
            Weight = draft.Weights[order.Id],
            Latitude = order.DeliveryLatitude,
            Longitude = order.DeliveryLongitude
        }).ToList()
    };

    private static string StopLocation(DeliveryOrder order) =>
        order.DeliveryLatitude is { } latitude && order.DeliveryLongitude is { } longitude
            ? FormattableString.Invariant($"{latitude},{longitude}")
            : order.DeliveryAddress;

    private static string WarehouseLocation(Warehouse warehouse) =>
        warehouse.Latitude is { } latitude && warehouse.Longitude is { } longitude
            ? FormattableString.Invariant($"{latitude},{longitude}")
            : warehouse.Address;

    private async Task<Warehouse> GetActiveWarehouseAsync(int id, string purpose, CancellationToken cancellationToken) =>
        await db.Warehouses.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id && item.IsActive, cancellationToken)
        ?? throw new BadRequestException(
            $"La sucursal o almacén de {purpose} no existe o está inactivo.", "warehouse.invalid");

    private static WarehouseSummary ToSummary(Warehouse item) =>
        new(item.Id, item.Code, item.Name, item.Address, item.Type, item.Latitude, item.Longitude);

    /// <summary>Carga tentativa calculada fuera de la transacción (pedidos y unidad sin tracking).</summary>
    private sealed record PlanDraft(
        Vehicle Vehicle,
        List<DeliveryOrder> Orders,
        Dictionary<int, decimal> Weights,
        decimal TotalWeight,
        RouteResult Route,
        string? Diagnostic,
        string Method,
        string? Note);

    /// <summary>
    /// Máximo de paradas por ruta: la Route Matrix admite 625 elementos y la ruta usa
    /// (paradas + salida) × (paradas + retorno) ⇒ 24 paradas.
    /// </summary>
    public const int MaxStopsPerRoute = 24;

    /// <summary>Nivel de urgencia: 0 = prioritario; después el nivel de prioridad (1 más urgente).</summary>
    public static int Tier(DeliveryOrder order) => order.IsPriority ? 0 : Math.Clamp(order.PriorityLevel, 1, 9);

    private static bool SameSector(DeliveryOrder order, DeliveryOrder seed) =>
        string.Equals(order.Sector?.Trim(), seed.Sector?.Trim(), StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Ordena las paradas con <see cref="RouteOptimizer"/>: con Google, tiempos reales de manejo
    /// (computeRouteMatrix); sin Google pero con coordenadas, distancia en línea recta; si faltan
    /// coordenadas, se conserva el orden por prioridad y sector.
    /// </summary>
    private async Task<(List<DeliveryOrder> Orders, string Method, string? Note)> OptimizeStopsAsync(
        Warehouse origin,
        List<DeliveryOrder> orders,
        Warehouse destination,
        CancellationToken cancellationToken)
    {
        if (orders.Count <= 1)
        {
            return (orders, "single-stop", null);
        }

        var stops = orders.Select(order => new OptimizerStop(Tier(order), order.Sector)).ToList();
        string? note = null;

        if (mapsService.IsConfigured)
        {
            try
            {
                var origins = new List<string> { WarehouseLocation(origin) };
                origins.AddRange(orders.Select(StopLocation));
                var destinations = orders.Select(StopLocation).Append(WarehouseLocation(destination)).ToList();

                var matrix = await mapsService.ComputeRouteMatrixAsync(origins, destinations, cancellationToken);
                var order = RouteOptimizer.Order(stops, ToCostMatrix(matrix.DurationSeconds, orders.Count));

                return (order.Select(index => orders[index]).ToList(), "google-route-matrix", null);
            }
            catch (Exception exception) when (exception is ExternalServiceException or HttpRequestException or TaskCanceledException
                                                  && !cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(exception, "No se pudo obtener la matriz de Google; se usa distancia en línea recta.");
                note = "Google Route Matrix no respondió; orden calculado con distancia en línea recta.";
            }
        }

        var points = new List<(decimal? Latitude, decimal? Longitude)> { (origin.Latitude, origin.Longitude) };
        points.AddRange(orders.Select(order => (order.DeliveryLatitude, order.DeliveryLongitude)));
        points.Add((destination.Latitude, destination.Longitude));

        if (points.All(point => point.Latitude is not null && point.Longitude is not null))
        {
            var haversine = RouteOptimizer.HaversineMatrix(points.Select(point => ((double)point.Latitude!.Value, (double)point.Longitude!.Value)).ToList());
            var order = RouteOptimizer.Order(stops, haversine);
            return (order.Select(index => orders[index]).ToList(), "haversine",
                note ?? "Sin API de Google en el servidor: orden calculado con distancia en línea recta.");
        }

        return (orders, "priority-sector",
            note ?? "Faltan coordenadas de entrega: las paradas siguen el orden por prioridad y sector.");
    }

    /// <summary>
    /// Convierte la matriz de Google (orígenes: salida + paradas; destinos: paradas + retorno)
    /// a la matriz cuadrada del optimizador (0 = salida, 1..n = paradas, n+1 = retorno).
    /// </summary>
    public static double[,] ToCostMatrix(double[,] googleDurations, int stopCount)
    {
        var size = stopCount + 2;
        var cost = new double[size, size];

        for (var from = 0; from < size; from++)
        {
            for (var to = 0; to < size; to++)
            {
                cost[from, to] = from == to ? 0 : double.NaN;
            }
        }

        for (var row = 0; row <= stopCount; row++)
        {
            for (var column = 0; column <= stopCount; column++)
            {
                if (row != column + 1)
                {
                    cost[row, column + 1] = googleDurations[row, column];
                }
            }
        }

        return cost;
    }
}
