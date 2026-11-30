/** Espejo de PurchasingReportsContracts.cs (api/reports/purchasing). Importes en MXN salvo usdBalance. */
export interface TreasuryAccountBalance {
  id: number;
  code: string;
  name: string;
  kind: string;
  currency: string;
  warehouseId: number | null;
  balance: number;
}

/** Solo llega a Contabilidad, Supervisión y dirección (ExpensesRead); Compras recibe null. */
export interface TreasuryDashboardSection {
  banksMxn: number;
  cashMxn: number;
  usdBalance: number;
  expensesPaidMxn: number;
  expensesPendingApproval: number;
  expensesPendingApprovalMxn: number;
  expensesAwaitingDirection: number;
  expensesApprovedUnpaidMxn: number;
  openShifts: number;
  shiftsPendingApproval: number;
  cutsWithDifference: number;
  cashShortageMxn: number;
  cashOverageMxn: number;
  accounts: TreasuryAccountBalance[];
}

export interface PurchasesBySupplierRow {
  supplierId: number;
  supplierName: string;
  taxId: string | null;
  receipts: number;
  receivedMxn: number;
  invoicedMxn: number;
  paidMxn: number;
  returnedMxn: number;
  openBalanceMxn: number;
  overdueMxn: number;
  linesOverTolerance: number;
  sharePercent: number;
}

export interface PurchasingDashboard {
  from: string;
  to: string;
  warehouseId: number | null;
  receivedMxn: number;
  receiptsCount: number;
  openOrdersCount: number;
  openOrdersMxn: number;
  pendingOrderApprovals: number;
  uninvoicedReceiptsMxn: number;
  payablesMxn: number;
  overdueMxn: number;
  dueNext7DaysMxn: number;
  pendingInvoiceAuthorizations: number;
  paidToSuppliersMxn: number;
  costVarianceAlerts: number;
  costVarianceTolerancePercent: number;
  supplierReturnsPendingApproval: number;
  openSupplierCreditMxn: number;
  quarantinePending: number;
  topSuppliers: PurchasesBySupplierRow[];
  treasury: TreasuryDashboardSection | null;
}

export interface CostVarianceRow {
  purchaseReceiptId: number;
  receiptFolio: string;
  receivedAtUtc: string;
  supplierId: number | null;
  supplierName: string;
  warehouseId: number;
  partNumber: string;
  description: string;
  acceptedQuantity: number;
  currency: string;
  orderedUnitCost: number;
  unitCost: number;
  unitCostMxn: number;
  previousAverageCost: number | null;
  variancePercent: number;
  varianceMxn: number;
  overTolerance: boolean;
}

export interface ExpensesByDepartmentRow {
  warehouseId: number;
  warehouseName: string;
  departmentId: number | null;
  departmentName: string;
  count: number;
  paidMxn: number;
  approvedUnpaidMxn: number;
  pendingApprovalMxn: number;
  rejected: number;
  deductibleMxn: number;
  nonDeductibleMxn: number;
  totalMxn: number;
}

export interface ExpensesByCategoryRow {
  categoryName: string;
  ledgerAccountCode: string;
  count: number;
  totalMxn: number;
}

export interface ExpensesReport {
  from: string;
  to: string;
  directionThresholdMxn: number;
  departments: ExpensesByDepartmentRow[];
  categories: ExpensesByCategoryRow[];
}

export interface CashCutReportRow {
  id: number;
  warehouseId: number;
  warehouseName: string;
  businessDate: string;
  sequence: number;
  isShift: boolean;
  cashier: string | null;
  status: string;
  openingFloat: number;
  cashTotal: number;
  grandTotal: number;
  expectedCash: number | null;
  countedCash: number | null;
  cashDifference: number | null;
  cardDifference: number | null;
  transferDifference: number | null;
  overThreshold: boolean;
  differenceReason: string | null;
  approvedBy: string | null;
  approvedAtUtc: string | null;
  closedAtUtc: string | null;
}

export interface CashCutsReport {
  from: string;
  to: string;
  differenceThresholdMxn: number;
  cuts: number;
  withDifference: number;
  shortageMxn: number;
  overageMxn: number;
  rows: CashCutReportRow[];
}

/** Filtro común: fechas yyyy-MM-dd (sin ellas la API toma del día 1 del mes a hoy) y sucursal (solo roles globales). */
export interface PurchasingReportFilter {
  from?: string | null;
  to?: string | null;
  warehouseId?: number | null;
}

export interface CostVarianceFilter extends PurchasingReportFilter {
  supplierId?: number | null;
  minPercent?: number | null;
  onlyOverTolerance?: boolean;
}
