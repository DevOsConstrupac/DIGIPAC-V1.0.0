import { CurrencyCode } from './suppliers.model';

/** Espejo de TreasuryContracts.cs (api/treasury y api/expenses). */
export type TreasuryAccountKind = 'Bank' | 'PettyCash' | 'CashFund';
export type TreasuryMovementKind =
  | 'OpeningBalance' | 'Deposit' | 'Withdrawal' | 'TransferIn' | 'TransferOut' | 'Replenishment' | 'SupplierPayment' | 'Expense' | 'Reversal';
export type ExpenseStatus = 'Draft' | 'Submitted' | 'Approved' | 'Rejected' | 'Paid' | 'Cancelled';
export type ExpenseVoucherKind = 'Cfdi' | 'Ticket' | 'None';
export type ExpenseApprovalLevel = 'Manager' | 'Direction';
export type ExpenseAction = 'edit' | 'submit' | 'approve' | 'reject' | 'pay' | 'cancel';

export interface TreasuryAccount {
  id: number;
  code: string;
  name: string;
  kind: TreasuryAccountKind;
  warehouseId: number | null;
  warehouseName: string | null;
  currency: CurrencyCode;
  bankName: string | null;
  maskedBankAccount: string | null;
  ledgerAccountCode: string;
  ledgerAccountName: string;
  fundAmount: number;
  balance: number;
  suggestedReplenishment: number;
  custodianUserId: string | null;
  notes: string | null;
  isActive: boolean;
  lastMovementDate: string | null;
  unreconciledMovements: number;
}

export interface TreasuryMovement {
  id: number;
  folio: string;
  treasuryAccountId: number;
  accountName: string;
  movementDate: string;
  kind: TreasuryMovementKind;
  amount: number;
  balanceAfter: number;
  currency: CurrencyCode;
  reference: string | null;
  description: string;
  counterpartAccountCode: string | null;
  sourceType: string | null;
  sourceId: number | null;
  transferGroup: string | null;
  reversalOfId: number | null;
  isReversed: boolean;
  bankStatementLineId: number | null;
  accountingEntryFolio: string | null;
  createdByUserId: string;
  createdAtUtc: string;
}

export interface TreasuryLedger {
  account: TreasuryAccount;
  from: string;
  to: string;
  openingBalance: number;
  inflows: number;
  outflows: number;
  closingBalance: number;
  movements: TreasuryMovement[];
}

export interface UpsertTreasuryAccountRequest {
  code: string;
  name: string;
  kind: TreasuryAccountKind;
  warehouseId: number | null;
  currency: CurrencyCode;
  bankName: string | null;
  bankAccount: string | null;
  ledgerAccountCode: string | null;
  ledgerAccountName: string | null;
  fundAmount: number;
  custodianUserId: string | null;
  notes: string | null;
  openingBalance?: number | null;
  openingDate?: string | null;
}

export interface ManualTreasuryMovementRequest {
  kind: 'Deposit' | 'Withdrawal';
  amount: number;
  movementDate: string | null;
  exchangeRate: number | null;
  reference: string | null;
  description: string;
  counterpartAccountCode: string;
  counterpartAccountName: string;
}

export interface TreasuryTransferRequest {
  fromAccountId: number;
  toAccountId: number;
  amount: number;
  movementDate: string | null;
  reference: string | null;
  description: string | null;
}

export interface ExpenseCategory {
  id: number;
  code: string;
  name: string;
  ledgerAccountCode: string;
  ledgerAccountName: string;
  isDeductible: boolean;
  isActive: boolean;
}

export interface Expense {
  id: number;
  folio: string;
  warehouseId: number;
  warehouseName: string | null;
  departmentId: number | null;
  departmentName: string | null;
  categoryId: number;
  categoryName: string;
  description: string;
  expenseDate: string;
  payeeName: string;
  payeeRfc: string | null;
  currency: CurrencyCode;
  exchangeRate: number;
  subtotal: number;
  taxAmount: number;
  withheldVat: number;
  withheldIsr: number;
  total: number;
  totalMxn: number;
  voucherKind: ExpenseVoucherKind;
  uuid: string | null;
  hasXml: boolean;
  hasAttachment: boolean;
  attachmentFileName: string | null;
  isDeductible: boolean;
  status: ExpenseStatus;
  requiredApproval: ExpenseApprovalLevel;
  submittedAtUtc: string | null;
  submittedByUserId: string | null;
  reviewedByUserId: string | null;
  reviewedAtUtc: string | null;
  reviewNotes: string | null;
  treasuryAccountId: number | null;
  treasuryAccountName: string | null;
  paymentReference: string | null;
  paidAtUtc: string | null;
  treasuryMovementFolio: string | null;
  accountingEntryFolio: string | null;
  notes: string | null;
  createdByUserId: string;
  createdAtUtc: string;
  cancellationReason: string | null;
  availableActions: ExpenseAction[];
}

export interface UpsertExpenseRequest {
  warehouseId: number;
  departmentId: number | null;
  categoryId: number;
  description: string;
  expenseDate: string | null;
  payeeName: string | null;
  payeeRfc: string | null;
  currency: CurrencyCode;
  exchangeRate: number | null;
  subtotal: number | null;
  taxAmount: number | null;
  withheldVat: number | null;
  withheldIsr: number | null;
  xml: string | null;
  notes: string | null;
}

export interface ExpenseFilter {
  status?: ExpenseStatus | null;
  warehouseId?: number | null;
  categoryId?: number | null;
  from?: string | null;
  to?: string | null;
  search?: string | null;
}

export const accountKindLabels: Record<TreasuryAccountKind, string> = {
  Bank: 'Banco',
  PettyCash: 'Caja chica',
  CashFund: 'Fondo de caja',
};

export const movementKindLabels: Record<TreasuryMovementKind, string> = {
  OpeningBalance: 'Saldo inicial',
  Deposit: 'Depósito',
  Withdrawal: 'Retiro',
  TransferIn: 'Traspaso recibido',
  TransferOut: 'Traspaso enviado',
  Replenishment: 'Reposición',
  SupplierPayment: 'Pago a proveedor',
  Expense: 'Gasto',
  Reversal: 'Reversa',
};

export const expenseStatusLabels: Record<ExpenseStatus, string> = {
  Draft: 'Borrador',
  Submitted: 'Por aprobar',
  Approved: 'Aprobado',
  Rejected: 'Rechazado',
  Paid: 'Pagado',
  Cancelled: 'Cancelado',
};

export const expenseStatusBadge: Record<ExpenseStatus, string> = {
  Draft: 'badge--neutral',
  Submitted: 'badge--warning',
  Approved: 'badge--info',
  Rejected: 'badge--danger',
  Paid: 'badge--success',
  Cancelled: 'badge--neutral',
};

export const voucherLabels: Record<ExpenseVoucherKind, string> = {
  Cfdi: 'CFDI',
  Ticket: 'Ticket / foto',
  None: 'Sin comprobante',
};

export const approvalLabels: Record<ExpenseApprovalLevel, string> = {
  Manager: 'Gerente o Supervisor',
  Direction: 'Dirección',
};

/** Igual que Expenses:DirectionThresholdMxn en la API (solo informativo; quien decide es la API). */
export const EXPENSE_DIRECTION_THRESHOLD_MXN = 5000;
