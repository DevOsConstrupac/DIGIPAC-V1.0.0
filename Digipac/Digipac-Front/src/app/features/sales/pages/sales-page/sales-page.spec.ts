import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../../../../environments/environment';
import { Material } from '../../../../core/models/inventory.model';
import { CreditEvaluation } from '../../../../core/models/accounting.model';
import { SaleLineDraft, creditProblem, estimateTotals, normalizePhone, paymentProblem } from './sales-form';
import { SalesPage } from './sales-page';

const api = environment.apiBaseUrl;

const line = (overrides: Partial<SaleLineDraft> = {}): SaleLineDraft => ({
  materialId: 1, label: 'CEM · Cemento', unitOfMeasure: 'BULTO', quantity: 2, unitPrice: 150, taxRate: 16,
  weightKg: 50, fulfillmentAction: 'Reserve', supplierId: null, isPurchasable: true, ...overrides,
});

const material = (id: number, overrides: Partial<Material> = {}): Material => ({
  id, sourceKey: `MAT-${id}`, partNumber: '', barcode: null, group: 'G', brand: null, description: `Material ${id}`,
  unitOfMeasure: 'PZA', currency: 'MXN', unitCost: 50, suggestedPrice: 100, taxRate: 16, satCode: null, weightKg: 10,
  isActive: true, isService: false, isFinishedProduct: false, isPurchasable: true, isSellable: true, isInventoryTracked: true,
  minimumStock: 0, reorderPoint: 0, maximumStock: 0, isObsolete: false, obsoletedAtUtc: null, obsoleteReason: null, ...overrides,
});

describe('sales-form', () => {
  it('estimates totals with the same rounding as the API', () => {
    expect(estimateTotals([line(), line({ materialId: 2, quantity: 3, unitPrice: 100 })])).toEqual({
      subtotal: 600, tax: 96, total: 696, pendingQuote: false,
    });
    expect(estimateTotals([line({ unitPrice: null })]).pendingQuote).toBe(true);
  });

  it('normalizes Mexican cell phones to 10 digits', () => {
    expect(normalizePhone('+52 (999) 123-4567')).toBe('9991234567');
    expect(normalizePhone('+521 999 123 4567')).toBe('9991234567');
    expect(normalizePhone('999 123 456')).toBeNull();
  });

  it('applies different payment rules for cash, card and credit', () => {
    const base = { amountTendered: null, reference: null, downPayment: null, downPaymentInstrument: null };
    expect(paymentProblem({ ...base, method: 'Cash', amountTendered: 600 }, 696)).toContain('efectivo');
    expect(paymentProblem({ ...base, method: 'Cash', amountTendered: 700 }, 696)).toBeNull();
    expect(paymentProblem({ ...base, method: 'Card' }, 696)).toContain('autorización');
    expect(paymentProblem({ ...base, method: 'Card', reference: '883421' }, 696)).toBeNull();
    expect(paymentProblem({ ...base, method: 'Credit', downPayment: 0 }, 696)).toContain('Evalúa el crédito');
    expect(paymentProblem({ ...base, method: 'Credit', creditEvaluationId: 4, downPayment: 696 }, 696)).toContain('contado');
    expect(paymentProblem({ ...base, method: 'Credit', creditEvaluationId: 4, downPayment: 0 }, 696)).toBeNull();
    expect(paymentProblem({ ...base, method: 'Credit', creditEvaluationId: 4, downPayment: 100, downPaymentInstrument: 'Card' }, 696)).toContain('Anticipo');
  });

  it('asks for the reference that each cash instrument needs', () => {
    const base = { method: 'Cash' as const, amountTendered: null, reference: null, downPayment: null, downPaymentInstrument: null };
    expect(paymentProblem({ ...base, instrument: 'BankTransfer' }, 100)).toContain('SPEI');
    expect(paymentProblem({ ...base, instrument: 'ElectronicWallet' }, 100)).toContain('monedero');
    expect(paymentProblem({ ...base, instrument: 'DebitCard', cardEntryMode: 'Terminal' }, 100)).toContain('terminal');
    expect(paymentProblem({ ...base, instrument: 'CreditCard', cardEntryMode: 'Gateway', gatewayToken: '' }, 100)).toContain('token');
    expect(paymentProblem({ ...base, instrument: 'CreditCard', cardEntryMode: 'Gateway', gatewayToken: 'tok_visa' }, 100)).toBeNull();
    expect(paymentProblem({ ...base, instrument: 'BankTransfer', reference: 'SPEI-1234' }, 100)).toBeNull();
  });

  it('blocks credit without an approved evaluation that covers the financed amount ($90k vs $100k)', () => {
    const evaluation = {
      id: 4, customerId: 7, decision: 'Limited', maxApprovedAmount: 90_000, reasons: ['Supera la capacidad de pago'],
    } as CreditEvaluation;
    expect(creditProblem(null, 100_000, null)).toContain('cliente');
    expect(creditProblem(null, 100_000, 7)).toContain('Evalúa');
    expect(creditProblem(evaluation, 100_000, 7)).toContain('10000.00');
    expect(creditProblem(evaluation, 90_000, 7)).toBeNull();
    expect(creditProblem({ ...evaluation, decision: 'Rejected' }, 1, 7)).toContain('rechazado');
    expect(creditProblem(evaluation, 50, 8)).toContain('Evalúa');
  });
});

describe('SalesPage', () => {
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SalesPage],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), provideToastr()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  /** Catálogo de clientes y existencias del almacén se recargan solos (al iniciar, cambiar de almacén y tras vender). */
  function flushBackground(): void {
    http.match((req) => req.url === `${api}/customer-directory`).forEach((req) => req.flush([]));
    http.match((req) => req.url === `${api}/sales/stock`).forEach((req) => req.flush([]));
    http.match((req) => req.url.endsWith('/credit-history')).forEach((req) => req.flush([]));
  }

  afterEach(() => {
    flushBackground();
    http.verify();
  });

  async function create() {
    const fixture = TestBed.createComponent(SalesPage);
    await fixture.whenStable();
    http.expectOne((req) => req.url === `${api}/materials`).flush([material(1), material(2, { isSellable: false })]);
    http.expectOne((req) => req.url === `${api}/warehouses`).flush([{ id: 1, code: 'MTZ', name: 'Matriz', address: '', type: 'Branch', latitude: null, longitude: null }]);
    http.expectOne((req) => req.url === `${api}/suppliers`).flush([]);
    http.expectOne(`${api}/Auth/me`).flush({ username: 'ventas', role: 'Sales', warehouseId: 1, warehouseName: 'Matriz', isGlobal: false, isUnassigned: false });
    await fixture.whenStable();
    flushBackground();
    return fixture;
  }

  it('only offers sellable materials and requires the customer phone', async () => {
    const fixture = await create();
    const page = fixture.componentInstance;
    expect(page.materials().map((item) => item.id)).toEqual([1]);

    page.customer = 'Constructora';
    page.deliveryAddress = 'Calle 60 #500';
    page.sector = 'Centro';
    page.addLine(material(1));
    page.createSale();

    expect(page.error()).toContain('celular');
    http.expectNone(`${api}/sales/orders`);
  });

  it('sends a multi-line sale with the cash payment and shows the change', async () => {
    const fixture = await create();
    const page = fixture.componentInstance;
    page.customer = 'Constructora';
    page.customerPhone = '999 123 4567';
    page.deliveryAddress = 'Calle 60 #500';
    page.sector = 'Centro';
    page.addLine(material(1));
    page.addLine(material(3, { suggestedPrice: 0 })); // sin precio: lo cotiza el servidor
    page.updateLine(0, { quantity: 2 });
    page.amountTendered.set(500);

    expect(page.totals().total).toBe(232);
    expect(page.change()).toBe(268);
    expect(page.weight()).toBe(30);

    page.createSale();
    const request = http.expectOne(`${api}/sales/orders`);
    expect(request.request.body.customerPhone).toBe('9991234567');
    expect(request.request.body.lines).toEqual([
      { materialId: 1, quantity: 2, unitPrice: 100, fulfillmentAction: 'Reserve', supplierId: null },
      { materialId: 3, quantity: 1, unitPrice: null, fulfillmentAction: 'Reserve', supplierId: null },
    ]);
    expect(request.request.body.payment).toEqual({
      method: 'Cash', instrument: 'Cash', amountTendered: 500, reference: null, downPayment: null, downPaymentInstrument: null,
    });
    expect(request.request.body.customerId).toBeNull();

    request.flush({ id: 9, folio: 'VENTA-000009', total: 232, balanceDue: 0, changeGiven: 268, lines: [], payments: [] });
    await fixture.whenStable();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('VENTA-000009');
    expect(page.lines()).toEqual([]);
  });

  it('registers a payment against a pending credit balance', async () => {
    const fixture = await create();
    const page = fixture.componentInstance;

    page.findPendingSale(9);
    http.expectOne(`${api}/sales/orders/9`).flush({ id: 9, folio: 'VENTA-000009', customer: 'X', total: 580, amountPaid: 116, balanceDue: 464, paymentMethod: 'Credit', paymentStatus: 'Partial', lines: [], payments: [] });
    expect(page.collectAmount()).toBe(464);

    page.collectAmount.set(200);
    page.collectTendered.set(200);
    page.collect();
    const payment = http.expectOne(`${api}/sales/orders/9/payments`);
    expect(payment.request.body).toEqual({ instrument: 'Cash', amount: 200, amountTendered: 200, reference: null, notes: null });
    payment.flush({ id: 9, folio: 'VENTA-000009', customer: 'X', total: 580, amountPaid: 316, balanceDue: 264, paymentMethod: 'Credit', paymentStatus: 'Partial', lines: [], payments: [] });
    expect(page.pendingSale()?.balanceDue).toBe(264);
  });

  it('evaluates the candidate customer and sends a PPD credit sale with the approved evaluation', async () => {
    const fixture = await create();
    const page = fixture.componentInstance;
    page.customerPhone = '9991234567';
    page.deliveryAddress = 'Calle 60 #500';
    page.sector = 'Centro';
    page.addLine(material(1));
    page.updateLine(0, { quantity: 10 }); // 1,160 con IVA
    page.downPayment.set(160);
    page.amountTendered.set(160);

    page.setMethod('Credit');
    http.expectOne((req) => req.url === `${api}/accounting/customers` && req.params.get('creditOnly') === 'true').flush([
      { id: 7, legalName: 'CONSTRUCTORA DEL SURESTE', taxId: 'CSU0101011A1', phone: '9991234567', declaredMonthlyIncome: 90000, overdueBalance: 0, isCreditCandidate: true },
    ]);
    page.selectCustomer(7);
    expect(page.customer).toBe('CONSTRUCTORA DEL SURESTE');
    expect(page.creditIssue()).toContain('Evalúa');
    // Se muestra el historial vigente que entregó el cliente (ya no hay autorización ni consulta al buró).
    http.expectOne(`${api}/customer-directory/7/credit-history`).flush([
      { id: 3, documentTypeLabel: 'Reporte de Buró de Crédito entregado por el cliente', score: 720, verdict: 'Favorable', verdictLabel: 'Favorable',
        expiresAtUtc: '2027-02-01T00:00:00', isCurrent: true },
    ]);
    expect(page.creditHistoryLabel()).toBe('Favorable · score 720 · Reporte de Buró de Crédito entregado por el cliente · vence 2027-02-01');

    page.evaluateCredit();
    const evaluation = http.expectOne(`${api}/accounting/credit/evaluations`);
    expect(evaluation.request.body).toEqual({ customerId: 7, requestedAmount: 1000, declaredMonthlyIncome: 90000 });
    evaluation.flush({ id: 4, customerId: 7, score: 720, scoreBand: 'Bueno', minimumScore: 600, scoreMin: 300, scoreMax: 850, decision: 'Approved',
      maxApprovedAmount: 1000, paymentCapacity: 90000, reasons: ['ok'], creditDays: 30, scoreProvided: true, creditHistoryReviewId: 3 });
    await fixture.whenStable();
    expect(page.creditIssue()).toBeNull();
    expect((fixture.nativeElement as HTMLElement).querySelector('[role="meter"]')?.getAttribute('aria-valuenow')).toBe('720');

    page.createSale();
    const sale = http.expectOne(`${api}/sales/orders`);
    expect(sale.request.body.customerId).toBe(7);
    expect(sale.request.body.payment).toEqual({
      method: 'Credit', amountTendered: 160, reference: null, downPayment: 160, downPaymentInstrument: 'Cash', creditEvaluationId: 4,
    });
    sale.flush({ id: 11, folio: 'VENTA-000011', total: 1160, balanceDue: 1000, lines: [], payments: [],
      fiscal: { invoiceId: 21, invoiceSerie: 'A', invoiceFolio: '21', invoiceStatus: 'Stamped', invoiceUuid: 'AAAA', paymentMethodCode: 'PPD', dueDate: '2026-12-08T00:00:00', complements: [] } });
    await fixture.whenStable();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Ticket de venta parcial');
    expect(text).toContain('2026-12-08');
    expect(page.evaluation()).toBeNull();
  });

  it('opens quotes on the seller own warehouse (not the first one alphabetically) and reloads on warehouse change', async () => {
    const fixture = TestBed.createComponent(SalesPage);
    const page = fixture.componentInstance;
    page.selectTab('quotes');
    await fixture.whenStable();
    // Sin almacén todavía: no se pide nada (antes se pedía con warehouseId nulo y nunca se volvía a cargar).
    http.expectNone((req) => req.url === `${api}/sales/quotes`);

    http.expectOne((req) => req.url === `${api}/materials`).flush([]);
    http.expectOne((req) => req.url === `${api}/warehouses`).flush([
      { id: 7, code: 'OFI', name: 'Construpac Oficinas', address: '', type: 'Branch', latitude: null, longitude: null },
      { id: 1, code: 'MTZ', name: 'Matriz Mérida', address: '', type: 'Branch', latitude: null, longitude: null },
    ]);
    http.expectOne((req) => req.url === `${api}/suppliers`).flush([]);
    http.expectNone((req) => req.url === `${api}/sales/quotes`); // Falta saber el almacén del usuario.
    http.expectOne(`${api}/Auth/me`).flush({ username: 'ventas', role: 'Sales', warehouseId: 1, warehouseName: 'Matriz Mérida', isGlobal: false, isUnassigned: false });
    await fixture.whenStable();

    // Un vendedor asignado solo puede operar su sucursal: se elige sola y es la única opción (otras darían 403).
    expect(page.warehouseId()).toBe(1);
    expect(page.saleWarehouses().map((item) => item.id)).toEqual([1]);
    expect(page.transferDestinations().map((item) => item.id)).toEqual([7]);
    const first = http.expectOne((req) => req.url === `${api}/sales/quotes`);
    expect(first.request.params.get('warehouseId')).toBe('1');
    expect(page.quotesLoading()).toBe(true);
    first.flush([{ id: 5, folio: 'COT-000005', customerId: 3, customerName: 'Montebello', warehouseId: 1, total: 1160, validUntil: '2026-12-01T00:00:00',
      status: 'Draft', isExpired: false, lines: [], invoiceStatus: null, invoiceId: null }]);
    await fixture.whenStable();
    expect(page.quotesLoading()).toBe(false);
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('COT-000005');

    // Un rol global (p. ej. Contabilidad) sí ve todos los almacenes y al cambiar de almacén se recarga.
    page.scope.set({ username: 'conta', role: 'Accounting', warehouseId: null, warehouseName: null, isGlobal: true, isUnassigned: false });
    expect(page.saleWarehouses().map((item) => item.id)).toEqual([7, 1]);
    page.warehouseId.set(7);
    await fixture.whenStable();
    const second = http.expectOne((req) => req.url === `${api}/sales/quotes`);
    expect(second.request.params.get('warehouseId')).toBe('7');
    second.flush('falló', { status: 500, statusText: 'Server Error' });
    await fixture.whenStable();
    expect(page.quotes()).toEqual([]);
    expect(page.quotesError()).toBeTruthy();
    flushBackground();
  });

  it('shows the frequency badge on the label line so the catalog select keeps its position', async () => {
    const fixture = await create();
    const page = fixture.componentInstance;
    page.directory.set([{ id: 3, legalName: 'MONTEBELLO', isFrequent: true, isActive: true } as never]);
    page.selectDirectoryCustomer(3);
    await fixture.whenStable();
    const field = (fixture.nativeElement as HTMLElement).querySelector('.field__label')!.closest('.field')!;
    expect(field.querySelector('select')).not.toBeNull();
    expect(field.querySelector('.field__label .badge')?.textContent).toContain('Frecuente');
    expect(field.lastElementChild?.querySelector('.badge')).toBeNull();
  });

  it('blocks the evaluation when the customer has no current delivered history and hides the score gauge without score', async () => {
    const fixture = await create();
    const page = fixture.componentInstance;
    page.setMethod('Credit');
    http.expectOne((req) => req.url === `${api}/accounting/customers`).flush([{ id: 7, legalName: 'X', declaredMonthlyIncome: 90000, isCreditCandidate: true, overdueBalance: 0 }]);
    page.selectCustomer(7);
    http.expectOne(`${api}/customer-directory/7/credit-history`).flush([{ id: 1, isCurrent: false }]);
    await fixture.whenStable();

    const root = fixture.nativeElement as HTMLElement;
    expect(page.creditHistoryLabel()).toBe('Sin historial vigente');
    expect(root.textContent).toContain('Regístralo en Clientes');
    expect([...root.querySelectorAll('button')].find((button) => button.textContent?.includes('Evaluar crédito'))?.disabled).toBe(true);
    expect(root.textContent).not.toContain('autorizó consultar su buró');

    // Con un historial sin score, la evaluación no muestra medidor: decide el dictamen.
    page.evaluation.set({ id: 5, customerId: 7, score: 0, scoreBand: 'Sin score (dictamen del revisor)', decision: 'Approved', maxApprovedAmount: 1000,
      paymentCapacity: 90000, reasons: [], creditDays: 30, scoreProvided: false } as unknown as CreditEvaluation);
    await fixture.whenStable();
    expect(root.querySelector('[role="meter"]')).toBeNull();
    expect(root.textContent).toContain('decidieron el dictamen del revisor');
  });

  it('keeps the seller on cash when the credit would exceed the approved amount', async () => {
    const fixture = await create();
    const page = fixture.componentInstance;
    page.customer = 'Constructora';
    page.customerPhone = '9991234567';
    page.deliveryAddress = 'Calle 60 #500';
    page.sector = 'Centro';
    page.addLine(material(1));
    page.updateLine(0, { quantity: 1000, unitPrice: 100, taxRate: 0 });

    page.setMethod('Credit');
    http.expectOne((req) => req.url === `${api}/accounting/customers`).flush([{ id: 7, legalName: 'X', declaredMonthlyIncome: 90000, isCreditCandidate: true, overdueBalance: 0 }]);
    page.selectCustomer(7);
    page.evaluation.set({ id: 4, customerId: 7, decision: 'Limited', maxApprovedAmount: 90000, reasons: [] } as unknown as CreditEvaluation);

    page.createSale();
    expect(page.error()).toContain('supera lo aprobado');
    http.expectNone(`${api}/sales/orders`);
  });
});
