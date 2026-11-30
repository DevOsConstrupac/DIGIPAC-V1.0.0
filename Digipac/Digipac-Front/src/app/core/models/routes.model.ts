import { DeliveryOrder } from './orders.model';
import { WarehouseSummary } from './warehouses.model';

/** Zonas de ruteo (cuadrantes desde la Plaza Grande): una carga nunca mezcla zonas. */
export type RoutingZone = 'N' | 'E' | 'S' | 'O' | 'CENTRO';

export const routingZoneLabels: Record<RoutingZone, string> = {
  N: 'Norte',
  E: 'Oriente',
  S: 'Sur',
  O: 'Poniente',
  CENTRO: 'Centro',
};

export interface PlanRouteRequest {
  date: string;
  returnWarehouseId?: number;
  originWarehouseId?: number | null;
  /** Solo estos pedidos (los marcados en la lista). */
  orderIds?: number[];
  /** Solo pedidos de esta zona. */
  zone?: RoutingZone | null;
}

export interface PendingRouteOrder {
  id: number;
  externalFolio: string | null;
  customer: string;
  deliveryAddress: string;
  sector: string;
  weight: number;
  isPriority: boolean;
  priorityLevel: number;
  scheduledDate: string | null;
  latitude: number | null;
  longitude: number | null;
  zone: string;
  zoneName: string;
  /** Por qué sus coordenadas no sirven (se volverán a geocodificar al planear); null = válidas. */
  coordinateProblem: string | null;
  salesWarehouseId: number | null;
  /** Consolidado abierto al que pertenece: sus pedidos viajan juntos como una sola parada. */
  consolidationId?: number | null;
  consolidationFolio?: string | null;
}

export interface RouteStop {
  sequence: number;
  orderId: number;
  customer: string;
  deliveryAddress: string;
  weight: number;
  latitude: number | null;
  longitude: number | null;
  zone?: string | null;
  /** Sus coordenadas eran inválidas y se volvieron a geocodificar al planear. */
  regeocoded?: boolean;
}

export type RouteOptimizationMethod =
  | 'Google optimizeWaypointOrder'
  | 'google-route-matrix'
  | 'haversine'
  | 'priority-sector'
  | 'single-stop';

export const routeOptimizationLabels: Record<RouteOptimizationMethod, string> = {
  'Google optimizeWaypointOrder': 'Optimizado por Google Routes (optimizeWaypointOrder) respetando la prioridad',
  'google-route-matrix': 'Tiempos reales de Google + prioridad y sector',
  haversine: 'Distancia en línea recta + prioridad (orden óptimo)',
  'priority-sector': 'Prioridad y sector (sin coordenadas)',
  'single-stop': 'Una sola parada',
};

export interface RoutePlan {
  loadId: number;
  vehicleId: number;
  vehicleName: string;
  vehicleCapacity: number;
  totalWeight: number;
  remainingCapacity: number;
  distance: number;
  duration: number;
  polyline: string;
  mapDiagnostic: string | null;
  optimizationMethod: RouteOptimizationMethod;
  optimizationNote: string | null;
  originAddress: string | null;
  originLatitude: number | null;
  originLongitude: number | null;
  returnWarehouseId: number | null;
  returnName: string | null;
  returnAddress: string | null;
  returnLatitude: number | null;
  returnLongitude: number | null;
  zone?: string | null;
  zoneName?: string | null;
  stops: RouteStop[];
}

export interface PlanRouteResponse {
  initialDate: string;
  message: string;
  origin: WarehouseSummary | null;
  returnDestination: WarehouseSummary | null;
  routePlans: RoutePlan[];
  orders: DeliveryOrder[];
  unassignedOrders: DeliveryOrder[];
}
