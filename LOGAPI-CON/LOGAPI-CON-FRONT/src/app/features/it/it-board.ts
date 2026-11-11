import {
  GpsHealthStatus,
  HealthLevel,
  ITicket,
  TICKET_STATUSES,
  TicketPriority,
  TicketStatus,
} from '../../core/models/it.model';

/** Tono semántico de los estilos globales (`.badge--*`, `.alert--*`). */
export type Tone = 'success' | 'warning' | 'danger' | 'info' | 'neutral';

export interface KanbanColumn {
  status: TicketStatus;
  label: string;
  tickets: ITicket[];
}

export const STATUS_LABELS: Record<TicketStatus, string> = {
  New: 'Nuevo',
  Diagnosis: 'Diagnóstico',
  InProgress: 'En atención',
  Resolved: 'Validación',
  Closed: 'Cerrado',
};

/** Texto del botón que cierra la etapa actual. */
export const ADVANCE_LABELS: Record<TicketStatus, string | null> = {
  New: 'Iniciar diagnóstico',
  Diagnosis: 'Pasar a atención',
  InProgress: 'Enviar a validación',
  Resolved: 'Validar y archivar',
  Closed: null,
};

export const PRIORITY_LABELS: Record<TicketPriority, string> = {
  Low: 'Baja',
  Medium: 'Media',
  High: 'Alta',
  Critical: 'Crítica',
};

/** Parcial: una categoría nueva del backend se muestra con su nombre original. */
export const CATEGORY_LABELS: Readonly<Partial<Record<string, string>>> = {
  Hardware: 'Hardware',
  Software: 'Software',
  Network: 'Red',
  Access: 'Accesos',
  Gps: 'GPS',
  Printing: 'Impresión',
  Other: 'Otro',
};

/** Crítica = rojo, Alta = ámbar, Media = azul, Baja = neutro. */
export const PRIORITY_TONES: Record<TicketPriority, Tone> = {
  Critical: 'danger',
  High: 'warning',
  Medium: 'info',
  Low: 'neutral',
};

const PRIORITY_RANK: Record<TicketPriority, number> = { Critical: 4, High: 3, Medium: 2, Low: 1 };

/** Siguiente etapa del flujo estricto (igual que `TicketWorkflow.Next`); null si ya está archivado. */
export function nextStage(from: TicketStatus): TicketStatus | null {
  const index = TICKET_STATUSES.indexOf(from);
  return index >= 0 && index < TICKET_STATUSES.length - 1 ? TICKET_STATUSES[index + 1] : null;
}

/** Solo se avanza a la etapa inmediata siguiente: sin saltos ni retrocesos. */
export function canMove(from: TicketStatus, to: TicketStatus): boolean {
  return nextStage(from) === to;
}

/** Pasar a Validación exige describir la solución aplicada. */
export function requiresNotes(target: TicketStatus): boolean {
  return target === 'Resolved';
}

/** Columnas de las etapas abiertas (lo cerrado va al archivo); primero lo más urgente y luego lo más antiguo. */
export function buildKanban(tickets: readonly ITicket[]): KanbanColumn[] {
  return TICKET_STATUSES.filter((status) => status !== 'Closed').map((status) => ({
    status,
    label: STATUS_LABELS[status],
    tickets: tickets
      .filter((ticket) => ticket.status === status)
      .sort(
        (a, b) =>
          PRIORITY_RANK[b.priority] - PRIORITY_RANK[a.priority] ||
          a.createdAtUtc.localeCompare(b.createdAtUtc),
      ),
  }));
}

/** Archivo: tickets cerrados, lo más reciente primero. */
export function archivedTickets(tickets: readonly ITicket[]): ITicket[] {
  return tickets.filter((ticket) => ticket.status === 'Closed').sort((a, b) => b.updatedAtUtc.localeCompare(a.updatedAtUtc));
}

export const HEALTH_LABELS: Record<HealthLevel, string> = {
  Healthy: 'Operando',
  Degraded: 'Degradado',
  Unhealthy: 'Caído',
};

export function healthTone(level: HealthLevel): Tone {
  return level === 'Healthy' ? 'success' : level === 'Degraded' ? 'warning' : 'danger';
}

export const GPS_LABELS: Record<GpsHealthStatus, string> = {
  Online: 'En línea',
  Stale: 'Sin señal reciente',
  Offline: 'Fuera de línea',
  NoData: 'Nunca ha reportado',
  NoDevice: 'Sin equipo',
};

export function gpsTone(status: GpsHealthStatus): Tone {
  switch (status) {
    case 'Online':
      return 'success';
    case 'Stale':
      return 'warning';
    case 'Offline':
    case 'NoData':
      return 'danger';
    default:
      return 'neutral';
  }
}
