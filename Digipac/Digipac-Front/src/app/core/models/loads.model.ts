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
  /** Regular, Extraordinary o Urgent (rutas extraordinarias, Etapa 2 de logística). */
  routeKind?: 'Regular' | 'Extraordinary' | 'Urgent';
  originWarehouseId: number | null;
  returnWarehouseId: number | null;
  actualReturnWarehouseId: number | null;
  driverUserId: string | null;
  dispatchedAtUtc: string | null;
  completedAtUtc: string | null;
  returnedAtUtc: string | null;
  returnedByUserId: string | null;
  returnLocation: string | null;
  returnLatitude: number | null;
  returnLongitude: number | null;
  orders: LoadOrder[];
}

export interface AssignLoadRequest {
  routeDate: string;
  vehicleId: number;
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
  /** Etapa 4: lectura GPS del dispositivo (precisión en metros y momento de la lectura, ISO UTC). */
  accuracyMeters?: number | null;
  capturedAt?: string | null;
  /** Material que regresa sin entregar (obligatorio si quedan pedidos a bordo o hubo parciales). */
  undeliveredNotes?: string | null;
  /** Pedidos que se confirman a bordo; deben coincidir con los que la API ve sin entregar. */
  declaredReturnOrderIds?: number[];
  /** Solo Supervisor: motivo para cerrar sin GPS válido o fuera de rango (levanta una incidencia). */
  overrideReason?: string | null;
}

export type ReturnGpsStatus = 'Valid' | 'Missing' | 'Stale' | 'Inaccurate' | 'OutOfRange' | 'NoWarehouseLocation';

export interface ReturnChecklistItem {
  code: 'stops' | 'undelivered' | 'gps' | 'range';
  label: string;
  passed: boolean;
  detail: string | null;
}

export interface ReturnOnBoardOrder {
  orderId: number;
  folio: string | null;
  customer: string;
  sequence: number;
  status: string;
}

/** Cierre previo del retorno (POST /loads/{id}/return/checklist): no guarda nada. */
export interface ReturnChecklist {
  loadId: number;
  arrivalWarehouseId: number | null;
  arrivalWarehouseName: string | null;
  items: ReturnChecklistItem[];
  onBoardOrders: ReturnOnBoardOrder[];
  undeliveredNotesRequired: boolean;
  gpsStatus: ReturnGpsStatus;
  gpsStatusLabel: string;
  distanceMeters: number | null;
  accuracyMeters: number | null;
  maxDistanceMeters: number;
  maxAccuracyMeters: number;
  requiresOverride: boolean;
  canOverride: boolean;
  ready: boolean;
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
