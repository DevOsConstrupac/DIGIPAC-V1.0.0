export interface PurchaseDashboardOrder {
  id: number;
  folio: string;
  status: string;
  totalAmount: number;
  createdAtUtc: string;
}

export interface PurchaseDashboard {
  totalOrders: number;
  pendingOrders: number;
  activeOrders: number;
  receivedOrders: number;
  cancelledOrders: number;
  totalCommittedAmount: number;
  catalogMaterials: number;
  recentOrders: PurchaseDashboardOrder[];
  /** Solicitudes (SOL-…) aún no convertidas en orden de compra. */
  requestOrders: number;
}

/** Valores de `PurchaseOrderStatus` (la API los devuelve como texto). */
export type PurchaseOrderStatus = 'Draft' | 'PendingApproval' | 'Approved' | 'PartiallyReceived' | 'Received' | 'Cancelled';

export const purchaseOrderStatusLabels: Record<PurchaseOrderStatus, string> = {
  Draft: 'Solicitud',
  PendingApproval: 'Pendiente de aprobación',
  Approved: 'Aprobada',
  PartiallyReceived: 'Recibida parcialmente',
  Received: 'Recibida',
  Cancelled: 'Cancelada',
};

export interface PurchaseOrderLine {
  id: number;
  lineNumber: number;
  materialId: number | null;
  partNumber: string;
  description: string;
  quantity: number;
  receivedQuantity: number;
  pendingQuantity: number;
  unitCost: number;
  totalCost: number;
}

/** Acciones que la API permite en el estado actual de la orden. */
export type PurchaseAction = 'linkSupplier' | 'convert' | 'approve' | 'receive' | 'cancel';

export interface PurchaseOrder {
  id: number;
  folio: string;
  /** Una solicitud puede no tener proveedor todavía. */
  supplierId: number | null;
  supplierName: string | null;
  destinationWarehouseId: number;
  destinationWarehouseName: string | null;
  status: PurchaseOrderStatus;
  /** Pedido de venta que originó la compra: lo recibido se le reserva. */
  deliveryOrderId: number | null;
  totalAmount: number;
  createdByUserId: string;
  createdAtUtc: string;
  approvedByUserId: string | null;
  approvedAtUtc: string | null;
  lines: PurchaseOrderLine[];
  notes: string | null;
  /** Folio SOL-… original cuando la solicitud se convirtió en OC. */
  requestFolio: string | null;
  convertedAtUtc: string | null;
  cancelledAtUtc: string | null;
  cancellationReason: string | null;
  availableActions: PurchaseAction[] | null;
}

export interface CreatePurchaseRequest {
  destinationWarehouseId: number;
  supplierId: number | null;
  notes: string | null;
  lines: { materialId: number; quantity: number; unitCost: number | null }[];
}

/** Recepción de compra. Sin `lines` se recibe todo lo pendiente. */
export interface ReceivePurchaseOrderRequest {
  lines?: { lineId: number; quantity: number }[] | null;
  notes?: string | null;
}

/** Valores de `WarehouseTransferStatus` (la API los devuelve como texto). */
export type WarehouseTransferStatus = 'Requested' | 'Approved' | 'InTransit' | 'Received' | 'Cancelled';

export const warehouseTransferStatusLabels: Record<WarehouseTransferStatus, string> = {
  Requested: 'Solicitado',
  Approved: 'Aprobado',
  InTransit: 'En tránsito',
  Received: 'Recibido',
  Cancelled: 'Cancelado',
};

export interface WarehouseTransferLine {
  id: number;
  materialId: number | null;
  partNumber: string;
  description: string;
  quantity: number;
}

export interface WarehouseTransfer {
  id: number;
  folio: string;
  sourceWarehouseId: number;
  sourceWarehouseName: string | null;
  destinationWarehouseId: number;
  destinationWarehouseName: string | null;
  status: WarehouseTransferStatus;
  /** Pedido de venta que originó el traspaso: su reserva viaja con el material. */
  deliveryOrderId: number | null;
  requestedByUserId: string;
  createdAtUtc: string;
  approvedByUserId: string | null;
  approvedAtUtc: string | null;
  receivedByUserId: string | null;
  receivedAtUtc: string | null;
  lines: WarehouseTransferLine[];
}
