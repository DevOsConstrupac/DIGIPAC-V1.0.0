/**
 * Contratos del módulo de IT (mesa de ayuda y diagnóstico). Reflejan `TicketContracts.cs` y
 * `SystemHealthContracts.cs` del backend.
 *
 * Prioridad y estatus se guardan como entero en SQL Server (Low=1…Critical=4, New=1…Closed=4),
 * pero la API los envía y recibe por nombre.
 */

/** Módulo de IT (mesa de ayuda y diagnóstico): Administración, Dirección e IT (igual que la política `ItSupport`). */
export const IT_MODULE_ROLES = ['Administrator', 'Owner', 'IT'] as const;

export type TicketPriority = 'Low' | 'Medium' | 'High' | 'Critical';
/** Etapas: New → Diagnosis → InProgress → Resolved (Validación) → Closed (archivo). */
export type TicketStatus = 'New' | 'Diagnosis' | 'InProgress' | 'Resolved' | 'Closed';
export type TicketSource = 'Manual' | 'System';

/** En el orden del backend (valor numérico 1–4). */
export const TICKET_PRIORITIES: readonly TicketPriority[] = ['Low', 'Medium', 'High', 'Critical'];
/** En el orden del flujo (igual que `TicketWorkflow.Stages` del backend). */
export const TICKET_STATUSES: readonly TicketStatus[] = ['New', 'Diagnosis', 'InProgress', 'Resolved', 'Closed'];

export const TICKET_CATEGORIES = ['Hardware', 'Software', 'Network', 'Access', 'Gps', 'Printing', 'Other'] as const;
export type TicketCategory = (typeof TICKET_CATEGORIES)[number];

export interface ITicket {
  id: number;
  ticketCode: string;
  title: string;
  description: string;
  priority: TicketPriority;
  status: TicketStatus;
  category: string;
  warehouseId: number | null;
  warehouseName: string | null;
  /** Null en incidentes automáticos sin usuario autenticado. */
  reportedByUserId: string | null;
  reportedByUsername: string | null;
  assignedToUserId: string | null;
  assignedToUsername: string | null;
  createdAtUtc: string;
  updatedAtUtc: string;
  resolvedAtUtc: string | null;
  resolutionNotes: string | null;
  /** `System`: abierto por el manejador global de excepciones con el folio que vio el usuario. */
  source?: TicketSource;
  correlationId?: string | null;
  traceId?: string | null;
  errorPath?: string | null;
  exceptionType?: string | null;
  occurrenceCount?: number;
  lastOccurredAtUtc?: string | null;
}

/** Conteos sobre todos los tickets visibles (sin filtros). */
export interface TicketBoardSummary {
  new: number;
  inProgress: number;
  resolved: number;
  closed: number;
  openCritical: number;
  unassigned: number;
  diagnosis?: number;
}

export interface TicketListResponse {
  items: ITicket[];
  summary: TicketBoardSummary;
}

export interface TicketAssignee {
  id: string;
  username: string;
  role: string;
}

export interface TicketFilters {
  status?: TicketStatus | null;
  priority?: TicketPriority | null;
  category?: string | null;
  /** Id de usuario, `me` o `unassigned`. */
  assignedTo?: string | null;
  search?: string | null;
}

export interface CreateTicketRequest {
  title: string;
  description: string;
  priority: TicketPriority;
  category: string;
  warehouseId: number | null;
}

export interface UpdateTicketStatusRequest {
  status: TicketStatus;
  notes?: string | null;
}

// ------------------------------------------------------------------ Salud del sistema

export type HealthLevel = 'Healthy' | 'Degraded' | 'Unhealthy';
export type GpsHealthStatus = 'Online' | 'Stale' | 'Offline' | 'NoData' | 'NoDevice';

export interface DatabaseHealth {
  status: HealthLevel;
  canConnect: boolean;
  latencyMs: number;
  pendingMigrations: number | null;
  message: string;
}

export interface SignalRHealth {
  status: HealthLevel;
  hubPath: string;
  activeConnections: number;
  connectedUsers: number;
  byRole: Record<string, number>;
  totalConnected: number;
  totalDisconnected: number;
  abnormalDisconnects: number;
  trackingSinceUtc: string;
}

export interface GoogleMapsHealth {
  status: HealthLevel;
  serverKeyConfigured: boolean;
  reachable: boolean;
  latencyMs: number | null;
  probedAtUtc: string;
  message: string;
}

export interface GpsUnitHealth {
  vehicleId: number;
  name: string;
  licensePlate: string;
  gpsDeviceId: string | null;
  currentLoadId: number | null;
  status: GpsHealthStatus;
  lastRecordedAtUtc: string | null;
  lastReceivedAtUtc: string | null;
  minutesSinceLastReading: number | null;
  ingestDelaySeconds: number | null;
  lastSource: string | null;
  lastSpeedKmh: number | null;
  latitude: number | null;
  longitude: number | null;
  readingsLast24h: number;
}

export interface GpsFleetHealth {
  status: HealthLevel;
  staleAfterMinutes: number;
  totalUnits: number;
  online: number;
  stale: number;
  offline: number;
  noData: number;
  noDevice: number;
  readingsLastHour: number;
  units: GpsUnitHealth[];
}

/** Respuesta de `GET /api/system/health` (siempre 200, con el detalle de cada componente). */
export interface SystemHealthStatus {
  status: HealthLevel;
  checkedAtUtc: string;
  environment: string;
  database: DatabaseHealth;
  signalR: SignalRHealth;
  googleMaps: GoogleMapsHealth;
  gps: GpsFleetHealth;
}
