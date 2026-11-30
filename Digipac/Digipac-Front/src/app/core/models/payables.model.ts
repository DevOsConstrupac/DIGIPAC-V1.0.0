import { CurrencyCode } from './suppliers.model';

/** Espejo de PayablesContracts.cs (api/payables). */
export type SupplierInvoiceStatus = 'PendingAuthorization' | 'Open' | 'Paid' | 'Cancelled' | 'Rejected';
export type InvoiceCaptureMode = 'Xml' | 'Manual';
export type ThreeWayMatchStatus = 'Matched' | 'WithinTolerance' | 'Variance' | 'NoReceipts';
export type SupplierPaymentStatus = 'Applied' | 'Cancelled';
export type SupplierPaymentMethod = 'Transfer' | 'Check' | 'Cash' | 'Card';
export type PayablesAction = 'authorize' | 'reject' | 'pay' | 'cancel';
export type AgingBucket = 'Current' | '1-30' | '31-60' | '61-90' | '90+';

export interface SupplierInvoiceReceipt {
  purchaseReceiptId: number;
  receiptFolio: string;
  purchaseOrderFolio: string | null;
  receivedAtUtc: string;
  orderedAmount: number;
  receivedAmount: number;
  receivedAmountMxn: number;
  isActive: boolean;
}

export interface SupplierPaymentApplication {
  paymentId: number;
  paymentFolio: string;
  invoiceId: number;
  invoiceFolio: string;
  paymentDate: string;
  amount: number;
  previousBalance: number;
  newBalance: number;
  amountMxnAtInvoiceRate: number;
  amountMxnAtPaymentRate: number;
  exchangeDifferenceMxn: number;
  isCancelled: boolean;
}

export interface SupplierInvoice {
  id: number;
  folio: string;
  supplierId: number;
  supplierName: string;
  warehouseId: number;
  warehouseName: string | null;
  captureMode: InvoiceCaptureMode;
  uuid: string | null;
  series: string | null;
  supplierFolio: string;
  issuerRfc: string;
  issueDate: string;
  dueDate: string;
  paymentMethodCode: string | null;
  currency: CurrencyCode;
  exchangeRate: number;
  subtotal: number;
  discount: number;
  taxAmount: number;
  withheldVat: number;
  withheldIsr: number;
  total: number;
  totalMxn: number;
  balance: number;
  balanceMxn: number;
  matchStatus: ThreeWayMatchStatus;
  orderedAmount: number;
  receivedAmount: number;
  matchVariance: number;
  matchVariancePercent: number;
  manualJustification: string | null;
  authorizationReason: string | null;
  reviewedByUserId: string | null;
  reviewedAtUtc: string | null;
  reviewNotes: string | null;
  status: SupplierInvoiceStatus;
  daysOverdue: number;
  agingBucket: AgingBucket;
  accountingEntryFolio: string | null;
  hasXml: boolean;
  notes: string | null;
  createdByUserId: string;
  createdAtUtc: string;
  cancelledAtUtc: string | null;
  cancellationReason: string | null;
  receipts: SupplierInvoiceReceipt[];
  payments: SupplierPaymentApplication[];
  availableActions: PayablesAction[];
}

export interface SupplierPayment {
  id: number;
  folio: string;
  supplierId: number;
  supplierName: string;
  warehouseId: number;
  paymentDate: string;
  method: SupplierPaymentMethod;
  currency: CurrencyCode;
  exchangeRate: number;
  amount: number;
  amountMxn: number;
  exchangeDifferenceMxn: number;
  reference: string | null;
  sourceAccount: string | null;
  notes: string | null;
  status: SupplierPaymentStatus;
  accountingEntryFolio: string | null;
  createdByUserId: string;
  createdAtUtc: string;
  cancelledAtUtc: string | null;
  cancellationReason: string | null;
  applications: SupplierPaymentApplication[];
  treasuryAccountId?: number | null;
  treasuryAccountName?: string | null;
}

export interface PayablesAgingRow {
  supplierId: number;
  supplierName: string;
  openInvoices: number;
  current: number;
  days1To30: number;
  days31To60: number;
  days61To90: number;
  over90: number;
  totalMxn: number;
  usdBalance: number;
  nextDueDate: string | null;
}

export interface PayablesAging {
  asOf: string;
  rows: PayablesAgingRow[];
  totals: PayablesAgingRow;
  pendingAuthorization: number;
  dueNext7DaysMxn: number;
}

export interface UninvoicedReceipt {
  purchaseReceiptId: number;
  receiptFolio: string;
  purchaseOrderFolio: string | null;
  supplierId: number;
  supplierName: string;
  warehouseId: number;
  currency: CurrencyCode;
  exchangeRate: number;
  subtotal: number;
  subtotalMxn: number;
  orderedAmount: number;
  receivedAtUtc: string;
  ageDays: number;
}

export interface UninvoicedReceipts {
  items: UninvoicedReceipt[];
  totalMxn: number;
  ledgerBalanceMxn: number;
}

export interface CreateSupplierInvoiceRequest {
  supplierId: number;
  receiptIds: number[];
  warehouseId?: number | null;
  xml?: string | null;
  manualJustification?: string | null;
  series?: string | null;
  supplierFolio?: string | null;
  issueDate?: string | null;
  dueDate?: string | null;
  currency?: CurrencyCode | null;
  exchangeRate?: number | null;
  subtotal?: number | null;
  discount?: number | null;
  taxAmount?: number | null;
  withheldVat?: number | null;
  withheldIsr?: number | null;
  notes?: string | null;
}

export interface CreateSupplierPaymentRequest {
  supplierId: number;
  warehouseId?: number | null;
  paymentDate?: string | null;
  method: SupplierPaymentMethod;
  currency?: CurrencyCode | null;
  exchangeRate?: number | null;
  reference?: string | null;
  sourceAccount?: string | null;
  /** Cuenta de tesorería de la que sale el pago (registra la salida en su libro). */
  treasuryAccountId?: number | null;
  notes?: string | null;
  applications: { invoiceId: number; amount: number }[];
}

export interface InvoiceFilter {
  status?: SupplierInvoiceStatus | 'Payable' | null;
  supplierId?: number | null;
  warehouseId?: number | null;
  overdue?: boolean;
  search?: string | null;
}

export const invoiceStatusLabels: Record<SupplierInvoiceStatus, string> = {
  PendingAuthorization: 'Por autorizar',
  Open: 'Por pagar',
  Paid: 'Pagada',
  Cancelled: 'Cancelada',
  Rejected: 'Rechazada',
};

export const invoiceStatusBadge: Record<SupplierInvoiceStatus, string> = {
  PendingAuthorization: 'badge--warning',
  Open: 'badge--info',
  Paid: 'badge--success',
  Cancelled: 'badge--neutral',
  Rejected: 'badge--danger',
};

export const matchStatusLabels: Record<ThreeWayMatchStatus, string> = {
  Matched: 'Coincide',
  WithinTolerance: 'Dentro de tolerancia',
  Variance: 'Con diferencia',
  NoReceipts: 'Sin recepciones',
};

export const matchStatusBadge: Record<ThreeWayMatchStatus, string> = {
  Matched: 'badge--success',
  WithinTolerance: 'badge--info',
  Variance: 'badge--danger',
  NoReceipts: 'badge--warning',
};

export const paymentMethodLabels: Record<SupplierPaymentMethod, string> = {
  Transfer: 'Transferencia (03)',
  Check: 'Cheque (02)',
  Cash: 'Efectivo (01)',
  Card: 'Tarjeta (04)',
};

export const PAYMENT_METHODS: readonly SupplierPaymentMethod[] = ['Transfer', 'Check', 'Cash', 'Card'];

export const agingBucketLabels: Record<AgingBucket, string> = {
  Current: 'Por vencer',
  '1-30': '1-30 días',
  '31-60': '31-60 días',
  '61-90': '61-90 días',
  '90+': 'Más de 90',
};

/** Datos de un CFDI leídos en el navegador solo para mostrar una vista previa; la API vuelve a validarlo todo. */
export interface CfdiPreview {
  uuid: string | null;
  issuerRfc: string | null;
  issuerName: string | null;
  receiverRfc: string | null;
  series: string | null;
  folio: string | null;
  issueDate: string | null;
  currency: string | null;
  exchangeRate: number | null;
  subtotal: number | null;
  discount: number | null;
  total: number | null;
  voucherType: string | null;
  paymentMethod: string | null;
}
