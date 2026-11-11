/** Contratos de `DiagnosticsController` (bitácora técnica y auditoría). */
export type ErrorSource = 'Api' | 'Ui' | 'Realtime' | 'Network';

export const ERROR_SOURCE_LABELS: Record<ErrorSource, string> = {
  Api: 'API',
  Ui: 'Interfaz',
  Realtime: 'Tiempo real',
  Network: 'Red',
};

export interface ErrorLogItem {
  id: number;
  occurredAtUtc: string;
  lastOccurredAtUtc: string;
  occurrenceCount: number;
  source: ErrorSource;
  location: string;
  message: string;
  exceptionType: string | null;
  stackTrace: string | null;
  correlationId: string | null;
  appVersion: string;
  username: string | null;
  url: string | null;
  statusCode: number | null;
}

export interface ErrorLogPage {
  items: ErrorLogItem[];
  total: number;
  page: number;
  pageSize: number;
  last24hBySource: Partial<Record<ErrorSource, number>>;
}

export interface ClientErrorReport {
  source: Exclude<ErrorSource, 'Api'>;
  location: string;
  message: string;
  exceptionType?: string | null;
  stackTrace?: string | null;
  correlationId?: string | null;
  appVersion: string;
  url?: string | null;
  statusCode?: number | null;
}

export type AuditAction = 'Create' | 'Update' | 'Delete';

export const AUDIT_ACTION_LABELS: Record<AuditAction, string> = { Create: 'Alta', Update: 'Cambio', Delete: 'Baja' };

export interface AuditItem {
  id: number;
  atUtc: string;
  username: string | null;
  role: string | null;
  action: AuditAction;
  entityType: string;
  entityKey: string;
  /** JSON: { "Campo": [antes, después] } */
  changes: string | null;
  origin: string | null;
  correlationId: string | null;
  ipAddress: string | null;
}

export interface AuditPage {
  items: AuditItem[];
  total: number;
  page: number;
  pageSize: number;
}

export interface AuditChange {
  field: string;
  before: string;
  after: string;
}

/** Convierte el JSON de cambios en filas legibles (antes → después). */
export function parseChanges(changes: string | null): AuditChange[] {
  if (!changes) {
    return [];
  }

  try {
    const parsed = JSON.parse(changes) as Record<string, [unknown, unknown]>;
    const show = (value: unknown) => (value === null || value === undefined || value === '' ? '—' : String(value));
    return Object.entries(parsed).map(([field, pair]) => ({ field, before: show(pair?.[0]), after: show(pair?.[1]) }));
  } catch {
    return [{ field: '(detalle)', before: '—', after: changes }];
  }
}
