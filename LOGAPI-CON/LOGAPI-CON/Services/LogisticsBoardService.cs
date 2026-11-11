using LOGAPI_CON.Data;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using LOGAPI_CON.Security;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Services;

/// <summary>Estado logístico accionable de un pedido (los chips del tablero).</summary>
public static class LogisticsGroups
{
    public const string PendingRouting = "PendingRouting";
    public const string InTransit = "InTransit";
    public const string Delivered = "Delivered";
    public const string Incident = "Incident";

    public static readonly IReadOnlyList<string> All = [PendingRouting, InTransit, Delivered, Incident];

    /// <summary>Validado por Logística y esperando ruta (incluye reprogramados).</summary>
    public static readonly OrderStatus[] PendingRoutingStatuses =
        [OrderStatus.PendingLogisticsValidation, OrderStatus.LogisticsValidated, OrderStatus.PendingRouting, OrderStatus.Rescheduled];

    /// <summary>Ya en una carga: preparación, salida autorizada, en camino y confirmación con el cliente.</summary>
    public static readonly OrderStatus[] InTransitStatuses =
        [OrderStatus.Routed, OrderStatus.ReadyToLoad, OrderStatus.Loaded, OrderStatus.SupervisorValidated, OrderStatus.InTransit, OrderStatus.ClientValidated];

    public static readonly OrderStatus[] DeliveredStatuses = [OrderStatus.Delivered, OrderStatus.Finished];

    /// <summary>No se entregó o quedó remanente: requieren acción de Logística.</summary>
    public static readonly OrderStatus[] IncidentStatuses = [OrderStatus.Returned, OrderStatus.PartiallyDelivered];

    public static string? GroupOf(OrderStatus status) =>
        PendingRoutingStatuses.Contains(status) ? PendingRouting
        : InTransitStatuses.Contains(status) ? InTransit
        : DeliveredStatuses.Contains(status) ? Delivered
        : IncidentStatuses.Contains(status) ? Incident
        : null;
}

/// <param name="Group">Grupo principal del estatus (PendingRouting, InTransit, Delivered, Incident).</param>
/// <param name="IsDelayed">Fecha programada vencida sin entrega: también cuenta como incidencia.</param>
public sealed record LogisticsBoardItem(
    int OrderId,
    string? Folio,
    string Customer,
    string DeliveryAddress,
    string Sector,
    decimal Weight,
    int Status,
    string Group,
    bool IsDelayed,
    bool IsPriority,
    DateTime? ScheduledDate,
    DateTime? StageEnteredAtUtc,
    int? LoadId,
    string? VehicleName);

/// <summary>Conteos por chip. <c>Incident</c> incluye los retrasados de otros grupos.</summary>
public sealed record LogisticsBoardCounts(int PendingRouting, int InTransit, int Delivered, int Incident, int Delayed);

public sealed record LogisticsBoardResponse(
    IReadOnlyList<LogisticsBoardItem> Items,
    LogisticsBoardCounts Counts,
    int DeliveredDays,
    bool Truncated);

/// <summary>
/// Tablero logístico: pedidos abiertos de Logística (pendientes de ruteo, en ruta, incidencias) más los entregados
/// recientes. El frontend filtra al instante por varios estados a la vez sin volver a consultar.
/// </summary>
public sealed class LogisticsBoardService(AppDbContext db, IBusinessClock clock)
{
    public const int MaxItems = 1000;
    public const int MaxDeliveredDays = 90;

    public async Task<LogisticsBoardResponse> GetAsync(int deliveredDays, string? search, CancellationToken cancellationToken, WarehouseScope? scope = null)
    {
        if (deliveredDays is < 1 or > MaxDeliveredDays)
        {
            throw new BadRequestException($"El periodo de entregados debe estar entre 1 y {MaxDeliveredDays} días.", "logistics.invalid_period");
        }

        var open = LogisticsGroups.PendingRoutingStatuses
            .Concat(LogisticsGroups.InTransitStatuses)
            .Concat(LogisticsGroups.IncidentStatuses)
            .ToArray();
        var delivered = LogisticsGroups.DeliveredStatuses;
        var deliveredSince = clock.UtcNow.AddDays(-deliveredDays);

        var query = db.DeliveryOrders.AsNoTracking().Where(order =>
            open.Contains(order.Status) ||
            (delivered.Contains(order.Status) && (order.StageEnteredAtUtc ?? order.CreatedAt) >= deliveredSince));

        if (scope is { IsGlobal: false })
        {
            var warehouseId = scope.WarehouseId;
            query = query.Where(order => order.SalesWarehouseId == null || order.SalesWarehouseId == warehouseId);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(order => order.Customer.Contains(term) || order.DeliveryAddress.Contains(term) ||
                                         order.Sector.Contains(term) || (order.ExternalFolio != null && order.ExternalFolio.Contains(term)));
        }

        var orders = await query
            .OrderByDescending(order => order.IsPriority)
            .ThenByDescending(order => order.StageEnteredAtUtc ?? order.CreatedAt)
            .Take(MaxItems + 1)
            .Select(order => new
            {
                order.Id, order.ExternalFolio, order.Customer, order.DeliveryAddress, order.Sector, order.Weight,
                order.Status, order.IsPriority, order.ScheduledDate, order.StageEnteredAtUtc,
            })
            .ToListAsync(cancellationToken);

        var truncated = orders.Count > MaxItems;
        if (truncated) orders.RemoveAt(orders.Count - 1);

        // Carga vigente de cada pedido (la más reciente no cancelada) con su unidad.
        var ids = orders.Select(order => order.Id).ToList();
        var loads = await db.LoadOrders.AsNoTracking()
            .Where(item => ids.Contains(item.OrderId) && item.Load.Status != LoadStatus.Cancelled)
            .Select(item => new { item.OrderId, item.LoadId, item.Load.VehicleId })
            .ToListAsync(cancellationToken);
        var latestLoad = loads.GroupBy(item => item.OrderId).ToDictionary(group => group.Key, group => group.MaxBy(item => item.LoadId)!);
        var vehicleIds = latestLoad.Values.Select(item => item.VehicleId).Distinct().ToList();
        var vehicles = await db.Vehicles.AsNoTracking()
            .Where(vehicle => vehicleIds.Contains(vehicle.Id))
            .ToDictionaryAsync(vehicle => vehicle.Id, vehicle => vehicle.Name, cancellationToken);

        var today = clock.Today;
        var items = orders.Select(order =>
        {
            var group = LogisticsGroups.GroupOf(order.Status)!;
            var delayed = group is LogisticsGroups.PendingRouting or LogisticsGroups.InTransit &&
                          order.ScheduledDate is { } scheduled && clock.ToBusinessDate(scheduled) < today;
            var load = latestLoad.GetValueOrDefault(order.Id);
            return new LogisticsBoardItem(
                order.Id, order.ExternalFolio, order.Customer, order.DeliveryAddress, order.Sector, order.Weight,
                (int)order.Status, group, delayed, order.IsPriority, order.ScheduledDate, order.StageEnteredAtUtc,
                load?.LoadId, load is null ? null : vehicles.GetValueOrDefault(load.VehicleId));
        }).ToList();

        var counts = new LogisticsBoardCounts(
            items.Count(item => item.Group == LogisticsGroups.PendingRouting),
            items.Count(item => item.Group == LogisticsGroups.InTransit),
            items.Count(item => item.Group == LogisticsGroups.Delivered),
            items.Count(item => item.Group == LogisticsGroups.Incident || item.IsDelayed),
            items.Count(item => item.IsDelayed));

        return new LogisticsBoardResponse(items, counts, deliveredDays, truncated);
    }
}
