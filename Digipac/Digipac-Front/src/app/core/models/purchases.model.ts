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
  requestOrders: number;
}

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

export type PurchaseAction = 'linkSupplier' | 'convert' | 'approve' | 'receive' | 'cancel';

export interface PurchaseOrder {
  id: number;
  folio: string;
  supplierId: number | null;
  supplierName: string | null;
  destinationWarehouseId: number;
  destinationWarehouseName: string | null;
  status: PurchaseOrderStatus;
  deliveryOrderId: number | null;
  totalAmount: number;
  createdByUserId: string;
  createdAtUtc: string;
  approvedByUserId: string | null;
  approvedAtUtc: string | null;
  lines: PurchaseOrderLine[];
  notes: string | null;
  requestFolio: string | null;
  convertedAtUtc: string | null;
  cancelledAtUtc: string | null;
  cancellationReason: string | null;
  availableActions: PurchaseAction[] | null;
  costsHidden?: boolean;
  /** Moneda de los costos de la OC; el kárdex y las pólizas siempre van en MXN. */
  currency?: 'MXN' | 'USD';
  exchangeRate?: number;
  receiptsCount?: number;
}

export interface CreatePurchaseRequest {
  destinationWarehouseId: number;
  supplierId: number | null;
  notes: string | null;
  lines: { materialId: number; quantity: number; unitCost: number | null }[];
  currency?: 'MXN' | 'USD' | null;
  exchangeRate?: number | null;
}

export interface ReceivePurchaseLineRequest {
  lineId: number;
  /** Aceptado: entra al almacén. */
  quantity: number;
  /** Rechazado en el andén (requiere motivo). */
  rejectedQuantity?: number;
  rejectionReason?: string | null;
  /** Costo real (moneda de la OC). Solo quien ve costos. */
  unitCost?: number | null;
}

export interface ReceivePurchaseOrderRequest {
  lines?: ReceivePurchaseLineRequest[] | null;
  notes?: string | null;
  supplierDocument?: string | null;
  exchangeRate?: number | null;
  costVarianceReason?: string | null;
}

export interface PurchaseReceiptLine {
  id: number;
  purchaseOrderLineId: number;
  lineNumber: number;
  materialId: number | null;
  partNumber: string;
  description: string;
  deliveredQuantity: number;
  acceptedQuantity: number;
  rejectedQuantity: number;
  rejectionReason: string | null;
  orderedUnitCost: number;
  unitCost: number;
  unitCostMxn: number;
  totalCostMxn: number;
  costVariancePercent: number;
  previousAverageCost: number | null;
  newAverageCost: number | null;
  isInventoryTracked: boolean;
  inventoryMovementId: number | null;
}

/** Recepción {PREFIJO}-REC-000000. */
export interface PurchaseReceipt {
  id: number;
  folio: string;
  purchaseOrderId: number;
  purchaseOrderFolio: string;
  supplierId: number | null;
  supplierName: string | null;
  warehouseId: number;
  warehouseName: string | null;
  supplierDocument: string | null;
  currency: 'MXN' | 'USD';
  exchangeRate: number;
  exchangeRateSource: 'Order' | 'Receipt';
  subtotal: number;
  subtotalMxn: number;
  costVarianceReason: string | null;
  notes: string | null;
  receivedByUserId: string;
  receivedAtUtc: string;
  accountingEntryFolio: string | null;
  lines: PurchaseReceiptLine[];
  costsHidden: boolean;
}

export interface MaterialCostHistoryEntry {
  receiptId: number;
  receiptFolio: string;
  purchaseOrderFolio: string;
  supplierId: number | null;
  supplierName: string | null;
  warehouseId: number;
  materialId: number;
  partNumber: string;
  description: string;
  receivedAtUtc: string;
  quantity: number;
  currency: 'MXN' | 'USD';
  exchangeRate: number;
  unitCost: number;
  unitCostMxn: number;
  orderedUnitCost: number;
  costVariancePercent: number;
  previousAverageCost: number | null;
  newAverageCost: number | null;
}

export interface SupplierLastCost {
  supplierId: number | null;
  supplierName: string | null;
  lastReceivedAtUtc: string;
  currency: 'MXN' | 'USD';
  lastUnitCost: number;
  lastUnitCostMxn: number;
  minUnitCostMxn: number;
  maxUnitCostMxn: number;
  receipts: number;
}

export interface MaterialCostHistory {
  materialId: number;
  bySupplier: SupplierLastCost[];
  entries: MaterialCostHistoryEntry[];
}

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
  officeSupplyId?: number | null;
  shippedQuantity?: number | null;
  receivedQuantity?: number | null;
  discrepancyNotes?: string | null;
}

export type WarehouseTransferKind = 'Inventory' | 'OfficeSupply';
export type WarehouseTransferAction = 'approve' | 'ship' | 'receive' | 'cancel';

/** Hallazgo ligado a un traspaso (diferencia al confirmar la entrada). */
export interface InventoryFindingSummary {
  id: number; folio: string; warehouseId: number; scope: WarehouseTransferKind; severity: 'Low' | 'Medium' | 'High'; status: string;
  title: string; expectedQuantity: number | null; actualQuantity: number | null; difference: number | null; createdAtUtc: string;
}

export interface WarehouseTransfer {
  id: number;
  folio: string;
  sourceWarehouseId: number;
  sourceWarehouseName: string | null;
  destinationWarehouseId: number;
  destinationWarehouseName: string | null;
  status: WarehouseTransferStatus;
  deliveryOrderId: number | null;
  requestedByUserId: string;
  createdAtUtc: string;
  approvedByUserId: string | null;
  approvedAtUtc: string | null;
  receivedByUserId: string | null;
  receivedAtUtc: string | null;
  lines: WarehouseTransferLine[];
  kind?: WarehouseTransferKind;
  notes?: string | null;
  shippedByUserId?: string | null;
  shippedAtUtc?: string | null;
  cancelledByUserId?: string | null;
  cancelledAtUtc?: string | null;
  cancellationReason?: string | null;
  hasDiscrepancies?: boolean;
  availableActions?: WarehouseTransferAction[];
  findings?: InventoryFindingSummary[] | null;
}

export interface CreateWarehouseTransferRequest {
  kind: WarehouseTransferKind;
  sourceWarehouseId: number;
  destinationWarehouseId: number;
  notes: string | null;
  lines: { materialId?: number | null; officeSupplyId?: number | null; quantity: number }[];
}

export interface ReceiveWarehouseTransferRequest {
  notes: string | null;
  lines?: { lineId: number; receivedQuantity: number; notes: string | null }[];
}
