import { DeliveryOrder } from './orders.model';
import { PartialDelivery } from './partial-deliveries.model';
import { WarehouseSummary, WarehouseType } from './warehouses.model';

export type Department = 'Sales' | 'Inventory' | 'Logistics' | 'Supervisor' | 'Driver';

export type WorkflowActionKind = 'Advance' | 'Return' | 'Cancel' | 'Navigate' | 'Deliver' | 'Partial';

export interface DepartmentCount {
  department: Department;
  label: string;
  count: number;
}

export interface WorkflowInboxItem {
  orderId: number;
  externalFolio: string | null;
  customer: string;
  deliveryAddress: string;
  sector: string;
  weight: number;
  status: number;
  statusLabel: string;
  department: Department;
  departmentLabel: string;
  taskTitle: string;
  assignedToUserId: string | null;
  assignedToUsername: string | null;
  stageEnteredAtUtc: string;
  scheduledDate: string | null;
  isPriority: boolean;
  priorityLevel: number;
  canAct: boolean;
  isMine: boolean;
}

export interface PendingReturnTask {
  loadId: number;
  vehicleId: number;
  vehicleName: string;
  licensePlate: string;
  routeDate: string;
  returnWarehouseId: number | null;
  returnWarehouseName: string | null;
  returnWarehouseType: WarehouseType | null;
  completedAtUtc: string | null;
  ordersCount: number;
}

export interface WorkflowInboxResponse {
  items: WorkflowInboxItem[];
  page: number;
  pageSize: number;
  totalItems: number;
  totalPages: number;
  departments: DepartmentCount[];
  pendingReturns: PendingReturnTask[];
  isSupervisory: boolean;
  myDepartment: string | null;
}

export interface WorkflowAction {
  code: string;
  label: string;
  kind: WorkflowActionKind;
  requiresReason: boolean;
  style: 'primary' | 'secondary' | 'danger';
  navigateTo: string | null;
  help: string | null;
}

export interface WorkflowStage {
  status: number;
  statusLabel: string;
  department: Department;
  departmentLabel: string;
  taskTitle: string;
  instructions: string;
  actions: WorkflowAction[];
}

export interface OrderLoadInfo {
  loadId: number;
  status: number;
  vehicleId: number;
  vehicleName: string;
  licensePlate: string;
  routeDate: string;
  driverUserId: string | null;
  driverUsername: string | null;
  sequence: number;
  stopsCount: number;
  origin: WarehouseSummary | null;
  returnDestination: WarehouseSummary | null;
}

export interface OrderHistoryEntry {
  id: number;
  previousStatus: number;
  previousStatusLabel: string;
  newStatus: number;
  newStatusLabel: string;
  changedAt: string;
  changedByUserId: string;
  changedByUsername: string | null;
  reason: string;
  ticketReference: string | null;
}

export interface OrderWorkDetail {
  order: DeliveryOrder;
  statusLabel: string;
  stage: WorkflowStage | null;
  canAct: boolean;
  isTerminal: boolean;
  assignedToUserId: string | null;
  assignedToUsername: string | null;
  load: OrderLoadInfo | null;
  history: OrderHistoryEntry[];
  evidenceCount: number;
  evidenceSinceStageCount: number;
  partialDeliveries: PartialDelivery[];
  pendingWeight: number;
  rowVersion: string;
}

export interface WorkflowActionRequest {
  reason?: string | null;
  comments?: string | null;
  deliveredWeight?: number | null;
  rescheduledDate?: string | null;
  rowVersion?: string | null;
}

/** Estatus destino al que pueden pasar TODAS las órdenes seleccionadas (POST /workflow/orders/bulk/options). */
export interface BulkTransitionOption {
  status: number;
  statusLabel: string;
  kind: WorkflowActionKind;
  requiresReason: boolean;
  style: 'primary' | 'secondary' | 'danger';
}

export interface BulkTransitionOptionsResponse {
  ordersCount: number;
  options: BulkTransitionOption[];
}

/** Mover varias órdenes al mismo estatus en una sola transacción (todo o nada). */
export interface BulkTransitionRequest {
  orderIds: number[];
  targetStatus: number;
  reason?: string | null;
}

export interface BulkTransitionItem {
  orderId: number;
  previousStatus: number;
  newStatus: number;
  newStatusLabel: string;
}

export interface BulkTransitionResponse {
  updated: number;
  items: BulkTransitionItem[];
}

/** Mismo límite que `WorkflowService.BulkMaxOrders` en el backend. */
export const BULK_MAX_ORDERS = 100;

export const departmentLabels: Record<Department, string> = {
  Sales: 'Ventas',
  Inventory: 'Inventario',
  Logistics: 'Logística',
  Supervisor: 'Supervisión',
  Driver: 'Chofer',
};
