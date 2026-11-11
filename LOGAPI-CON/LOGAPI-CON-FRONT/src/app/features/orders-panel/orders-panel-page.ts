import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { EMPTY, Subject, catchError, debounceTime, filter, map, of, switchMap, tap } from 'rxjs';
import { errorMessage } from '../../core/errors/app-error';
import { canUseBulkActions } from '../../core/security/access';
import {
  BULK_MAX_ORDERS,
  BulkTransitionOption,
  PendingReturnTask,
  WorkflowInboxItem,
  WorkflowInboxResponse,
} from '../../core/models/workflow.model';
import { WarehouseSummary, warehouseTypeLabels } from '../../core/models/warehouses.model';
import { ORDER_PHASE_STEPS, OrderPhase, orderStatusPhase } from '../../core/models/order-status';
import { Auth } from '../../core/services/auth';
import { LoadingService } from '../../core/services/loading';
import { LoadsService } from '../../core/services/loads';
import { NotificationsService } from '../../core/services/notifications';
import { ToastService } from '../../core/services/toast';
import { WarehousesService } from '../../core/services/warehouses';
import { WorkflowService } from '../../core/services/workflow';
import { Spinner } from '../../shared/spinner/spinner';
import { hoursSince, normalizeUtc, timeAgo } from '../../shared/time-ago';

interface InboxFilters {
  department: string | null;
  search: string;
  mine: boolean;
  page: number;
}

/**
 * Panel de órdenes: tareas pendientes de cada departamento según el flujo del pedido.
 * Al abrir una orden el usuario entra a la interfaz de trabajo de su etapa.
 *
 * Administración, Dirección e IT ven además una columna de selección y la barra de acciones en masa:
 * mueven varias órdenes al mismo estatus en una sola operación transaccional (todo o nada).
 */
@Component({
  selector: 'app-orders-panel-page',
  imports: [FormsModule, RouterLink, DatePipe, DecimalPipe, Spinner],
  templateUrl: './orders-panel-page.html',
  styleUrl: './orders-panel-page.scss',
})
export class OrdersPanelPage implements OnInit {
  private readonly workflow = inject(WorkflowService);
  private readonly loads = inject(LoadsService);
  private readonly warehousesApi = inject(WarehousesService);
  private readonly notifications = inject(NotificationsService);
  private readonly toasts = inject(ToastService);
  private readonly loader = inject(LoadingService);
  private readonly auth = inject(Auth);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  private readonly reload$ = new Subject<void>();
  private readonly selection$ = new Subject<readonly number[]>();

  readonly filters = signal<InboxFilters>({ department: null, search: '', mine: false, page: 1 });
  readonly data = signal<WorkflowInboxResponse | null>(null);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly searchText = signal('');

  // ---------------------------------------------------------------- Estado específico de cada orden
  readonly phaseOf = orderStatusPhase;
  readonly phaseSteps = Array.from({ length: ORDER_PHASE_STEPS }, (_, index) => index + 1);
  /** Filtro por fase sobre la página cargada (null = todas). */
  readonly phaseFilter = signal<OrderPhase | null>(null);
  readonly pageItems = computed<WorkflowInboxItem[]>(() => this.data()?.items ?? []);
  /** Fases presentes en la página con su conteo y el desglose de estatus específicos de cada una. */
  readonly phaseSummary = computed(() => {
    const groups = new Map<OrderPhase, { phase: OrderPhase; label: string; step: number; count: number; statuses: Map<string, number> }>();
    for (const item of this.pageItems()) {
      const info = orderStatusPhase(item.status);
      const group = groups.get(info.phase) ?? { ...info, count: 0, statuses: new Map<string, number>() };
      group.count++;
      group.statuses.set(item.statusLabel, (group.statuses.get(item.statusLabel) ?? 0) + 1);
      groups.set(info.phase, group);
    }
    return [...groups.values()]
      .sort((a, b) => (a.step || 99) - (b.step || 99))
      .map((group) => ({
        ...group,
        detail: [...group.statuses.entries()].map(([label, count]) => `${label}: ${count}`).join(' · '),
      }));
  });
  readonly items = computed<WorkflowInboxItem[]>(() => {
    const phase = this.phaseFilter();
    const items = this.pageItems();
    return phase === null ? items : items.filter((item) => orderStatusPhase(item.status).phase === phase);
  });
  readonly returns = computed<PendingReturnTask[]>(() => this.data()?.pendingReturns ?? []);
  readonly totalPending = computed(() => (this.data()?.departments ?? []).reduce((sum, item) => sum + item.count, 0));
  readonly heading = computed(() => {
    const data = this.data();
    if (!data) return 'Órdenes';
    if (data.isSupervisory) return 'Órdenes de todos los departamentos';
    const mine = data.departments[0];
    return mine ? `Pendientes de ${mine.label}` : 'Órdenes';
  });

  // ---------------------------------------------------------------- Acciones en masa
  /** Estricto: solo Administración, Dirección e IT (el backend aplica la misma política). */
  readonly canBulk = signal(canUseBulkActions(this.auth.getRole()));
  readonly selectedIds = signal<ReadonlySet<number>>(new Set());
  readonly selectedCount = computed(() => this.selectedIds().size);
  readonly selectableItems = computed(() => this.items().filter((item) => item.canAct));
  readonly allPageSelected = computed(() => {
    const selectable = this.selectableItems();
    const selected = this.selectedIds();
    return selectable.length > 0 && selectable.every((item) => selected.has(item.orderId));
  });
  readonly somePageSelected = computed(() => this.selectedCount() > 0 && !this.allPageSelected());

  readonly bulkOptions = signal<BulkTransitionOption[]>([]);
  readonly bulkOptionsLoading = signal(false);
  readonly bulkTarget = signal<number | null>(null);
  readonly bulkReason = signal('');
  readonly bulkConfirming = signal(false);
  readonly bulkSaving = signal(false);
  readonly bulkError = signal<string | null>(null);
  readonly bulkOption = computed(() => this.bulkOptions().find((option) => option.status === this.bulkTarget()) ?? null);
  readonly bulkReasonMissing = computed(() => !!this.bulkOption()?.requiresReason && this.bulkReason().trim().length < 3);
  readonly bulkCanApply = computed(
    () =>
      this.selectedCount() > 0 &&
      !!this.bulkOption() &&
      !this.bulkReasonMissing() &&
      !this.bulkSaving() &&
      !this.bulkOptionsLoading(),
  );

  // Registro de retorno de unidad
  readonly warehouses = signal<WarehouseSummary[]>([]);
  readonly returnTask = signal<PendingReturnTask | null>(null);
  readonly returnWarehouseId = signal<number | null>(null);
  readonly returnNotes = signal('');
  readonly returnSaving = signal(false);
  readonly returnError = signal<string | null>(null);
  readonly returnDeviates = computed(() => {
    const task = this.returnTask();
    const selected = this.returnWarehouseId();
    return !!task?.returnWarehouseId && selected !== null && selected !== task.returnWarehouseId;
  });

  readonly typeLabels = warehouseTypeLabels;
  readonly timeAgo = timeAgo;
  readonly utc = normalizeUtc;
  readonly bulkMax = BULK_MAX_ORDERS;

  ngOnInit(): void {
    this.reload$
      .pipe(
        tap(() => {
          this.loading.set(true);
          this.error.set(null);
        }),
        // switchMap descarta respuestas viejas si el usuario cambia filtros rápido;
        // catchError interno mantiene vivo el flujo para poder reintentar.
        switchMap(() =>
          this.workflow.getInbox(this.filters()).pipe(
            catchError((error: unknown) => {
              this.loading.set(false);
              this.error.set(errorMessage(error));
              return EMPTY;
            }),
          ),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((response) => {
        this.data.set(response);
        this.loading.set(false);
        this.pruneSelection();
        this.openReturnFromQuery();
      });

    // Destinos comunes de la selección: los resuelve el backend con la misma regla que la transición.
    this.selection$
      .pipe(
        tap((ids) => this.bulkOptionsLoading.set(ids.length > 0)),
        debounceTime(250),
        switchMap((ids) =>
          ids.length === 0
            ? of<BulkTransitionOption[]>([])
            : this.workflow.getBulkOptions(ids).pipe(
                map((response) => response.options),
                catchError((error: unknown) => {
                  this.bulkError.set(errorMessage(error));
                  return of<BulkTransitionOption[]>([]);
                }),
              ),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((options) => {
        this.bulkOptionsLoading.set(false);
        this.bulkOptions.set(options);
        if (!options.some((option) => option.status === this.bulkTarget())) {
          this.bulkTarget.set(null);
        }
      });

    // Cuando llega una tarea nueva en tiempo real, el panel se actualiza solo.
    this.notifications.incoming$
      .pipe(debounceTime(600), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.reload$.next());

    this.route.queryParamMap
      .pipe(
        filter((params) => params.has('load')),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(() => this.openReturnFromQuery());

    this.reload();
  }

  reload(): void {
    this.reload$.next();
  }

  /** Activa/desactiva el filtro de fase; la selección en masa se limpia para no actuar sobre filas ocultas. */
  togglePhase(phase: OrderPhase): void {
    this.phaseFilter.update((current) => (current === phase ? null : phase));
    this.clearSelection();
  }

  setDepartment(department: string | null): void {
    this.filters.update((current) => ({ ...current, department, page: 1 }));
    this.reload();
  }

  toggleMine(mine: boolean): void {
    this.filters.update((current) => ({ ...current, mine, page: 1 }));
    this.reload();
  }

  search(): void {
    this.filters.update((current) => ({ ...current, search: this.searchText(), page: 1 }));
    this.reload();
  }

  goToPage(page: number): void {
    const totalPages = this.data()?.totalPages ?? 1;
    if (page < 1 || page > totalPages) return;
    this.filters.update((current) => ({ ...current, page }));
    this.reload();
  }

  open(item: WorkflowInboxItem): void {
    void this.router.navigate(['/orders', item.orderId]);
  }

  ageClass(item: WorkflowInboxItem): string {
    const hours = hoursSince(item.stageEnteredAtUtc);
    if (hours >= 24) return 'age age--late';
    if (hours >= 8) return 'age age--warn';
    return 'age';
  }

  // ---------------------------------------------------------------- Selección y acciones en masa
  isSelected(orderId: number): boolean {
    return this.selectedIds().has(orderId);
  }

  toggleSelected(item: WorkflowInboxItem, checked: boolean): void {
    if (!this.canBulk() || !item.canAct) return;
    const next = new Set(this.selectedIds());
    if (checked) {
      if (next.size >= BULK_MAX_ORDERS) {
        this.bulkError.set(`Puedes seleccionar como máximo ${BULK_MAX_ORDERS} órdenes por acción.`);
        return;
      }
      next.add(item.orderId);
    } else {
      next.delete(item.orderId);
    }
    this.setSelection(next);
  }

  togglePage(checked: boolean): void {
    if (!this.canBulk()) return;
    const next = new Set(this.selectedIds());
    for (const item of this.selectableItems()) {
      if (checked && next.size < BULK_MAX_ORDERS) next.add(item.orderId);
      if (!checked) next.delete(item.orderId);
    }
    this.setSelection(next);
  }

  clearSelection(): void {
    this.setSelection(new Set());
    this.bulkTarget.set(null);
    this.bulkReason.set('');
  }

  setBulkTarget(status: number | null): void {
    this.bulkTarget.set(status);
    this.bulkConfirming.set(false);
    this.bulkError.set(null);
  }

  requestBulkApply(): void {
    if (!this.bulkCanApply()) return;
    this.bulkError.set(null);
    this.bulkConfirming.set(true);
  }

  cancelBulkApply(): void {
    this.bulkConfirming.set(false);
  }

  confirmBulkApply(): void {
    const option = this.bulkOption();
    const ids = [...this.selectedIds()];
    if (!this.canBulk() || !option || ids.length === 0 || this.bulkReasonMissing() || this.bulkSaving()) return;

    this.bulkSaving.set(true);
    this.bulkError.set(null);

    this.loader
      .track(
        this.workflow.bulkTransition({
          orderIds: ids,
          targetStatus: option.status,
          reason: this.bulkReason().trim() || null,
        }),
        `Moviendo ${ids.length} ${ids.length === 1 ? 'orden' : 'órdenes'}…`,
      )
      .subscribe({
        next: (result) => {
          this.bulkSaving.set(false);
          this.bulkConfirming.set(false);
          this.toasts.success(
            `${result.updated} ${result.updated === 1 ? 'orden pasó' : 'órdenes pasaron'} a «${option.statusLabel}».`,
            'Acción en masa aplicada',
          );
          this.clearSelection();
          this.reload();
        },
        error: (error: unknown) => {
          this.bulkSaving.set(false);
          this.bulkConfirming.set(false);
          this.bulkError.set(errorMessage(error));
        },
      });
  }

  private setSelection(next: ReadonlySet<number>): void {
    this.selectedIds.set(next);
    this.bulkConfirming.set(false);
    this.bulkError.set(null);
    this.selection$.next([...next]);
  }

  /** Tras recargar, solo siguen seleccionadas las órdenes visibles y accionables (nada oculto se mueve). */
  private pruneSelection(): void {
    const current = this.selectedIds();
    if (current.size === 0) return;
    const visible = new Set(this.selectableItems().map((item) => item.orderId));
    const next = new Set([...current].filter((id) => visible.has(id)));
    if (next.size !== current.size) this.setSelection(next);
  }

  // ---------------------------------------------------------------- Retorno de unidad
  startReturn(task: PendingReturnTask): void {
    this.returnTask.set(task);
    this.returnWarehouseId.set(task.returnWarehouseId);
    this.returnNotes.set('');
    this.returnError.set(null);

    if (this.warehouses().length === 0) {
      this.warehousesApi.getAll().subscribe({
        next: (list) => this.warehouses.set(list),
        error: (error: unknown) => this.returnError.set(errorMessage(error)),
      });
    }
  }

  cancelReturn(): void {
    this.returnTask.set(null);
    if (this.route.snapshot.queryParamMap.has('load')) {
      void this.router.navigate([], { queryParams: { load: null }, queryParamsHandling: 'merge' });
    }
  }

  confirmReturn(): void {
    const task = this.returnTask();
    const warehouseId = this.returnWarehouseId();

    if (!task || warehouseId === null) {
      this.returnError.set('Selecciona la sucursal o almacén al que llegó la unidad.');
      return;
    }

    if (this.returnDeviates() && this.returnNotes().trim().length < 5) {
      this.returnError.set('La unidad llegó a un destino distinto al planeado: explica el motivo.');
      return;
    }

    this.returnSaving.set(true);
    this.returnError.set(null);

    this.loads
      .registerReturn(task.loadId, { returnWarehouseId: warehouseId, notes: this.returnNotes().trim() || null })
      .subscribe({
        next: () => {
          this.returnSaving.set(false);
          this.toasts.success(`La unidad ${task.vehicleName} quedó disponible.`, 'Retorno registrado');
          this.cancelReturn();
          this.reload();
        },
        error: (error: unknown) => {
          this.returnSaving.set(false);
          this.returnError.set(errorMessage(error));
        },
      });
  }

  private openReturnFromQuery(): void {
    const loadId = Number(this.route.snapshot.queryParamMap.get('load'));
    if (!loadId || this.returnTask()?.loadId === loadId) return;
    const task = this.returns().find((item) => item.loadId === loadId);
    if (task) this.startReturn(task);
  }
}
