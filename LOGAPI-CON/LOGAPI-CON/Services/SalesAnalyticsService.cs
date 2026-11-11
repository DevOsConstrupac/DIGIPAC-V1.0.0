using LOGAPI_CON.Data;
using LOGAPI_CON.DTOs;
using LOGAPI_CON.Errors;
using LOGAPI_CON.Models;
using Microsoft.EntityFrameworkCore;

namespace LOGAPI_CON.Services;

/// <summary>
/// Analítica de ventas sobre las partidas (<see cref="SalesOrderLine"/>), excluyendo pedidos cancelados.
/// Las fechas del filtro son días de calendario de negocio (inclusive) y los agrupamientos por día/hora
/// usan la zona horaria de negocio. Los pedidos anteriores a la venta multi-producto no tienen partidas.
/// </summary>
public sealed class SalesAnalyticsService(AppDbContext db, IBusinessClock clock)
{
    public const int MaxRangeDays = 366;

    /// <summary>Etiquetas de día (0 = lunes).</summary>
    public static readonly IReadOnlyList<string> Weekdays = ["Lunes", "Martes", "Miércoles", "Jueves", "Viernes", "Sábado", "Domingo"];

    public async Task<TopMaterialsResponse> TopMaterialsAsync(DateTime? from, DateTime? to, int take, int? warehouseId, CancellationToken cancellationToken)
    {
        var (start, end, startUtc, endUtc) = Range(from, to);
        take = Math.Clamp(take, 1, 50);

        var rows = await Lines(startUtc, endUtc, warehouseId)
            .GroupBy(line => new { line.MaterialId, line.SourceKey, line.Description, line.UnitOfMeasure })
            .Select(group => new TopMaterialItem(
                group.Key.MaterialId, group.Key.SourceKey, group.Key.Description, group.Key.UnitOfMeasure,
                group.Sum(line => line.Quantity), group.Sum(line => line.Total),
                group.Select(line => line.DeliveryOrderId).Distinct().Count()))
            .ToListAsync(cancellationToken);

        return new TopMaterialsResponse(start, end,
            rows.OrderByDescending(row => row.Quantity).ThenBy(row => row.SourceKey).Take(take).ToList(),
            rows.OrderByDescending(row => row.Amount).ThenBy(row => row.SourceKey).Take(take).ToList());
    }

    public async Task<SalesHeatmapResponse> HeatmapAsync(DateTime? from, DateTime? to, int? warehouseId, CancellationToken cancellationToken)
    {
        var (start, end, startUtc, endUtc) = Range(from, to);

        // Un renglón por pedido (fecha y total) y agrupamiento en memoria con la zona de negocio.
        var orders = await Lines(startUtc, endUtc, warehouseId)
            .GroupBy(line => line.DeliveryOrderId)
            .Select(group => new { SoldAtUtc = group.Min(line => line.SoldAtUtc), Amount = group.Sum(line => line.Total) })
            .ToListAsync(cancellationToken);

        var amount = Enumerable.Range(0, 7).Select(_ => new decimal[24]).ToArray();
        var count = Enumerable.Range(0, 7).Select(_ => new int[24]).ToArray();

        foreach (var order in orders)
        {
            var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(order.SoldAtUtc, DateTimeKind.Utc), clock.TimeZone);
            var day = ((int)local.DayOfWeek + 6) % 7; // lunes = 0
            amount[day][local.Hour] += order.Amount;
            count[day][local.Hour]++;
        }

        return new SalesHeatmapResponse(start, end, clock.TimeZone.Id,
            amount.Select(row => (IReadOnlyList<decimal>)row).ToList(),
            count.Select(row => (IReadOnlyList<int>)row).ToList(),
            amount.Select(row => row.Sum()).ToList(),
            Enumerable.Range(0, 24).Select(hour => amount.Sum(row => row[hour])).ToList());
    }

    /// <summary>
    /// Comparativo por sucursal y materiales con poca cobertura (existencia disponible ÷ venta diaria
    /// &lt; <paramref name="coverageDays"/> días): candidatos a recibir un traspaso.
    /// </summary>
    public async Task<WarehouseComparisonResponse> WarehouseComparisonAsync(DateTime? from, DateTime? to, int coverageDays, CancellationToken cancellationToken)
    {
        var (start, end, startUtc, endUtc) = Range(from, to);
        coverageDays = Math.Clamp(coverageDays, 1, 90);
        var days = Math.Max(1, (end - start).Days + 1);

        var lines = await Lines(startUtc, endUtc, null)
            .Select(line => new { line.WarehouseId, line.DeliveryOrderId, line.MaterialId, line.SourceKey, line.Description, line.Quantity, line.Total, line.FulfillmentAction })
            .ToListAsync(cancellationToken);

        var warehouseIds = lines.Select(line => line.WarehouseId).Distinct().ToList();
        var names = await db.Warehouses.AsNoTracking()
            .Where(item => warehouseIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);

        var materialIds = lines.Select(line => line.MaterialId).Distinct().ToList();
        var stocks = await db.WarehouseStocks.AsNoTracking()
            .Where(item => materialIds.Contains(item.MaterialId) && warehouseIds.Contains(item.WarehouseId))
            .Select(item => new { item.WarehouseId, item.MaterialId, Available = item.QuantityOnHand - item.QuantityReserved })
            .ToDictionaryAsync(item => (item.WarehouseId, item.MaterialId), item => item.Available, cancellationToken);

        var totalAmount = lines.Sum(line => line.Total);

        var result = lines.GroupBy(line => line.WarehouseId).Select(group =>
        {
            var amount = group.Sum(line => line.Total);
            var transfers = group.Where(line => line.FulfillmentAction == SalesOrderService.Transfer).ToList();

            var lowCoverage = group
                .GroupBy(line => new { line.MaterialId, line.SourceKey, line.Description })
                .Select(material =>
                {
                    var daily = Math.Round(material.Sum(line => line.Quantity) / days, 3);
                    var available = stocks.GetValueOrDefault((group.Key, material.Key.MaterialId));
                    decimal? coverage = daily > 0 ? Math.Round(Math.Max(0m, available) / daily, 1) : null;
                    return new TransferSuggestion(material.Key.MaterialId, material.Key.SourceKey, material.Key.Description, available, daily, coverage);
                })
                .Where(item => item.CoverageDays is { } value && value < coverageDays)
                .OrderBy(item => item.CoverageDays)
                .Take(5)
                .ToList();

            return new WarehouseSalesItem(
                group.Key,
                names.GetValueOrDefault(group.Key, $"Almacén {group.Key}"),
                group.Select(line => line.DeliveryOrderId).Distinct().Count(),
                group.Sum(line => line.Quantity),
                amount,
                totalAmount == 0 ? 0 : Math.Round(amount / totalAmount * 100m, 1),
                transfers.Count,
                transfers.Sum(line => line.Quantity),
                lowCoverage);
        })
        .OrderByDescending(item => item.Amount)
        .ToList();

        return new WarehouseComparisonResponse(start, end, totalAmount, result);
    }

    private IQueryable<SalesOrderLine> Lines(DateTime startUtc, DateTime endUtc, int? warehouseId)
    {
        var query = db.SalesOrderLines.AsNoTracking()
            .Where(line => line.SoldAtUtc >= startUtc && line.SoldAtUtc < endUtc && line.DeliveryOrder.Status != OrderStatus.Cancelled);
        return warehouseId is { } id ? query.Where(line => line.WarehouseId == id) : query;
    }

    /// <summary>Rango por días de negocio (por defecto, los últimos 30) y sus límites en UTC.</summary>
    private (DateTime Start, DateTime End, DateTime StartUtc, DateTime EndUtc) Range(DateTime? from, DateTime? to)
    {
        var end = to is { } toValue ? clock.ToBusinessDate(toValue) : clock.Today;
        var start = from is { } fromValue ? clock.ToBusinessDate(fromValue) : end.AddDays(-29);

        if (start > end)
        {
            throw new BadRequestException("La fecha inicial no puede ser posterior a la final.", "analytics.invalid_range");
        }

        if ((end - start).TotalDays >= MaxRangeDays)
        {
            throw new BadRequestException($"El rango máximo es de {MaxRangeDays} días.", "analytics.range_too_large");
        }

        var startUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(start, DateTimeKind.Unspecified), clock.TimeZone);
        var endUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(end.AddDays(1), DateTimeKind.Unspecified), clock.TimeZone);
        return (start, end, startUtc, endUtc);
    }
}
