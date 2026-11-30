using Digipac.Data;
using Digipac.DTOs;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Microsoft.EntityFrameworkCore;

namespace Digipac.Services.Reports;

/// <summary>
/// Tablero y reportes ejecutivos de Compras y Tesorería: compras por proveedor, variación de costos en recepciones,
/// gastos por sucursal/departamento y cortes de caja con diferencias. Solo lectura; importes en MXN (moneda base).
/// El periodo son fechas de negocio (America/Merida) inclusivas; <c>warehouseId</c> ya viene resuelto por el alcance del usuario.
/// </summary>
public sealed class PurchasingTreasuryReportService(AppDbContext db, ICurrentUser currentUser, IBusinessClock clock, IConfiguration configuration)
{
    public const int MaxRangeDays = 400;

    /// <summary>Quienes ven el bloque de tesorería, gastos y caja en el tablero (Compras solo ve lo de compras).</summary>
    public static readonly string[] TreasuryViewers = [.. AppRoles.Oversight, AppRoles.Accounting, AppRoles.Supervisor];

    public decimal CostTolerancePercent => configuration.GetValue("Purchasing:CostVarianceTolerancePercent", 5m);
    public decimal CashDifferenceThreshold => configuration.GetValue("CashRegister:DifferenceThresholdMxn", 200m);
    public decimal ExpenseDirectionThreshold => configuration.GetValue("Expenses:DirectionThresholdMxn", 5000m);
    public DateTime Today => clock.Today;

    // ---------------------------------------------------------------- Tablero

    public async Task<PurchasingDashboardResponse> DashboardAsync(DateTime? from, DateTime? to, int? warehouseId, CancellationToken cancellationToken)
    {
        var (start, end, startUtc, endUtc) = Range(from, to);
        var today = clock.Today;
        var receipts = await ReceiptLinesAsync(startUtc, endUtc, warehouseId, cancellationToken);

        var orders = db.PurchaseOrders.AsNoTracking().Where(item => warehouseId == null || item.DestinationWarehouseId == warehouseId);
        var openOrders = await orders.Where(item => item.Status == PurchaseOrderStatus.Approved || item.Status == PurchaseOrderStatus.PartiallyReceived)
            .Select(item => new { item.TotalAmount, item.ExchangeRate }).ToListAsync(cancellationToken);
        var pendingOrderApprovals = await orders.CountAsync(item => item.Status == PurchaseOrderStatus.PendingApproval, cancellationToken);

        var invoices = await OpenInvoicesAsync(warehouseId, cancellationToken);
        var pendingAuthorizations = await db.SupplierInvoices.AsNoTracking()
            .CountAsync(item => item.Status == SupplierInvoiceStatus.PendingAuthorization && (warehouseId == null || item.WarehouseId == warehouseId), cancellationToken);
        var paid = await db.SupplierPayments.AsNoTracking()
            .Where(item => item.Status == SupplierPaymentStatus.Applied && item.PaymentDate >= start && item.PaymentDate < end.AddDays(1)
                           && (warehouseId == null || item.WarehouseId == warehouseId))
            .SumAsync(item => (decimal?)item.AmountMxn, cancellationToken) ?? 0m;

        var returns = db.SupplierReturns.AsNoTracking().Where(item => warehouseId == null || item.WarehouseId == warehouseId);
        var returnsPending = await returns.CountAsync(item => item.Status == SupplierReturnStatus.Requested, cancellationToken);
        var openCredit = await returns.Where(item => item.Status == SupplierReturnStatus.Approved)
            .SumAsync(item => (decimal?)(item.CreditAmount - item.SettledAmount), cancellationToken) ?? 0m;
        var quarantine = await db.QuarantineItems.AsNoTracking()
            .CountAsync(item => item.Status == QuarantineStatus.Pending && (warehouseId == null || item.WarehouseId == warehouseId), cancellationToken);

        var bySupplier = await PurchasesBySupplierAsync(start, end, warehouseId, cancellationToken);
        var treasury = currentUser.IsInAnyRole(TreasuryViewers) ? await TreasurySectionAsync(start, end, startUtc, endUtc, warehouseId, cancellationToken) : null;

        return new PurchasingDashboardResponse(start, end, warehouseId,
            Money(receipts.Sum(line => line.TotalCostMxn)), receipts.Select(line => line.PurchaseReceiptId).Distinct().Count(),
            openOrders.Count, Money(openOrders.Sum(item => item.TotalAmount * item.ExchangeRate)), pendingOrderApprovals,
            await UninvoicedAsync(warehouseId, cancellationToken),
            Money(invoices.Sum(item => item.BalanceMxn)), Money(invoices.Where(item => item.DueDate < today).Sum(item => item.BalanceMxn)),
            Money(invoices.Where(item => item.DueDate >= today && item.DueDate <= today.AddDays(7)).Sum(item => item.BalanceMxn)), pendingAuthorizations,
            Money(paid), receipts.Count(line => Math.Abs(line.CostVariancePercent) > CostTolerancePercent), CostTolerancePercent,
            returnsPending, Money(openCredit), quarantine, bySupplier.Take(5).ToList(), treasury);
    }

    private async Task<TreasuryDashboardSection> TreasurySectionAsync(DateTime start, DateTime end, DateTime startUtc, DateTime endUtc, int? warehouseId,
        CancellationToken cancellationToken)
    {
        var accounts = await db.TreasuryAccounts.AsNoTracking().Where(item => item.IsActive && (warehouseId == null || item.WarehouseId == null || item.WarehouseId == warehouseId))
            .OrderBy(item => item.Kind).ThenBy(item => item.Code).ToListAsync(cancellationToken);
        var expenses = await db.Expenses.AsNoTracking()
            .Where(item => warehouseId == null || item.WarehouseId == warehouseId)
            .Where(item => item.Status == ExpenseStatus.Submitted || item.Status == ExpenseStatus.Approved
                           || (item.Status == ExpenseStatus.Paid && item.ExpenseDate >= start && item.ExpenseDate < end.AddDays(1)))
            .Select(item => new { item.Status, item.TotalMxn, item.RequiredApproval }).ToListAsync(cancellationToken);
        var cuts = await CashCutsQuery(start, end, warehouseId).Select(item => new { item.CashDifference }).ToListAsync(cancellationToken);
        var shifts = db.CashRegisterCuts.AsNoTracking().Where(item => item.CashierUserId != null && (warehouseId == null || item.WarehouseId == warehouseId));
        var threshold = CashDifferenceThreshold;
        var differences = cuts.Where(item => item.CashDifference is { } difference && difference != 0).Select(item => item.CashDifference!.Value).ToList();

        return new TreasuryDashboardSection(
            Money(accounts.Where(item => !item.IsCash && item.Currency == Currencies.Mxn).Sum(item => item.Balance)),
            Money(accounts.Where(item => item.IsCash && item.Currency == Currencies.Mxn).Sum(item => item.Balance)),
            Money(accounts.Where(item => item.Currency != Currencies.Mxn).Sum(item => item.Balance)),
            Money(expenses.Where(item => item.Status == ExpenseStatus.Paid).Sum(item => item.TotalMxn)),
            expenses.Count(item => item.Status == ExpenseStatus.Submitted),
            Money(expenses.Where(item => item.Status == ExpenseStatus.Submitted).Sum(item => item.TotalMxn)),
            expenses.Count(item => item.Status == ExpenseStatus.Submitted && item.RequiredApproval == ExpenseApprovalLevel.Direction),
            Money(expenses.Where(item => item.Status == ExpenseStatus.Approved).Sum(item => item.TotalMxn)),
            await shifts.CountAsync(item => item.Status == CashCutStatus.Open, cancellationToken),
            await shifts.CountAsync(item => item.Status == CashCutStatus.PendingApproval, cancellationToken),
            differences.Count(item => Math.Abs(item) > threshold),
            Money(-differences.Where(item => item < 0).Sum()),
            Money(differences.Where(item => item > 0).Sum()),
            accounts.Select(item => new TreasuryAccountBalance(item.Id, item.Code, item.Name, item.Kind.ToString(), item.Currency, item.WarehouseId, item.Balance)).ToList());
    }

    // ---------------------------------------------------------------- Compras

    /// <summary>
    /// Por proveedor en el periodo: recibido (costo aceptado), facturado, pagado y devuelto; saldo por pagar y vencido al día
    /// de hoy. SharePercent es su participación en lo recibido. Ordenado de mayor a menor compra.
    /// </summary>
    public async Task<IReadOnlyList<PurchasesBySupplierRow>> PurchasesBySupplierAsync(DateTime? from, DateTime? to, int? warehouseId, CancellationToken cancellationToken)
    {
        var (start, end, startUtc, endUtc) = Range(from, to);
        var today = clock.Today;
        var tolerance = CostTolerancePercent;
        var receipts = await ReceiptLinesAsync(startUtc, endUtc, warehouseId, cancellationToken);
        var invoiced = (await db.SupplierInvoices.AsNoTracking()
                .Where(item => item.Status != SupplierInvoiceStatus.Cancelled && item.Status != SupplierInvoiceStatus.Rejected
                               && item.IssueDate >= start && item.IssueDate < end.AddDays(1) && (warehouseId == null || item.WarehouseId == warehouseId))
                .Select(item => new { item.SupplierId, item.TotalMxn }).ToListAsync(cancellationToken))
            .GroupBy(item => item.SupplierId).ToDictionary(group => group.Key, group => group.Sum(item => item.TotalMxn));
        var paid = (await db.SupplierPayments.AsNoTracking()
                .Where(item => item.Status == SupplierPaymentStatus.Applied && item.PaymentDate >= start && item.PaymentDate < end.AddDays(1)
                               && (warehouseId == null || item.WarehouseId == warehouseId))
                .Select(item => new { item.SupplierId, item.AmountMxn }).ToListAsync(cancellationToken))
            .GroupBy(item => item.SupplierId).ToDictionary(group => group.Key, group => group.Sum(item => item.AmountMxn));
        var returned = (await db.SupplierReturns.AsNoTracking()
                .Where(item => (item.Status == SupplierReturnStatus.Approved || item.Status == SupplierReturnStatus.Settled)
                               && item.ApprovedAtUtc >= startUtc && item.ApprovedAtUtc < endUtc && (warehouseId == null || item.WarehouseId == warehouseId))
                .Select(item => new { item.SupplierId, item.CreditAmount }).ToListAsync(cancellationToken))
            .GroupBy(item => item.SupplierId).ToDictionary(group => group.Key, group => group.Sum(item => item.CreditAmount));
        var open = (await OpenInvoicesAsync(warehouseId, cancellationToken)).GroupBy(item => item.SupplierId)
            .ToDictionary(group => group.Key, group => (Balance: group.Sum(item => item.BalanceMxn), Overdue: group.Where(item => item.DueDate < today).Sum(item => item.BalanceMxn)));

        var supplierIds = receipts.Where(line => line.SupplierId != null).Select(line => line.SupplierId!.Value)
            .Concat(invoiced.Keys).Concat(paid.Keys).Concat(returned.Keys).Concat(open.Keys).Distinct().ToList();
        var suppliers = await db.Suppliers.AsNoTracking().Where(item => supplierIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => (item.LegalName, item.TaxId), cancellationToken);
        var totalReceived = receipts.Where(line => line.SupplierId != null).Sum(line => line.TotalCostMxn);

        return supplierIds.Select(id =>
            {
                var lines = receipts.Where(line => line.SupplierId == id).ToList();
                var received = lines.Sum(line => line.TotalCostMxn);
                var balance = open.GetValueOrDefault(id);
                var supplier = suppliers.GetValueOrDefault(id);
                return new PurchasesBySupplierRow(id, supplier.LegalName ?? $"Proveedor #{id}", supplier.TaxId, lines.Select(line => line.PurchaseReceiptId).Distinct().Count(),
                    Money(received), Money(invoiced.GetValueOrDefault(id)), Money(paid.GetValueOrDefault(id)), Money(returned.GetValueOrDefault(id)),
                    Money(balance.Balance), Money(balance.Overdue), lines.Count(line => Math.Abs(line.CostVariancePercent) > tolerance),
                    totalReceived <= 0 ? 0m : Math.Round(received * 100m / totalReceived, 2, MidpointRounding.AwayFromZero));
            })
            .OrderByDescending(item => item.ReceivedMxn).ThenByDescending(item => item.InvoicedMxn).ThenBy(item => item.SupplierName)
            .ToList();
    }

    /// <summary>
    /// Partidas recibidas cuyo costo difiere del de la orden (|%| ≥ <paramref name="minPercent"/>; por omisión cualquier
    /// diferencia). VarianceMxn = (costo recibido − costo de la OC) × cantidad aceptada × tipo de cambio de la recepción.
    /// </summary>
    public async Task<IReadOnlyList<CostVarianceRow>> CostVarianceAsync(DateTime? from, DateTime? to, int? warehouseId, int? supplierId, decimal? minPercent,
        bool onlyOverTolerance, CancellationToken cancellationToken)
    {
        var (_, _, startUtc, endUtc) = Range(from, to);
        var tolerance = CostTolerancePercent;
        var threshold = Math.Abs(minPercent ?? 0m);
        var lines = (await ReceiptLinesAsync(startUtc, endUtc, warehouseId, cancellationToken))
            .Where(line => supplierId == null || line.SupplierId == supplierId)
            .Where(line => line.UnitCost != line.OrderedUnitCost && Math.Abs(line.CostVariancePercent) >= threshold)
            .Where(line => !onlyOverTolerance || Math.Abs(line.CostVariancePercent) > tolerance)
            .ToList();
        var supplierIds = lines.Where(line => line.SupplierId != null).Select(line => line.SupplierId!.Value).Distinct().ToList();
        var suppliers = await db.Suppliers.AsNoTracking().Where(item => supplierIds.Contains(item.Id)).ToDictionaryAsync(item => item.Id, item => item.LegalName, cancellationToken);

        return lines
            .Select(line => new CostVarianceRow(line.PurchaseReceiptId, Folios.Build(line.FolioPrefix, FolioTypes.PurchaseReceipt, line.PurchaseReceiptId), line.ReceivedAtUtc,
                line.SupplierId, line.SupplierId is { } id ? suppliers.GetValueOrDefault(id) ?? string.Empty : "Sin proveedor", line.WarehouseId, line.PartNumber,
                line.Description, line.AcceptedQuantity, line.Currency, line.OrderedUnitCost, line.UnitCost, line.UnitCostMxn, line.PreviousAverageCost,
                line.CostVariancePercent, Money((line.UnitCost - line.OrderedUnitCost) * line.AcceptedQuantity * line.ExchangeRate),
                Math.Abs(line.CostVariancePercent) > tolerance))
            .OrderByDescending(item => Math.Abs(item.VarianceMxn)).ThenByDescending(item => item.ReceivedAtUtc)
            .Take(2000)
            .ToList();
    }

    // ---------------------------------------------------------------- Gastos y caja

    /// <summary>Gastos del periodo (fecha del gasto) por sucursal y departamento, y por categoría. Sin borradores ni cancelados.</summary>
    public async Task<ExpensesReportResponse> ExpensesAsync(DateTime? from, DateTime? to, int? warehouseId, CancellationToken cancellationToken)
    {
        var (start, end, _, _) = Range(from, to);
        var expenses = await db.Expenses.AsNoTracking()
            .Where(item => item.ExpenseDate >= start && item.ExpenseDate < end.AddDays(1) && (warehouseId == null || item.WarehouseId == warehouseId)
                           && item.Status != ExpenseStatus.Draft && item.Status != ExpenseStatus.Cancelled)
            .Select(item => new
            {
                item.WarehouseId, item.DepartmentId, item.Status, item.TotalMxn, item.IsDeductible,
                CategoryName = item.Category.Name, item.Category.LedgerAccountCode,
            })
            .ToListAsync(cancellationToken);
        var warehouseIds = expenses.Select(item => item.WarehouseId).Distinct().ToList();
        var warehouses = await db.Warehouses.AsNoTracking().Where(item => warehouseIds.Contains(item.Id)).ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);
        var departmentIds = expenses.Where(item => item.DepartmentId != null).Select(item => item.DepartmentId!.Value).Distinct().ToList();
        var departments = await db.Departments.AsNoTracking().Where(item => departmentIds.Contains(item.Id)).ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);

        var byDepartment = expenses.GroupBy(item => (item.WarehouseId, item.DepartmentId))
            .Select(group =>
            {
                var live = group.Where(item => item.Status != ExpenseStatus.Rejected).ToList();
                return new ExpensesByDepartmentRow(group.Key.WarehouseId, warehouses.GetValueOrDefault(group.Key.WarehouseId) ?? $"Sucursal #{group.Key.WarehouseId}",
                    group.Key.DepartmentId, group.Key.DepartmentId is { } id ? departments.GetValueOrDefault(id) ?? $"Departamento #{id}" : "Sin departamento",
                    live.Count,
                    Money(live.Where(item => item.Status == ExpenseStatus.Paid).Sum(item => item.TotalMxn)),
                    Money(live.Where(item => item.Status == ExpenseStatus.Approved).Sum(item => item.TotalMxn)),
                    Money(live.Where(item => item.Status == ExpenseStatus.Submitted).Sum(item => item.TotalMxn)),
                    group.Count(item => item.Status == ExpenseStatus.Rejected),
                    Money(live.Where(item => item.IsDeductible).Sum(item => item.TotalMxn)),
                    Money(live.Where(item => !item.IsDeductible).Sum(item => item.TotalMxn)),
                    Money(live.Sum(item => item.TotalMxn)));
            })
            .OrderBy(item => item.WarehouseName).ThenByDescending(item => item.TotalMxn).ToList();
        var byCategory = expenses.Where(item => item.Status != ExpenseStatus.Rejected).GroupBy(item => (item.CategoryName, item.LedgerAccountCode))
            .Select(group => new ExpensesByCategoryRow(group.Key.CategoryName, group.Key.LedgerAccountCode, group.Count(), Money(group.Sum(item => item.TotalMxn))))
            .OrderByDescending(item => item.TotalMxn).ToList();
        return new ExpensesReportResponse(start, end, ExpenseDirectionThreshold, byDepartment, byCategory);
    }

    /// <summary>Cortes y turnos de caja del periodo (fecha de negocio) con su arqueo; <paramref name="onlyDifferences"/> deja los que no cuadraron.</summary>
    public async Task<CashCutsReportResponse> CashCutsAsync(DateTime? from, DateTime? to, int? warehouseId, bool onlyDifferences, CancellationToken cancellationToken)
    {
        var (start, end, _, _) = Range(from, to);
        var threshold = CashDifferenceThreshold;
        var cuts = await CashCutsQuery(start, end, warehouseId).OrderByDescending(item => item.BusinessDate).ThenBy(item => item.WarehouseId).ThenBy(item => item.Sequence)
            .Take(3000).ToListAsync(cancellationToken);
        static bool Differs(CashRegisterCut cut) =>
            (cut.CashDifference ?? 0m) != 0m || (cut.CardDifference ?? 0m) != 0m || (cut.TransferDifference ?? 0m) != 0m;
        if (onlyDifferences) cuts = cuts.Where(Differs).ToList();

        var userIds = cuts.SelectMany(item => new[] { item.CashierUserId, item.ApprovedByUserId }).Where(id => id != null).Distinct().ToList();
        var users = await db.AuthUsers.AsNoTracking().Where(item => userIds.Contains(item.Id)).ToDictionaryAsync(item => item.Id, item => item.Username, cancellationToken);
        var warehouseIds = cuts.Select(item => item.WarehouseId).Distinct().ToList();
        var warehouses = await db.Warehouses.AsNoTracking().Where(item => warehouseIds.Contains(item.Id)).ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);
        string? Name(string? id) => id is null ? null : users.GetValueOrDefault(id) ?? id;

        var rows = cuts.Select(item => new CashCutReportRow(item.Id, item.WarehouseId, warehouses.GetValueOrDefault(item.WarehouseId) ?? $"Sucursal #{item.WarehouseId}",
            item.BusinessDate, item.Sequence, item.IsShift, Name(item.CashierUserId), item.Status.ToString(), item.OpeningFloat, item.CashTotal, item.GrandTotal,
            item.ExpectedCash, item.CountedCash, item.CashDifference, item.CardDifference, item.TransferDifference, Math.Abs(item.CashDifference ?? 0m) > threshold,
            item.DifferenceReason, Name(item.ApprovedByUserId), item.ApprovedAtUtc, item.ClosedAtUtc)).ToList();
        var differences = cuts.Where(item => item.CashDifference is { } value && value != 0).Select(item => item.CashDifference!.Value).ToList();
        return new CashCutsReportResponse(start, end, threshold, rows.Count, cuts.Count(Differs), Money(-differences.Where(item => item < 0).Sum()),
            Money(differences.Where(item => item > 0).Sum()), rows);
    }

    // ---------------------------------------------------------------- Excel

    public static byte[] PurchasesBySupplierToXlsx(DateTime from, DateTime to, IReadOnlyList<PurchasesBySupplierRow> rows)
    {
        var sheet = new XlsxSheet("Compras por proveedor", 40, 16, 10, 16, 16, 16, 16, 16, 16, 12, 10) { FreezeAfterRow = 3 };
        sheet.Row(XlsxCell.Text("Compras por proveedor", XlsxStyle.Title))
            .Row(XlsxCell.Text($"Del {from:dd/MM/yyyy} al {to:dd/MM/yyyy} · MXN · saldo y vencido al día de hoy", XlsxStyle.Muted))
            .Row(Headers("Proveedor", "RFC", "Recepciones", "Recibido", "Facturado", "Pagado", "Devuelto", "Saldo por pagar", "Vencido", "Partidas fuera de tolerancia", "% del total"));
        foreach (var row in rows)
        {
            sheet.Row(XlsxCell.Text(row.SupplierName), XlsxCell.Text(row.TaxId), XlsxCell.Int(row.Receipts), XlsxCell.Money(row.ReceivedMxn), XlsxCell.Money(row.InvoicedMxn),
                XlsxCell.Money(row.PaidMxn), XlsxCell.Money(row.ReturnedMxn), XlsxCell.Money(row.OpenBalanceMxn), XlsxCell.Money(row.OverdueMxn),
                XlsxCell.Int(row.LinesOverTolerance), XlsxCell.Money(row.SharePercent));
        }

        sheet.Row(XlsxCell.Text("Total", XlsxStyle.Bold), XlsxCell.Text(null), XlsxCell.Int(rows.Sum(row => row.Receipts)), XlsxCell.Money(rows.Sum(row => row.ReceivedMxn), true),
            XlsxCell.Money(rows.Sum(row => row.InvoicedMxn), true), XlsxCell.Money(rows.Sum(row => row.PaidMxn), true), XlsxCell.Money(rows.Sum(row => row.ReturnedMxn), true),
            XlsxCell.Money(rows.Sum(row => row.OpenBalanceMxn), true), XlsxCell.Money(rows.Sum(row => row.OverdueMxn), true), XlsxCell.Int(rows.Sum(row => row.LinesOverTolerance)));
        return XlsxWorkbookWriter.Build("Compras por proveedor", [sheet]);
    }

    public static byte[] CostVarianceToXlsx(DateTime from, DateTime to, decimal tolerance, IReadOnlyList<CostVarianceRow> rows)
    {
        var sheet = new XlsxSheet("Variación de costos", 18, 12, 34, 14, 40, 10, 8, 14, 14, 14, 14, 10, 14, 10) { FreezeAfterRow = 3 };
        sheet.Row(XlsxCell.Text("Variación de costos en recepciones", XlsxStyle.Title))
            .Row(XlsxCell.Text($"Del {from:dd/MM/yyyy} al {to:dd/MM/yyyy} · tolerancia ±{tolerance:0.##} % · costo de la OC vs costo recibido", XlsxStyle.Muted))
            .Row(Headers("Recepción", "Fecha", "Proveedor", "Clave", "Descripción", "Cantidad", "Moneda", "Costo OC", "Costo recibido", "Costo MXN", "Costo promedio previo",
                "Variación %", "Impacto MXN", "Fuera de tolerancia"));
        foreach (var row in rows)
        {
            sheet.Row(XlsxCell.Text(row.ReceiptFolio), XlsxCell.Text(row.ReceivedAtUtc.ToString("dd/MM/yyyy")), XlsxCell.Text(row.SupplierName), XlsxCell.Text(row.PartNumber),
                XlsxCell.Text(row.Description), new XlsxCell(row.AcceptedQuantity), XlsxCell.Text(row.Currency), XlsxCell.Money(row.OrderedUnitCost), XlsxCell.Money(row.UnitCost),
                XlsxCell.Money(row.UnitCostMxn), row.PreviousAverageCost is { } average ? XlsxCell.Money(average) : XlsxCell.Text(null), XlsxCell.Money(row.VariancePercent),
                XlsxCell.Money(row.VarianceMxn), XlsxCell.Text(row.OverTolerance ? "Sí" : "No"));
        }

        sheet.Row(XlsxCell.Text("Total", XlsxStyle.Bold), XlsxCell.Text(null), XlsxCell.Text(null), XlsxCell.Text(null), XlsxCell.Text(null), XlsxCell.Text(null), XlsxCell.Text(null),
            XlsxCell.Text(null), XlsxCell.Text(null), XlsxCell.Text(null), XlsxCell.Text(null), XlsxCell.Text(null), XlsxCell.Money(rows.Sum(row => row.VarianceMxn), true));
        return XlsxWorkbookWriter.Build("Variación de costos", [sheet]);
    }

    public static byte[] ExpensesToXlsx(ExpensesReportResponse report)
    {
        var departments = new XlsxSheet("Por departamento", 28, 30, 10, 16, 16, 16, 10, 16, 16, 16) { FreezeAfterRow = 3 };
        departments.Row(XlsxCell.Text("Gastos por sucursal y departamento", XlsxStyle.Title))
            .Row(XlsxCell.Text($"Del {report.From:dd/MM/yyyy} al {report.To:dd/MM/yyyy} · MXN · más de {report.DirectionThresholdMxn:N2} los aprueba Dirección", XlsxStyle.Muted))
            .Row(Headers("Sucursal", "Departamento", "Gastos", "Pagado", "Aprobado sin pagar", "Por aprobar", "Rechazados", "Deducible", "No deducible", "Total"));
        foreach (var row in report.Departments)
        {
            departments.Row(XlsxCell.Text(row.WarehouseName), XlsxCell.Text(row.DepartmentName), XlsxCell.Int(row.Count), XlsxCell.Money(row.PaidMxn),
                XlsxCell.Money(row.ApprovedUnpaidMxn), XlsxCell.Money(row.PendingApprovalMxn), XlsxCell.Int(row.Rejected), XlsxCell.Money(row.DeductibleMxn),
                XlsxCell.Money(row.NonDeductibleMxn), XlsxCell.Money(row.TotalMxn));
        }

        var rows = report.Departments;
        departments.Row(XlsxCell.Text("Total", XlsxStyle.Bold), XlsxCell.Text(null), XlsxCell.Int(rows.Sum(row => row.Count)), XlsxCell.Money(rows.Sum(row => row.PaidMxn), true),
            XlsxCell.Money(rows.Sum(row => row.ApprovedUnpaidMxn), true), XlsxCell.Money(rows.Sum(row => row.PendingApprovalMxn), true), XlsxCell.Int(rows.Sum(row => row.Rejected)),
            XlsxCell.Money(rows.Sum(row => row.DeductibleMxn), true), XlsxCell.Money(rows.Sum(row => row.NonDeductibleMxn), true), XlsxCell.Money(rows.Sum(row => row.TotalMxn), true));

        var categories = new XlsxSheet("Por categoría", 34, 14, 10, 16) { FreezeAfterRow = 1 };
        categories.Row(Headers("Categoría", "Cuenta", "Gastos", "Total"));
        foreach (var row in report.Categories) categories.Row(XlsxCell.Text(row.CategoryName), XlsxCell.Text(row.LedgerAccountCode), XlsxCell.Int(row.Count), XlsxCell.Money(row.TotalMxn));
        return XlsxWorkbookWriter.Build("Gastos por departamento", [departments, categories]);
    }

    public static byte[] CashCutsToXlsx(CashCutsReportResponse report)
    {
        var sheet = new XlsxSheet("Cortes de caja", 24, 12, 6, 18, 16, 14, 14, 14, 14, 14, 14, 14, 10, 34, 18) { FreezeAfterRow = 3 };
        sheet.Row(XlsxCell.Text("Cortes de caja y diferencias", XlsxStyle.Title))
            .Row(XlsxCell.Text($"Del {report.From:dd/MM/yyyy} al {report.To:dd/MM/yyyy} · {report.Cuts} cortes, {report.WithDifference} con diferencia · faltantes {report.ShortageMxn:N2} · sobrantes {report.OverageMxn:N2} · umbral ±{report.DifferenceThresholdMxn:N2}", XlsxStyle.Muted))
            .Row(Headers("Sucursal", "Fecha", "Turno", "Cajero", "Estatus", "Fondo", "Efectivo cobrado", "Esperado", "Contado", "Dif. efectivo", "Dif. tarjeta", "Dif. transferencia",
                "Sobre umbral", "Motivo", "Aprobó"));
        foreach (var row in report.Rows)
        {
            sheet.Row(XlsxCell.Text(row.WarehouseName), XlsxCell.Text(row.BusinessDate.ToString("dd/MM/yyyy")), XlsxCell.Int(row.Sequence),
                XlsxCell.Text(row.IsShift ? row.Cashier : "Corte de sucursal"), XlsxCell.Text(row.Status), XlsxCell.Money(row.OpeningFloat), XlsxCell.Money(row.CashTotal),
                Optional(row.ExpectedCash), Optional(row.CountedCash), Optional(row.CashDifference), Optional(row.CardDifference), Optional(row.TransferDifference),
                XlsxCell.Text(row.OverThreshold ? "Sí" : "No"), XlsxCell.Text(row.DifferenceReason), XlsxCell.Text(row.ApprovedBy));
        }

        return XlsxWorkbookWriter.Build("Cortes de caja", [sheet]);
    }

    // ---------------------------------------------------------------- Internos

    private sealed record ReceiptLine(int PurchaseReceiptId, string? FolioPrefix, int? SupplierId, int WarehouseId, DateTime ReceivedAtUtc, string Currency,
        decimal ExchangeRate, string PartNumber, string Description, decimal AcceptedQuantity, decimal OrderedUnitCost, decimal UnitCost, decimal UnitCostMxn,
        decimal TotalCostMxn, decimal CostVariancePercent, decimal? PreviousAverageCost);

    private sealed record OpenInvoice(int SupplierId, DateTime DueDate, decimal BalanceMxn);

    private async Task<List<ReceiptLine>> ReceiptLinesAsync(DateTime startUtc, DateTime endUtc, int? warehouseId, CancellationToken cancellationToken) =>
        await db.PurchaseReceiptLines.AsNoTracking()
            .Where(line => line.PurchaseReceipt.ReceivedAtUtc >= startUtc && line.PurchaseReceipt.ReceivedAtUtc < endUtc
                           && (warehouseId == null || line.PurchaseReceipt.WarehouseId == warehouseId))
            .Select(line => new ReceiptLine(line.PurchaseReceiptId, line.PurchaseReceipt.FolioPrefix, line.PurchaseReceipt.SupplierId, line.PurchaseReceipt.WarehouseId,
                line.PurchaseReceipt.ReceivedAtUtc, line.PurchaseReceipt.Currency, line.PurchaseReceipt.ExchangeRate, line.PartNumber, line.Description,
                line.AcceptedQuantity, line.OrderedUnitCost, line.UnitCost, line.UnitCostMxn, line.TotalCostMxn, line.CostVariancePercent, line.PreviousAverageCost))
            .ToListAsync(cancellationToken);

    private async Task<List<OpenInvoice>> OpenInvoicesAsync(int? warehouseId, CancellationToken cancellationToken) =>
        (await db.SupplierInvoices.AsNoTracking()
            .Where(item => item.Status == SupplierInvoiceStatus.Open && item.Balance > 0 && (warehouseId == null || item.WarehouseId == warehouseId))
            .Select(item => new { item.SupplierId, item.DueDate, item.Balance, item.ExchangeRate }).ToListAsync(cancellationToken))
        .Select(item => new OpenInvoice(item.SupplierId, item.DueDate, Money(item.Balance * item.ExchangeRate))).ToList();

    /// <summary>Recepciones aceptadas aún sin factura activa (saldo de 201.02 por documento).</summary>
    private async Task<decimal> UninvoicedAsync(int? warehouseId, CancellationToken cancellationToken)
    {
        var invoiced = db.SupplierInvoiceReceipts.AsNoTracking().Where(link => link.IsActive
            && link.SupplierInvoice.Status != SupplierInvoiceStatus.Cancelled && link.SupplierInvoice.Status != SupplierInvoiceStatus.Rejected);
        return Money(await db.PurchaseReceiptLines.AsNoTracking()
            .Where(line => (warehouseId == null || line.PurchaseReceipt.WarehouseId == warehouseId) && !invoiced.Any(link => link.PurchaseReceiptId == line.PurchaseReceiptId))
            .SumAsync(line => (decimal?)line.TotalCostMxn, cancellationToken) ?? 0m);
    }

    private IQueryable<CashRegisterCut> CashCutsQuery(DateTime start, DateTime end, int? warehouseId) =>
        db.CashRegisterCuts.AsNoTracking().Where(item => item.BusinessDate >= start && item.BusinessDate < end.AddDays(1) && (warehouseId == null || item.WarehouseId == warehouseId));

    /// <summary>Periodo inclusivo en fechas de negocio (por omisión del día 1 del mes a hoy) y sus límites UTC [inicio, fin + 1 día).</summary>
    private (DateTime Start, DateTime End, DateTime StartUtc, DateTime EndUtc) Range(DateTime? from, DateTime? to)
    {
        var end = (to ?? clock.Today).Date;
        var start = (from ?? new DateTime(end.Year, end.Month, 1)).Date;
        if (start > end) throw new BadRequestException("La fecha inicial es posterior a la final.", "reports.invalid_range");
        if ((end - start).TotalDays > MaxRangeDays) throw new BadRequestException($"El periodo máximo es de {MaxRangeDays} días.", "reports.range_too_long");
        var startUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(start, DateTimeKind.Unspecified), clock.TimeZone);
        var endUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(end.AddDays(1), DateTimeKind.Unspecified), clock.TimeZone);
        return (start, end, startUtc, endUtc);
    }

    private static XlsxCell[] Headers(params string[] labels) => labels.Select(label => XlsxCell.Text(label, XlsxStyle.Header)).ToArray();

    private static XlsxCell Optional(decimal? value) => value is { } amount ? XlsxCell.Money(amount) : XlsxCell.Text(null);

    private static decimal Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
