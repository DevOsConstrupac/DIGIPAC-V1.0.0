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
import { readDeviceLocation } from '../../core/services/delivery-evidence';
import { ReturnChecklist, ReturnChecklistItem, ReturnVehicleRequest } from '../../core/models/loads.model';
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

  // ---- Estado de cada orden
  readonly phaseOf = orderStatusPhase;
  readonly phaseSteps = Array.from({ length: ORDER_PHASE_STEPS }, (_, index) => index + 1);
  readonly phaseFilter = signal<OrderPhase | null>(null);
  readonly pageItems = computed<WorkflowInboxItem[]>(() => this.data()?.items ?? []);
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

  // ---- Acciones en masa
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

  readonly warehouses = signal<WarehouseSummary[]>([]);
  readonly returnTask = signal<PendingReturnTask | null>(null);
  readonly returnWarehouseId = signal<number | null>(null);
  readonly returnNotes = signal('');
  readonly returnSaving = signal(false);
  readonly returnError = signal<string | null>(null);
  // Etapa 4: cierre previo y validación GPS del retorno.
  readonly returnCapture = signal<{ latitude: number; longitude: number; accuracyMeters: number; capturedAt: string } | null>(null);
  readonly locating = signal(false);
  readonly checklist = signal<ReturnChecklist | null>(null);
  readonly checklistLoading = signal(false);
  readonly declaredReturns = signal<ReadonlySet<number>>(new Set());
  readonly undeliveredNotes = signal('');
  readonly overrideReason = signal('');
  /** Paradas y material se revisan al momento; el GPS lo califica la API. */
  readonly stopsConfirmed = computed(() => (this.checklist()?.onBoardOrders ?? []).every((o) => this.declaredReturns().has(o.orderId)));
  readonly materialDeclared = computed(() => !this.checklist()?.undeliveredNotesRequired || this.undeliveredNotes().trim().length >= 10);
  readonly checklistItems = computed<ReturnChecklistItem[]>(() => (this.checklist()?.items ?? []).map((item) =>
    item.code === 'stops' ? { ...item, passed: this.stopsConfirmed() }
      : item.code === 'undelivered' ? { ...item, passed: this.materialDeclared() } : item));
  readonly returnCanConfirm = computed(() => {
    const checklist = this.checklist();
    if (!checklist || this.checklistLoading() || this.locating()) return false;
    const gpsOk = !checklist.requiresOverride || (checklist.canOverride && this.overrideReason().trim().length >= 10);
    return this.stopsConfirmed() && this.materialDeclared() && gpsOk;
  });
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
        // switchMap descarta respuestas viejas si se cambian filtros rápido; el catchError interno mantiene vivo el flujo.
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

    // Los destinos comunes los resuelve el backend con la misma regla que la transición.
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

  /** La selección se limpia para no actuar sobre filas ocultas. */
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

  // ---- Selección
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

  /** Tras recargar solo siguen seleccionadas las órdenes visibles y accionables. */
  private pruneSelection(): void {
    const current = this.selectedIds();
    if (current.size === 0) return;
    const visible = new Set(this.selectableItems().map((item) => item.orderId));
    const next = new Set([...current].filter((id) => visible.has(id)));
    if (next.size !== current.size) this.setSelection(next);
  }

  // ---- Retorno de unidad
  startReturn(task: PendingReturnTask): void {
    this.returnTask.set(task);
    this.returnWarehouseId.set(task.returnWarehouseId);
    this.returnNotes.set('');
    this.returnError.set(null);
    this.checklist.set(null);
    this.declaredReturns.set(new Set());
    this.undeliveredNotes.set('');
    this.overrideReason.set('');
    void this.locateAndCheck();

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

  /** Lee la ubicación del dispositivo (si la da) y recalcula el cierre previo. */
  async locateAndCheck(): Promise<void> {
    this.locating.set(true);
    const coords = await readDeviceLocation();
    this.returnCapture.set(coords
      ? { latitude: coords.latitude, longitude: coords.longitude, accuracyMeters: coords.accuracy, capturedAt: new Date().toISOString() }
      : null);
    this.locating.set(false);
    this.refreshChecklist();
  }

  setReturnWarehouse(id: number | null): void {
    this.returnWarehouseId.set(id);
    this.refreshChecklist();
  }

  toggleDeclared(orderId: number, checked: boolean): void {
    const next = new Set(this.declaredReturns());
    if (checked) next.add(orderId); else next.delete(orderId);
    this.declaredReturns.set(next);
  }

  refreshChecklist(): void {
    const task = this.returnTask();
    if (!task || this.returnWarehouseId() === null) return;
    this.checklistLoading.set(true);
    this.loads.returnChecklist(task.loadId, this.returnRequest()).subscribe({
      next: (checklist) => {
        this.checklistLoading.set(false);
        this.checklist.set(checklist);
      },
      error: (error: unknown) => {
        this.checklistLoading.set(false);
        this.returnError.set(errorMessage(error));
      },
    });
  }

  private returnRequest(): ReturnVehicleRequest {
    const capture = this.returnCapture();
    return {
      returnWarehouseId: this.returnWarehouseId(),
      notes: this.returnNotes().trim() || null,
      returnLatitude: capture ? Number(capture.latitude.toFixed(6)) : null,
      returnLongitude: capture ? Number(capture.longitude.toFixed(6)) : null,
      accuracyMeters: capture ? Math.round(capture.accuracyMeters * 100) / 100 : null,
      capturedAt: capture?.capturedAt ?? null,
      undeliveredNotes: this.undeliveredNotes().trim() || null,
      declaredReturnOrderIds: [...this.declaredReturns()],
      overrideReason: this.checklist()?.requiresOverride ? this.overrideReason().trim() || null : null,
    };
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

    if (!this.returnCanConfirm()) {
      this.returnError.set(this.checklist()?.requiresOverride && !this.checklist()?.canOverride
        ? 'La ubicación no valida la llegada: solo el supervisor puede autorizar este retorno, con motivo.'
        : 'Completa el cierre previo: confirma los pedidos a bordo, declara el material y, si aplica, el motivo de la autorización.');
      return;
    }

    const overridden = !!this.checklist()?.requiresOverride;
    this.returnSaving.set(true);
    this.returnError.set(null);

    this.loads
      .registerReturn(task.loadId, this.returnRequest())
      .subscribe({
        next: () => {
          this.returnSaving.set(false);
          if (overridden) {
            this.toasts.warning(`La unidad ${task.vehicleName} quedó disponible; se levantó una incidencia para revisión.`, 'Retorno autorizado');
          } else {
            this.toasts.success(`La unidad ${task.vehicleName} quedó disponible.`, 'Retorno registrado');
          }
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
