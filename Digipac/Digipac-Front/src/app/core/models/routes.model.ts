import { DeliveryOrder } from './orders.model';
import { WarehouseSummary } from './warehouses.model';

export interface PlanRouteRequest {
  date: string;
  returnWarehouseId?: number;
  originWarehouseId?: number | null;
}

export interface RouteStop {
  sequence: number;
  orderId: number;
  customer: string;
  deliveryAddress: string;
  weight: number;
  latitude: number | null;
  longitude: number | null;
}

export type RouteOptimizationMethod = 'google-route-matrix' | 'haversine' | 'priority-sector' | 'single-stop';

export const routeOptimizationLabels: Record<RouteOptimizationMethod, string> = {
  'google-route-matrix': 'Tiempos reales de Google + prioridad y sector',
  haversine: 'Distancia en línea recta + prioridad y sector',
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
