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
  /** Momento en que el pedido entró a su estatus actual. */
  stageEnteredAtUtc?: string | null;
  /** Versión de concurrencia (base64) que se devuelve al editar. */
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

/** Edición de datos de captura. `rowVersion` es la versión con la que se mostró el pedido (409 si cambió). */
export interface UpdateDeliveryOrderRequest extends CreateDeliveryOrderRequest {
  rowVersion: string;
}

// Las etiquetas viven junto al enum (alineadas con el backend); se re-exportan por compatibilidad.
export { OrderStatus, orderStatusLabel, orderStatusLabels } from './order-status';
