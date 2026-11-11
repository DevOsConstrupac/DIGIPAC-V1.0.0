import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { toAppError } from '../../../../core/errors/app-error';
import { Material } from '../../../../core/models/inventory.model';
import {
  CreateSalesOrderRequest,
  PaymentInstrument,
  SalesAvailability,
  SalesFulfillmentAction,
  SalesOrder,
  SalesPaymentMethod,
  paymentInstrumentLabels,
  paymentMethodLabels,
  paymentStatusLabels,
} from '../../../../core/models/sales.model';
import { SupplierSummary } from '../../../../core/models/suppliers.model';
import { WarehouseSummary } from '../../../../core/models/warehouses.model';
import { SalesService } from '../../../../core/services/sales';
import { SuppliersService } from '../../../../core/services/suppliers';
import { ToastService } from '../../../../core/services/toast';
import { WarehousesService } from '../../../../core/services/warehouses';
import { MaterialPicker } from '../../../../shared/material-picker/material-picker';
import { SaleLineDraft, estimateTotals, normalizePhone, paymentProblem } from './sales-form';
import { ZonesService } from '../../../../core/services/zones';
import { ZoneQuote } from '../../../../core/models/zones.model';
import { errorMessage } from '../../../../core/errors/app-error';

/**
 * Venta multi-producto: varias partidas (cada una con su forma de surtido), celular obligatorio del
 * cliente y forma de pago (efectivo con cambio, tarjeta con autorización o crédito con anticipo).
 * Incluye el cobro de saldos pendientes. Todo el estado vive en signals (la app es *zoneless*).
 */
@Component({
  selector: 'app-sales-page',
  imports: [FormsModule, RouterLink, CurrencyPipe, DecimalPipe, MaterialPicker],
  templateUrl: './sales-page.html',
  styleUrl: './sales-page.scss',
})
export class SalesPage implements OnInit {
  private readonly salesService = inject(SalesService);
  private readonly suppliersService = inject(SuppliersService);
  private readonly warehousesService = inject(WarehousesService);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  readonly methodLabels = paymentMethodLabels;
  readonly instrumentLabels = paymentInstrumentLabels;
  readonly statusLabels = paymentStatusLabels;
  readonly methods: SalesPaymentMethod[] = ['Cash', 'Card', 'Credit'];
  readonly instruments: PaymentInstrument[] = ['Cash', 'Card', 'BankTransfer'];
  readonly actionLabels: Record<SalesFulfillmentAction, string> = { Reserve: 'Reservar local', Transfer: 'Traspaso', Purchase: 'Compra directa' };

  readonly materials = signal<Material[]>([]);
  readonly warehouses = signal<WarehouseSummary[]>([]);
  readonly suppliers = signal<SupplierSummary[]>([]);

  // ------------------------------------------------------------ Datos del pedido
  customer = '';
  customerPhone = '';
  deliveryAddress = '';
  sector = '';
  scheduledDate = '';
  readonly warehouseId = signal<number | null>(null);
  readonly destinationWarehouseId = signal<number | null>(null);
  /** null = se usa el peso calculado de las partidas. */
  readonly weightOverride = signal<number | null>(null);

  readonly lines = signal<SaleLineDraft[]>([]);
  readonly availability = signal<Record<number, SalesAvailability>>({});

  // ------------------------------------------------------------ Pago
  readonly method = signal<SalesPaymentMethod>('Cash');
  readonly amountTendered = signal<number | null>(null);
  readonly reference = signal('');
  readonly downPayment = signal<number | null>(null);
  readonly downPaymentInstrument = signal<PaymentInstrument>('Cash');

  readonly saving = signal(false);
  readonly error = signal<string | null>(null);
  readonly lastSale = signal<SalesOrder | null>(null);

  // ------------------------------------------------------------ Cobro de saldo
  readonly lookupId = signal<number | null>(null);
  readonly pendingSale = signal<SalesOrder | null>(null);
  readonly collectInstrument = signal<PaymentInstrument>('Cash');
  readonly collectAmount = signal<number | null>(null);
  readonly collectTendered = signal<number | null>(null);
  readonly collectReference = signal('');
  readonly collecting = signal(false);

  // Zona logística de la dirección: fuera del Anillo Periférico se suma el cargo "Fuera de Mérida".
  private readonly zones = inject(ZonesService);
  readonly zone = signal<ZoneQuote | null>(null);
  readonly zoneLoading = signal(false);
  readonly zoneError = signal<string | null>(null);
  private quotedAddress = '';

  readonly totals = computed(() => {
    const base = estimateTotals(this.lines());
    const surcharge = this.zone()?.classification.surcharge ?? 0;
    return { ...base, surcharge, total: Math.round((base.total + surcharge) * 100) / 100 };
  });
  readonly computedWeight = computed(() =>
    Math.round(this.lines().reduce((sum, line) => sum + (line.weightKg ?? 0) * line.quantity, 0) * 100) / 100,
  );
  readonly weight = computed(() => this.weightOverride() ?? this.computedWeight());
  readonly change = computed(() => {
    const tendered = this.amountTendered();
    if (this.method() === 'Cash') return tendered !== null ? tendered - this.totals().total : null;
    if (this.method() === 'Credit' && this.downPaymentInstrument() === 'Cash' && tendered !== null) return tendered - (this.downPayment() ?? 0);
    return null;
  });
  readonly balanceAfterSale = computed(() =>
    this.method() === 'Credit' ? Math.max(0, this.totals().total - (this.downPayment() ?? 0)) : 0,
  );
  readonly needsTransferDestination = computed(() => this.lines().some((line) => line.fulfillmentAction === 'Transfer'));
  readonly transferDestinations = computed(() => this.warehouses().filter((item) => item.id !== this.warehouseId()));

  ngOnInit(): void {
    this.salesService.getMaterials().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (items) => this.materials.set(items.filter((item) => item.isSellable)),
      error: () => this.error.set('No fue posible cargar el catálogo de materiales.'),
    });
    this.warehousesService.getAll().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (items) => {
        this.warehouses.set(items);
        if (this.warehouseId() === null && items.length > 0) this.warehouseId.set(items[0].id);
      },
      error: () => this.error.set('No fue posible cargar los almacenes.'),
    });
    this.suppliersService.getAll().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (items) => this.suppliers.set(items.filter((item) => item.isActive)),
      error: () => this.suppliers.set([]),
    });
  }

  // ------------------------------------------------------------ Partidas
  addLine(material: Material): void {
    if (this.lines().some((line) => line.materialId === material.id)) {
      this.toasts.info('Ese material ya está en la venta; ajusta su cantidad.');
      return;
    }

    this.lines.update((lines) => [
      ...lines,
      {
        materialId: material.id,
        label: `${material.sourceKey} · ${material.description}`,
        unitOfMeasure: material.unitOfMeasure,
        quantity: 1,
        unitPrice: material.suggestedPrice > 0 ? material.suggestedPrice : null,
        taxRate: material.taxRate,
        weightKg: material.weightKg,
        fulfillmentAction: 'Reserve',
        supplierId: null,
        isPurchasable: material.isPurchasable,
      },
    ]);
  }

  updateLine(index: number, patch: Partial<SaleLineDraft>): void {
    this.lines.update((lines) => lines.map((line, i) => (i === index ? { ...line, ...patch } : line)));
    if ('quantity' in patch) {
      const materialId = this.lines()[index]?.materialId;
      if (materialId) this.availability.update(({ [materialId]: _, ...rest }) => rest);
    }
  }

  removeLine(index: number): void {
    this.lines.update((lines) => lines.filter((_, i) => i !== index));
  }

  /** Disponibilidad de una partida; sugiere la forma de surtido. */
  checkLine(index: number): void {
    const line = this.lines()[index];
    const warehouseId = this.warehouseId();
    if (!line || !warehouseId || !(line.quantity > 0)) return;

    this.salesService.checkAvailability(line.materialId, warehouseId, line.quantity).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (result) => {
        this.availability.update((current) => ({ ...current, [line.materialId]: result }));
        const action: SalesFulfillmentAction = result.canReserve ? 'Reserve' : result.canTransfer ? 'Transfer' : result.canPurchase ? 'Purchase' : line.fulfillmentAction;
        this.updateLine(index, { fulfillmentAction: action });
      },
      error: (error: unknown) => this.toasts.error(toAppError(error).message),
    });
  }

  // ------------------------------------------------------------ Venta
  createSale(): void {
    this.error.set(null);
    const warehouseId = this.warehouseId();
    const lines = this.lines();
    const phone = normalizePhone(this.customerPhone);

    if (!this.customer.trim() || !this.deliveryAddress.trim() || !this.sector.trim() || !warehouseId) {
      this.error.set('Completa cliente, dirección, sector y almacén de venta.');
      return;
    }
    if (!phone) {
      this.error.set('El celular del cliente es obligatorio (10 dígitos): con él consulta su pedido.');
      return;
    }
    if (lines.length === 0 || lines.some((line) => !(line.quantity > 0))) {
      this.error.set('Agrega al menos un material con cantidad mayor que cero.');
      return;
    }
    if (lines.some((line) => line.fulfillmentAction === 'Purchase' && !line.supplierId)) {
      this.error.set('Selecciona el proveedor de cada partida que se surte por compra directa.');
      return;
    }
    if (!(this.weight() > 0)) {
      this.error.set('Indica el peso total del pedido (kg) para planear la ruta.');
      return;
    }

    const payment = {
      method: this.method(),
      amountTendered: this.amountTendered(),
      reference: this.reference().trim() || null,
      downPayment: this.method() === 'Credit' ? (this.downPayment() ?? 0) : null,
      downPaymentInstrument: this.method() === 'Credit' ? this.downPaymentInstrument() : null,
    };
    const problem = paymentProblem(payment, this.totals().total);
    if (problem) {
      this.error.set(problem);
      return;
    }

    const request: CreateSalesOrderRequest = {
      customer: this.customer.trim(),
      customerPhone: phone,
      weight: this.weight(),
      deliveryAddress: this.deliveryAddress.trim(),
      sector: this.sector.trim(),
      deliveryLatitude: this.zone()?.latitude ?? null,
      deliveryLongitude: this.zone()?.longitude ?? null,
      scheduledDate: this.scheduledDate ? `${this.scheduledDate}T00:00:00` : null,
      warehouseId,
      destinationWarehouseId: this.needsTransferDestination() ? this.destinationWarehouseId() : null,
      lines: lines.map((line) => ({
        materialId: line.materialId,
        quantity: line.quantity,
        unitPrice: line.unitPrice,
        fulfillmentAction: line.fulfillmentAction,
        supplierId: line.fulfillmentAction === 'Purchase' ? line.supplierId : null,
      })),
      payment,
    };

    this.saving.set(true);
    this.salesService.createOrder(request).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (sale) => {
        this.saving.set(false);
        this.lastSale.set(sale);
        this.toasts.success(`Venta ${sale.folio} registrada (pedido #${sale.id}).`);
        this.resetForm();
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.error.set(toAppError(error).message);
      },
    });
  }

  // ------------------------------------------------------------ Cobro de saldo pendiente
  findPendingSale(id: number | null = this.lookupId()): void {
    if (!id) return;
    this.salesService.getSale(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (sale) => {
        this.pendingSale.set(sale);
        this.collectAmount.set(sale.balanceDue > 0 ? sale.balanceDue : null);
        if (sale.balanceDue <= 0) this.toasts.info(sale.paymentMethod ? 'La venta ya está liquidada.' : 'Ese pedido no se registró como venta.');
      },
      error: (error: unknown) => {
        this.pendingSale.set(null);
        this.toasts.error(toAppError(error).message);
      },
    });
  }

  collect(): void {
    const sale = this.pendingSale();
    const amount = this.collectAmount();
    if (!sale || !amount || amount <= 0) {
      this.toasts.warning('Indica el importe del abono.');
      return;
    }
    if (amount > sale.balanceDue) {
      this.toasts.warning('El abono no puede exceder el saldo pendiente.');
      return;
    }

    this.collecting.set(true);
    this.salesService
      .registerPayment(sale.id, {
        instrument: this.collectInstrument(),
        amount,
        amountTendered: this.collectInstrument() === 'Cash' ? this.collectTendered() : null,
        reference: this.collectReference().trim() || null,
        notes: null,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (updated) => {
          this.collecting.set(false);
          this.pendingSale.set(updated);
          this.collectAmount.set(updated.balanceDue > 0 ? updated.balanceDue : null);
          this.collectTendered.set(null);
          this.collectReference.set('');
          this.toasts.success(updated.balanceDue > 0 ? `Abono registrado. Saldo: $${updated.balanceDue.toFixed(2)}` : 'Venta liquidada.');
        },
        error: (error: unknown) => {
          this.collecting.set(false);
          this.toasts.error(toAppError(error).message);
        },
      });
  }

  private resetForm(): void {
    this.customer = '';
    this.customerPhone = '';
    this.deliveryAddress = '';
    this.sector = '';
    this.quotedAddress = '';
    this.zone.set(null);
    this.zoneError.set(null);
    this.scheduledDate = '';
    this.lines.set([]);
    this.availability.set({});
    this.weightOverride.set(null);
    this.amountTendered.set(null);
    this.reference.set('');
    this.downPayment.set(null);
  }

  /** Al cambiar la dirección se descarta la zona anterior (el cargo podría ser otro). */
  addressChanged(value: string): void {
    this.deliveryAddress = value;
    if (value.trim() !== this.quotedAddress) {
      this.zone.set(null);
      this.zoneError.set(null);
    }
  }

  /** Ubica la dirección, asigna el sector logístico y muestra el cargo si queda fuera del periférico. */
  quoteZone(): void {
    const address = this.deliveryAddress.trim();
    if (address.length < 5 || address === this.quotedAddress || this.zoneLoading()) {
      return;
    }

    this.zoneLoading.set(true);
    this.zoneError.set(null);
    this.zones.quote(address).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (quote) => {
        this.quotedAddress = address;
        this.zone.set(quote);
        this.sector = quote.classification.zoneName;
        this.zoneLoading.set(false);
      },
      error: (error: unknown) => {
        this.zone.set(null);
        this.zoneError.set(errorMessage(error));
        this.zoneLoading.set(false);
      },
    });
  }
}
