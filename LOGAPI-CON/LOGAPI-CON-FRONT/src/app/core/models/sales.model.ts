import { Material } from './inventory.model';

export type SalesFulfillmentAction = 'Reserve' | 'Transfer' | 'Purchase';
export type SalesPaymentMethod = 'Cash' | 'Card' | 'Credit';
export type PaymentInstrument = 'Cash' | 'Card' | 'BankTransfer';
export type SalesPaymentStatus = 'Pending' | 'Partial' | 'Paid';

export const paymentMethodLabels: Record<SalesPaymentMethod, string> = {
  Cash: 'Efectivo',
  Card: 'Tarjeta',
  Credit: 'Pagos parciales / crédito',
};

export const paymentInstrumentLabels: Record<PaymentInstrument, string> = {
  Cash: 'Efectivo',
  Card: 'Tarjeta',
  BankTransfer: 'Transferencia',
};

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
  /** null = se cotiza con las listas de precios. */
  unitPrice: number | null;
  fulfillmentAction: SalesFulfillmentAction;
  supplierId: number | null;
}

export interface SalesPaymentRequest {
  method: SalesPaymentMethod;
  /** Efectivo (o anticipo en efectivo): lo que entrega el cliente. */
  amountTendered: number | null;
  /** Tarjeta: autorización del voucher. */
  reference: string | null;
  /** Crédito: anticipo (0 = todo a crédito). */
  downPayment: number | null;
  downPaymentInstrument: PaymentInstrument | null;
}

export interface CreateSalesOrderRequest {
  customer: string;
  /** Celular a 10 dígitos (obligatorio: da acceso a la consulta pública del pedido). */
  customerPhone: string;
  weight: number;
  deliveryAddress: string;
  sector: string;
  /** Ubicación de la cotización de zona (evita volver a geocodificar en el servidor). */
  deliveryLatitude?: number | null;
  deliveryLongitude?: number | null;
  scheduledDate: string | null;
  warehouseId: number;
  destinationWarehouseId: number | null;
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
  /** Cambio entregado (efectivo). */
  changeGiven: number | null;
}

export interface RegisterSalesPaymentRequest {
  instrument: PaymentInstrument;
  amount: number;
  amountTendered: number | null;
  reference: string | null;
  notes: string | null;
}

// ------------------------------------------------------------------ Portal público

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

// ------------------------------------------------------------------ Analítica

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
