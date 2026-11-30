export type CfdiStatus = 'Pending' | 'Stamped' | 'Error' | 'Cancelled';
export type CfdiType = 'Income' | 'Payment';
export type CreditDecision = 'Approved' | 'Limited' | 'Rejected';
export type ReceivableSemaphore = 'Current' | 'DueSoon' | 'Overdue' | 'Paid' | 'Cancelled';
export type AgingRisk = 'Green' | 'Yellow' | 'Red';
export type ReportFormat = 'pdf' | 'xlsx';

export const cfdiStatusLabels: Record<CfdiStatus, string> = {
  Stamped: 'Timbrada con UUID',
  Pending: 'Pendiente de timbrar',
  Error: 'Error de timbrado',
  Cancelled: 'Cancelada',
};

export const cfdiStatusBadge: Record<CfdiStatus, string> = {
  Stamped: 'badge--success',
  Pending: 'badge--warning',
  Error: 'badge--danger',
  Cancelled: 'badge--neutral',
};

export const semaphoreLabels: Record<ReceivableSemaphore, string> = {
  Current: 'Al corriente',
  DueSoon: 'Por vencer',
  Overdue: 'Vencido',
  Paid: 'Liquidado',
  Cancelled: 'Cancelado',
};

export const semaphoreBadge: Record<ReceivableSemaphore, string> = {
  Current: 'badge--success',
  DueSoon: 'badge--warning',
  Overdue: 'badge--danger',
  Paid: 'badge--neutral',
  Cancelled: 'badge--neutral',
};

export const riskLabels: Record<AgingRisk, string> = {
  Green: 'Verde',
  Yellow: 'Amarillo',
  Red: 'Rojo',
};

export const decisionLabels: Record<CreditDecision, string> = {
  Approved: 'Aprobado',
  Limited: 'Aprobado parcialmente',
  Rejected: 'Rechazado',
};

/** Mismo criterio que ReceivablesService.SemaphoreFor (7 días = por vencer). */
export function receivableSemaphore(dueDate: string, today: Date, status = 'Open', dueSoonDays = 7): ReceivableSemaphore {
  if (status === 'Paid') return 'Paid';
  if (status === 'Cancelled') return 'Cancelled';
  const due = new Date(`${dueDate.slice(0, 10)}T00:00:00`);
  const base = new Date(today.getFullYear(), today.getMonth(), today.getDate());
  const days = Math.round((due.getTime() - base.getTime()) / 86_400_000);
  if (days < 0) return 'Overdue';
  return days <= dueSoonDays ? 'DueSoon' : 'Current';
}

/** Posición (0–100 %) del score dentro del rango 300–850 del buró. */
export function scorePercent(score: number, min = 300, max = 850): number {
  if (!Number.isFinite(score)) return 0;
  return Math.round(Math.min(100, Math.max(0, ((score - min) / (max - min)) * 100)));
}

export function scoreTone(score: number, minimum: number): 'success' | 'warning' | 'danger' {
  if (score < minimum) return 'danger';
  return score < minimum + 80 ? 'warning' : 'success';
}

export interface CatalogItem {
  code: string;
  label: string;
}

export interface AccountingCatalogs {
  company: { legalName: string; rfc: string; fiscalRegime: string; postalCode: string; invoiceSerie: string; paymentSerie: string };
  pac: { providerName: string; isSandbox: boolean };
  fiscalRegimes: CatalogItem[];
  cfdiUses: CatalogItem[];
  cancellationReasons: CatalogItem[];
}

export interface CreditEvaluationRequest {
  customerId: number;
  requestedAmount: number;
  declaredMonthlyIncome: number | null;
}

/** Documento con el que el cliente acredita su historial (ya no se consulta el buró automáticamente). */
export type CreditHistoryDocumentType = 'CustomerReport' | 'CirculoReport' | 'CommercialReferences' | 'BankStatements' | 'Other';
export type CreditHistoryVerdict = 'Favorable' | 'Unfavorable';

export const creditHistoryDocumentLabels: Record<CreditHistoryDocumentType, string> = {
  CustomerReport: 'Reporte de Buró de Crédito (lo trae el cliente)',
  CirculoReport: 'Reporte de Círculo de Crédito (lo trae el cliente)',
  CommercialReferences: 'Referencias comerciales',
  BankStatements: 'Estados de cuenta bancarios',
  Other: 'Otro documento',
};

/** Historial crediticio entregado por el cliente y revisado por Contabilidad o Ventas. */
export interface CreditHistory {
  id: number;
  customerId: number;
  documentType: CreditHistoryDocumentType;
  documentTypeLabel: string;
  documentReference: string;
  reportDate: string;
  score: number | null;
  scoreBand: string | null;
  externalMonthlyDebt: number;
  verdict: CreditHistoryVerdict;
  verdictLabel: string;
  notes: string | null;
  hasAttachment: boolean;
  attachmentFileName: string | null;
  attachmentSizeBytes: number | null;
  reviewedByUserId: string;
  reviewedAtUtc: string;
  expiresAtUtc: string;
  isCurrent: boolean;
  /** Nombre de acceso de quien revisó (el id interno queda en reviewedByUserId). */
  reviewedByUsername: string | null;
}

export interface RecordCreditHistoryRequest {
  documentType: CreditHistoryDocumentType;
  documentReference: string;
  /** yyyy-MM-dd */
  reportDate: string;
  score: number | null;
  externalMonthlyDebt: number | null;
  verdict: CreditHistoryVerdict;
  notes: string | null;
}

export interface CreditEvaluation {
  id: number;
  customerId: number;
  customerName: string;
  requestedAmount: number;
  declaredMonthlyIncome: number;
  score: number;
  scoreBand: string;
  minimumScore: number;
  scoreMin: number;
  scoreMax: number;
  paymentCapacity: number;
  currentOpenBalance: number;
  externalDebt: number;
  maxApprovedAmount: number;
  decision: CreditDecision;
  reasons: string[];
  bureauProvider: string;
  bureauReference: string;
  evaluatedAtUtc: string;
  expiresAtUtc: string;
  creditDays: number;
  /** false: el historial no traía score; decidió el dictamen del revisor y la capacidad de pago. */
  scoreProvided: boolean;
  creditHistoryReviewId: number | null;
}

export interface FiscalCustomer {
  id: number;
  customerCode: string;
  legalName: string;
  taxId: string | null;
  fiscalRegime: string | null;
  cfdiUse: string | null;
  fiscalPostalCode: string | null;
  contactName: string;
  phone: string;
  email: string;
  defaultDeliveryAddress: string;
  isCreditCandidate: boolean;
  creditLimit: number | null;
  creditDays: number;
  declaredMonthlyIncome: number | null;
  openBalance: number;
  overdueBalance: number;
  fiscalProblems: string[];
  isActive: boolean;
}

export interface UpsertFiscalCustomerRequest {
  customerCode: string | null;
  legalName: string;
  taxId: string;
  fiscalRegime: string;
  cfdiUse: string;
  fiscalPostalCode: string;
  contactName: string | null;
  phone: string | null;
  email: string | null;
  defaultDeliveryAddress: string | null;
  isCreditCandidate: boolean;
  creditLimit: number | null;
  creditDays: number;
  declaredMonthlyIncome: number | null;
}

export interface CfdiInvoice {
  id: number;
  type: CfdiType;
  serie: string;
  folio: string;
  deliveryOrderId: number | null;
  orderFolio: string | null;
  relatedInvoiceId: number | null;
  paymentMethodCode: string | null;
  paymentFormCode: string | null;
  receiverRfc: string;
  receiverName: string;
  receiverFiscalRegime: string;
  receiverPostalCode: string;
  cfdiUse: string;
  subtotal: number;
  discount: number;
  ivaAmount: number;
  iepsAmount: number;
  total: number;
  status: CfdiStatus;
  uuid: string | null;
  stampedAtUtc: string | null;
  pacProvider: string | null;
  isSandbox: boolean;
  stampAttempts: number;
  errorKind: 'None' | 'Validation' | 'Pac';
  lastError: string | null;
  createdAtUtc: string;
  cancelledAtUtc: string | null;
  cancellationReason: string | null;
  warehouseId: number | null;
  /** El pedido se canceló en Órdenes: un CFDI timbrado debe cancelarse ante el SAT. */
  orderCancelled?: boolean;
}

export interface CfdiInvoicePage {
  items: CfdiInvoice[];
  total: number;
  counts: { stamped: number; pending: number; error: number; cancelled: number };
}

export interface InvoiceQuery {
  status?: CfdiStatus | '';
  type?: CfdiType | '';
  from?: string;
  to?: string;
  search?: string;
  warehouseId?: number | null;
  page?: number;
  pageSize?: number;
}

export interface StampInvoiceRequest {
  receiverRfc?: string | null;
  receiverName?: string | null;
  receiverFiscalRegime?: string | null;
  receiverPostalCode?: string | null;
  cfdiUse?: string | null;
  updateCustomerProfile?: boolean;
}

export interface CreditPayment {
  id: number;
  partialityNumber: number;
  amount: number;
  previousBalance: number;
  newBalance: number;
  instrument: string;
  paymentFormCode: string;
  reference: string | null;
  paidAtUtc: string;
  complementInvoiceId: number | null;
  complementStatus: CfdiStatus | null;
  complementUuid: string | null;
  complementError: string | null;
}

export interface Receivable {
  id: number;
  deliveryOrderId: number;
  orderFolio: string | null;
  customerId: number | null;
  customerName: string;
  customerRfc: string | null;
  warehouseId: number | null;
  originalAmount: number;
  paidAmount: number;
  balance: number;
  issuedAtUtc: string;
  dueDate: string;
  creditDays: number;
  daysToDue: number;
  daysOverdue: number;
  semaphore: ReceivableSemaphore;
  agingBucket: string;
  status: 'Open' | 'Paid' | 'Cancelled';
  invoiceId: number | null;
  invoiceUuid: string | null;
  invoiceStatus: CfdiStatus | null;
  payments: CreditPayment[];
}

export interface ReceivablePage {
  items: Receivable[];
  summary: { totalBalance: number; current: number; dueSoon: number; overdue: number; accounts: number; overdueAccounts: number };
}

export interface CashTotals {
  cash: number;
  creditCard: number;
  debitCard: number;
  transfer: number;
  wallet: number;
  total: number;
  paymentsCount: number;
}

export interface CashCut extends CashTotals {
  id: number;
  warehouseId: number;
  warehouseName: string;
  businessDate: string;
  sequence: number;
  status: 'Open' | 'Closed';
  countedCash: number | null;
  cashDifference: number | null;
  openedAtUtc: string;
  closedAtUtc: string | null;
  closedByUserId: string | null;
  notes: string | null;
}

export interface DailyCashSummary {
  from: string;
  to: string;
  cuts: CashCut[];
  totals: CashTotals;
}

export interface AccountingEntryLine {
  lineNumber: number;
  accountCode: string;
  accountName: string;
  debit: number;
  credit: number;
  description: string | null;
}

export interface AccountingEntry {
  id: number;
  folio: string;
  type: 'Income' | 'Journal';
  entryDate: string;
  concept: string;
  sourceType: string;
  sourceId: string;
  deliveryOrderId: number | null;
  warehouseId: number | null;
  totalDebit: number;
  totalCredit: number;
  isBalanced: boolean;
  lines: AccountingEntryLine[];
}

export interface FiscalReport {
  header: {
    legalName: string;
    rfc: string;
    fiscalRegime: string;
    fiscalRegimeLabel: string;
    branch: string;
    from: string;
    to: string;
    generatedAtUtc: string;
    generatedBy: string;
    isSandbox: boolean;
  };
  income: {
    orders: number;
    grossSales: number;
    discounts: number;
    netSales: number;
    deliveryCharges: number;
    iva: number;
    ieps: number;
    total: number;
    cashSales: number;
    creditSales: number;
  };
  cfdi: {
    issued: number;
    stampedPue: number;
    stampedPpd: number;
    cancelled: number;
    pending: number;
    errors: number;
    stampedAmount: number;
    paymentComplements: number;
    invoices: Array<{ serie: string; folio: string; createdAtUtc: string; type: string; method: string | null; receiverRfc: string; receiverName: string; total: number; status: CfdiStatus; uuid: string | null }>;
  };
  aging: {
    asOf: string;
    customers: Array<{
      customerId: number | null;
      customerName: string;
      rfc: string | null;
      openInvoices: number;
      current: number;
      days1To30: number;
      days31To60: number;
      days61To90: number;
      over90: number;
      total: number;
      maxDaysOverdue: number;
      risk: AgingRisk;
    }>;
    totals: { current: number; days1To30: number; days31To60: number; days61To90: number; over90: number; total: number };
  };
  collections: { totals: CashTotals; cuts: CashCut[] };
  complements: Array<{
    paidAtUtc: string;
    customerName: string;
    customerRfc: string | null;
    invoiceFolio: string | null;
    invoiceUuid: string | null;
    partialityNumber: number;
    previousBalance: number;
    amount: number;
    newBalance: number;
    paymentForm: string;
    complementFolio: string | null;
    complementUuid: string | null;
    complementStatus: CfdiStatus | null;
  }>;
}

export interface ReportRange {
  from?: string;
  to?: string;
  warehouseId?: number | null;
}
