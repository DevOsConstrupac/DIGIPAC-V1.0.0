/** Espejo de DTOs/TimeClockContracts.cs. Instantes en UTC; businessDate es día de calendario (America/Merida). */

export type TimeClockState = 'Active' | 'Idle' | 'Out';

export interface SessionPolicy {
  accessTokenMinutes: number;
  warningMinutes: number;
  maxSessionHours: number;
  sessionExpiresAtUtc: string;
}

export interface TimeClockClientPolicy {
  enabled: boolean;
  heartbeatSeconds: number;
  idleThresholdMinutes: number;
}

export interface TimeClockStatus {
  enabled: boolean;
  state: TimeClockState;
  entryId: number | null;
  clockInAtUtc: string | null;
  lastActivityAtUtc: string | null;
  activeSeconds: number;
  idleSeconds: number;
  idleThresholdMinutes: number;
  /** Acumulado del día de negocio: periodos cerrados de hoy + el periodo en curso. */
  todayActiveSeconds?: number;
  todayIdleSeconds?: number;
}

export interface TimeClockEntryView {
  id: number;
  clockInAtUtc: string;
  clockOutAtUtc: string | null;
  lastActivityAtUtc: string;
  activeSeconds: number;
  idleSeconds: number;
  status: 'Open' | 'Closed';
  closeReason: 'Logout' | 'Inactivity' | 'DayChange' | null;
}

export interface TimeClockDayRow {
  userId: string;
  username: string;
  role: string;
  warehouseId: number | null;
  warehouseName: string | null;
  businessDate: string;
  firstClockInAtUtc: string;
  lastClockOutAtUtc: string | null;
  open: boolean;
  entries: number;
  activeSeconds: number;
  idleSeconds: number;
  totalSeconds: number;
  activePercent: number;
  detail: TimeClockEntryView[];
  /** Actividades registradas en el día (interacciones agrupadas por latido; nunca qué se hizo). */
  activities: number;
  departmentId: number | null;
  departmentName: string | null;
}

export interface TimeClockUserTotal {
  userId: string;
  username: string;
  role: string;
  warehouseName: string | null;
  days: number;
  activeSeconds: number;
  idleSeconds: number;
  totalSeconds: number;
  activePercent: number;
  activities: number;
  departmentName: string | null;
}

export interface TimeClockSummary {
  users: number;
  days: number;
  activeSeconds: number;
  idleSeconds: number;
  totalSeconds: number;
  activePercent: number;
  openNow: number;
}

export interface TimeClockReport {
  from: string;
  to: string;
  idleThresholdMinutes: number;
  autoClockOutMinutes: number;
  summary: TimeClockSummary;
  byUser: TimeClockUserTotal[];
  rows: TimeClockDayRow[];
}

export type TimeClockKpiScope = 'All' | 'Warehouse' | 'Departments';

/** Qué partes del módulo ve el usuario (lo decide la API). */
export interface TimeClockAccess {
  /** Chequeo completo: IT y Administración. */
  detail: boolean;
  /** KPIs por área: IT, Administración, Dirección, Supervisión y encargados de departamento. */
  kpis: boolean;
  kpiScope: TimeClockKpiScope | null;
}

export interface TimeClockMe {
  current: TimeClockStatus;
  days: TimeClockDayRow[];
  access: TimeClockAccess | null;
}

export interface TimeClockFilter {
  from?: string | null;
  to?: string | null;
  warehouseId?: number | null;
  userId?: string | null;
  departmentId?: number | null;
}

export interface TimeClockKpiSummary {
  users: number;
  days: number;
  activeSeconds: number;
  idleSeconds: number;
  activePercent: number;
  averageActivePerDaySeconds: number;
  /** Minutos desde la medianoche (hora local) de la entrada promedio. */
  averageFirstClockInMinutes: number | null;
  activities: number;
  openNow: number;
}

export interface TimeClockAreaKpi {
  departmentId: number | null;
  name: string;
  warehouseName: string | null;
  users: number;
  days: number;
  activeSeconds: number;
  idleSeconds: number;
  activePercent: number;
  averageActivePerDaySeconds: number;
  averageFirstClockInMinutes: number | null;
}

export interface TimeClockUserKpi {
  userId: string;
  username: string;
  role: string;
  departmentName: string | null;
  warehouseName: string | null;
  days: number;
  activeSeconds: number;
  idleSeconds: number;
  activePercent: number;
  averageActivePerDaySeconds: number;
  averageFirstClockInMinutes: number | null;
  activities: number;
}

export interface TimeClockDailyKpi {
  date: string;
  users: number;
  activeSeconds: number;
  idleSeconds: number;
  activePercent: number;
}

export interface TimeClockKpis {
  from: string;
  to: string;
  idleThresholdMinutes: number;
  scope: TimeClockKpiScope;
  scopeLabel: string;
  summary: TimeClockKpiSummary;
  areas: TimeClockAreaKpi[];
  users: TimeClockUserKpi[];
  daily: TimeClockDailyKpi[];
  departments: { id: number; name: string; warehouseName: string | null }[];
}

export interface UserSessionView {
  id: string;
  startedAtUtc: string;
  endedAtUtc: string | null;
  endReason: 'Logout' | 'Idle' | 'Limit' | null;
  tokenExpiresAtUtc: string;
  maxExpiresAtUtc: string;
  refreshCount: number;
  live: boolean;
  ipAddress: string | null;
  userAgent: string | null;
}

export interface UserSessions {
  userId: string;
  username: string;
  role: string;
  from: string;
  to: string;
  sessions: UserSessionView[];
}
