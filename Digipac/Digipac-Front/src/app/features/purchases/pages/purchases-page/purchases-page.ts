import { Auth } from '../../../../core/services/auth';
import { PURCHASE_REQUEST_ROLES, canWrite, hidesPurchaseCosts } from '../../../../core/security/access';
import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { ReportButton } from '../../../../shared/reports/report-button';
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
  PurchaseReceipt,
  ReceivePurchaseLineRequest,
  ReceivePurchaseOrderRequest,
  purchaseOrderStatusLabels,
} from '../../../../core/models/purchases.model';
import { CURRENCIES, CurrencyCode, SupplierSummary } from '../../../../core/models/suppliers.model';
import { SuppliersPanel } from '../../panels/suppliers-panel';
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
  currency: CurrencyCode;
  exchangeRate: number | null;
}

const STATUS_TONES: Record<PurchaseOrderStatus, Tone> = {
  Draft: 'neutral',
  PendingApproval: 'warning',
  Approved: 'info',
  PartiallyReceived: 'info',
  Received: 'success',
  Cancelled: 'danger',
};

const emptyDraft = (): RequestDraft => ({
  destinationWarehouseId: null, supplierId: null, notes: '', lines: [], currency: 'MXN', exchangeRate: null,
});

@Component({
  selector: 'app-purchases-page',
  imports: [ReportButton, FormsModule, RouterLink, CurrencyPipe, DecimalPipe, UtcDatePipe, MaterialPicker, SuppliersPanel],
  templateUrl: './purchases-page.html',
  styleUrl: './purchases-page.scss',
})
export class PurchasesPage implements OnInit {
  private readonly role = inject(Auth).getRole();
  readonly canRequest = canWrite(this.role, PURCHASE_REQUEST_ROLES);
  readonly hideCosts = hidesPurchaseCosts(this.role);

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
  readonly receiveQuantities = signal<Record<number, number>>({});
  readonly rejectedQuantities = signal<Record<number, number>>({});
  readonly rejectionReasons = signal<Record<number, string>>({});
  /** Costo real capturado por línea (moneda de la OC); vacío = el pactado. */
  readonly actualCosts = signal<Record<number, number | null>>({});
  readonly receiptDocument = signal('');
  readonly receiptExchangeRate = signal<number | null>(null);
  readonly costVarianceReason = signal('');
  readonly receipts = signal<PurchaseReceipt[]>([]);
  readonly cancelReason = signal<string | null>(null);

  readonly currencies = CURRENCIES;
  /** Pestaña: órdenes de compra o catálogo de proveedores. */
  readonly view = signal<'orders' | 'suppliers'>('orders');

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

  // ---- Detalle
  select(order: PurchaseOrder): void {
    const changed = this.selected()?.id !== order.id;
    this.selected.set(order);
    this.supplierChoice.set(order.supplierId);
    this.cancelReason.set(null);
    this.receiveQuantities.set(Object.fromEntries(order.lines.map((line) => [line.id, line.pendingQuantity])));
    this.rejectedQuantities.set({});
    this.rejectionReasons.set({});
    this.actualCosts.set({});
    this.receiptDocument.set('');
    this.receiptExchangeRate.set(null);
    this.costVarianceReason.set('');
    if (changed) this.receipts.set([]);
    this.loadReceipts(order);
  }

  /** Recepciones (REC) de la orden: solo se consultan si ya tiene alguna. */
  loadReceipts(order: PurchaseOrder): void {
    if (!order.receiptsCount) {
      this.receipts.set([]);
      return;
    }
    this.purchases.getOrderReceipts(order.id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (list) => {
        if (this.selected()?.id === order.id) this.receipts.set(list);
      },
      error: () => this.receipts.set([]),
    });
  }

  rejectedQuantity(lineId: number): number {
    return this.rejectedQuantities()[lineId] ?? 0;
  }

  setRejectedQuantity(lineId: number, value: number | string | null): void {
    const quantity = Number(value);
    this.rejectedQuantities.update((current) => ({ ...current, [lineId]: Number.isFinite(quantity) && quantity > 0 ? quantity : 0 }));
  }

  rejectionReason(lineId: number): string {
    return this.rejectionReasons()[lineId] ?? '';
  }

  setRejectionReason(lineId: number, value: string): void {
    this.rejectionReasons.update((current) => ({ ...current, [lineId]: value }));
  }

  actualCost(lineId: number): number | null {
    return this.actualCosts()[lineId] ?? null;
  }

  setActualCost(lineId: number, value: number | string | null): void {
    const cost = value === null || value === '' ? null : Number(value);
    this.actualCosts.update((current) => ({ ...current, [lineId]: cost !== null && Number.isFinite(cost) && cost >= 0 ? cost : null }));
  }

  /** Variación (%) del costo real capturado contra el pactado; null si no se capturó. */
  costVariance(lineId: number, orderedCost: number): number | null {
    const actual = this.actualCost(lineId);
    if (actual === null || actual === orderedCost) return null;
    return orderedCost > 0 ? ((actual - orderedCost) / orderedCost) * 100 : 100;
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

  receive(): void {
    const order = this.selected();
    if (!order) return;

    const quantities = this.receiveQuantities();
    const rejected = this.rejectedQuantities();
    const reasons = this.rejectionReasons();
    const costs = this.actualCosts();
    const lines = order.lines
      .map((line) => ({
        line,
        quantity: quantities[line.id] ?? 0,
        rejected: rejected[line.id] ?? 0,
        reason: (reasons[line.id] ?? '').trim(),
        cost: this.hideCosts ? null : (costs[line.id] ?? null),
      }))
      .filter((item) => item.quantity > 0 || item.rejected > 0);

    if (lines.length === 0) {
      this.toasts.warning('Indica al menos una cantidad a recibir o a rechazar.');
      return;
    }

    const excess = lines.find((item) => item.quantity > item.line.pendingQuantity);
    if (excess) {
      this.toasts.warning(`La línea ${excess.line.lineNumber} solo tiene ${excess.line.pendingQuantity} pendientes.`);
      return;
    }

    const missingReason = lines.find((item) => item.rejected > 0 && item.reason.length < 5);
    if (missingReason) {
      this.toasts.warning(`Indica por qué se rechaza material de la línea ${missingReason.line.lineNumber} (mínimo 5 caracteres).`);
      return;
    }

    const request: ReceivePurchaseOrderRequest = {
      lines: lines.map((item): ReceivePurchaseLineRequest => ({
        lineId: item.line.id,
        quantity: item.quantity,
        ...(item.rejected > 0 ? { rejectedQuantity: item.rejected, rejectionReason: item.reason } : {}),
        ...(item.cost !== null && item.cost !== item.line.unitCost ? { unitCost: item.cost } : {}),
      })),
    };

    const document = this.receiptDocument().trim();
    if (document) request.supplierDocument = document;
    const rate = this.receiptExchangeRate();
    if (!this.hideCosts && order.currency === 'USD' && rate && rate > 0) request.exchangeRate = rate;
    const variance = this.costVarianceReason().trim();
    if (variance) request.costVarianceReason = variance;

    this.run(this.purchases.receive(order.id, request), 'Recepción registrada en el almacén.');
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

  // ---- Nueva solicitud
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

  /** Al elegir proveedor se propone su moneda habitual (se puede cambiar). */
  chooseDraftSupplier(supplierId: number | null): void {
    const supplier = this.suppliers().find((item) => item.id === supplierId);
    const currency = supplier?.defaultCurrency ?? this.draft().currency;
    this.updateDraft({ supplierId, currency, exchangeRate: currency === 'USD' ? this.draft().exchangeRate : null });
  }

  /** Fila de la recepción con la variación de costo calculada (para la plantilla). */
  receiptVarianceLabel(percent: number): string {
    return `${percent > 0 ? '+' : ''}${percent.toFixed(2)}%`;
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
    if (draft.currency === 'USD' && !(Number(draft.exchangeRate) > 0)) {
      this.toasts.warning('Indica el tipo de cambio estimado para la compra en USD.');
      return;
    }

    this.busy.set(true);
    this.purchases
      .createRequest({
        destinationWarehouseId: draft.destinationWarehouseId,
        supplierId: draft.supplierId,
        notes: draft.notes.trim() || null,
        lines: draft.lines.map((line) => ({ materialId: line.materialId, quantity: line.quantity, unitCost: line.unitCost })),
        currency: draft.currency,
        exchangeRate: draft.currency === 'USD' ? Number(draft.exchangeRate) : null,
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

  /** 5xx, sin conexión, 401 y 429 ya los avisa el interceptor. */
  private notifyError(error: unknown): void {
    const appError = toAppError(error);
    if (appError.status >= 500 || appError.status === 0 || appError.status === 401 || appError.status === 429) return;
    this.toasts.error(appError.message);
  }
}
