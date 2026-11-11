import { DeliveryOrder } from './orders.model';
import { WarehouseSummary } from './warehouses.model';

export interface PlanRouteRequest {
  date: string;
  /**
   * Sucursal o almacén al que regresan todas las unidades (obligatorio en el backend).
   * Si la pantalla no lo envía, RoutesService pide al usuario que lo seleccione antes de enviar.
   */
  returnWarehouseId?: number;
  /** Opcional: punto de salida. Si se omite, se usa el destino de retorno (viaje redondo). */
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
  /** Cómo se ordenaron las paradas en el backend. */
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
  /** Pedidos que quedaron asignados a alguna carga. */
  orders: DeliveryOrder[];
  /** Pedidos que no cupieron en ninguna unidad (o sin peso pendiente). */
  unassignedOrders: DeliveryOrder[];
}
