import { WarehouseSummary } from './warehouses.model';

export interface LoadOrder {
  id: number;
  loadId: number;
  orderId: number;
  sequence: number;
  assignedWeight: number;
}

/** Valores numéricos de LoadStatus del backend. */
export enum LoadStatus {
  Planned = 1,
  ReadyToLoad = 2,
  Loaded = 3,
  InTransit = 4,
  Finished = 5,
  Returned = 6,
  Cancelled = 7,
}

export const loadStatusLabels: Record<number, string> = {
  1: 'Planeada',
  2: 'Lista para cargar',
  3: 'Cargada',
  4: 'En ruta',
  5: 'Entregas concluidas · regresando',
  6: 'Unidad retornada',
  7: 'Cancelada',
};

export interface Load {
  id: number;
  vehicleId: number;
  routeDate: string;
  status: number;
  totalWeight: number;
  createdAtUtc: string;
  createdByUserId: string;
  plannedPolyline: string | null;
  routeMode: string;
  originWarehouseId: number | null;
  returnWarehouseId: number | null;
  actualReturnWarehouseId: number | null;
  driverUserId: string | null;
  dispatchedAtUtc: string | null;
  completedAtUtc: string | null;
  returnedAtUtc: string | null;
  returnedByUserId: string | null;
  /** Notas del retorno (motivo de desvío u observaciones). */
  returnLocation: string | null;
  returnLatitude: number | null;
  returnLongitude: number | null;
  orders: LoadOrder[];
}

export interface AssignLoadRequest {
  routeDate: string;
  vehicleId: number;
  /**
   * Sucursal o almacén al que debe regresar la unidad (obligatorio en el backend).
   * Si la pantalla no lo envía, LoadsService pide al usuario que lo seleccione antes de enviar.
   */
  returnWarehouseId?: number;
  originWarehouseId?: number | null;
  driverUserId?: string | null;
  orders: ManualLoadOrderRequest[];
}

export interface ManualLoadOrderRequest {
  orderId: number;
  sequence: number;
}

export interface ReturnVehicleRequest {
  returnWarehouseId: number | null;
  notes: string | null;
  returnLatitude?: number | null;
  returnLongitude?: number | null;
}

export interface DriverOption {
  id: string;
  username: string;
}

export interface LoadRouteStop {
  sequence: number;
  orderId: number;
  customer: string;
  deliveryAddress: string;
  weight: number;
  latitude: number | null;
  longitude: number | null;
  status: number;
  statusLabel: string;
}

export interface LoadRoute {
  loadId: number;
  status: number;
  routeDate: string;
  vehicleId: number;
  vehicleName: string;
  licensePlate: string;
  driverUserId: string | null;
  polyline: string | null;
  origin: WarehouseSummary | null;
  returnDestination: WarehouseSummary | null;
  stops: LoadRouteStop[];
}
