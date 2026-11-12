export interface DeliveryOrder {
  id: number;
  externalFolio: string | null;
  customer: string;
  weight: number;
  deliveryAddress: string;
  sector: string;
  createdAt: string;
  scheduledDate: string | null;
  status: number;
  isPriority: boolean;
  priorityReason: string | null;
  deliveryLatitude: number | null;
  deliveryLongitude: number | null;
  customerId?: number | null;
  priorityLevel?: number;
  assignedToUserId?: string | null;
  assignedAtUtc?: string | null;
  stageEnteredAtUtc?: string | null;
  rowVersion?: string;
}

export interface PagedOrdersResponse {
  items: DeliveryOrder[];
  page: number;
  pageSize: number;
  totalItems: number;
  totalPages: number;
}

export interface CreateDeliveryOrderRequest {
  customer: string;
  weight: number;
  deliveryAddress: string;
  sector: string;
  scheduledDate: string | null;
}

export interface UpdateDeliveryOrderRequest extends CreateDeliveryOrderRequest {
  rowVersion: string;
}

// Se re-exportan por compatibilidad.
export { OrderStatus, orderStatusLabel, orderStatusLabels } from './order-status';
