import { DiagnosticsPanel } from './diagnostics-panel';
import { DecimalPipe, LowerCasePipe } from '@angular/common';
import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { toAppError } from '../../core/errors/app-error';
import {
  CreateTicketRequest,
  GpsUnitHealth,
  ITicket,
  SystemHealthStatus,
  TICKET_CATEGORIES,
  TICKET_PRIORITIES,
  TicketAssignee,
  TicketBoardSummary,
  TicketPriority,
  TICKET_STATUSES,
  TicketStatus,
} from '../../core/models/it.model';
import { WarehouseSummary } from '../../core/models/warehouses.model';
import { GoogleMapsLoader } from '../../core/services/google-maps-loader';
import { ItSupportService } from '../../core/services/it-support';
import { NotificationsService } from '../../core/services/notifications';
import { ToastService } from '../../core/services/toast';
import { WarehousesService } from '../../core/services/warehouses';
import { timeAgo } from '../../shared/time-ago';
import { UtcDatePipe } from '../../shared/utc-date.pipe';
import {
  CATEGORY_LABELS,
  GPS_LABELS,
  HEALTH_LABELS,
  PRIORITY_LABELS,
  PRIORITY_TONES,
  STATUS_LABELS,
  Tone,
  ADVANCE_LABELS,
  archivedTickets,
  nextStage,
  buildKanban,
  canMove,
  gpsTone,
  healthTone,
  requiresNotes,
} from './it-board';

export type ItTab = 'helpdesk' | 'health' | 'diagnostics';
type BrowserMapsState = 'idle' | 'checking' | 'ok' | 'error';

/** Movimiento a Resuelto/Cerrado en espera de la nota obligatoria. */
interface PendingMove {
  ticket: ITicket;
  target: TicketStatus;
  notes: string;
}

/** Intervalo de actualización del Health Dashboard mientras está visible. */
export const HEALTH_POLL_MS = 15_000;

const EMPTY_SUMMARY: TicketBoardSummary = { new: 0, inProgress: 0, resolved: 0, closed: 0, openCritical: 0, unassigned: 0 };

const emptyDraft = (): CreateTicketRequest => ({
  title: '',
  description: '',
  priority: 'Medium',
  category: 'Other',
  warehouseId: null,
});

/**
 * Módulo de IT (solo Administración e IT): mesa de ayuda en tablero Kanban y panel de salud
 * en vivo (SignalR, unidades GPS de VEHICLEPOSITIONS y conectividad con Google Maps).
 */
@Component({
  selector: 'app-it-page',
  imports: [DiagnosticsPanel, FormsModule, RouterLink, DecimalPipe, LowerCasePipe, UtcDatePipe],
  templateUrl: './it-page.html',
  // Dos hojas para respetar el presupuesto por hoja de estilos de componente (4 kB).
  styleUrls: ['./it-page.scss', './it-health.scss'],
})
export class ItPage implements OnInit {
  private readonly api = inject(ItSupportService);
  private readonly warehousesService = inject(WarehousesService);
  private readonly notifications = inject(NotificationsService);
  private readonly mapsLoader = inject(GoogleMapsLoader);
  private readonly toasts = inject(ToastService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);

  readonly priorities = TICKET_PRIORITIES;
  readonly categories = TICKET_CATEGORIES;
  readonly statusLabels = STATUS_LABELS;
  readonly priorityLabels = PRIORITY_LABELS;
  readonly priorityTones = PRIORITY_TONES;
  readonly categoryLabels = CATEGORY_LABELS;
  readonly healthLabels = HEALTH_LABELS;
  readonly gpsLabels = GPS_LABELS;
  readonly healthTone = healthTone;
  readonly gpsTone = gpsTone;
  readonly advanceLabels = ADVANCE_LABELS;
  readonly stageFlow = TICKET_STATUSES;

  readonly tab = signal<ItTab>('helpdesk');

  // ------------------------------------------------------------ Helpdesk
  readonly tickets = signal<ITicket[]>([]);
  readonly summary = signal<TicketBoardSummary>(EMPTY_SUMMARY);
  readonly assignees = signal<TicketAssignee[]>([]);
  readonly warehouses = signal<WarehouseSummary[]>([]);
  readonly loadingTickets = signal(false);
  readonly ticketsError = signal<string | null>(null);
  readonly busyTicketId = signal<number | null>(null);
  readonly columns = computed(() => buildKanban(this.tickets()));
  readonly archive = computed(() => archivedTickets(this.tickets()));

  readonly showForm = signal(false);
  readonly saving = signal(false);
  draft: CreateTicketRequest = emptyDraft();

  readonly pendingMove = signal<PendingMove | null>(null);

  search = '';
  priorityFilter: TicketPriority | '' = '';
  categoryFilter = '';
  assignedFilter = '';

  // ------------------------------------------------------------ Health
  readonly health = signal<SystemHealthStatus | null>(null);
  readonly loadingHealth = signal(false);
  readonly healthError = signal<string | null>(null);
  readonly lastHealthAt = signal<number | null>(null);
  readonly browserMaps = signal<BrowserMapsState>('idle');
  /** Lecturas GPS recibidas por SignalR desde la última consulta (vehicleId → instante UTC). */
  readonly liveReadings = signal<ReadonlyMap<number, string>>(new Map());
  readonly hubState = this.notifications.realtimeState;
  readonly now = signal(Date.now());
  private pollTimer: ReturnType<typeof setInterval> | null = null;

  readonly gpsUnits = computed<GpsUnitHealth[]>(() => {
    const units = this.health()?.gps.units ?? [];
    const live = this.liveReadings();
    return units.map((unit) => {
      const at = live.get(unit.vehicleId);
      return at && (!unit.lastRecordedAtUtc || at > unit.lastRecordedAtUtc)
        ? { ...unit, status: 'Online', lastRecordedAtUtc: at, minutesSinceLastReading: 0 }
        : unit;
    });
  });

  readonly roleEntries = computed(() =>
    Object.entries(this.health()?.signalR.byRole ?? {}).sort(([, a], [, b]) => b - a),
  );

  ngOnInit(): void {
    const requested = this.route.snapshot.queryParamMap.get('tab');
    this.selectTab(requested === 'health' || requested === 'diagnostics' ? requested : 'helpdesk', false);

    this.loadTickets();
    this.api.getAssignees().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (list) => this.assignees.set(list),
      error: () => this.assignees.set([]),
    });
    this.warehousesService.getAll().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (list) => this.warehouses.set(list),
      error: () => this.warehouses.set([]),
    });

    // GPS en vivo: cada posición que llega por SignalR marca la unidad como "en línea" al instante.
    this.notifications.vehiclePositions$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((position) => {
      const next = new Map(this.liveReadings());
      next.set(position.vehicleId, position.recordedAtUtc);
      this.liveReadings.set(next);
    });

    this.destroyRef.onDestroy(() => this.stopPolling());
  }

  selectTab(tab: ItTab, updateUrl = true): void {
    this.tab.set(tab);
    if (updateUrl) {
      void this.router.navigate([], { relativeTo: this.route, queryParams: { tab }, replaceUrl: true });
    }

    if (tab === 'health') {
      this.refreshHealth();
      this.startPolling();
      this.checkBrowserMaps();
    } else {
      this.stopPolling();
    }
  }

  // ------------------------------------------------------------ Helpdesk: datos
  loadTickets(): void {
    this.loadingTickets.set(true);
    this.ticketsError.set(null);
    this.api
      .listTickets({
        search: this.search,
        priority: this.priorityFilter || null,
        category: this.categoryFilter || null,
        assignedTo: this.assignedFilter || null,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (response) => {
          this.tickets.set(response.items);
          this.summary.set(response.summary);
          this.loadingTickets.set(false);
        },
        error: (error: unknown) => {
          this.ticketsError.set(toAppError(error).message);
          this.loadingTickets.set(false);
        },
      });
  }

  clearFilters(): void {
    this.search = '';
    this.priorityFilter = '';
    this.categoryFilter = '';
    this.assignedFilter = '';
    this.loadTickets();
  }

  toggleForm(): void {
    this.showForm.update((open) => !open);
    if (!this.showForm()) {
      this.draft = emptyDraft();
    }
  }

  createTicket(): void {
    if (this.draft.title.trim().length < 5 || this.draft.description.trim().length < 10) {
      this.toasts.warning('El título necesita al menos 5 caracteres y la descripción al menos 10.');
      return;
    }

    this.saving.set(true);
    this.api.createTicket({ ...this.draft, title: this.draft.title.trim(), description: this.draft.description.trim() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (ticket) => {
          this.saving.set(false);
          this.toasts.success(`Ticket ${ticket.ticketCode} creado.`);
          this.draft = emptyDraft();
          this.showForm.set(false);
          this.loadTickets();
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.notifyError(error);
        },
      });
  }

  assign(ticket: ITicket, assigneeId: string): void {
    const target = assigneeId || null;
    if (target === ticket.assignedToUserId) {
      return;
    }

    this.busyTicketId.set(ticket.id);
    this.api.assignTicket(ticket.id, target).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (updated) => {
        this.busyTicketId.set(null);
        this.replace(updated);
      },
      error: (error: unknown) => {
        this.busyTicketId.set(null);
        this.notifyError(error);
        this.loadTickets(); // devuelve el selector a su valor real
      },
    });
  }

  // ------------------------------------------------------------ Helpdesk: etapas estrictas
  /** Cierra la etapa actual; pasar a Validación pide la solución aplicada. No hay movimientos libres. */
  advance(ticket: ITicket): void {
    const target = nextStage(ticket.status);
    if (!target || this.busyTicketId() === ticket.id) {
      return;
    }

    if (requiresNotes(target)) {
      this.pendingMove.set({ ticket, target, notes: '' });
      return;
    }

    this.applyMove(ticket, target, null);
  }

  /** Compatibilidad: solo acepta la etapa inmediata siguiente. */
  requestMove(ticket: ITicket, target: TicketStatus | ''): void {
    if (!target || target === ticket.status) {
      return;
    }

    if (!canMove(ticket.status, target)) {
      this.toasts.warning(`Los tickets avanzan por etapas: de ${STATUS_LABELS[ticket.status]} solo se pasa a la siguiente.`);
      return;
    }

    this.advance(ticket);
  }

  confirmPendingMove(): void {
    const pending = this.pendingMove();
    if (!pending) {
      return;
    }

    if (!pending.notes.trim()) {
      this.toasts.warning('Describe la solución aplicada.');
      return;
    }

    this.pendingMove.set(null);
    this.applyMove(pending.ticket, pending.target, pending.notes.trim());
  }

  cancelPendingMove(): void {
    this.pendingMove.set(null);
  }

  updatePendingNotes(notes: string): void {
    const pending = this.pendingMove();
    if (pending) {
      this.pendingMove.set({ ...pending, notes });
    }
  }

  private applyMove(ticket: ITicket, target: TicketStatus, notes: string | null): void {
    this.busyTicketId.set(ticket.id);
    this.api.advance(ticket.id, notes).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (updated) => {
        this.busyTicketId.set(null);
        this.replace(updated);
        this.loadTickets(); // conteos del servidor (sobre todos los tickets, sin filtros)
      },
      error: (error: unknown) => {
        this.busyTicketId.set(null);
        this.notifyError(error);
      },
    });
  }

  private replace(updated: ITicket): void {
    this.tickets.update((list) => list.map((item) => (item.id === updated.id ? updated : item)));
  }

  // ------------------------------------------------------------ Health Dashboard
  refreshHealth(): void {
    if (this.loadingHealth()) {
      return;
    }

    this.loadingHealth.set(true);
    this.api.getHealth().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (health) => {
        this.health.set(health);
        this.liveReadings.set(new Map()); // la respuesta ya incluye las lecturas recibidas
        this.healthError.set(null);
        this.loadingHealth.set(false);
        this.lastHealthAt.set(Date.now());
        this.now.set(Date.now());
      },
      error: (error: unknown) => {
        this.healthError.set(toAppError(error).message);
        this.loadingHealth.set(false);
      },
    });
  }

  /** Comprueba que el navegador pueda cargar Maps JavaScript API con la llave del frontend. */
  checkBrowserMaps(force = false): void {
    if (!force && this.browserMaps() !== 'idle') {
      return;
    }

    this.browserMaps.set('checking');
    this.mapsLoader
      .load()
      .then(() => this.browserMaps.set('ok'))
      .catch(() => this.browserMaps.set('error'));
  }

  ago(iso: string | null | undefined): string {
    return timeAgo(iso, this.now());
  }

  hubTone(): Tone {
    switch (this.hubState()) {
      case 'connected':
        return 'success';
      case 'connecting':
      case 'reconnecting':
        return 'warning';
      default:
        return 'danger';
    }
  }

  hubLabel(): string {
    switch (this.hubState()) {
      case 'connected':
        return 'Conectado';
      case 'connecting':
        return 'Conectando…';
      case 'reconnecting':
        return 'Reconectando…';
      default:
        return 'Desconectado';
    }
  }

  browserMapsTone(): Tone {
    const state = this.browserMaps();
    return state === 'ok' ? 'success' : state === 'error' ? 'danger' : 'neutral';
  }

  browserMapsLabel(): string {
    switch (this.browserMaps()) {
      case 'ok':
        return 'Maps JavaScript API cargada';
      case 'error':
        return 'No se pudo cargar Maps JavaScript API';
      case 'checking':
        return 'Comprobando…';
      default:
        return 'Sin comprobar';
    }
  }

  private startPolling(): void {
    if (this.pollTimer === null) {
      this.pollTimer = setInterval(() => this.refreshHealth(), HEALTH_POLL_MS);
    }
  }

  private stopPolling(): void {
    if (this.pollTimer !== null) {
      clearInterval(this.pollTimer);
      this.pollTimer = null;
    }
  }

  /** 5xx, sin conexión, 401 y 429 ya los avisa el interceptor global. */
  private notifyError(error: unknown): void {
    const appError = toAppError(error);
    if (appError.status >= 500 || appError.status === 0 || appError.status === 401 || appError.status === 429) {
      return;
    }
    this.toasts.error(appError.message);
  }
}
