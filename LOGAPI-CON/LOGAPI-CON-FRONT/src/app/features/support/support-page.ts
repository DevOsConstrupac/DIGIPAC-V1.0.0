import { hasAnyRole } from '../../core/security/access';
import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { toAppError } from '../../core/errors/app-error';
import {
  IT_MODULE_ROLES,
  ITicket,
  TICKET_CATEGORIES,
  TICKET_PRIORITIES,
  TicketCategory,
  TicketPriority,
  TicketStatus,
} from '../../core/models/it.model';
import { WarehouseSummary } from '../../core/models/warehouses.model';
import { Auth } from '../../core/services/auth';
import { ItSupportService } from '../../core/services/it-support';
import { ToastService } from '../../core/services/toast';
import { WarehousesService } from '../../core/services/warehouses';
import { timeAgo } from '../../shared/time-ago';
import { CATEGORY_LABELS, PRIORITY_LABELS, PRIORITY_TONES, STATUS_LABELS, Tone } from '../it/it-board';

export const TITLE_MIN = 5;
export const TITLE_MAX = 150;
export const DESCRIPTION_MIN = 10;
export const DESCRIPTION_MAX = 4000;

/** Qué significa cada prioridad para quien reporta (evita que todo se marque "Crítica"). */
export const PRIORITY_HINTS: Record<TicketPriority, string> = {
  Low: 'Molestia menor; puedo seguir trabajando.',
  Medium: 'Me retrasa, pero hay una alternativa.',
  High: 'No puedo trabajar en una tarea importante.',
  Critical: 'Se detuvo la operación (ventas, rutas o almacén).',
};

const STATUS_TONES: Record<TicketStatus, Tone> = {
  New: 'info',
  Diagnosis: 'warning',
  InProgress: 'warning',
  Resolved: 'success',
  Closed: 'neutral',
};

/** Mismas reglas que `CreateTicketRequest` en el backend; null = válido. */
export function ticketDraftProblem(title: string, description: string): string | null {
  const t = title.trim();
  const d = description.trim();
  if (t.length < TITLE_MIN) return `El título debe tener al menos ${TITLE_MIN} caracteres.`;
  if (t.length > TITLE_MAX) return `El título admite hasta ${TITLE_MAX} caracteres.`;
  if (d.length < DESCRIPTION_MIN) return `Describe el problema con al menos ${DESCRIPTION_MIN} caracteres.`;
  if (d.length > DESCRIPTION_MAX) return `La descripción admite hasta ${DESCRIPTION_MAX} caracteres.`;
  return null;
}

/**
 * Portal de soporte para cualquier usuario: levanta un ticket para IT y sigue el estatus de los suyos.
 * El tablero Kanban de `/it` sigue siendo exclusivo de Administración e IT.
 *
 * Si llega con `?folio=<correlationId>` (desde un error del servidor), la descripción se precarga con ese folio.
 */
@Component({
  selector: 'app-support-page',
  imports: [FormsModule, RouterLink],
  templateUrl: './support-page.html',
  styleUrl: './support-page.scss',
})
export class SupportPage implements OnInit {
  private readonly api = inject(ItSupportService);
  private readonly auth = inject(Auth);
  private readonly warehousesService = inject(WarehousesService);
  private readonly toasts = inject(ToastService);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);

  readonly priorities = TICKET_PRIORITIES;
  readonly categories = TICKET_CATEGORIES;
  readonly priorityLabels = PRIORITY_LABELS;
  readonly priorityHints = PRIORITY_HINTS;
  readonly priorityTones = PRIORITY_TONES;
  readonly categoryLabels = CATEGORY_LABELS;
  readonly statusLabels = STATUS_LABELS;
  readonly statusTones = STATUS_TONES;
  readonly limits = { TITLE_MAX, DESCRIPTION_MAX };

  readonly isSupport = hasAnyRole(this.auth.getRole(), IT_MODULE_ROLES);
  private readonly username = this.auth.getSession()?.username ?? null;

  // Borrador (ngModel) y estado de envío.
  title = '';
  description = '';
  priority: TicketPriority = 'Medium';
  category: TicketCategory = 'Software';
  warehouseId: number | null = null;

  readonly warehouses = signal<WarehouseSummary[]>([]);
  readonly saving = signal(false);
  readonly error = signal<string | null>(null);
  readonly created = signal<ITicket | null>(null);

  readonly tickets = signal<ITicket[]>([]);
  readonly loadingTickets = signal(false);
  readonly ticketsError = signal<string | null>(null);

  readonly openTickets = computed(() => this.tickets().filter((ticket) => ticket.status === 'New' || ticket.status === 'InProgress').length);

  ngOnInit(): void {
    const folio = this.route.snapshot.queryParamMap.get('folio')?.trim();
    if (folio && /^[A-Za-z0-9._-]{1,64}$/.test(folio)) {
      this.category = 'Software';
      this.description = `Folio de error: ${folio}\n\n¿Qué estabas haciendo cuando apareció el error?\n`;
    }

    this.warehousesService.getAll().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (list) => this.warehouses.set(list),
      error: () => this.warehouses.set([]),
    });
    this.loadTickets();
  }

  loadTickets(): void {
    this.loadingTickets.set(true);
    this.ticketsError.set(null);

    this.api.listTickets().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (response) => {
        // La API ya limita a los propios para usuarios estándar; IT y Administración ven todos, así que aquí
        // solo se muestran los que levantó quien está en sesión.
        const mine = this.isSupport && this.username
          ? response.items.filter((ticket) => ticket.reportedByUsername === this.username)
          : response.items;
        this.tickets.set(mine);
        this.loadingTickets.set(false);
      },
      error: (error: unknown) => {
        this.loadingTickets.set(false);
        this.ticketsError.set(toAppError(error).message);
      },
    });
  }

  submit(): void {
    this.error.set(null);
    const problem = ticketDraftProblem(this.title, this.description);
    if (problem) {
      this.error.set(problem);
      return;
    }

    this.saving.set(true);
    this.api.createTicket({
      title: this.title.trim(),
      description: this.description.trim(),
      priority: this.priority,
      category: this.category,
      warehouseId: this.warehouseId,
    }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (ticket) => {
        this.saving.set(false);
        this.created.set(ticket);
        this.tickets.update((list) => [ticket, ...list.filter((item) => item.id !== ticket.id)]);
        this.toasts.success(`Tu ticket ${ticket.ticketCode} llegó a la mesa de ayuda de IT.`, 'Ticket enviado');
        this.reset();
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.error.set(toAppError(error).message);
      },
    });
  }

  reset(): void {
    this.title = '';
    this.description = '';
    this.priority = 'Medium';
    this.category = 'Software';
    this.warehouseId = null;
    this.error.set(null);
  }

  ago(value: string): string {
    return timeAgo(value);
  }
}
