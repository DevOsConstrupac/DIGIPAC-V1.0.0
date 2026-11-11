/**
 * Espejo de `LOGAPI_CON.Models.OrderStatus` (backend). La API serializa el enum como número.
 * Usar SIEMPRE estas constantes en lugar de números escritos a mano.
 */
export const OrderStatus = {
  Created: 1,
  PendingValidation: 2,
  Planned: 3,
  InPreparation: 4,
  Assigned: 5,
  ReadyToLoad: 6,
  Loaded: 7,
  InTransit: 8,
  Delivered: 9,
  Rescheduled: 10,
  Cancelled: 11,
  Returned: 12,
  Special: 13,
  Validated: 14,
  PendingInventoryValidation: 15,
  InventoryValidated: 16,
  PendingLogisticsValidation: 17,
  LogisticsValidated: 18,
  PendingRouting: 19,
  Routed: 20,
  SupervisorValidated: 21,
  PartiallyDelivered: 22,
  ClientValidated: 23,
  Finished: 24,
} as const;

export type OrderStatusCode = (typeof OrderStatus)[keyof typeof OrderStatus];

/** Mismas etiquetas que `WorkflowDefinitions.StatusLabels` en el backend. */
export const orderStatusLabels: Record<number, string> = {
  [OrderStatus.Created]: 'Creado',
  [OrderStatus.PendingValidation]: 'Pendiente de validación',
  [OrderStatus.Planned]: 'Planeado',
  [OrderStatus.InPreparation]: 'En preparación',
  [OrderStatus.Assigned]: 'Asignado',
  [OrderStatus.ReadyToLoad]: 'Listo para cargar',
  [OrderStatus.Loaded]: 'Cargado',
  [OrderStatus.InTransit]: 'En ruta',
  [OrderStatus.Delivered]: 'Entregado',
  [OrderStatus.Rescheduled]: 'Reagendado',
  [OrderStatus.Cancelled]: 'Cancelado',
  [OrderStatus.Returned]: 'Devuelto',
  [OrderStatus.Special]: 'Especial',
  [OrderStatus.Validated]: 'Validado',
  [OrderStatus.PendingInventoryValidation]: 'Pendiente de validación por inventario',
  [OrderStatus.InventoryValidated]: 'Validado por inventario',
  [OrderStatus.PendingLogisticsValidation]: 'Pendiente de validación por logística',
  [OrderStatus.LogisticsValidated]: 'Validado por logística',
  [OrderStatus.PendingRouting]: 'Pendiente de ruteo',
  [OrderStatus.Routed]: 'Ruteado',
  [OrderStatus.SupervisorValidated]: 'Validado por supervisión',
  [OrderStatus.PartiallyDelivered]: 'Entrega parcial',
  [OrderStatus.ClientValidated]: 'Validado por el cliente',
  [OrderStatus.Finished]: 'Finalizado',
};

export function orderStatusLabel(status: number): string {
  return orderStatusLabels[status] ?? `Estatus ${status}`;
}

/**
 * Fase operativa de una orden: agrupa los 24 estatus del flujo en etapas legibles (pendiente, en preparación,
 * en ruta, entregada, cancelada…). Se muestra JUNTO al estatus específico, no en su lugar, para que siempre se
 * sepa en qué punto exacto está la orden además del departamento que la atiende.
 */
export type OrderPhase =
  | 'pending'
  | 'validation'
  | 'preparation'
  | 'routing'
  | 'transit'
  | 'delivered'
  | 'exception'
  | 'cancelled';

export interface OrderPhaseInfo {
  phase: OrderPhase;
  label: string;
  /** Paso 1..6 del recorrido principal (0 = fuera del recorrido: incidencia o cancelada). */
  step: number;
}

export const ORDER_PHASE_STEPS = 6;

const PHASES: Record<OrderPhase, Omit<OrderPhaseInfo, 'phase'>> = {
  pending: { label: 'Pendiente', step: 1 },
  validation: { label: 'En validación', step: 2 },
  preparation: { label: 'En preparación', step: 3 },
  routing: { label: 'En ruteo', step: 4 },
  transit: { label: 'En ruta', step: 5 },
  delivered: { label: 'Entregada', step: 6 },
  exception: { label: 'Incidencia', step: 0 },
  cancelled: { label: 'Cancelada', step: 0 },
};

const STATUS_PHASE: Record<number, OrderPhase> = {
  [OrderStatus.Created]: 'pending',
  [OrderStatus.PendingValidation]: 'pending',
  [OrderStatus.Validated]: 'validation',
  [OrderStatus.PendingInventoryValidation]: 'validation',
  [OrderStatus.InventoryValidated]: 'validation',
  [OrderStatus.PendingLogisticsValidation]: 'validation',
  [OrderStatus.LogisticsValidated]: 'validation',
  [OrderStatus.SupervisorValidated]: 'validation',
  [OrderStatus.Planned]: 'preparation',
  [OrderStatus.InPreparation]: 'preparation',
  [OrderStatus.Assigned]: 'preparation',
  [OrderStatus.ReadyToLoad]: 'preparation',
  [OrderStatus.Loaded]: 'preparation',
  [OrderStatus.PendingRouting]: 'routing',
  [OrderStatus.Routed]: 'routing',
  [OrderStatus.InTransit]: 'transit',
  [OrderStatus.ClientValidated]: 'transit',
  [OrderStatus.Delivered]: 'delivered',
  [OrderStatus.PartiallyDelivered]: 'delivered',
  [OrderStatus.Finished]: 'delivered',
  [OrderStatus.Rescheduled]: 'exception',
  [OrderStatus.Returned]: 'exception',
  [OrderStatus.Special]: 'exception',
  [OrderStatus.Cancelled]: 'cancelled',
};

export function orderStatusPhase(status: number): OrderPhaseInfo {
  const phase = STATUS_PHASE[status] ?? 'pending';
  return { phase, ...PHASES[phase] };
}

/** Entrega concluida (con o sin cierre de Supervisión). */
export const DELIVERED_STATUSES: readonly number[] = [OrderStatus.Delivered, OrderStatus.Finished];

/**
 * Mismo conjunto que `TrackingController.TrackedStatuses`: solo pedidos EN RUTA (la unidad salió y la
 * entrega sigue abierta). Entregados, parciales, devueltos y finalizados ya no aparecen en seguimiento.
 */
export const TRACKED_STATUSES: readonly number[] = [
  OrderStatus.InTransit,
  OrderStatus.ClientValidated,
];

/** Paradas que ya no requieren visita (entregadas, con entrega parcial cerrada, canceladas o devueltas). */
export const CLOSED_STOP_STATUSES: readonly number[] = [
  OrderStatus.Delivered,
  OrderStatus.PartiallyDelivered,
  OrderStatus.ClientValidated,
  OrderStatus.Finished,
  OrderStatus.Cancelled,
  OrderStatus.Returned,
];
