using Digipac.Errors;
using Digipac.Models;
using Digipac.Security;
using Digipac.Services.Reports;
using Digipac.Tests.TestSupport;
using Microsoft.Extensions.Configuration;

namespace Digipac.Tests;

/// <summary>Tablero y reportes de Compras y Tesorería · Etapa 6: compras por proveedor, variación de costos, gastos y cortes de caja.</summary>
public sealed class PurchasingReportsTests : IDisposable
{
    private static readonly DateTime From = new(2026, 11, 1);
    private static readonly DateTime To = new(2026, 11, 8); // TestHarness: hoy es 8/11/2026 en Mérida
    private readonly TestHarness _harness = new(AppRoles.Accounting, "conta-1");
    private readonly PurchasingTreasuryReportService _reports;

    public PurchasingReportsTests()
    {
        _reports = new PurchasingTreasuryReportService(_harness.Db, _harness.User, _harness.Clock, new ConfigurationBuilder().Build());
    }

    public void Dispose() => _harness.Dispose();

    [Fact]
    public async Task Dashboard_and_supplier_report_add_up_receipts_invoices_payments_and_returns()
    {
        await SeedPurchasingAsync();

        var bySupplier = await _reports.PurchasesBySupplierAsync(From, To, null, TestHarness.Ct);
        var golfo = bySupplier[0];
        Assert.Equal(("Cementos del Golfo", 2, 2_120m, 1_160m, 500m, 300m),(golfo.SupplierName, golfo.Receipts, golfo.ReceivedMxn, golfo.InvoicedMxn, golfo.PaidMxn, golfo.ReturnedMxn));
        Assert.Equal((660m, 660m, 1), (golfo.OpenBalanceMxn, golfo.OverdueMxn, golfo.LinesOverTolerance));
        Assert.Equal(100m - golfo.SharePercent, bySupplier[1].SharePercent);
        Assert.Single(await _reports.PurchasesBySupplierAsync(From, To, 2, TestHarness.Ct)); // por sucursal

        var dashboard = await _reports.DashboardAsync(From, To, null, TestHarness.Ct);
        Assert.Equal((3, 2_420m, 1, 660m, 660m), (dashboard.ReceiptsCount, dashboard.ReceivedMxn, dashboard.CostVarianceAlerts, dashboard.PayablesMxn, dashboard.OverdueMxn));
        // Saldo vigente de la provisión 201.02 (como la CxP, no depende del periodo): REC 2 (1,020), 3 (300) y la del día 25 (300).
        Assert.Equal(1_620m, dashboard.UninvoicedReceiptsMxn);
        Assert.Equal((0, 300m), (dashboard.SupplierReturnsPendingApproval, dashboard.OpenSupplierCreditMxn)); // la devolución ya está autorizada
        Assert.NotNull(dashboard.Treasury);

        // Compras ve compras, no la tesorería.
        _harness.ActAs(AppRoles.Purchasing, "buyer-1");
        Assert.Null((await _reports.DashboardAsync(From, To, null, TestHarness.Ct)).Treasury);
    }

    [Fact]
    public async Task Cost_variance_lists_lines_whose_cost_differs_from_the_order_and_flags_the_tolerance()
    {
        await SeedPurchasingAsync();

        var all = await _reports.CostVarianceAsync(From, To, null, null, null, false, TestHarness.Ct);
        Assert.Equal(2, all.Count);
        var worst = all[0];
        Assert.Equal(("CEM-50", 10m, 100m, true), (worst.PartNumber, worst.VariancePercent, worst.VarianceMxn, worst.OverTolerance));
        Assert.False(all[1].OverTolerance); // 2 % está dentro del 5 %
        Assert.Single(await _reports.CostVarianceAsync(From, To, null, null, null, true, TestHarness.Ct));
        Assert.Single(await _reports.CostVarianceAsync(From, To, null, null, 5m, false, TestHarness.Ct));
        Assert.NotEmpty(PurchasingTreasuryReportService.CostVarianceToXlsx(From, To, 5m, all));

        var invalid = await Assert.ThrowsAsync<BadRequestException>(() => _reports.CostVarianceAsync(To, From, null, null, null, false, TestHarness.Ct));
        Assert.Equal("reports.invalid_range", invalid.ErrorCode);
    }

    [Fact]
    public async Task Expenses_group_by_branch_and_department_and_cash_cuts_show_differences()
    {
        await _harness.EnsureWarehouseAsync(1);
        var category = new ExpenseCategory { Code = "PAP", Name = "Papelería", LedgerAccountCode = "601.84", LedgerAccountName = "Otros gastos" };
        var department = new Department { Code = "ADM", Name = "Administración", WarehouseId = 1 };
        _harness.Db.AddRange(category, department);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        Expense Expense(ExpenseStatus status, decimal total, int? departmentId, bool deductible = true, int day = 5) => new()
        {
            WarehouseId = 1, DepartmentId = departmentId, CategoryId = category.Id, Description = "Gasto de prueba", ExpenseDate = new DateTime(2026, 11, day),
            PayeeName = "Proveedor", Subtotal = total, Total = total, TotalMxn = total, IsDeductible = deductible, Status = status, CreatedByUserId = "conta-1",
        };
        var overThreshold = Expense(ExpenseStatus.Submitted, 6_000m, department.Id);
        overThreshold.RequiredApproval = ExpenseApprovalLevel.Direction; // > Expenses:DirectionThresholdMxn (5,000)
        _harness.Db.Expenses.AddRange(Expense(ExpenseStatus.Paid, 1_000m, department.Id), overThreshold,
            Expense(ExpenseStatus.Approved, 200m, null, deductible: false), Expense(ExpenseStatus.Rejected, 50m, department.Id),
            Expense(ExpenseStatus.Draft, 9_999m, department.Id), Expense(ExpenseStatus.Paid, 70m, department.Id, day: 20));
        _harness.Db.CashRegisterCuts.AddRange(
            new CashRegisterCut { WarehouseId = 1, BusinessDate = new DateTime(2026, 11, 6), Status = CashCutStatus.Closed, CashierUserId = "cajero-1", OpeningFloat = 500m,
                CashTotal = 3_000m, ExpectedCash = 3_500m, CountedCash = 3_250m, CashDifference = -250m, DifferenceReason = "Faltante en arqueo", ApprovedByUserId = "super-1" },
            new CashRegisterCut { WarehouseId = 1, BusinessDate = new DateTime(2026, 11, 7), Status = CashCutStatus.Closed, CashTotal = 800m, CountedCash = 810m, CashDifference = 10m },
            new CashRegisterCut { WarehouseId = 1, BusinessDate = new DateTime(2026, 11, 7), Sequence = 2, Status = CashCutStatus.Closed, CashTotal = 100m, CountedCash = 100m, CashDifference = 0m });
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        var expenses = await _reports.ExpensesAsync(From, To, null, TestHarness.Ct);
        var admin = expenses.Departments.Single(row => row.DepartmentId == department.Id);
        Assert.Equal((2, 1_000m, 6_000m, 1, 7_000m), (admin.Count, admin.PaidMxn, admin.PendingApprovalMxn, admin.Rejected, admin.TotalMxn));
        var none = expenses.Departments.Single(row => row.DepartmentId == null);
        Assert.Equal(("Sin departamento", 200m, 200m), (none.DepartmentName, none.ApprovedUnpaidMxn, none.NonDeductibleMxn));
        Assert.Equal(7_200m, Assert.Single(expenses.Categories).TotalMxn);
        Assert.NotEmpty(PurchasingTreasuryReportService.ExpensesToXlsx(expenses));

        var cuts = await _reports.CashCutsAsync(From, To, null, onlyDifferences: true, TestHarness.Ct);
        Assert.Equal((2, 2, 250m, 10m), (cuts.Rows.Count, cuts.WithDifference, cuts.ShortageMxn, cuts.OverageMxn));
        Assert.True(cuts.Rows.Single(row => row.CashDifference == -250m).OverThreshold);
        Assert.Equal(3, (await _reports.CashCutsAsync(From, To, null, onlyDifferences: false, TestHarness.Ct)).Cuts);
        Assert.NotEmpty(PurchasingTreasuryReportService.CashCutsToXlsx(cuts));

        var dashboard = (await _reports.DashboardAsync(From, To, null, TestHarness.Ct)).Treasury!;
        Assert.Equal((1, 6_000m, 1, 1, 250m), (dashboard.ExpensesPendingApproval, dashboard.ExpensesPendingApprovalMxn, dashboard.ExpensesAwaitingDirection,
            dashboard.CutsWithDifference, dashboard.CashShortageMxn));
    }

    // ------------------------------------------------------------------ Apoyo

    /// <summary>
    /// Golfo: REC 1 (10 × 110 contra OC a 100, +10 %) facturada 1,160 con abono de 500 y vencida; REC 2 (10 × 102 contra 100, +2 %)
    /// sin factura; devolución autorizada de 300. Maya: REC 3 por 300 en la sucursal 2, sin factura.
    /// </summary>
    private async Task SeedPurchasingAsync()
    {
        await _harness.EnsureWarehouseAsync(1);
        await _harness.EnsureWarehouseAsync(2);
        var golfo = new Supplier { SupplierCode = "PRV-G", LegalName = "Cementos del Golfo", TaxId = "CGO010101AA1", IsActive = true, Country = "MX" };
        var maya = new Supplier { SupplierCode = "PRV-M", LegalName = "Aceros Maya", TaxId = "AMA010101AA1", IsActive = true, Country = "MX" };
        _harness.Db.Suppliers.AddRange(golfo, maya);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        PurchaseReceipt Receipt(int supplierId, int warehouseId, int day, decimal ordered, decimal cost, string part = "CEM-50") => new()
        {
            PurchaseOrderId = 1, SupplierId = supplierId, WarehouseId = warehouseId, ReceivedAtUtc = new DateTime(2026, 11, day, 16, 0, 0, DateTimeKind.Utc),
            Lines =
            [
                new PurchaseReceiptLine
                {
                    PurchaseOrderLineId = 1, LineNumber = 1, MaterialId = 1, PartNumber = part, Description = "Material", DeliveredQuantity = 10m, AcceptedQuantity = 10m,
                    OrderedUnitCost = ordered, UnitCost = cost, UnitCostMxn = cost, TotalCostMxn = cost * 10m, CostVariancePercent = (cost - ordered) * 100m / ordered,
                    IsInventoryTracked = true,
                },
            ],
        };
        var first = Receipt(golfo.Id, 1, 3, 100m, 110m);
        _harness.Db.PurchaseReceipts.AddRange(first, Receipt(golfo.Id, 1, 4, 100m, 102m, "VAR-38"), Receipt(maya.Id, 2, 5, 30m, 30m, "ALA-16"),
            Receipt(maya.Id, 2, 25, 30m, 30m, "ALA-16")); // fuera del periodo
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        var invoice = new SupplierInvoice
        {
            SupplierId = golfo.Id, WarehouseId = 1, SupplierFolio = "F-1", IssuerRfc = golfo.TaxId!, IssueDate = new DateTime(2026, 11, 3), DueDate = new DateTime(2026, 11, 6),
            Subtotal = 1_000m, TaxAmount = 160m, Total = 1_160m, TotalMxn = 1_160m, Balance = 660m, Status = SupplierInvoiceStatus.Open, CreatedByUserId = "conta-1",
        };
        invoice.Receipts.Add(new SupplierInvoiceReceipt { PurchaseReceiptId = first.Id, ReceivedAmount = 1_100m, ReceivedAmountMxn = 1_100m });
        _harness.Db.SupplierInvoices.Add(invoice);
        _harness.Db.SupplierPayments.Add(new SupplierPayment
        {
            SupplierId = golfo.Id, WarehouseId = 1, PaymentDate = new DateTime(2026, 11, 7), Amount = 500m, AmountMxn = 500m, Status = SupplierPaymentStatus.Applied,
            CreatedByUserId = "conta-1",
        });
        _harness.Db.SupplierReturns.Add(new SupplierReturn
        {
            SupplierId = golfo.Id, WarehouseId = 1, PurchaseReceiptId = first.Id, Reason = "Sacos rotos", Status = SupplierReturnStatus.Approved, CreditAmount = 300m,
            RequestedByUserId = "almacen-1", ApprovedByUserId = "buyer-2", ApprovedAtUtc = new DateTime(2026, 11, 7, 15, 0, 0, DateTimeKind.Utc),
        });
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
    }
}
