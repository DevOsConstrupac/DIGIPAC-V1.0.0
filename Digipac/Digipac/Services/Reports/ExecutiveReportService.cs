using System.Globalization;
using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services.Reports;

public static class ReportAreas
{
    public const string It = "it";
    public const string Sales = "sales";
    public const string Logistics = "logistics";
    public const string Purchasing = "purchasing";

    public static readonly IReadOnlyList<string> All = [It, Sales, Logistics, Purchasing];
}

public sealed class ExecutiveReportService(AppDbContext db, IBusinessClock clock, ICurrentUser currentUser)
{
    private static readonly CultureInfo Mx = CultureInfo.GetCultureInfo("es-MX");

    private sealed record Period(DateTime Start, DateTime End, DateTime StartUtc, DateTime EndUtc, DateTime PrevStartUtc, DateTime PrevStart, DateTime PrevEnd);

    /// <summary>Sucursal del reporte: null = consolidado (solo roles globales sin contexto).</summary>
    private int? _warehouse;

    public Task<ExecutiveReport> BuildAsync(string area, DateTime? from, DateTime? to, CancellationToken cancellationToken) =>
        BuildAsync(area, from, to, null, cancellationToken);

    /// <summary>Reporte local: con sucursal, ventas, cobros, inventario, traspasos y compras se limitan a ella.</summary>
    public Task<ExecutiveReport> BuildAsync(string area, DateTime? from, DateTime? to, int? warehouseId, CancellationToken cancellationToken)
    {
        _warehouse = warehouseId;
        var period = ResolvePeriod(from, to);
        return area switch
        {
            ReportAreas.It => BuildItAsync(period, cancellationToken),
            ReportAreas.Sales => BuildSalesAsync(period, cancellationToken),
            ReportAreas.Logistics => BuildLogisticsAsync(period, cancellationToken),
            ReportAreas.Purchasing => BuildPurchasingAsync(period, cancellationToken),
            _ => throw new NotFoundException($"No existe el reporte «{area}».", "report.unknown_area"),
        };
    }

    // ---- IT
    private async Task<ExecutiveReport> BuildItAsync(Period p, CancellationToken ct)
    {
        var tickets = await db.Tickets.AsNoTracking()
            .Select(t => new { t.TicketCode, t.Title, t.Priority, t.Status, t.Category, t.AssignedToUserId, t.CreatedAtUtc, t.ResolvedAtUtc })
            .ToListAsync(ct);
        var users = await UserNamesAsync(ct);

        static bool IsOpen(TicketStatus s) => s is TicketStatus.New or TicketStatus.InProgress or TicketStatus.Diagnosis;
        static bool IsDone(TicketStatus s) => s is TicketStatus.Resolved or TicketStatus.Closed;

        var current = tickets.Where(t => t.CreatedAtUtc >= p.StartUtc && t.CreatedAtUtc < p.EndUtc).ToList();
        var previous = tickets.Where(t => t.CreatedAtUtc >= p.PrevStartUtc && t.CreatedAtUtc < p.StartUtc).ToList();
        var open = tickets.Where(t => IsOpen(t.Status)).ToList();

        decimal? AvgHours(DateTime fromUtc, DateTime toUtc)
        {
            var resolved = tickets.Where(t => t.ResolvedAtUtc is { } r && r >= fromUtc && r < toUtc).ToList();
            return resolved.Count == 0 ? null : Round((decimal)resolved.Average(t => (t.ResolvedAtUtc!.Value - t.CreatedAtUtc).TotalHours), 1);
        }

        decimal? rateNow = current.Count == 0 ? null : Pct(current.Count(t => IsDone(t.Status)), current.Count);
        decimal? ratePrev = previous.Count == 0 ? null : Pct(previous.Count(t => IsDone(t.Status)), previous.Count);

        var kpis = new List<ReportKpi>
        {
            Kpi("tickets_total", "Tareas registradas", current.Count, "number", previous.Count),
            Kpi("tickets_active", "Tareas activas (abiertas hoy)", open.Count, "number", null,
                "Nuevas, en diagnóstico o en proceso al momento de generar el reporte."),
            Kpi("resolution_rate", "Tasa de resolución", rateNow, "percent", ratePrev,
                "Tareas del periodo que ya están resueltas o cerradas."),
            Kpi("mttr_hours", "Tiempo medio de atención", AvgHours(p.StartUtc, p.EndUtc), "hours", AvgHours(p.PrevStartUtc, p.StartUtc),
                "Horas del alta a la resolución. El sistema no registra la hora de primera respuesta."),
            Kpi("critical_open", "Críticas o altas abiertas", open.Count(t => t.Priority >= TicketPriority.High), "number", null),
        };

        string Name(string? userId) => userId is null ? "Sin asignar" : users.GetValueOrDefault(userId, userId);

        var workload = open.GroupBy(t => t.AssignedToUserId)
            .Select(g => new
            {
                Name = Name(g.Key),
                Total = g.Count(),
                Critical = g.Count(t => t.Priority == TicketPriority.Critical),
                High = g.Count(t => t.Priority == TicketPriority.High),
                Oldest = g.Min(t => t.CreatedAtUtc),
            })
            .OrderByDescending(x => x.Total).ToList();

        var tables = new List<ReportTable>
        {
            new("Carga de trabajo por técnico", ["Técnico", "Abiertas", "Críticas", "Altas", "Más antigua"],
                workload.Select(w => Row(w.Name, N(w.Total), N(w.Critical), N(w.High), D(w.Oldest))).ToList()),
            new("Incidencias pendientes por criticidad", ["Folio", "Título", "Criticidad", "Estado", "Responsable", "Antigüedad"],
                open.OrderByDescending(t => t.Priority).ThenBy(t => t.CreatedAtUtc).Take(25)
                    .Select(t => Row(t.TicketCode, t.Title, PriorityLabel(t.Priority), TicketStatusLabel(t.Status), Name(t.AssignedToUserId), Age(t.CreatedAtUtc)))
                    .ToList(),
                open.Count > 25 ? $"Se muestran 25 de {open.Count} pendientes." : null),
            new("Tareas del periodo por categoría", ["Categoría", "Registradas", "Resueltas", "Tasa"],
                current.GroupBy(t => t.Category).OrderByDescending(g => g.Count())
                    .Select(g => Row(g.Key, N(g.Count()), N(g.Count(t => IsDone(t.Status))), P(Pct(g.Count(t => IsDone(t.Status)), g.Count()))))
                    .ToList()),
        };

        return Report(ReportAreas.It, "Reporte ejecutivo de IT y mesa de ayuda", p, kpis, tables, []);
    }

    // ---- Ventas
    private async Task<ExecutiveReport> BuildSalesAsync(Period p, CancellationToken ct)
    {
        var sales = await db.DeliveryOrders.AsNoTracking()
            .Where(o => o.PaymentMethod != null && o.CreatedAt >= p.PrevStartUtc && o.CreatedAt < p.EndUtc)
            .Where(o => _warehouse == null || o.SalesWarehouseId == _warehouse)
            .Select(o => new { o.CreatedAt, o.Status, o.Total, o.AmountPaid, o.PaymentStatus, o.SalesWarehouseId })
            .ToListAsync(ct);
        var warehouses = await WarehouseNamesAsync(ct);
        var payments = await db.SalesPayments.AsNoTracking()
            .Where(x => x.ReceivedAtUtc >= p.PrevStartUtc && x.ReceivedAtUtc < p.EndUtc)
            .Where(x => _warehouse == null || db.DeliveryOrders.Any(o => o.Id == x.DeliveryOrderId && o.SalesWarehouseId == _warehouse))
            .Select(x => new { x.ReceivedAtUtc, x.Amount, x.Instrument })
            .ToListAsync(ct);

        var cur = sales.Where(s => s.CreatedAt >= p.StartUtc).ToList();
        var prev = sales.Where(s => s.CreatedAt < p.StartUtc).ToList();
        var curOk = cur.Where(s => s.Status != OrderStatus.Cancelled).ToList();
        var prevOk = prev.Where(s => s.Status != OrderStatus.Cancelled).ToList();

        var revNow = curOk.Sum(s => s.Total);
        var revPrev = prevOk.Sum(s => s.Total);
        static decimal? Ticket(decimal revenue, int count) => count == 0 ? null : Round(revenue / count, 2);
        static decimal? CloseRate(int ok, int all) => all == 0 ? null : Pct(ok, all);
        var curPayments = payments.Where(x => x.ReceivedAtUtc >= p.StartUtc).ToList();

        var kpis = new List<ReportKpi>
        {
            Kpi("revenue", "Ingresos por ventas", revNow, "currency", revPrev, "Total de ventas no canceladas (con impuestos)."),
            Kpi("sales_count", "Ventas registradas", curOk.Count, "number", prevOk.Count),
            Kpi("avg_ticket", "Ticket promedio", Ticket(revNow, curOk.Count), "currency", Ticket(revPrev, prevOk.Count)),
            Kpi("close_rate", "Tasa de concreción", CloseRate(curOk.Count, cur.Count), "percent", CloseRate(prevOk.Count, prev.Count),
                "Ventas no canceladas ÷ ventas capturadas."),
            Kpi("lead_conversion", "Conversión de prospectos", null, "percent", null,
                "No disponible: el sistema aún no registra prospectos ni cotizaciones."),
            Kpi("collected", "Cobrado en el periodo", curPayments.Sum(x => x.Amount), "currency",
                payments.Where(x => x.ReceivedAtUtc < p.StartUtc).Sum(x => x.Amount), "Pagos de contado y abonos recibidos."),
            Kpi("receivable", "Saldo por cobrar (ventas del periodo)", curOk.Sum(s => Math.Max(0m, s.Total - s.AmountPaid)), "currency", null),
        };

        string Branch(int? id) => id is { } value ? warehouses.GetValueOrDefault(value, $"#{value}") : "Sin sucursal";

        var byBranch = curOk.GroupBy(s => s.SalesWarehouseId)
            .Select(g => new
            {
                Name = Branch(g.Key),
                Count = g.Count(),
                Total = g.Sum(s => s.Total),
                Prev = prevOk.Where(s => s.SalesWarehouseId == g.Key).Sum(s => s.Total),
            })
            .OrderByDescending(x => x.Total).ToList();

        var tables = new List<ReportTable>
        {
            new("Ventas por sucursal", ["Sucursal", "Ventas", "Ingresos", "Participación", "Periodo anterior", "Variación"],
                byBranch.Select(b => Row(b.Name, N(b.Count), C(b.Total), P(revNow == 0 ? null : Round(b.Total / revNow * 100, 1), signed: false),
                    C(b.Prev), P(Change(b.Total, b.Prev)))).ToList()),
            new("Estado de cobros y abonos", ["Estado", "Ventas", "Importe", "Cobrado", "Saldo"],
                curOk.GroupBy(s => s.PaymentStatus ?? SalesPaymentStatus.Pending).OrderBy(g => g.Key)
                    .Select(g => Row(PaymentStatusLabel(g.Key), N(g.Count()), C(g.Sum(s => s.Total)), C(g.Sum(s => s.AmountPaid)),
                        C(g.Sum(s => Math.Max(0m, s.Total - s.AmountPaid))))).ToList()),
            new("Cobranza por instrumento", ["Instrumento", "Movimientos", "Monto"],
                curPayments.GroupBy(x => x.Instrument).OrderByDescending(g => g.Sum(x => x.Amount))
                    .Select(g => Row(InstrumentLabel(g.Key), N(g.Count()), C(g.Sum(x => x.Amount)))).ToList()),
        };

        return Report(ReportAreas.Sales, "Reporte ejecutivo de ventas", p, kpis, tables, []);
    }

    // ---- Logística e inventarios
    private async Task<ExecutiveReport> BuildLogisticsAsync(Period p, CancellationToken ct)
    {
        var stocks = await db.WarehouseStocks.AsNoTracking()
            .Where(s => _warehouse == null || s.WarehouseId == _warehouse)
            .Select(s => new
            {
                s.WarehouseId, s.QuantityOnHand, s.QuantityReserved, s.AverageUnitCost,
                s.Material.PartNumber, s.Material.Description, s.Material.ReorderPoint, s.Material.MinimumStock,
                s.Material.IsActive, s.Material.IsObsolete, s.Material.IsInventoryTracked,
            })
            .ToListAsync(ct);
        var warehouses = await WarehouseNamesAsync(ct);
        var dispatches = await db.InventoryMovements.AsNoTracking()
            .Where(m => m.MovementType == InventoryMovementType.SaleDispatch && m.CreatedAtUtc >= p.PrevStartUtc && m.CreatedAtUtc < p.EndUtc)
            .Where(m => _warehouse == null || m.WarehouseId == _warehouse)
            .Select(m => new { m.CreatedAtUtc, m.Quantity, m.UnitCost })
            .ToListAsync(ct);
        var transfers = await db.WarehouseTransfers.AsNoTracking()
            .Where(t => t.CreatedAtUtc >= p.PrevStartUtc && t.CreatedAtUtc < p.EndUtc)
            .Where(t => _warehouse == null || t.SourceWarehouseId == _warehouse || t.DestinationWarehouseId == _warehouse)
            .Select(t => new { t.CreatedAtUtc, t.Status, t.ReceivedAtUtc })
            .ToListAsync(ct);
        var loads = await db.Loads.AsNoTracking()
            .Where(l => l.DispatchedAtUtc != null && l.DispatchedAtUtc >= p.PrevStartUtc && l.DispatchedAtUtc < p.EndUtc)
            .Where(l => _warehouse == null || l.ReturnWarehouseId == _warehouse)
            .Select(l => new { l.DispatchedAtUtc, l.CompletedAtUtc })
            .ToListAsync(ct);
        var outcomes = await db.OrderStatusHistories.AsNoTracking()
            .Where(h => h.ChangedAt >= p.PrevStartUtc && h.ChangedAt < p.EndUtc &&
                        (h.NewStatus == OrderStatus.Delivered || h.NewStatus == OrderStatus.PartiallyDelivered || h.NewStatus == OrderStatus.Returned))
            .Select(h => new { h.OrderId, h.NewStatus, h.ChangedAt })
            .ToListAsync(ct);
        var orderIds = outcomes.Select(x => x.OrderId).Distinct().ToList();
        var scheduled = await db.DeliveryOrders.AsNoTracking()
            .Where(o => orderIds.Contains(o.Id))
            .Select(o => new { o.Id, o.ScheduledDate })
            .ToDictionaryAsync(o => o.Id, o => o.ScheduledDate, ct);

        var inventoryValue = Round(stocks.Sum(s => s.QuantityOnHand * s.AverageUnitCost), 2);
        decimal Cogs(DateTime fromUtc, DateTime toUtc) =>
            dispatches.Where(m => m.CreatedAtUtc >= fromUtc && m.CreatedAtUtc < toUtc).Sum(m => m.Quantity * m.UnitCost);
        decimal? Turnover(decimal cogs) => inventoryValue == 0 ? null : Round(cogs / inventoryValue, 2);

        var lowStock = stocks
            .Where(s => s.IsActive && !s.IsObsolete && s.IsInventoryTracked && s.ReorderPoint > 0 &&
                        s.QuantityOnHand - s.QuantityReserved <= s.ReorderPoint)
            .OrderBy(s => (s.QuantityOnHand - s.QuantityReserved) / s.ReorderPoint)
            .ToList();

        var curTransfers = transfers.Where(t => t.CreatedAtUtc >= p.StartUtc).ToList();
        var prevTransfers = transfers.Where(t => t.CreatedAtUtc < p.StartUtc).ToList();
        var received = curTransfers.Where(t => t.ReceivedAtUtc is not null).ToList();
        decimal? transferHours = received.Count == 0 ? null
            : Round((decimal)received.Average(t => (t.ReceivedAtUtc!.Value - t.CreatedAtUtc).TotalHours), 1);

        (decimal? Effective, decimal? OnTime, int Count) Delivery(DateTime fromUtc, DateTime toUtc)
        {
            var list = outcomes.Where(o => o.ChangedAt >= fromUtc && o.ChangedAt < toUtc).ToList();
            if (list.Count == 0) return (null, null, 0);
            var delivered = list.Where(o => o.NewStatus == OrderStatus.Delivered).ToList();
            var withSchedule = delivered.Where(o => scheduled.GetValueOrDefault(o.OrderId) is not null).ToList();
            decimal? onTime = withSchedule.Count == 0 ? null : Pct(withSchedule.Count(o =>
                clock.ToBusinessDate(DateTime.SpecifyKind(o.ChangedAt, DateTimeKind.Utc)).Date <= scheduled[o.OrderId]!.Value.Date), withSchedule.Count);
            return (Pct(delivered.Count, list.Count), onTime, list.Count);
        }

        decimal? RouteHours(DateTime fromUtc, DateTime toUtc)
        {
            var done = loads.Where(l => l.DispatchedAtUtc >= fromUtc && l.DispatchedAtUtc < toUtc && l.CompletedAtUtc != null).ToList();
            return done.Count == 0 ? null : Round((decimal)done.Average(l => (l.CompletedAtUtc!.Value - l.DispatchedAtUtc!.Value).TotalHours), 1);
        }

        var deliveryNow = Delivery(p.StartUtc, p.EndUtc);
        var deliveryPrev = Delivery(p.PrevStartUtc, p.StartUtc);

        var kpis = new List<ReportKpi>
        {
            Kpi("inventory_value", "Valor del inventario", inventoryValue, "currency", null,
                "Existencia × costo promedio ponderado, al generar el reporte."),
            Kpi("turnover", "Rotación del periodo", Turnover(Cogs(p.StartUtc, p.EndUtc)), "ratio", Turnover(Cogs(p.PrevStartUtc, p.StartUtc)),
                "Costo de las salidas por venta ÷ valor actual del inventario."),
            Kpi("low_stock", "Alertas de stock bajo", lowStock.Count, "number", null,
                "Disponible (existencia − reservado) ≤ punto de reposición."),
            Kpi("transfers", "Traspasos solicitados", curTransfers.Count, "number", prevTransfers.Count),
            Kpi("transfer_hours", "Tiempo medio de traspaso", transferHours, "hours", null, "Horas de la solicitud a la recepción."),
            Kpi("delivery_effectiveness", "Efectividad de entrega", deliveryNow.Effective, "percent", deliveryPrev.Effective,
                "Entregas completas ÷ (completas + parciales + devueltas)."),
            Kpi("on_time", "Entregas a tiempo", deliveryNow.OnTime, "percent", deliveryPrev.OnTime,
                "Entregas completas en o antes de la fecha programada."),
            Kpi("route_hours", "Duración media de ruta", RouteHours(p.StartUtc, p.EndUtc), "hours", RouteHours(p.PrevStartUtc, p.StartUtc)),
        };

        string Wh(int id) => warehouses.GetValueOrDefault(id, $"#{id}");

        var tables = new List<ReportTable>
        {
            new("Trazabilidad de traspasos", ["Estado", "Periodo", "Periodo anterior"],
                Enum.GetValues<WarehouseTransferStatus>()
                    .Select(s => Row(TransferStatusLabel(s), N(curTransfers.Count(t => t.Status == s)), N(prevTransfers.Count(t => t.Status == s))))
                    .ToList(),
                "Estado actual de los traspasos creados en cada periodo."),
            new("Alertas de stock bajo", ["Material", "Descripción", "Almacén", "Disponible", "Reposición", "Mínimo"],
                lowStock.Take(25).Select(s => Row(s.PartNumber, s.Description, Wh(s.WarehouseId),
                    Q(s.QuantityOnHand - s.QuantityReserved), Q(s.ReorderPoint), Q(s.MinimumStock))).ToList(),
                lowStock.Count > 25 ? $"Se muestran 25 de {lowStock.Count} alertas." : null),
            new("Valor de inventario por almacén", ["Almacén", "Materiales con existencia", "Valor"],
                stocks.GroupBy(s => s.WarehouseId)
                    .Select(g => new { g.Key, Count = g.Count(s => s.QuantityOnHand > 0), Value = g.Sum(s => s.QuantityOnHand * s.AverageUnitCost) })
                    .OrderByDescending(x => x.Value)
                    .Select(x => Row(Wh(x.Key), N(x.Count), C(x.Value))).ToList()),
        };

        return Report(ReportAreas.Logistics, "Reporte ejecutivo de logística e inventarios", p, kpis, tables,
            [$"Entregas evaluadas en el periodo: {deliveryNow.Count}."]);
    }

    // ---- Compras
    private async Task<ExecutiveReport> BuildPurchasingAsync(Period p, CancellationToken ct)
    {
        var orders = await db.PurchaseOrders.AsNoTracking()
            .Where(o => _warehouse == null || o.DestinationWarehouseId == _warehouse)
            .Select(o => new
            {
                o.Id, o.Folio, o.Status, o.CreatedAtUtc, o.ApprovedAtUtc, o.TotalAmount,
                Supplier = o.Supplier != null ? o.Supplier.LegalName : null,
                Ordered = o.Lines.Sum(l => l.Quantity),
                Received = o.Lines.Sum(l => l.ReceivedQuantity),
            })
            .ToListAsync(ct);
        var lines = await db.PurchaseOrderLines.AsNoTracking()
            .Where(l => l.PurchaseOrder.CreatedAtUtc >= p.PrevStartUtc && l.PurchaseOrder.CreatedAtUtc < p.EndUtc &&
                        l.PurchaseOrder.Status != PurchaseOrderStatus.Cancelled && l.UnitCost > 0 &&
                        (_warehouse == null || l.PurchaseOrder.DestinationWarehouseId == _warehouse))
            .Select(l => new { l.PartNumber, l.Description, l.UnitCost, l.PurchaseOrder.CreatedAtUtc })
            .ToListAsync(ct);
        var receipts = await db.InventoryMovements.AsNoTracking()
            .Where(m => m.MovementType == InventoryMovementType.PurchaseReceipt && m.ReferenceType == MovementReference.PurchaseOrderType)
            .Select(m => new { m.ReferenceId, m.CreatedAtUtc })
            .ToListAsync(ct);
        var firstReceipt = receipts.Where(r => r.ReferenceId != null)
            .GroupBy(r => r.ReferenceId!).ToDictionary(g => g.Key, g => g.Min(r => r.CreatedAtUtc));

        static bool Issued(PurchaseOrderStatus s) =>
            s is PurchaseOrderStatus.Approved or PurchaseOrderStatus.PartiallyReceived or PurchaseOrderStatus.Received;
        static decimal? Fill(IEnumerable<(decimal Ordered, decimal Received)> list)
        {
            var items = list.ToList();
            var total = items.Sum(x => x.Ordered);
            return total == 0 ? null : Round(items.Sum(x => x.Received) / total * 100, 1);
        }

        var cur = orders.Where(o => o.CreatedAtUtc >= p.StartUtc && o.CreatedAtUtc < p.EndUtc).ToList();
        var prev = orders.Where(o => o.CreatedAtUtc >= p.PrevStartUtc && o.CreatedAtUtc < p.StartUtc).ToList();
        var pending = orders.Where(o => o.Status == PurchaseOrderStatus.PendingApproval).OrderBy(o => o.CreatedAtUtc).ToList();
        var issuedNow = cur.Where(o => Issued(o.Status)).ToList();
        var issuedPrev = prev.Where(o => Issued(o.Status)).ToList();

        var kpis = new List<ReportKpi>
        {
            Kpi("po_issued", "Órdenes emitidas", issuedNow.Count, "number", issuedPrev.Count, "Aprobadas, en recepción o recibidas."),
            Kpi("po_received", "Órdenes recibidas completas", cur.Count(o => o.Status == PurchaseOrderStatus.Received), "number",
                prev.Count(o => o.Status == PurchaseOrderStatus.Received)),
            Kpi("po_amount", "Monto comprometido", issuedNow.Sum(o => o.TotalAmount), "currency", issuedPrev.Sum(o => o.TotalAmount)),
            Kpi("fill_rate", "Cumplimiento de surtido", Fill(issuedNow.Select(o => (o.Ordered, o.Received))), "percent",
                Fill(issuedPrev.Select(o => (o.Ordered, o.Received))), "Cantidad recibida ÷ cantidad ordenada."),
            Kpi("pending_approval", "Pendientes de autorización", pending.Count, "number", null),
            Kpi("pending_amount", "Monto por autorizar", pending.Sum(o => o.TotalAmount), "currency", null),
        };

        var suppliers = issuedNow.GroupBy(o => o.Supplier ?? "Sin proveedor")
            .Select(g =>
            {
                var leadDays = g.Where(o => o.ApprovedAtUtc is not null && firstReceipt.ContainsKey(o.Id.ToString(CultureInfo.InvariantCulture)))
                    .Select(o => (firstReceipt[o.Id.ToString(CultureInfo.InvariantCulture)] - o.ApprovedAtUtc!.Value).TotalDays).ToList();
                return new
                {
                    Name = g.Key,
                    Count = g.Count(),
                    Amount = g.Sum(o => o.TotalAmount),
                    Fill = Fill(g.Select(o => (o.Ordered, o.Received))),
                    Lead = leadDays.Count == 0 ? (decimal?)null : Round((decimal)leadDays.Average(), 1),
                };
            })
            .OrderByDescending(x => x.Amount).ToList();

        var prevLines = lines.Where(l => l.CreatedAtUtc < p.StartUtc).ToList();
        var costs = lines.Where(l => l.CreatedAtUtc >= p.StartUtc).GroupBy(l => l.PartNumber)
            .Select(g =>
            {
                var previousCosts = prevLines.Where(l => l.PartNumber == g.Key).Select(l => l.UnitCost).ToList();
                var avg = g.Average(l => l.UnitCost);
                var prevAvg = previousCosts.Count == 0 ? (decimal?)null : previousCosts.Average();
                var min = g.Min(l => l.UnitCost);
                var max = g.Max(l => l.UnitCost);
                return new
                {
                    g.Key, g.First().Description, Min = min, Max = max, Avg = avg, PrevAvg = prevAvg,
                    Change = prevAvg is { } pa ? Change(avg, pa) : null,
                    Spread = min == 0 ? 0 : (max - min) / min * 100,
                };
            })
            .OrderByDescending(x => Math.Abs(x.Change ?? x.Spread)).Take(15).ToList();

        var tables = new List<ReportTable>
        {
            new("Rendimiento de proveedores", ["Proveedor", "Órdenes", "Monto", "Surtido", "Días aprobación → recepción"],
                suppliers.Select(s => Row(s.Name, N(s.Count), C(s.Amount), P(s.Fill, signed: false), s.Lead is { } d ? d.ToString("0.0", Mx) : "—")).ToList()),
            new("Fluctuación de costos de materiales", ["Material", "Descripción", "Mínimo", "Máximo", "Promedio", "Prom. anterior", "Variación"],
                costs.Select(c => Row(c.Key, c.Description, C(c.Min), C(c.Max), C(c.Avg), c.PrevAvg is { } pa ? C(pa) : "—", P(c.Change))).ToList(),
                "Costo unitario en órdenes de compra no canceladas; ordenado por la mayor variación."),
            new("Órdenes pendientes de autorización", ["Folio", "Proveedor", "Monto", "Antigüedad"],
                pending.Take(25).Select(o => Row(o.Folio, o.Supplier ?? "Sin proveedor", C(o.TotalAmount), Age(o.CreatedAtUtc))).ToList(),
                pending.Count > 25 ? $"Se muestran 25 de {pending.Count} órdenes." : null),
        };

        return Report(ReportAreas.Purchasing, "Reporte ejecutivo de compras", p, kpis, tables, []);
    }

    // ---- Utilidades
    private Period ResolvePeriod(DateTime? from, DateTime? to)
    {
        var end = to is { } toValue ? clock.ToBusinessDate(toValue).Date : clock.Today;
        var start = from is { } fromValue ? clock.ToBusinessDate(fromValue).Date : end.AddDays(-29);
        if (start > end) throw new BadRequestException("La fecha inicial no puede ser posterior a la final.", "report.invalid_range");
        if ((end - start).TotalDays > 366) throw new BadRequestException("El periodo máximo de un reporte es de un año.", "report.range_too_long");

        var days = (end - start).Days + 1;
        var prevStart = start.AddDays(-days);
        DateTime Utc(DateTime local) => TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), clock.TimeZone);
        return new Period(start, end, Utc(start), Utc(end.AddDays(1)), Utc(prevStart), prevStart, start.AddDays(-1));
    }

    private ExecutiveReport Report(string area, string title, Period p, List<ReportKpi> kpis, List<ReportTable> tables, List<string> notes)
    {
        var now = clock.UtcNow;
        var header = new ReportHeader(
            $"RPT-{area.ToUpperInvariant()}-{now:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            area, title, p.Start, p.End, p.PrevStart, p.PrevEnd, now,
            currentUser.Username ?? currentUser.Id ?? "desconocido", clock.TimeZone.Id);
        return new ExecutiveReport(header, kpis, tables,
            [.. notes, "Cifras calculadas por la API al generar el reporte; los comparativos usan el periodo anterior de igual duración."]);
    }

    private Task<Dictionary<string, string>> UserNamesAsync(CancellationToken ct) =>
        db.AuthUsers.AsNoTracking().ToDictionaryAsync(u => u.Id, u => u.Username, ct);

    private Task<Dictionary<int, string>> WarehouseNamesAsync(CancellationToken ct) =>
        db.Warehouses.AsNoTracking().ToDictionaryAsync(w => w.Id, w => w.Name, ct);

    private static ReportKpi Kpi(string key, string label, decimal? value, string format, decimal? previous, string? note = null) =>
        new(key, label, value, format, previous, value is { } v && previous is { } pv ? Change(v, pv) : null, note);

    public static decimal? Change(decimal current, decimal previous) =>
        previous == 0 ? null : Round((current - previous) / Math.Abs(previous) * 100, 1);

    private static decimal Pct(int part, int total) => total == 0 ? 0 : Round(part * 100m / total, 1);
    private static decimal Round(decimal value, int decimals) => Math.Round(value, decimals, MidpointRounding.AwayFromZero);
    private static IReadOnlyList<string> Row(params string[] cells) => cells;
    private static string N(int value) => value.ToString("N0", Mx);
    private static string Q(decimal value) => value.ToString("#,##0.###", Mx);
    private static string C(decimal value) => value.ToString("C2", Mx);

    private static string P(decimal? value, bool signed = true) =>
        value is { } v ? $"{(signed && v > 0 ? "+" : "")}{v.ToString("0.0", Mx)} %" : "—";

    private string D(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), clock.TimeZone).ToString("dd/MM/yyyy", Mx);

    private string Age(DateTime createdUtc)
    {
        var span = clock.UtcNow - createdUtc;
        return span.TotalDays >= 1 ? $"{(int)span.TotalDays} d" : $"{Math.Max(0, (int)span.TotalHours)} h";
    }

    private static string PriorityLabel(TicketPriority value) => value switch
    {
        TicketPriority.Critical => "Crítica",
        TicketPriority.High => "Alta",
        TicketPriority.Medium => "Media",
        _ => "Baja",
    };

    private static string TicketStatusLabel(TicketStatus value) => value switch
    {
        TicketStatus.New => "Nueva",
        TicketStatus.Diagnosis => "Diagnóstico",
        TicketStatus.InProgress => "En proceso",
        TicketStatus.Resolved => "Resuelta",
        _ => "Cerrada",
    };

    private static string PaymentStatusLabel(SalesPaymentStatus value) => value switch
    {
        SalesPaymentStatus.Paid => "Liquidadas",
        SalesPaymentStatus.Partial => "Con abonos",
        _ => "Sin abonos",
    };

    private static string InstrumentLabel(PaymentInstrument value) => value switch
    {
        PaymentInstrument.Cash => "Efectivo",
        PaymentInstrument.Card => "Tarjeta",
        _ => "Transferencia",
    };

    private static string TransferStatusLabel(WarehouseTransferStatus value) => value switch
    {
        WarehouseTransferStatus.Requested => "Solicitados",
        WarehouseTransferStatus.Approved => "Aprobados",
        WarehouseTransferStatus.InTransit => "En tránsito",
        WarehouseTransferStatus.Received => "Recibidos",
        _ => "Cancelados",
    };
}
