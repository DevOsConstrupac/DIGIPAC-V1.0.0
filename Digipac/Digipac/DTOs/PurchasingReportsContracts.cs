namespace Digipac.DTOs;

// Tablero y reportes ejecutivos de Compras y Tesorería (Etapa 6). Importes en MXN (moneda base) salvo UsdBalance.

public sealed record TreasuryAccountBalance(int Id, string Code, string Name, string Kind, string Currency, int? WarehouseId, decimal Balance);

/// <summary>Bloque de tesorería, gastos y caja; solo para Contabilidad, Supervisión y dirección (Compras no lo recibe).</summary>
public sealed record TreasuryDashboardSection(
    decimal BanksMxn,
    decimal CashMxn,
    decimal UsdBalance,
    decimal ExpensesPaidMxn,
    int ExpensesPendingApproval,
    decimal ExpensesPendingApprovalMxn,
    int ExpensesAwaitingDirection,
    decimal ExpensesApprovedUnpaidMxn,
    int OpenShifts,
    int ShiftsPendingApproval,
    int CutsWithDifference,
    decimal CashShortageMxn,
    decimal CashOverageMxn,
    IReadOnlyList<TreasuryAccountBalance> Accounts);

public sealed record PurchasingDashboardResponse(
    DateTime From,
    DateTime To,
    int? WarehouseId,
    decimal ReceivedMxn,
    int ReceiptsCount,
    int OpenOrdersCount,
    decimal OpenOrdersMxn,
    int PendingOrderApprovals,
    decimal UninvoicedReceiptsMxn,
    decimal PayablesMxn,
    decimal OverdueMxn,
    decimal DueNext7DaysMxn,
    int PendingInvoiceAuthorizations,
    decimal PaidToSuppliersMxn,
    int CostVarianceAlerts,
    decimal CostVarianceTolerancePercent,
    int SupplierReturnsPendingApproval,
    decimal OpenSupplierCreditMxn,
    int QuarantinePending,
    IReadOnlyList<PurchasesBySupplierRow> TopSuppliers,
    TreasuryDashboardSection? Treasury);

public sealed record PurchasesBySupplierRow(
    int SupplierId,
    string SupplierName,
    string? TaxId,
    int Receipts,
    decimal ReceivedMxn,
    decimal InvoicedMxn,
    decimal PaidMxn,
    decimal ReturnedMxn,
    decimal OpenBalanceMxn,
    decimal OverdueMxn,
    int LinesOverTolerance,
    decimal SharePercent);

public sealed record CostVarianceRow(
    int PurchaseReceiptId,
    string ReceiptFolio,
    DateTime ReceivedAtUtc,
    int? SupplierId,
    string SupplierName,
    int WarehouseId,
    string PartNumber,
    string Description,
    decimal AcceptedQuantity,
    string Currency,
    decimal OrderedUnitCost,
    decimal UnitCost,
    decimal UnitCostMxn,
    decimal? PreviousAverageCost,
    decimal VariancePercent,
    decimal VarianceMxn,
    bool OverTolerance);

public sealed record ExpensesByDepartmentRow(
    int WarehouseId,
    string WarehouseName,
    int? DepartmentId,
    string DepartmentName,
    int Count,
    decimal PaidMxn,
    decimal ApprovedUnpaidMxn,
    decimal PendingApprovalMxn,
    int Rejected,
    decimal DeductibleMxn,
    decimal NonDeductibleMxn,
    decimal TotalMxn);

public sealed record ExpensesByCategoryRow(string CategoryName, string LedgerAccountCode, int Count, decimal TotalMxn);

public sealed record ExpensesReportResponse(DateTime From, DateTime To, decimal DirectionThresholdMxn, IReadOnlyList<ExpensesByDepartmentRow> Departments,
    IReadOnlyList<ExpensesByCategoryRow> Categories);

public sealed record CashCutReportRow(
    int Id,
    int WarehouseId,
    string WarehouseName,
    DateTime BusinessDate,
    int Sequence,
    bool IsShift,
    string? Cashier,
    string Status,
    decimal OpeningFloat,
    decimal CashTotal,
    decimal GrandTotal,
    decimal? ExpectedCash,
    decimal? CountedCash,
    decimal? CashDifference,
    decimal? CardDifference,
    decimal? TransferDifference,
    bool OverThreshold,
    string? DifferenceReason,
    string? ApprovedBy,
    DateTime? ApprovedAtUtc,
    DateTime? ClosedAtUtc);

public sealed record CashCutsReportResponse(DateTime From, DateTime To, decimal DifferenceThresholdMxn, int Cuts, int WithDifference, decimal ShortageMxn,
    decimal OverageMxn, IReadOnlyList<CashCutReportRow> Rows);
