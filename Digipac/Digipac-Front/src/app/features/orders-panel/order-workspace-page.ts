import { DatePipe, DecimalPipe } from '@angular/common';
import { localDateIso } from '../../shared/dates';
import { OrderStatus } from '../../core/models/order-status';
import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { EMPTY, catchError, filter, map, switchMap, tap } from 'rxjs';
import { errorMessage } from '../../core/errors/app-error';
import { DeliveryEvidence, EvidenceType, evidenceTypeLabels } from '../../core/models/delivery-evidence.model';
import { LoadRoute, loadStatusLabels } from '../../core/models/loads.model';
import { warehouseTypeLabels } from '../../core/models/warehouses.model';
import { OrderWorkDetail, WorkflowAction } from '../../core/models/workflow.model';
import { Auth } from '../../core/services/auth';
import { DeliveryEvidenceService, readDeviceLocation } from '../../core/services/delivery-evidence';
import { LoadsService } from '../../core/services/loads';
import { NotificationsService } from '../../core/services/notifications';
import { OrdersService } from '../../core/services/orders';
import { ToastService } from '../../core/services/toast';
import { WorkflowService } from '../../core/services/workflow';
import { normalizeUtc, timeAgo } from '../../shared/time-ago';
import { RouteMap } from '../../shared/route-map/route-map';
import { VehiclePosition } from '../../core/models/telemetry.model';
import { TelemetryService } from '../../core/services/telemetry';

/** Mismo conjunto que OrdersController.EditableStatuses. */
const EDITABLE_STATUSES = new Set<number>([
  OrderStatus.Created, OrderStatus.PendingValidation, OrderStatus.Planned, OrderStatus.InPreparation,
  OrderStatus.Assigned, OrderStatus.Rescheduled, OrderStatus.Returned, OrderStatus.Validated,
  OrderStatus.PendingInventoryValidation, OrderStatus.InventoryValidated,
  OrderStatus.PendingLogisticsValidation, OrderStatus.LogisticsValidated, OrderStatus.PendingRouting,
]);

const EVIDENCE_STATUSES = new Set<number>([
  OrderStatus.InTransit, OrderStatus.ClientValidated, OrderStatus.Delivered, OrderStatus.Finished,
]);
const MAX_PHOTO_BYTES = 10 * 1024 * 1024;

interface EditForm {
  customer: string;
  weight: number;
  deliveryAddress: string;
  sector: string;
  scheduledDate: string;
}

@Component({
  selector: 'app-order-workspace-page',
  imports: [FormsModule, RouterLink, DatePipe, DecimalPipe, RouteMap],
  templateUrl: './order-workspace-page.html',
  styleUrl: './order-workspace-page.scss',
})
export class OrderWorkspacePage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly workflow = inject(WorkflowService);
  private readonly ordersApi = inject(OrdersService);
  private readonly evidenceApi = inject(DeliveryEvidenceService);
  private readonly loadsApi = inject(LoadsService);
  private readonly notifications = inject(NotificationsService);
  private readonly telemetry = inject(TelemetryService);
  private readonly toasts = inject(ToastService);
  private readonly auth = inject(Auth);
  private readonly destroyRef = inject(DestroyRef);

  readonly orderId = signal(0);
  readonly detail = signal<OrderWorkDetail | null>(null);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly busy = signal(false);
  readonly actionError = signal<string | null>(null);

  readonly pendingAction = signal<WorkflowAction | null>(null);
  readonly reason = signal('');
  readonly comments = signal('');
  readonly partialWeight = signal<number | null>(null);
  readonly partialDate = signal('');

  readonly evidences = signal<DeliveryEvidence[]>([]);
  readonly previews = signal<Record<number, string>>({});
  readonly uploading = signal(false);
  readonly evidenceComment = signal('');
  readonly evidenceType = signal<EvidenceType>('Delivery');
  readonly evidenceTypes = Object.keys(evidenceTypeLabels) as EvidenceType[];
  /** Parcial: evidencias antiguas pueden traer un tipo fuera de la lista y se muestran tal cual. */
  readonly evidenceTypeLabels: Partial<Record<string, string>> = evidenceTypeLabels;
  readonly waiverReason = signal('');

  readonly loadRoute = signal<LoadRoute | null>(null);

  readonly editing = signal(false);
  readonly editForm = signal<EditForm>({ customer: '', weight: 0, deliveryAddress: '', sector: '', scheduledDate: '' });

  readonly stage = computed(() => this.detail()?.stage ?? null);
  readonly department = computed(() => this.stage()?.department ?? null);
  readonly isMine = computed(() => {
    const detail = this.detail();
    return !!detail?.assignedToUserId && detail.assignedToUserId === this.currentUserId();
  });
  readonly canEdit = computed(() => {
    const detail = this.detail();
    const dept = this.department();
    return !!detail?.canAct && EDITABLE_STATUSES.has(detail.order.status) && (dept === 'Sales' || dept === 'Logistics');
  });
  readonly showEvidence = computed(() => {
    const status = this.detail()?.order.status;
    return (status !== undefined && EVIDENCE_STATUSES.has(status)) || (this.detail()?.evidenceCount ?? 0) > 0;
  });
  readonly canUploadEvidence = computed(
    () => !!this.detail()?.canAct && this.detail()?.order.status === OrderStatus.InTransit,
  );
  /** Etapa 3: la API dice si la entrega ya cumple (foto «Entrega», recogida en sucursal o autorización del supervisor). */
  readonly needsEvidence = computed(() => {
    const evidence = this.detail()?.evidence;
    return evidence ? !evidence.satisfied : (this.detail()?.evidenceSinceStageCount ?? 0) === 0;
  });
  readonly canWaiveEvidence = computed(() => {
    const detail = this.detail();
    return this.auth.getRole() === 'Supervisor' && !!detail?.evidence?.required && this.needsEvidence() &&
      (detail.order.status === OrderStatus.InTransit || detail.order.status === OrderStatus.ClientValidated);
  });
  readonly vehiclePosition = signal<VehiclePosition | null>(null);

  readonly typeLabels = warehouseTypeLabels;
  readonly loadLabels = loadStatusLabels;
  readonly timeAgo = timeAgo;
  readonly utc = normalizeUtc;
  // Fecha local: toISOString daría el día siguiente después de las 18:00 en UTC-6.
  readonly today = localDateIso();

  ngOnInit(): void {
    this.notifications.vehiclePositions$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((position) => {
        if (position.vehicleId === this.loadRoute()?.vehicleId) {
          this.vehiclePosition.set({ ...position, isStale: false });
        }
      });

    this.route.paramMap
      .pipe(
        map((params) => Number(params.get('id'))),
        filter((id) => Number.isInteger(id) && id > 0),
        tap((id) => {
          this.orderId.set(id);
          this.loading.set(true);
          this.error.set(null);
        }),
        switchMap((id) =>
          this.workflow.getDetail(id).pipe(
            catchError((error: unknown) => {
              this.loading.set(false);
              this.error.set(errorMessage(error));
              return EMPTY;
            }),
          ),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((detail) => {
        this.applyDetail(detail);
        void this.notifications.dismissEntity('DeliveryOrder', detail.order.id);
      });

    this.notifications.incoming$
      .pipe(
        filter((item) => item.entityType === 'DeliveryOrder' && item.entityId === this.orderId()),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((item) => {
        this.reload();
        void this.notifications.dismissEntity(item.entityType, item.entityId);
      });

    this.destroyRef.onDestroy(() => Object.values(this.previews()).forEach((url) => URL.revokeObjectURL(url)));
  }

  reload(): void {
    const id = this.orderId();
    if (!id) return;
    this.workflow.getDetail(id).subscribe({
      next: (detail) => this.applyDetail(detail),
      error: (error: unknown) => this.error.set(errorMessage(error)),
    });
  }

  // ---- Tomar / liberar tarea
  claim(): void {
    this.run(this.workflow.claim(this.orderId()), 'Tomaste la tarea. Tus compañeros verán que la estás atendiendo.');
  }

  release(): void {
    this.run(this.workflow.release(this.orderId()), 'Liberaste la tarea para tu departamento.');
  }

  // ---- Acciones del flujo
  choose(action: WorkflowAction): void {
    this.actionError.set(null);

    if (action.kind === 'Navigate' && action.navigateTo) {
      void this.router.navigateByUrl(action.navigateTo);
      return;
    }

    if ((action.kind === 'Deliver' || action.kind === 'Partial') && this.needsEvidence()) {
      this.actionError.set('Antes de registrar la entrega (completa o parcial) sube al menos una foto de tipo «Entrega», o pide al supervisor que autorice cerrarla sin foto.');
      return;
    }

    this.reason.set('');
    this.comments.set('');
    this.partialWeight.set(null);
    this.partialDate.set('');
    this.pendingAction.set(action);
  }

  cancelAction(): void {
    this.pendingAction.set(null);
    this.actionError.set(null);
  }

  confirmAction(): void {
    const action = this.pendingAction();
    const detail = this.detail();
    if (!action || !detail) return;

    const reason = this.reason().trim();

    if (action.requiresReason && reason.length < 3) {
      this.actionError.set('Escribe el motivo (mínimo 3 caracteres).');
      return;
    }

    if (action.kind === 'Partial') {
      const weight = this.partialWeight();
      if (!weight || weight <= 0 || weight >= detail.pendingWeight) {
        this.actionError.set(`El peso entregado debe ser mayor a 0 y menor a ${detail.pendingWeight} kg.`);
        return;
      }
      if (!this.partialDate() || this.partialDate() < this.today) {
        this.actionError.set('Indica una nueva fecha de entrega a partir de hoy.');
        return;
      }
    }

    const previousDepartment = detail.stage?.departmentLabel;
    this.busy.set(true);
    this.actionError.set(null);

    this.workflow
      .execute(detail.order.id, action.code, {
        reason: reason || null,
        comments: this.comments().trim() || null,
        deliveredWeight: action.kind === 'Partial' ? this.partialWeight() : null,
        rescheduledDate: action.kind === 'Partial' ? this.partialDate() : null,
        rowVersion: detail.rowVersion,
      })
      .subscribe({
        next: (updated) => {
          this.busy.set(false);
          this.pendingAction.set(null);
          this.applyDetail(updated);

          const next = updated.stage;
          this.toasts.success(
            next
              ? `Tarea de ${previousDepartment} completada. El pedido ahora está con ${next.departmentLabel}.`
              : `El pedido quedó ${updated.statusLabel.toLowerCase()}.`,
            'Tarea completada',
          );

          if (!updated.canAct) {
            void this.router.navigate(['/orders']);
          }
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.actionError.set(errorMessage(error));
          if (this.isConflict(error)) this.reload();
        },
      });
  }

  // ---- Corrección de datos
  startEdit(): void {
    const order = this.detail()?.order;
    if (!order) return;
    this.editForm.set({
      customer: order.customer,
      weight: order.weight,
      deliveryAddress: order.deliveryAddress,
      sector: order.sector,
      scheduledDate: order.scheduledDate?.slice(0, 10) ?? '',
    });
    this.editing.set(true);
  }

  patchEdit<K extends keyof EditForm>(key: K, value: EditForm[K]): void {
    this.editForm.update((form) => ({ ...form, [key]: value }));
  }

  saveEdit(): void {
    const form = this.editForm();
    if (!form.customer.trim() || !form.deliveryAddress.trim() || !form.sector.trim() || !(form.weight > 0)) {
      this.actionError.set('Completa cliente, dirección, sector y un peso mayor a cero.');
      return;
    }

    this.busy.set(true);
    this.ordersApi
      .update(this.orderId(), {
        customer: form.customer.trim(),
        weight: Number(form.weight),
        deliveryAddress: form.deliveryAddress.trim(),
        sector: form.sector.trim(),
        scheduledDate: form.scheduledDate || null,
        // Versión con la que se mostró el pedido: si alguien lo cambió entretanto, la API responde 409.
        rowVersion: this.detail()?.rowVersion ?? '',
      })
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.editing.set(false);
          this.toasts.success('Datos del pedido actualizados.');
          this.reload();
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.actionError.set(errorMessage(error));
        },
      });
  }

  // ---- Evidencias
  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (!file) return;

    if (!['image/jpeg', 'image/png', 'image/webp'].includes(file.type)) {
      this.actionError.set('Solo se permiten fotografías JPG, PNG o WEBP.');
      return;
    }

    if (file.size > MAX_PHOTO_BYTES) {
      this.actionError.set('La fotografía no puede superar 10 MB.');
      return;
    }

    this.uploading.set(true);
    this.actionError.set(null);
    void this.uploadWithCapture(file);
  }

  /** Sube la foto con la posición del dispositivo (si la da) y la hora de captura. */
  private async uploadWithCapture(file: File): Promise<void> {
    const coords = await readDeviceLocation();
    const now = Date.now();
    // La cámara pone lastModified = momento de la toma; un archivo viejo de la galería se marca con la hora de subida.
    const taken = file.lastModified && file.lastModified <= now && now - file.lastModified < 7 * 86_400_000 ? file.lastModified : now;
    const capture = {
      latitude: coords?.latitude ?? null,
      longitude: coords?.longitude ?? null,
      accuracyMeters: coords?.accuracy ?? null,
      capturedAt: new Date(taken).toISOString(),
    };

    this.evidenceApi.upload(this.orderId(), file, this.evidenceComment().trim(), this.evidenceType(), capture).subscribe({
      next: () => {
        this.uploading.set(false);
        this.evidenceComment.set('');
        this.toasts.success(coords ? 'Evidencia guardada con ubicación.' : 'Evidencia guardada (sin ubicación del dispositivo).');
        this.reload();
      },
      error: (error: unknown) => {
        this.uploading.set(false);
        this.actionError.set(errorMessage(error));
      },
    });
  }

  /** Supervisor: autoriza cerrar esta entrega sin foto; el motivo queda en una incidencia para revisión. */
  waiveEvidence(): void {
    const reason = this.waiverReason().trim();
    if (reason.length < 10) {
      this.actionError.set('Explica por qué no hay foto (mínimo 10 caracteres).');
      return;
    }

    this.busy.set(true);
    this.actionError.set(null);
    this.evidenceApi.waive(this.orderId(), reason).subscribe({
      next: (waiver) => {
        this.busy.set(false);
        this.waiverReason.set('');
        this.toasts.warning(`Entrega sin foto autorizada. Se levantó la incidencia ${waiver.folio} para revisión.`);
        this.reload();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.actionError.set(errorMessage(error));
      },
    });
  }

  // ---- Internos
  private applyDetail(detail: OrderWorkDetail): void {
    this.detail.set(detail);
    this.loading.set(false);
    this.error.set(null);

    if (this.showEvidence()) {
      this.loadEvidence();
    }

    if (detail.load) {
      this.loadsApi.getRoute(detail.load.loadId).subscribe({
        next: (route) => {
          this.loadRoute.set(route);
          this.loadVehiclePosition(route.vehicleId);
        },
        error: () => this.loadRoute.set(null),
      });
    } else {
      this.loadRoute.set(null);
      this.vehiclePosition.set(null);
    }
  }

  private loadVehiclePosition(vehicleId: number): void {
    this.telemetry.getLatest(12).subscribe({
      next: (positions) => this.vehiclePosition.set(positions.find((item) => item.vehicleId === vehicleId) ?? null),
      error: () => this.vehiclePosition.set(null),
    });
  }

  private loadEvidence(): void {
    this.evidenceApi.getAll(this.orderId()).subscribe({
      next: (items) => {
        this.evidences.set(items);
        const known = this.previews();
        items
          .filter((item) => !known[item.id])
          .forEach((item) =>
            this.evidenceApi.download(this.orderId(), item.id).subscribe({
              next: (blob) => this.previews.update((current) => ({ ...current, [item.id]: URL.createObjectURL(blob) })),
              error: () => undefined,
            }),
          );
      },
      error: () => this.evidences.set([]),
    });
  }

  private run(request: ReturnType<WorkflowService['claim']>, success: string): void {
    this.busy.set(true);
    this.actionError.set(null);
    request.subscribe({
      next: (detail) => {
        this.busy.set(false);
        this.applyDetail(detail);
        this.toasts.success(success);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.actionError.set(errorMessage(error));
      },
    });
  }

  private currentUserId(): string | null {
    const token = this.auth.getToken();
    if (!token) return null;
    try {
      const payload = JSON.parse(atob(token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/'))) as Record<string, unknown>;
      return typeof payload['sub'] === 'string' ? payload['sub'] : null;
    } catch {
      return null;
    }
  }

  private isConflict(error: unknown): boolean {
    return typeof error === 'object' && error !== null && (error as { status?: number }).status === 409;
  }
}
