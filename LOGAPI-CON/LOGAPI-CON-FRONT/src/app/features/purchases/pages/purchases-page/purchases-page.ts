import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { toAppError } from '../../../../core/errors/app-error';
import { Material } from '../../../../core/models/inventory.model';
import {
  PurchaseAction,
  PurchaseDashboard,
  PurchaseOrder,
  PurchaseOrderStatus,
  purchaseOrderStatusLabels,
} from '../../../../core/models/purchases.model';
import { SupplierSummary } from '../../../../core/models/suppliers.model';
import { WarehouseSummary } from '../../../../core/models/warehouses.model';
import { InventoryService } from '../../../../core/services/inventory';
import { PurchasesService } from '../../../../core/services/purchases';
import { SuppliersService } from '../../../../core/services/suppliers';
import { ToastService } from '../../../../core/services/toast';
import { WarehousesService } from '../../../../core/services/warehouses';
import { MaterialPicker } from '../../../../shared/material-picker/material-picker';
import { UtcDatePipe } from '../../../../shared/utc-date.pipe';

type Tone = 'success' | 'warning' | 'danger' | 'info' | 'neutral';

interface DraftLine {
  materialId: number;
  label: string;
  unitOfMeasure: string;
  quantity: number;
  unitCost: number;
}

interface RequestDraft {
  destinationWarehouseId: number | null;
  supplierId: number | null;
  notes: string;
  lines: DraftLine[];
}

const STATUS_TONES: Record<PurchaseOrderStatus, Tone> = {
  Draft: 'neutral',
  PendingApproval: 'warning',
  Approved: 'info',
  PartiallyReceived: 'info',
  Received: 'success',
  Cancelled: 'danger',
};

const emptyDraft = (): RequestDraft => ({ destinationWarehouseId: null, supplierId: null, notes: '', lines: [] });

/**
 * Compras: solicitudes (SOL-…) → vinculación de proveedor → orden de compra (OC-…) → aprobación →
 * recepción parcial o total. Todo el estado vive en signals: la app es *zoneless*, y mutar propiedades
 * simples dentro de `subscribe` no repintaba la vista hasta el siguiente clic (la pantalla "se congelaba").
 */
@Component({
  selector: 'app-purchases-page',
  imports: [FormsModule, RouterLink, CurrencyPipe, DecimalPipe, UtcDatePipe, MaterialPicker],
  templateUrl: './purchases-page.html',
  styleUrl: './purchases-page.scss',
})
export class PurchasesPage implements OnInit {
  private readonly purchases = inject(PurchasesService);
  private readonly suppliersService = inject(SuppliersService);
  private readonly warehousesService = inject(WarehousesService);
  private readonly inventory = inject(InventoryService);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  readonly statusLabels = purchaseOrderStatusLabels;
  readonly statusOptions = Object.keys(purchaseOrderStatusLabels) as PurchaseOrderStatus[];

  readonly dashboard = signal<PurchaseDashboard | null>(null);
  readonly orders = signal<PurchaseOrder[]>([]);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly statusFilter = signal<PurchaseOrderStatus | ''>('');

  readonly suppliers = signal<SupplierSummary[]>([]);
  readonly warehouses = signal<WarehouseSummary[]>([]);
  readonly materials = signal<Material[]>([]);

  readonly selected = signal<PurchaseOrder | null>(null);
  readonly busy = signal(false);
  readonly supplierChoice = signal<number | null>(null);
  /** Cantidades a recibir por línea (lineId → cantidad). */
  readonly receiveQuantities = signal<Record<number, number>>({});
  readonly cancelReason = signal<string | null>(null);

  readonly showRequestForm = signal(false);
  readonly draft = signal<RequestDraft>(emptyDraft());

  readonly activeSuppliers = computed(() => this.suppliers().filter((supplier) => supplier.isActive));
  readonly draftTotal = computed(() => this.draft().lines.reduce((sum, line) => sum + line.quantity * line.unitCost, 0));

  ngOnInit(): void {
    this.load();
    this.suppliersService.getAll().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (list) => this.suppliers.set(list),
      error: () => this.suppliers.set([]),
    });
    this.warehousesService.getAll().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (list) => this.warehouses.set(list),
      error: () => this.warehouses.set([]),
    });
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);

    this.purchases.getDashboard().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (dashboard) => this.dashboard.set(dashboard),
      error: (error: unknown) => this.error.set(toAppError(error).message),
    });

    this.purchases.getAll(this.statusFilter() || null).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (orders) => {
        this.orders.set(orders);
        this.loading.set(false);
        const current = this.selected();
        if (current) {
          this.selected.set(orders.find((order) => order.id === current.id) ?? current);
        }
      },
      error: (error: unknown) => {
        this.error.set(toAppError(error).message);
        this.loading.set(false);
      },
    });
  }

  setStatusFilter(status: PurchaseOrderStatus | ''): void {
    this.statusFilter.set(status);
    this.load();
  }

  tone(status: PurchaseOrderStatus | string): Tone {
    return STATUS_TONES[status as PurchaseOrderStatus] ?? 'neutral';
  }

  label(status: PurchaseOrderStatus | string): string {
    return purchaseOrderStatusLabels[status as PurchaseOrderStatus] ?? status;
  }

  can(order: PurchaseOrder, action: PurchaseAction): boolean {
    return order.availableActions?.includes(action) ?? false;
  }

  // ------------------------------------------------------------ Detalle
  select(order: PurchaseOrder): void {
    this.selected.set(order);
    this.supplierChoice.set(order.supplierId);
    this.cancelReason.set(null);
    this.receiveQuantities.set(Object.fromEntries(order.lines.map((line) => [line.id, line.pendingQuantity])));
  }

  closeDetail(): void {
    this.selected.set(null);
    this.cancelReason.set(null);
  }

  receiveQuantity(lineId: number): number {
    return this.receiveQuantities()[lineId] ?? 0;
  }

  setReceiveQuantity(lineId: number, value: number | string | null): void {
    const quantity = Number(value);
    this.receiveQuantities.update((current) => ({ ...current, [lineId]: Number.isFinite(quantity) ? quantity : 0 }));
  }

  linkSupplier(): void {
    const order = this.selected();
    const supplierId = this.supplierChoice();
    if (!order || !supplierId) {
      this.toasts.warning('Selecciona un proveedor.');
      return;
    }
    this.run(this.purchases.linkSupplier(order.id, supplierId), 'Proveedor vinculado.');
  }

  convert(): void {
    const order = this.selected();
    if (order) this.run(this.purchases.convertToOrder(order.id), `${order.folio} se convirtió en orden de compra.`);
  }

  approve(): void {
    const order = this.selected();
    if (order) this.run(this.purchases.approve(order.id), `${order.folio} aprobada.`);
  }

  /** Recibe solo las líneas con cantidad > 0 (recepción parcial). */
  receive(): void {
    const order = this.selected();
    if (!order) return;

    const quantities = this.receiveQuantities();
    const lines = order.lines
      .map((line) => ({ lineId: line.id, quantity: quantities[line.id] ?? 0, pending: line.pendingQuantity, number: line.lineNumber }))
      .filter((line) => line.quantity > 0);

    if (lines.length === 0) {
      this.toasts.warning('Indica al menos una cantidad a recibir.');
      return;
    }

    const excess = lines.find((line) => line.quantity > line.pending);
    if (excess) {
      this.toasts.warning(`La línea ${excess.number} solo tiene ${excess.pending} pendientes.`);
      return;
    }

    this.run(
      this.purchases.receive(order.id, { lines: lines.map(({ lineId, quantity }) => ({ lineId, quantity })) }),
      'Recepción registrada en el almacén.',
    );
  }

  beginCancel(): void {
    this.cancelReason.set('');
  }

  confirmCancel(): void {
    const order = this.selected();
    const reason = this.cancelReason()?.trim() ?? '';
    if (!order) return;
    if (reason.length < 5) {
      this.toasts.warning('Indica el motivo de la cancelación (al menos 5 caracteres).');
      return;
    }
    this.run(this.purchases.cancel(order.id, reason), `${order.folio} cancelada.`);
  }

  // ------------------------------------------------------------ Nueva solicitud
  openRequestForm(): void {
    this.draft.set({ ...emptyDraft(), destinationWarehouseId: this.warehouses()[0]?.id ?? null });
    this.showRequestForm.set(true);
    if (this.materials().length === 0) {
      this.inventory.getMaterials('', true).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: (list) => this.materials.set(list),
        error: () => this.materials.set([]),
      });
    }
  }

  closeRequestForm(): void {
    this.showRequestForm.set(false);
  }

  updateDraft(patch: Partial<RequestDraft>): void {
    this.draft.update((current) => ({ ...current, ...patch }));
  }

  addLine(material: Material): void {
    if (this.draft().lines.some((line) => line.materialId === material.id)) {
      this.toasts.info('Ese material ya está en la solicitud; ajusta su cantidad.');
      return;
    }
    this.updateDraft({
      lines: [
        ...this.draft().lines,
        { materialId: material.id, label: `${material.sourceKey} · ${material.description}`, unitOfMeasure: material.unitOfMeasure, quantity: 1, unitCost: material.unitCost },
      ],
    });
  }

  updateLine(index: number, patch: Partial<DraftLine>): void {
    this.updateDraft({ lines: this.draft().lines.map((line, i) => (i === index ? { ...line, ...patch } : line)) });
  }

  removeLine(index: number): void {
    this.updateDraft({ lines: this.draft().lines.filter((_, i) => i !== index) });
  }

  submitRequest(): void {
    const draft = this.draft();
    if (!draft.destinationWarehouseId) {
      this.toasts.warning('Selecciona el almacén destino.');
      return;
    }
    if (draft.lines.length === 0 || draft.lines.some((line) => !(line.quantity > 0) || line.unitCost < 0)) {
      this.toasts.warning('Agrega partidas con cantidad mayor que cero y costo válido.');
      return;
    }

    this.busy.set(true);
    this.purchases
      .createRequest({
        destinationWarehouseId: draft.destinationWarehouseId,
        supplierId: draft.supplierId,
        notes: draft.notes.trim() || null,
        lines: draft.lines.map((line) => ({ materialId: line.materialId, quantity: line.quantity, unitCost: line.unitCost })),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (created) => {
          this.busy.set(false);
          this.showRequestForm.set(false);
          this.toasts.success(`Solicitud ${created.folio} creada.`);
          this.select(created);
          this.load();
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.notifyError(error);
        },
      });
  }

  private run(request: Observable<PurchaseOrder>, success: string): void {
    this.busy.set(true);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (updated) => {
        this.busy.set(false);
        this.toasts.success(success);
        this.select(updated);
        this.load();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.notifyError(error);
      },
    });
  }

  /** 5xx, sin conexión, 401 y 429 ya los avisa el interceptor global. */
  private notifyError(error: unknown): void {
    const appError = toAppError(error);
    if (appError.status >= 500 || appError.status === 0 || appError.status === 401 || appError.status === 429) return;
    this.toasts.error(appError.message);
  }
}
