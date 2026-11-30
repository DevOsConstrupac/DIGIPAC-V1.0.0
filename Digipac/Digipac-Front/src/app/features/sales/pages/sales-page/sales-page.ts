import { Auth } from '../../../../core/services/auth';
import { CUSTOMER_WRITE_ROLES, SALES_WRITE_ROLES, canWrite } from '../../../../core/security/access';
import { CustomerQuickCreate } from '../../../../shared/customer-quick-create/customer-quick-create';
import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { Component, DestroyRef, OnInit, computed, effect, inject, signal, untracked } from '@angular/core';
import { Subscription, catchError, forkJoin, of } from 'rxjs';
import { CurrentUser } from '../../../../core/models/auth.models';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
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
import { SaleLineDraft, creditProblem, estimateTotals, normalizePhone, paymentProblem } from './sales-form';
import { ZonesService } from '../../../../core/services/zones';
import { ZoneQuote } from '../../../../core/models/zones.model';
import { errorMessage } from '../../../../core/errors/app-error';
import { CONTADO_INSTRUMENTS, CardEntryMode, SalesPaymentRequest, isCardInstrument } from '../../../../core/models/sales.model';
import { CreditEvaluation, CreditHistory, FiscalCustomer, cfdiStatusBadge, cfdiStatusLabels, decisionLabels } from '../../../../core/models/accounting.model';
import { AccountingService, saveFile } from '../../../../core/services/accounting';
import { CreditScoreBar } from '../../../../shared/credit-score-bar/credit-score-bar';
import { RiskGauge } from '../../../../shared/risk-gauge/risk-gauge';
import { CommercialService, CustomerDirectoryItem, Quote, WarehouseStockItem, frequencyLabel } from '../../../../core/services/commercial';
import { SalesHistoryPage } from '../../../sales-history/sales-history-page';
import { cardLastFour, maskCard, stockProblem } from './sales-form';
import { AddressSuggestion, PlacesAutocompleteService } from '../../../../core/services/places-autocomplete';

export type SalesTab = 'sale' | 'quotes' | 'history';

@Component({
  selector: 'app-sales-page',
  imports: [FormsModule, RouterLink, CurrencyPipe, DecimalPipe, MaterialPicker, CreditScoreBar, RiskGauge, SalesHistoryPage, CustomerQuickCreate],
  templateUrl: './sales-page.html',
  styleUrl: './sales-page.scss',
})
export class SalesPage implements OnInit {
  private readonly auth = inject(Auth);
  private readonly role = this.auth.getRole();
  readonly canWrite = canWrite(this.role, SALES_WRITE_ROLES);
  /** Ventas, Contabilidad e IT dan de alta clientes sin salir de la venta. */
  readonly canCreateCustomer = canWrite(this.role, CUSTOMER_WRITE_ROLES);
  readonly creatingCustomer = signal(false);

  private readonly salesService = inject(SalesService);
  private readonly suppliersService = inject(SuppliersService);
  private readonly warehousesService = inject(WarehousesService);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  readonly methodLabels = paymentMethodLabels;
  readonly instrumentLabels = paymentInstrumentLabels;
  readonly statusLabels = paymentStatusLabels;
  readonly methods: SalesPaymentMethod[] = ['Cash', 'Credit'];
  readonly instruments: readonly PaymentInstrument[] = CONTADO_INSTRUMENTS;
  readonly cfdiLabels = cfdiStatusLabels;
  readonly cfdiBadge = cfdiStatusBadge;
  readonly decisionLabels = decisionLabels;
  readonly isCard = isCardInstrument;

  private readonly accounting = inject(AccountingService);
  readonly actionLabels: Record<SalesFulfillmentAction, string> = { Reserve: 'Reservar local', Transfer: 'Traspaso', Purchase: 'Compra directa' };

  private readonly commercial = inject(CommercialService);
  readonly frequencyLabel = frequencyLabel;
  readonly maskCard = maskCard;

  // ---- Pestañas: Venta / Cotizaciones / Historial (el historial ya no es un módulo aparte)
  readonly tab = signal<SalesTab>('sale');

  // ---- Catálogo de clientes y cotizaciones
  readonly directory = signal<CustomerDirectoryItem[]>([]);
  readonly quotes = signal<Quote[]>([]);
  readonly quotesLoading = signal(false);
  readonly quotesError = signal<string | null>(null);
  /** Los almacenes ya respondieron (con o sin datos): hasta entonces no se sabe de qué almacén cotizar. */
  readonly warehousesReady = signal(false);
  private quotesRequest: Subscription | null = null;
  /** Cotización que se está convirtiendo: partidas y precios congelados. */
  readonly activeQuote = signal<Quote | null>(null);
  quoteValidDays = 15;
  quoteNotes = '';

  // ---- Existencias del almacén de venta seleccionado
  readonly stock = signal<Record<number, WarehouseStockItem>>({});
  readonly onlyInStock = signal(false);
  readonly cardDigits = signal('');

  readonly materials = signal<Material[]>([]);
  readonly pickerMaterials = computed(() => {
    const stock = this.stock();
    return this.onlyInStock() ? this.materials().filter((item) => (stock[item.id]?.available ?? 0) > 0) : this.materials();
  });
  readonly selectedDirectoryCustomer = computed(() => this.directory().find((item) => item.id === this.customerId()) ?? null);
  readonly warehouses = signal<WarehouseSummary[]>([]);
  /** Alcance del usuario: un vendedor con sucursal asignada solo puede vender y cotizar en ella (la API rechaza otras con 403). */
  readonly scope = signal<CurrentUser | null>(null);
  readonly saleWarehouses = computed(() => {
    const scope = this.scope();
    const all = this.warehouses();
    if (!scope || scope.isGlobal || !scope.warehouseId) return all;
    const own = all.filter((item) => item.id === scope.warehouseId);
    return own.length > 0 ? own : all;
  });
  readonly suppliers = signal<SupplierSummary[]>([]);

  // ---- Datos del pedido
  customer = '';
  customerPhone = '';
  deliveryAddress = '';
  sector = '';
  scheduledDate = '';
  /** El cliente recoge en sucursal: el pedido queda exento de foto de entrega (Etapa 3 de logística). */
  pickup = false;
  readonly warehouseId = signal<number | null>(null);
  readonly destinationWarehouseId = signal<number | null>(null);
  readonly weightOverride = signal<number | null>(null);

  readonly lines = signal<SaleLineDraft[]>([]);
  readonly availability = signal<Record<number, SalesAvailability>>({});

  // ---- Pago
  readonly method = signal<SalesPaymentMethod>('Cash');
  readonly amountTendered = signal<number | null>(null);
  readonly reference = signal('');
  readonly downPayment = signal<number | null>(null);
  readonly downPaymentInstrument = signal<PaymentInstrument>('Cash');
  readonly contadoInstrument = signal<PaymentInstrument>('Cash');
  readonly cardEntryMode = signal<CardEntryMode>('Terminal');
  readonly gatewayToken = signal('');

  // ---- Crédito (PPD): cliente candidato + evaluación de buró
  readonly creditCustomers = signal<FiscalCustomer[]>([]);
  readonly customerId = signal<number | null>(null);
  readonly monthlyIncome = signal<number | null>(null);
  readonly evaluation = signal<CreditEvaluation | null>(null);
  readonly evaluating = signal(false);
  /** Historial crediticio vigente del cliente de crédito: undefined = sin consultar, null = no tiene uno vigente. */
  readonly creditHistory = signal<CreditHistory | null | undefined>(undefined);
  readonly creditHistoryLabel = computed(() => {
    const history = this.creditHistory();
    if (history === undefined) return this.customerId() ? 'Consultando…' : '—';
    if (history === null) return 'Sin historial vigente';
    const score = history.score === null ? 'sin score' : `score ${history.score}`;
    return `${history.verdictLabel} · ${score} · ${history.documentTypeLabel} · vence ${history.expiresAtUtc.slice(0, 10)}`;
  });

  readonly saving = signal(false);
  readonly error = signal<string | null>(null);
  readonly lastSale = signal<SalesOrder | null>(null);

  // ---- Cobro de saldo
  readonly lookupId = signal<number | null>(null);
  readonly pendingSale = signal<SalesOrder | null>(null);
  readonly collectInstrument = signal<PaymentInstrument>('Cash');
  readonly collectAmount = signal<number | null>(null);
  readonly collectTendered = signal<number | null>(null);
  readonly collectReference = signal('');
  readonly collecting = signal(false);

  private readonly zones = inject(ZonesService);
  private readonly places = inject(PlacesAutocompleteService);
  /** Sugerencias de Google Places para la dirección de entrega. */
  readonly addressSuggestions = signal<AddressSuggestion[]>([]);
  /** La zona se detectó con coordenadas de Google (no con texto libre). */
  readonly zoneDetected = signal(false);
  private suggestTimer: ReturnType<typeof setTimeout> | null = null;
  private suggestRequest = 0;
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
    if (this.method() === 'Cash') return this.contadoInstrument() === 'Cash' && tendered !== null ? tendered - this.totals().total : null;
    if (this.method() === 'Credit' && this.downPaymentInstrument() === 'Cash' && tendered !== null) return tendered - (this.downPayment() ?? 0);
    return null;
  });
  readonly balanceAfterSale = computed(() =>
    this.method() === 'Credit' ? Math.max(0, this.totals().total - (this.downPayment() ?? 0)) : 0,
  );
  readonly creditIssue = computed(() =>
    this.method() === 'Credit' ? creditProblem(this.evaluation(), this.balanceAfterSale(), this.customerId()) : null,
  );
  readonly needsTransferDestination = computed(() => this.lines().some((line) => line.fulfillmentAction === 'Transfer'));
  readonly transferDestinations = computed(() => this.warehouses().filter((item) => item.id !== this.warehouseId()));

  constructor() {
    const requested = inject(ActivatedRoute).snapshot.queryParamMap.get('tab');
    if (requested === 'quotes' || requested === 'history') this.tab.set(requested);
    // Cada cambio de almacén recarga sus existencias: el vendedor solo ve y valida lo de esa sucursal.
    effect(() => {
      const warehouseId = this.warehouseId();
      if (warehouseId) this.loadStock(warehouseId);
    });
    // Cotizaciones: se cargan en cuanto la pestaña está abierta y ya se conoce el almacén (también al entrar con
    // ?tab=quotes, antes de que lleguen los almacenes) y se recargan al cambiar de almacén.
    effect(() => {
      if (this.tab() !== 'quotes' || !this.warehousesReady()) return;
      this.warehouseId();
      untracked(() => this.loadQuotes());
    });
  }

  loadStock(warehouseId: number | null = this.warehouseId()): void {
    if (!warehouseId) return;
    this.commercial.warehouseStock(warehouseId).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (items) => this.stock.set(Object.fromEntries(items.map((item) => [item.materialId, item]))),
      error: () => this.stock.set({}),
    });
  }

  selectTab(tab: SalesTab): void {
    this.tab.set(tab);
  }

  loadDirectory(): void {
    this.commercial.customers().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (items) => this.directory.set(items.filter((item) => item.isActive)),
      error: () => this.directory.set([]),
    });
  }

  /** Cliente recién dado de alta: se agrega al catálogo y queda seleccionado en la venta en curso. */
  onCustomerCreated(customer: CustomerDirectoryItem): void {
    this.creatingCustomer.set(false);
    this.directory.update((items) => [...items.filter((item) => item.id !== customer.id), customer]
      .sort((a, b) => a.legalName.localeCompare(b.legalName, 'es')));
    this.selectDirectoryCustomer(customer.id);
    this.toasts.success(`Cliente ${customer.legalName} registrado (${customer.customerCode}).`);
  }

  /** Cliente del catálogo: llena los datos de entrega y habilita cotizar (precios de cliente frecuente). */
  selectDirectoryCustomer(id: number | null): void {
    this.customerId.set(id);
    this.evaluation.set(null);
    const customer = this.directory().find((item) => item.id === id);
    if (!customer) return;
    this.customer = customer.legalName;
    if (customer.phone) this.customerPhone = customer.phone;
    if (customer.defaultDeliveryAddress && !this.deliveryAddress.trim()) this.addressChanged(customer.defaultDeliveryAddress);
    if (customer.defaultSector && !this.sector.trim()) this.sector = customer.defaultSector;
  }

  ngOnInit(): void {
    this.loadDirectory();
    this.salesService.getMaterials().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (items) => this.materials.set(items.filter((item) => item.isSellable)),
      error: () => this.error.set('No fue posible cargar el catálogo de materiales.'),
    });
    // El almacén por omisión es el del usuario: antes se tomaba el primero de la lista (orden alfabético) y, para un
    // vendedor asignado a otra sucursal, existencias y cotizaciones respondían 403 y la pestaña quedaba vacía.
    forkJoin({
      items: this.warehousesService.getAll(),
      scope: this.auth.me().pipe(catchError(() => of(null))),
    }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: ({ items, scope }) => {
        this.warehouses.set(items);
        this.scope.set(scope);
        const allowed = this.saleWarehouses();
        const preferred = allowed.find((item) => item.id === scope?.warehouseId) ?? allowed[0];
        if (this.warehouseId() === null && preferred) this.warehouseId.set(preferred.id);
        this.warehousesReady.set(true);
      },
      error: () => {
        this.error.set('No fue posible cargar los almacenes.');
        this.warehousesReady.set(true);
      },
    });
    this.suppliersService.getAll().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (items) => this.suppliers.set(items.filter((item) => item.isActive)),
      error: () => this.suppliers.set([]),
    });
  }

  // ---- Partidas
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

  // ---- Venta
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

    const shortage = stockProblem(lines, this.stock());
    if (shortage) {
      this.error.set(shortage);
      return;
    }

    const payment = this.buildPayment();
    const problem = paymentProblem(payment, this.totals().total) ?? this.creditIssue();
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
      deliveryMethod: this.pickup ? 'Pickup' : 'Delivery',
      warehouseId,
      destinationWarehouseId: this.needsTransferDestination() ? this.destinationWarehouseId() : null,
      customerId: this.customerId(),
      lines: lines.map((line) => ({
        materialId: line.materialId,
        quantity: line.quantity,
        unitPrice: line.unitPrice,
        fulfillmentAction: line.fulfillmentAction,
        supplierId: line.fulfillmentAction === 'Purchase' ? line.supplierId : null,
      })),
      payment,
    };

    const quote = this.activeQuote();
    const save$ = quote
      ? this.commercial.convertQuote(quote.id, {
          customer: request.customer, customerPhone: request.customerPhone, weight: request.weight, deliveryAddress: request.deliveryAddress,
          sector: request.sector, scheduledDate: request.scheduledDate, deliveryLatitude: request.deliveryLatitude, deliveryLongitude: request.deliveryLongitude,
          destinationWarehouseId: request.destinationWarehouseId ?? null, payment, fulfillment: request.lines,
        })
      : this.salesService.createOrder(request);

    this.saving.set(true);
    save$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (sale) => {
        this.saving.set(false);
        this.lastSale.set(sale);
        this.loadStock();
        this.toasts.success(quote ? `${quote.folio} convertida en la venta ${sale.folio} (pedido #${sale.id}).` : `Venta ${sale.folio} registrada (pedido #${sale.id}).`);
        if (sale.fiscal?.invoiceStatus === 'Error') {
          this.toasts.warning(`La factura quedó con error de timbrado; Contabilidad la reintenta: ${sale.fiscal.invoiceError ?? ''}`);
        }
        this.resetForm();
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.error.set(toAppError(error).message);
      },
    });
  }

  /** Contado (PUE) con su instrumento; crédito (PPD) con la evaluación aprobada. */
  buildPayment(): SalesPaymentRequest {
    const credit = this.method() === 'Credit';
    const instrument = credit ? this.downPaymentInstrument() : this.contadoInstrument();
    const payment: SalesPaymentRequest = {
      method: this.method(),
      amountTendered: this.amountTendered(),
      reference: this.reference().trim() || null,
      downPayment: credit ? (this.downPayment() ?? 0) : null,
      downPaymentInstrument: credit ? this.downPaymentInstrument() : null,
    };
    if (!credit) payment.instrument = instrument;
    if (isCardInstrument(instrument) && (!credit || (this.downPayment() ?? 0) > 0)) {
      payment.cardEntryMode = this.cardEntryMode();
      payment.cardNumber = cardLastFour(this.cardDigits());
      if (this.cardEntryMode() === 'Gateway') payment.gatewayToken = this.gatewayToken().trim() || null;
    }
    if (credit) payment.creditEvaluationId = this.evaluation()?.id ?? null;
    return payment;
  }

  setMethod(method: SalesPaymentMethod): void {
    this.method.set(method);
    if (method === 'Credit' && this.creditCustomers().length === 0) this.loadCreditCustomers();
  }

  loadCreditCustomers(): void {
    this.accounting.customers('', true).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (customers) => this.creditCustomers.set(customers),
      error: (error: unknown) => this.toasts.error(toAppError(error).message),
    });
  }

  selectCustomer(id: number | null): void {
    this.customerId.set(id);
    this.evaluation.set(null);
    this.creditHistory.set(undefined);
    const customer = this.creditCustomers().find((item) => item.id === id);
    if (!customer) return;
    if (!this.customer.trim()) this.customer = customer.legalName;
    if (!this.customerPhone.trim() && customer.phone) this.customerPhone = customer.phone;
    this.monthlyIncome.set(customer.declaredMonthlyIncome);
    this.loadCreditHistory(customer.id);
  }

  /** Historial vigente del cliente de crédito: sin él la API no evalúa (ya no se consulta el buró). */
  private loadCreditHistory(customerId: number): void {
    this.creditHistory.set(undefined);
    this.commercial.creditHistory(customerId).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (items) => { if (this.customerId() === customerId) this.creditHistory.set(items.find((item) => item.isCurrent) ?? null); },
      error: () => this.creditHistory.set(undefined), // Sin permiso o sin red: la API decide al evaluar.
    });
  }

  evaluateCredit(): void {
    const customerId = this.customerId();
    const requestedAmount = this.balanceAfterSale();
    if (!customerId || !(requestedAmount > 0)) {
      this.toasts.warning('Selecciona el cliente y agrega materiales: se evalúa el monto a financiar (total − anticipo).');
      return;
    }

    this.evaluating.set(true);
    this.accounting.evaluateCredit({ customerId, requestedAmount, declaredMonthlyIncome: this.monthlyIncome() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (evaluation) => {
          this.evaluating.set(false);
          this.evaluation.set(evaluation);
        },
        error: (error: unknown) => {
          this.evaluating.set(false);
          this.toasts.error(toAppError(error).message);
        },
      });
  }

  downloadTicket(sale: SalesOrder): void {
    this.accounting.saleTicket(sale.id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (file) => saveFile(file),
      error: (error: unknown) => this.toasts.error(toAppError(error).message),
    });
  }

  downloadInvoice(invoiceId: number, kind: 'pdf' | 'xml'): void {
    const request = kind === 'pdf' ? this.accounting.invoicePdf(invoiceId) : this.accounting.invoiceXml(invoiceId);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (file) => saveFile(file),
      error: (error: unknown) => this.toasts.error(toAppError(error).message),
    });
  }

  // ---- Cobro de saldo pendiente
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
    this.pickup = false;
    this.lines.set([]);
    this.availability.set({});
    this.weightOverride.set(null);
    this.amountTendered.set(null);
    this.reference.set('');
    this.downPayment.set(null);
    this.gatewayToken.set('');
    this.customerId.set(null);
    this.evaluation.set(null);
    this.creditHistory.set(undefined);
    this.monthlyIncome.set(null);
    this.cardDigits.set('');
    this.activeQuote.set(null);
  }

  // ---- Cotizaciones: Cotización → Venta → Factura
  saveQuote(): void {
    this.error.set(null);
    const customerId = this.customerId();
    const warehouseId = this.warehouseId();
    const lines = this.lines();
    if (!customerId || !warehouseId) {
      this.error.set('Para cotizar selecciona un cliente del catálogo y el almacén.');
      return;
    }
    if (lines.length === 0 || lines.some((line) => !(line.quantity > 0))) {
      this.error.set('Agrega al menos un material con cantidad mayor que cero.');
      return;
    }

    this.saving.set(true);
    this.commercial.createQuote({
      customerId, warehouseId, validDays: this.quoteValidDays, notes: this.quoteNotes.trim() || null,
      lines: lines.map((line) => ({ materialId: line.materialId, quantity: line.quantity, unitPrice: line.unitPrice, discountAmount: null })),
    }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (quote) => {
        this.saving.set(false);
        this.toasts.success(`Cotización ${quote.folio} guardada · total ${quote.total.toFixed(2)} MXN · vigente al ${quote.validUntil.slice(0, 10)}.`);
        this.quoteNotes = '';
        this.resetForm();
        this.selectTab('quotes');
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.error.set(toAppError(error).message);
      },
    });
  }

  /** Una sola petición viva: si se cambia de almacén a media carga, la respuesta anterior se descarta. */
  loadQuotes(): void {
    this.quotesRequest?.unsubscribe();
    this.quotesLoading.set(true);
    this.quotesError.set(null);
    this.quotesRequest = this.commercial.quotes({ warehouseId: this.warehouseId() }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (quotes) => {
        this.quotes.set(quotes);
        this.quotesLoading.set(false);
      },
      error: (error: unknown) => {
        this.quotes.set([]);
        this.quotesError.set(toAppError(error).message);
        this.quotesLoading.set(false);
      },
    });
  }

  /** Lleva la cotización a la pestaña Venta con sus partidas y precios congelados; solo falta entrega y pago. */
  startConversion(quote: Quote): void {
    this.resetForm();
    this.activeQuote.set(quote);
    this.customerId.set(quote.customerId);
    this.customer = quote.customerName;
    this.customerPhone = quote.customerPhone ?? '';
    const customer = this.directory().find((item) => item.id === quote.customerId);
    if (customer?.defaultDeliveryAddress) this.addressChanged(customer.defaultDeliveryAddress);
    if (customer?.defaultSector) this.sector = customer.defaultSector;
    this.warehouseId.set(quote.warehouseId);
    const catalog = new Map(this.materials().map((item) => [item.id, item]));
    this.lines.set(quote.lines.map((line) => ({
      materialId: line.materialId,
      label: `${line.sourceKey} · ${line.description}`,
      unitOfMeasure: line.unitOfMeasure,
      quantity: line.quantity,
      unitPrice: line.unitPrice,
      taxRate: line.taxRate,
      weightKg: catalog.get(line.materialId)?.weightKg ?? null,
      fulfillmentAction: 'Reserve',
      supplierId: null,
      isPurchasable: catalog.get(line.materialId)?.isPurchasable ?? false,
    })));
    this.tab.set('sale');
  }

  cancelQuote(quote: Quote): void {
    this.commercial.cancelQuote(quote.id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => { this.toasts.info(`${quote.folio} cancelada.`); this.loadQuotes(); },
      error: (error: unknown) => this.toasts.error(toAppError(error).message),
    });
  }

  quoteStatus(quote: Quote): string {
    if (quote.status === 'Converted') return `Facturada · ${quote.convertedOrderFolio ?? '#' + quote.convertedOrderId}`;
    if (quote.status === 'Cancelled') return 'Cancelada';
    return quote.isExpired ? 'Vencida' : 'Vigente';
  }

  /** Al cambiar la dirección se descarta la zona anterior: el cargo podría ser otro. */
  addressChanged(value: string): void {
    this.deliveryAddress = value;
    if (value.trim() !== this.quotedAddress) {
      this.zone.set(null);
      this.zoneError.set(null);
      this.zoneDetected.set(false);
    }

    if (this.suggestTimer) clearTimeout(this.suggestTimer);
    const request = ++this.suggestRequest;
    if (value.trim().length < 4) {
      this.addressSuggestions.set([]);
      return;
    }
    this.suggestTimer = setTimeout(() => {
      this.places.suggest(`${value}, Yucatán`)
        .then((items) => { if (request === this.suggestRequest) this.addressSuggestions.set(items); })
        .catch(() => this.addressSuggestions.set([]));
    }, 300);
  }

  /** Dirección elegida de Google: se ubica con sus coordenadas y la zona (dentro / fuera de Mérida) se calcula sola. */
  async chooseAddress(suggestion: AddressSuggestion): Promise<void> {
    this.suggestRequest++;
    this.addressSuggestions.set([]);
    try {
      const place = await this.places.resolve(suggestion);
      this.deliveryAddress = place.address.slice(0, 500);
      this.quoteZoneAt(place.latitude, place.longitude, this.deliveryAddress);
    } catch (error) {
      this.zoneError.set(errorMessage(error));
    }
  }

  private quoteZoneAt(latitude: number, longitude: number, address: string): void {
    this.zoneLoading.set(true);
    this.zoneError.set(null);
    this.zones.quote(`${latitude},${longitude}`).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (quote) => {
        this.quotedAddress = address.trim();
        this.zone.set(quote);
        this.zoneDetected.set(true);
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

  quoteZone(): void {
    // Al salir del campo se cierra la lista; si ya se eligió una sugerencia, su zona ya está calculada.
    setTimeout(() => this.addressSuggestions.set([]), 200);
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
