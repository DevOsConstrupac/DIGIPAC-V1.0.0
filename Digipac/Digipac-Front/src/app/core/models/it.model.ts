export const IT_MODULE_ROLES = ['Administrator', 'IT'] as const;

export type TicketPriority = 'Low' | 'Medium' | 'High' | 'Critical';
export type TicketStatus = 'New' | 'Diagnosis' | 'InProgress' | 'Resolved' | 'Closed';
export type TicketSource = 'Manual' | 'System';

/** Orden del backend (1–4). */
export const TICKET_PRIORITIES: readonly TicketPriority[] = ['Low', 'Medium', 'High', 'Critical'];
/** Orden del flujo (TicketWorkflow.Stages). */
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
  reportedByUserId: string | null;
  reportedByUsername: string | null;
  assignedToUserId: string | null;
  assignedToUsername: string | null;
  createdAtUtc: string;
  updatedAtUtc: string;
  resolvedAtUtc: string | null;
  resolutionNotes: string | null;
  source?: TicketSource;
  correlationId?: string | null;
  traceId?: string | null;
  errorPath?: string | null;
  exceptionType?: string | null;
  occurrenceCount?: number;
  lastOccurredAtUtc?: string | null;
}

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

// ---- Salud del sistema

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

export interface SystemHealthStatus {
  status: HealthLevel;
  checkedAtUtc: string;
  environment: string;
  database: DatabaseHealth;
  signalR: SignalRHealth;
  googleMaps: GoogleMapsHealth;
  gps: GpsFleetHealth;
}
