import { ITicket, TicketPriority, TicketStatus } from '../../core/models/it.model';
import { archivedTickets, buildKanban, canMove, gpsTone, healthTone, nextStage, PRIORITY_TONES, requiresNotes } from './it-board';

function ticket(id: number, status: TicketStatus, priority: TicketPriority, createdAtUtc: string): ITicket {
  return {
    id,
    ticketCode: `TK-${String(id).padStart(6, '0')}`,
    title: `Ticket ${id}`,
    description: 'Descripción de prueba',
    priority,
    status,
    category: 'Other',
    warehouseId: null,
    warehouseName: null,
    reportedByUserId: 'u1',
    reportedByUsername: 'usuario',
    assignedToUserId: null,
    assignedToUsername: null,
    createdAtUtc,
    updatedAtUtc: createdAtUtc,
    resolvedAtUtc: null,
    resolutionNotes: null,
  };
}

describe('it-board', () => {
  it('builds the open-stage columns in order with Spanish labels', () => {
    const columns = buildKanban([]);
    expect(columns.map((c) => c.status)).toEqual(['New', 'Diagnosis', 'InProgress', 'Resolved']); // Cerrado va al archivo
    expect(columns.map((c) => c.label)).toEqual(['Nuevo', 'Diagnóstico', 'En atención', 'Validación']);
  });

  it('sorts each column by priority (critical first) and then by age', () => {
    const columns = buildKanban([
      ticket(1, 'New', 'Low', '2026-11-08T10:00:00'),
      ticket(2, 'New', 'Critical', '2026-11-08T12:00:00'),
      ticket(3, 'New', 'Critical', '2026-11-08T09:00:00'),
      ticket(4, 'Closed', 'High', '2026-11-08T08:00:00'),
    ]);

    expect(columns[0].tickets.map((t) => t.id)).toEqual([3, 2, 1]);
    expect(columns.some((column) => column.tickets.some((t) => t.id === 4))).toBe(false); // cerrado: al archivo
    expect(archivedTickets([ticket(4, 'Closed', 'High', '2026-11-08T08:00:00')]).map((t) => t.id)).toEqual([4]);
    expect(columns[1].tickets).toEqual([]);
  });

  it('mirrors the backend transition rules', () => {
    // Flujo estricto: solo la etapa inmediata siguiente, sin saltos ni retrocesos.
    expect(canMove('New', 'Diagnosis')).toBe(true);
    expect(canMove('New', 'InProgress')).toBe(false);
    expect(canMove('New', 'Closed')).toBe(false);
    expect(canMove('Closed', 'InProgress')).toBe(false);
    expect(canMove('Resolved', 'Closed')).toBe(true);
    expect(nextStage('InProgress')).toBe('Resolved');
    expect(nextStage('Closed')).toBeNull();
    expect(requiresNotes('Resolved')).toBe(true);
    expect(requiresNotes('Closed')).toBe(false);
    expect(requiresNotes('Diagnosis')).toBe(false);
    expect(archivedTickets([]).length).toBe(0);
  });

  it('maps priorities to semantic colors', () => {
    expect(PRIORITY_TONES).toEqual({ Critical: 'danger', High: 'warning', Medium: 'info', Low: 'neutral' });
  });

  it('maps health levels and GPS states to tones', () => {
    expect(healthTone('Healthy')).toBe('success');
    expect(healthTone('Degraded')).toBe('warning');
    expect(healthTone('Unhealthy')).toBe('danger');
    expect(gpsTone('Online')).toBe('success');
    expect(gpsTone('Stale')).toBe('warning');
    expect(gpsTone('Offline')).toBe('danger');
    expect(gpsTone('NoData')).toBe('danger');
    expect(gpsTone('NoDevice')).toBe('neutral');
  });
});
