import { Material } from './inventory.model';

export type SalesFulfillmentAction = 'Reserve' | 'Transfer' | 'Purchase';
export type SalesPaymentMethod = 'Cash' | 'Card' | 'Credit';
export type PaymentInstrument = 'Cash' | 'Card' | 'BankTransfer' | 'CreditCard' | 'DebitCard' | 'ElectronicWallet';
export type CardEntryMode = 'Terminal' | 'Gateway';
export type SalesPaymentStatus = 'Pending' | 'Partial' | 'Paid';

export const paymentMethodLabels: Record<SalesPaymentMethod, string> = {
  Cash: 'Contado',
  Card: 'Tarjeta',
  Credit: 'Crédito (PPD)',
};

export const paymentInstrumentLabels: Record<PaymentInstrument, string> = {
  Cash: 'Efectivo',
  Card: 'Tarjeta',
  BankTransfer: 'Transferencia SPEI',
  CreditCard: 'Tarjeta de crédito',
  DebitCard: 'Tarjeta de débito',
  ElectronicWallet: 'Monedero electrónico',
};

/** Instrumentos de contado (PUE) que ofrece el punto de venta. */
export const CONTADO_INSTRUMENTS: readonly PaymentInstrument[] = ['Cash', 'CreditCard', 'DebitCard', 'BankTransfer', 'ElectronicWallet'];

export const isCardInstrument = (instrument: PaymentInstrument | null | undefined): boolean =>
  instrument === 'Card' || instrument === 'CreditCard' || instrument === 'DebitCard';

export const paymentStatusLabels: Record<SalesPaymentStatus, string> = {
  Pending: 'Pendiente de pago',
  Partial: 'Pago parcial',
  Paid: 'Liquidado',
};

export interface SalesAvailability {
  materialId: number;
  materialDescription: string;
  requestedQuantity: number;
  localAvailableQuantity: number;
  transferAvailableQuantity: number;
  canReserve: boolean;
  canTransfer: boolean;
  canPurchase: boolean;
  message: string;
}

export interface SalesOrderLineRequest {
  materialId: number;
  quantity: number;
  unitPrice: number | null;
  fulfillmentAction: SalesFulfillmentAction;
  supplierId: number | null;
}

export interface SalesPaymentRequest {
  method: SalesPaymentMethod;
  amountTendered: number | null;
  reference: string | null;
  downPayment: number | null;
  downPaymentInstrument: PaymentInstrument | null;
  instrument?: PaymentInstrument | null;
  cardEntryMode?: CardEntryMode | null;
  gatewayToken?: string | null;
  creditEvaluationId?: number | null;
  /** Solo se envían los últimos 4 dígitos; la API guarda ************1234. */
  cardNumber?: string | null;
}

export interface CreateSalesOrderRequest {
  customer: string;
  customerPhone: string;
  weight: number;
  deliveryAddress: string;
  sector: string;
  deliveryLatitude?: number | null;
  deliveryLongitude?: number | null;
  scheduledDate: string | null;
  warehouseId: number;
  destinationWarehouseId: number | null;
  customerId?: number | null;
  /** Delivery (domicilio u obra, exige foto de entrega) o Pickup (recoge en sucursal). Por omisión, Delivery. */
  deliveryMethod?: 'Delivery' | 'Pickup';
  lines: SalesOrderLineRequest[];
  payment: SalesPaymentRequest;
}

export interface SalesOrderLine {
  id: number;
  lineNumber: number;
  materialId: number;
  sourceKey: string;
  description: string;
  unitOfMeasure: string;
  quantity: number;
  unitPrice: number;
  taxRate: number;
  subtotal: number;
  taxAmount: number;
  total: number;
  fulfillmentAction: SalesFulfillmentAction;
}

export interface SalesPayment {
  id: number;
  instrument: PaymentInstrument;
  amount: number;
  amountTendered: number | null;
  changeGiven: number | null;
  reference: string | null;
  receivedAtUtc: string;
  maskedCardNumber?: string | null;
}

export interface SalesOrder {
  id: number;
  folio: string | null;
  customer: string;
  customerPhone: string | null;
  status: number;
  warehouseId: number | null;
  paymentMethod: SalesPaymentMethod | null;
  paymentStatus: SalesPaymentStatus | null;
  subtotal: number;
  taxAmount: number;
  total: number;
  amountPaid: number;
  balanceDue: number;
  createdAt: string;
  lines: SalesOrderLine[];
  payments: SalesPayment[];
  changeGiven: number | null;
  fiscal?: SalesFiscalSummary | null;
}

export interface SalesFiscalSummary {
  invoiceId: number | null;
  invoiceSerie: string | null;
  invoiceFolio: string | null;
  invoiceStatus: 'Pending' | 'Stamped' | 'Error' | 'Cancelled' | null;
  invoiceUuid: string | null;
  paymentMethodCode: string | null;
  invoiceError: string | null;
  receivableId: number | null;
  dueDate: string | null;
  receivableBalance: number | null;
  complements: Array<{ id: number; partialityNumber: number; amount: number; complementStatus: string | null; complementUuid: string | null }>;
}

export interface RegisterSalesPaymentRequest {
  instrument: PaymentInstrument;
  amount: number;
  amountTendered: number | null;
  reference: string | null;
  notes: string | null;
  generateComplement?: boolean;
}

// ---- Portal público

export interface PublicOrderItem {
  description: string;
  quantity: number;
  unitOfMeasure: string;
}

export interface PublicOrderStatus {
  id: number;
  folio: string | null;
  customer: string;
  deliveryAddress: string;
  weight: number;
  status: number;
  createdAt: string;
  scheduledDate: string | null;
  total: number;
  balanceDue: number;
  paymentStatus: SalesPaymentStatus | null;
  items: PublicOrderItem[];
}

// ---- Analítica

export interface TopMaterialItem {
  materialId: number;
  sourceKey: string;
  description: string;
  unitOfMeasure: string;
  quantity: number;
  amount: number;
  orders: number;
}

export interface TopMaterials {
  from: string;
  to: string;
  byQuantity: TopMaterialItem[];
  byAmount: TopMaterialItem[];
}

export interface SalesHeatmap {
  from: string;
  to: string;
  timeZone: string;
  /** [día 0=lunes..6=domingo][hora 0..23] */
  amount: number[][];
  orders: number[][];
  amountByWeekday: number[];
  amountByHour: number[];
}

export interface TransferSuggestion {
  materialId: number;
  sourceKey: string;
  description: string;
  available: number;
  dailySales: number;
  coverageDays: number | null;
}

export interface WarehouseSalesItem {
  warehouseId: number;
  warehouseName: string;
  orders: number;
  quantity: number;
  amount: number;
  sharePercent: number;
  transferLines: number;
  transferQuantity: number;
  lowCoverage: TransferSuggestion[];
}

export interface WarehouseComparison {
  from: string;
  to: string;
  totalAmount: number;
  warehouses: WarehouseSalesItem[];
}

export interface AnalyticsRange {
  from: string | null;
  to: string | null;
  warehouseId?: number | null;
}

export type SalesMaterial = Material;
