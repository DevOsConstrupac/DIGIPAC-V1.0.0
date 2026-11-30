using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Notifications;
using Digipac.Security;
using Digipac.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services;

public sealed class RoutePlanningService(
    AppDbContext db,
    IMapsService mapsService,
    LoadLifecycleService loads,
    OrderTransitionService transitions,
    INotificationService notifications,
    ICurrentUser currentUser,
    IBusinessClock clock,
    ILogger<RoutePlanningService> logger,
    MeridaZoning zoning,
    IUserScope? scope = null)
{
    public async Task<PlanRouteResponse> CreatePlanAsync(PlanRouteRequest request, CancellationToken cancellationToken = default)
    {
        var userId = currentUser.RequireId();
        // Día operativo en la zona de negocio, no en la del servidor.
        var routeDate = clock.ToBusinessDate(request.Date);

        // Aislamiento por sucursal: Logística de una sucursal solo rutea sus pedidos y sus unidades salen y regresan a ella
        // (o a su almacén principal).
        var current = scope is null ? WarehouseScope.Global : await scope.RequireAsync(cancellationToken);
        if (!current.IsGlobal)
        {
            var own = await db.Warehouses.AsNoTracking().Where(item => item.Id == current.WarehouseId)
                .Select(item => new { item.Id, item.MainWarehouseId }).FirstAsync(cancellationToken);
            bool Mine(int? id) => id is null || id == own.Id || id == own.MainWarehouseId;
            if (!Mine(request.ReturnWarehouseId) || !Mine(request.OriginWarehouseId))
            {
                throw new ForbiddenException("Solo puedes planificar rutas que salen y regresan a tu sucursal.", "scope.foreign_warehouse");
            }
        }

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

        // ---- Fase 1: lectura (sin transacción)
        var selected = request.OrderIds is { Count: > 0 } ids ? ids.Distinct().ToList() : null;
        var candidates = await PendingQuery(routeDate, current)
            .Where(order => selected == null || selected.Contains(order.Id))
            .ToListAsync(cancellationToken);
        var notes = new List<string>();
        if (selected is not null && candidates.Count < selected.Count)
        {
            notes.Add($"{selected.Count - candidates.Count} pedido(s) elegidos ya no están pendientes de ruteo para esa fecha o no son de tu sucursal.");
        }

        // Coordenadas inválidas ((0,0), fuera de la península o el punto por defecto del mapa) se vuelven a geocodificar:
        // con ellas Google trazaba un rodeo hacia un punto falso y el pin quedaba oculto o en el mar.
        var regeocoded = await RepairCoordinatesAsync(candidates, cancellationToken);
        if (request.Zone is { Length: > 0 } zoneFilter)
        {
            candidates.RemoveAll(order => ZoneOf(order) != zoneFilter);
        }

        if (candidates.Count == 0)
        {
            response.Message = request.Zone is { Length: > 0 }
                ? $"No hay pedidos pendientes de ruteo en la zona {MeridaZoning.RoutingZoneName(request.Zone)} para la fecha indicada."
                : "No hay pedidos pendientes de ruteo para la fecha indicada.";
            return response;
        }

        var candidateIds = candidates.Select(order => order.Id).ToList();
        var blocked = (await loads.FindOrdersInBlockingLoadsAsync(candidateIds, cancellationToken)).ToHashSet();
        var delivered = await DeliveredWeightsAsync(candidateIds, cancellationToken);

        decimal Remaining(DeliveryOrder order) => order.Weight - delivered.GetValueOrDefault(order.Id);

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

        // Consolidados: sus pedidos viajan juntos en la misma unidad y cuentan como una sola parada.
        var consolidationOf = await ConsolidationService.OpenMembershipAsync(db, pending.Select(order => order.Id).ToList(), cancellationToken);
        if (consolidationOf.Count > 0)
        {
            var groupIds = consolidationOf.Values.Distinct().ToList();
            var routableMembers = await db.ConsolidationOrders.AsNoTracking()
                .Where(member => member.RemovedAtUtc == null && groupIds.Contains(member.ConsolidationId) &&
                                 member.Order!.Status == OrderStatus.PendingRouting)
                .Select(member => new { member.ConsolidationId, member.OrderId })
                .ToListAsync(cancellationToken);
            var pendingIds = pending.Select(order => order.Id).ToHashSet();
            var incomplete = routableMembers.Where(member => !pendingIds.Contains(member.OrderId)).Select(member => member.ConsolidationId).ToHashSet();
            var excluded = pending.Where(order => consolidationOf.TryGetValue(order.Id, out var group) && incomplete.Contains(group)).ToList();
            if (excluded.Count > 0)
            {
                pending.RemoveAll(excluded.Contains);
                notes.Add($"{excluded.Count} pedido(s) consolidados se dejaron fuera: su consolidado no está completo en esta planeación (zona, selección o fecha).");
            }
        }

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

            var seed = pending.FirstOrDefault(order => Remaining(order) <= vehicle.Capacity);

            if (seed is null)
            {
                continue;
            }

            // Una carga = una zona logística. Antes la unidad se llenaba con cualquier pedido que cupiera y una ruta de la
            // Zona Norte terminaba con un pedido del sur, rodeando todo Mérida por el periférico.
            var seedZone = ZoneOf(seed);
            var vehicleCandidates = pending
                .Select((order, index) => (Order: order, Index: index))
                .Where(item => SameCluster(item.Order, seed, seedZone))
                .OrderBy(item => Tier(item.Order))
                .ThenBy(item => item.Index)
                .Select(item => item.Order)
                .ToList();

            var routeOrders = new List<DeliveryOrder>();
            decimal weight = 0;

            foreach (var order in vehicleCandidates)
            {
                if (!pending.Contains(order))
                {
                    continue; // ya subió junto con su consolidado
                }

                if (ConsolidationService.StopCount(routeOrders.Select(item => item.Id), consolidationOf) >= MaxStopsPerRoute)
                {
                    break;
                }

                // Un consolidado sube completo o no sube.
                List<DeliveryOrder> unit = consolidationOf.TryGetValue(order.Id, out var group)
                    ? pending.Where(item => consolidationOf.TryGetValue(item.Id, out var other) && other == group).ToList()
                    : [order];
                var unitWeight = unit.Sum(Remaining);

                if (weight + unitWeight > vehicle.Capacity)
                {
                    continue;
                }

                routeOrders.AddRange(unit);
                weight += unitWeight;
                pending.RemoveAll(unit.Contains);
            }

            if (routeOrders.Count == 0)
            {
                continue;
            }

            // ---- Fase 2: Google (fuera de la transacción)
            var optimization = await OptimizeStopsAsync(originWarehouse, routeOrders, returnWarehouse, cancellationToken);
            routeOrders = optimization.Orders;

            // Google optimiza el orden por calles (optimizeWaypointOrder) y se aplica dentro de cada nivel de prioridad:
            // un pedido prioritario nunca queda detrás de uno normal. Si eso cambia el orden de Google, se vuelve a trazar
            // en el orden final para que la polilínea pase por las paradas en la secuencia que verá el chofer.
            var optimize = routeOrders.Count > 1 && routeOrders.Count <= GoogleMapsService.MaxIntermediates;
            var (routeResult, diagnostic) = await CalculateRouteSafeAsync(originWarehouse, routeOrders, returnWarehouse, optimize, cancellationToken);
            var method = optimization.Method;
            var note = optimization.Note;
            if (optimize && routeResult.OptimizedStopOrder.Count == routeOrders.Count)
            {
                var googleOrder = routeResult.OptimizedStopOrder.Select(index => routeOrders[index]).ToList();
                var tiered = OrderByPriorityTier(googleOrder);
                routeOrders = tiered;
                method = "Google optimizeWaypointOrder";
                note = "Orden de paradas optimizado por Google Routes respetando la prioridad de los pedidos.";
                if (!tiered.SequenceEqual(googleOrder))
                {
                    (routeResult, diagnostic) = await CalculateRouteSafeAsync(originWarehouse, tiered, returnWarehouse, optimizeOrder: false, cancellationToken);
                }
            }

            // Los pedidos de un consolidado quedan seguidos: son una sola parada para el chofer.
            routeOrders = ConsolidationService.KeepTogether(routeOrders, item => item.Id, consolidationOf);

            drafts.Add(new PlanDraft(
                vehicle,
                routeOrders,
                routeOrders.ToDictionary(order => order.Id, Remaining),
                weight,
                routeResult,
                diagnostic,
                method,
                note,
                seedZone));
        }

        if (drafts.Count == 0)
        {
            response.Message = "Ningún pedido cabe en la capacidad de las unidades disponibles.";
            response.UnassignedOrders = pending.Concat(invalidWeight).ToList();
            return response;
        }

        // ---- Fase 3: transacción corta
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

        await db.SaveChangesAsync(cancellationToken);

        foreach (var (draft, load, vehicle) in created)
        {
            loads.LockVehicle(vehicle, load, userId);

            foreach (var snapshot in draft.Orders)
            {
                var order = trackedOrders[snapshot.Id];
                order.ScheduledDate = routeDate;
                if (regeocoded.Contains(snapshot.Id))
                {
                    // Se guarda la ubicación corregida: el mapa de Órdenes y el chofer verán el mismo punto que se ruteó.
                    order.DeliveryLatitude = snapshot.DeliveryLatitude;
                    order.DeliveryLongitude = snapshot.DeliveryLongitude;
                }
                await transitions.ApplyAsync(order, OrderStatus.Routed, userId,
                    $"Ruteo automático · carga #{load.Id} · {vehicle.Name}", cancellationToken);
                response.Orders.Add(order);
            }

            response.RoutePlans.Add(ToPlan(draft, load, originWarehouse, returnWarehouse, regeocoded));
        }

        // Los RowVersion originales siguen siendo los de la fase 1: un cambio concurrente posterior también se detecta aquí.
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await notifications.PublishPendingAsync(cancellationToken);

        response.UnassignedOrders = pending.Concat(invalidWeight).ToList();
        response.Message = $"Se crearon {created.Count} carga(s) automática(s). " +
                           $"Todas las unidades deben regresar a {returnWarehouse.Name}." +
                           (response.UnassignedOrders.Count > 0
                               ? $" {response.UnassignedOrders.Count} pedido(s) quedaron sin asignar (capacidad o una zona sin unidad disponible)."
                               : string.Empty) +
                           (regeocoded.Count > 0 ? $" Se corrigió la ubicación de {regeocoded.Count} pedido(s) con Google Geocoding." : string.Empty) +
                           (notes.Count > 0 ? " " + string.Join(" ", notes) : string.Empty);

        return response;
    }

    /// <summary>Pedidos que Logística puede elegir para rutear, con su zona y el estado de sus coordenadas.</summary>
    public async Task<IReadOnlyList<PendingRouteOrder>> ListPendingAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var routeDate = clock.ToBusinessDate(date);
        var current = scope is null ? WarehouseScope.Global : await scope.RequireAsync(cancellationToken);
        var orders = await PendingQuery(routeDate, current)
            .OrderByDescending(order => order.IsPriority).ThenBy(order => order.PriorityLevel).ThenBy(order => order.CreatedAt)
            .ToListAsync(cancellationToken);
        var blocked = (await loads.FindOrdersInBlockingLoadsAsync(orders.Select(order => order.Id).ToList(), cancellationToken)).ToHashSet();
        var consolidated = await ConsolidationService.FoliosForOrdersAsync(db, orders.Select(order => order.Id).ToList(), cancellationToken);

        return orders.Where(order => !blocked.Contains(order.Id)).Select(order =>
        {
            var zone = ZoneOf(order);
            var hasGroup = consolidated.TryGetValue(order.Id, out var group);
            return new PendingRouteOrder(order.Id, order.ExternalFolio, order.Customer, order.DeliveryAddress, order.Sector, order.Weight,
                order.IsPriority, order.PriorityLevel, order.ScheduledDate, order.DeliveryLatitude, order.DeliveryLongitude, zone,
                MeridaZoning.RoutingZoneName(zone), GeoSanity.Problem(order.DeliveryLatitude, order.DeliveryLongitude), order.SalesWarehouseId,
                hasGroup ? group.Id : null, hasGroup ? group.Folio : null);
        }).ToList();
    }

    private IQueryable<DeliveryOrder> PendingQuery(DateTime routeDate, WarehouseScope current) =>
        db.DeliveryOrders.AsNoTracking()
            .Where(order => order.Status == OrderStatus.PendingRouting &&
                            (order.ScheduledDate == null || order.ScheduledDate.Value.Date <= routeDate))
            .Where(order => current.IsGlobal || order.SalesWarehouseId == null || order.SalesWarehouseId == current.WarehouseId);

    /// <summary>Máximo de direcciones que se geocodifican por planeación (cuota de Google).</summary>
    public const int MaxGeocodesPerPlan = 40;

    /// <summary>Radio máximo entre paradas de una misma carga: «Norte» no incluye Progreso (30 km) con Montebello.</summary>
    public const double MaxClusterRadiusKm = 12;

    /// <summary>Corrige en memoria las coordenadas inválidas; devuelve los pedidos que se volvieron a ubicar.</summary>
    private async Task<HashSet<int>> RepairCoordinatesAsync(List<DeliveryOrder> orders, CancellationToken cancellationToken)
    {
        var fixedIds = new HashSet<int>();
        var budget = MaxGeocodesPerPlan;
        foreach (var order in orders.Where(order => !GeoSanity.IsUsable(order.DeliveryLatitude, order.DeliveryLongitude)))
        {
            var problem = GeoSanity.Problem(order.DeliveryLatitude, order.DeliveryLongitude);
            // Sin coordenadas válidas se rutea por dirección; nunca con el punto falso.
            order.DeliveryLatitude = null;
            order.DeliveryLongitude = null;
            if (!mapsService.IsConfigured || budget-- <= 0 || string.IsNullOrWhiteSpace(order.DeliveryAddress)) continue;

            var point = await mapsService.GeocodeAsync(order.DeliveryAddress, cancellationToken);
            if (point is { } found && GeoSanity.IsUsable(found))
            {
                order.DeliveryLatitude = Math.Round((decimal)found.Latitude, 8);
                order.DeliveryLongitude = Math.Round((decimal)found.Longitude, 8);
                fixedIds.Add(order.Id);
                logger.LogInformation("Pedido #{OrderId}: {Problem}; se volvió a geocodificar la dirección de entrega.", order.Id, problem);
            }
        }

        return fixedIds;
    }

    /// <summary>Sector capturado (nombre o clave de los 8 sectores de cobro) → zona de ruteo (cuadrante).</summary>
    private static readonly Dictionary<string, string> SectorNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["norte"] = "N", ["noreste"] = "N", ["noroeste"] = "N", ["este"] = "E", ["oriente"] = "E", ["sureste"] = "S", ["sur"] = "S",
        ["suroeste"] = "S", ["oeste"] = "O", ["poniente"] = "O", ["centro"] = MeridaZoning.CentroCode,
        ["N"] = "N", ["NE"] = "N", ["NO"] = "N", ["E"] = "E", ["SE"] = "S", ["S"] = "S", ["SO"] = "S", ["O"] = "O",
    };

    /// <summary>Zona logística: por coordenadas si son válidas; si no, por la zona o el sector capturados en la venta.</summary>
    public static string ZoneOf(DeliveryOrder order)
    {
        if (GeoSanity.IsUsable(order.DeliveryLatitude, order.DeliveryLongitude))
        {
            return MeridaZoning.RoutingZone(new GeoPoint((double)order.DeliveryLatitude!.Value, (double)order.DeliveryLongitude!.Value)).Code;
        }

        foreach (var text in new[] { order.DeliveryZone, order.Sector })
        {
            var value = text?.Trim();
            if (string.IsNullOrEmpty(value)) continue;
            if (SectorNames.TryGetValue(value, out var code)) return code;
        }

        return "SIN-ZONA";
    }

    /// <summary>Misma zona y, con coordenadas en ambos, a menos de <see cref="MaxClusterRadiusKm"/> del primer pedido.</summary>
    public static bool SameCluster(DeliveryOrder order, DeliveryOrder seed, string seedZone)
    {
        if (ZoneOf(order) != seedZone) return false;
        if (!GeoSanity.IsUsable(order.DeliveryLatitude, order.DeliveryLongitude) || !GeoSanity.IsUsable(seed.DeliveryLatitude, seed.DeliveryLongitude))
        {
            return seedZone != "SIN-ZONA" || SameSector(order, seed);
        }

        return MeridaZoning.DistanceKm(
            new GeoPoint((double)order.DeliveryLatitude!.Value, (double)order.DeliveryLongitude!.Value),
            new GeoPoint((double)seed.DeliveryLatitude!.Value, (double)seed.DeliveryLongitude!.Value)) <= MaxClusterRadiusKm;
    }

    /// <summary>Relee con tracking y comprueba que pedidos y unidades sigan como se calcularon.</summary>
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

    /// <summary>Orden estable: primero los pedidos marcados prioritarios y por nivel; dentro de cada nivel, el orden recibido.</summary>
    public static List<DeliveryOrder> OrderByPriorityTier(IEnumerable<DeliveryOrder> orders) =>
        orders.OrderBy(order => order.IsPriority ? 0 : 1).ThenBy(order => order.PriorityLevel).ToList();

    private async Task<(RouteResult Result, string? Diagnostic)> CalculateRouteSafeAsync(
        Warehouse origin,
        IReadOnlyList<DeliveryOrder> orders,
        Warehouse destination,
        bool optimizeOrder,
        CancellationToken cancellationToken)
    {
        try
        {
            var stops = orders.Select(StopLocation).ToList();
            var points = orders.Select(order => order.DeliveryLatitude is { } lat && order.DeliveryLongitude is { } lng
                    ? new GeoPoint((double)lat, (double)lng) : (GeoPoint?)null)
                .Append(origin.Latitude is { } wl && origin.Longitude is { } wg ? new GeoPoint((double)wl, (double)wg) : null)
                .ToList();
            var interior = points.All(point => point is not null) && zoning.AllInside(points.Select(point => point!.Value));
            var result = await mapsService.CalculateRouteAsync(
                WarehouseLocation(origin), stops, WarehouseLocation(destination), optimizeOrder, preferInterior: interior, cancellationToken);
            return (result, null);
        }
        catch (ExternalServiceException exception) when (exception.ErrorCode == "maps.not_configured")
        {
            // Sin API key en el servidor, el frontend traza la ruta con Maps JavaScript.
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

    private static RoutePlan ToPlan(PlanDraft draft, Load load, Warehouse origin, Warehouse destination, IReadOnlySet<int> regeocoded) => new()
    {
        Zone = draft.Zone,
        ZoneName = MeridaZoning.RoutingZoneName(draft.Zone),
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
            Longitude = order.DeliveryLongitude,
            Zone = ZoneOf(order),
            Regeocoded = regeocoded.Contains(order.Id)
        }).ToList()
    };

    private static string StopLocation(DeliveryOrder order) =>
        GeoSanity.IsUsable(order.DeliveryLatitude, order.DeliveryLongitude)
            ? FormattableString.Invariant($"{order.DeliveryLatitude},{order.DeliveryLongitude}")
            : order.DeliveryAddress;

    private static string WarehouseLocation(Warehouse warehouse) =>
        GeoSanity.IsUsable(warehouse.Latitude, warehouse.Longitude)
            ? FormattableString.Invariant($"{warehouse.Latitude},{warehouse.Longitude}")
            : warehouse.Address;

    private async Task<Warehouse> GetActiveWarehouseAsync(int id, string purpose, CancellationToken cancellationToken) =>
        await db.Warehouses.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id && item.IsActive, cancellationToken)
        ?? throw new BadRequestException(
            $"La sucursal o almacén de {purpose} no existe o está inactivo.", "warehouse.invalid");

    private static WarehouseSummary ToSummary(Warehouse item) =>
        new(item.Id, item.Code, item.Name, item.Address, item.Type, item.Latitude, item.Longitude);

    private sealed record PlanDraft(
        Vehicle Vehicle,
        List<DeliveryOrder> Orders,
        Dictionary<int, decimal> Weights,
        decimal TotalWeight,
        RouteResult Route,
        string? Diagnostic,
        string Method,
        string? Note,
        string Zone);

    /// <summary>La Route Matrix admite 625 elementos y la ruta usa (paradas + salida) × (paradas + retorno) ⇒ 24 paradas.</summary>
    public const int MaxStopsPerRoute = 24;

    public static int Tier(DeliveryOrder order) => order.IsPriority ? 0 : Math.Clamp(order.PriorityLevel, 1, 9);

    private static bool SameSector(DeliveryOrder order, DeliveryOrder seed) =>
        string.Equals(order.Sector?.Trim(), seed.Sector?.Trim(), StringComparison.OrdinalIgnoreCase);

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

    /// <summary>Convierte la matriz de Google (orígenes: salida + paradas; destinos: paradas + retorno) a la matriz cuadrada del optimizador.</summary>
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
