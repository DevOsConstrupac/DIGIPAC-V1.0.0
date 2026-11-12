import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../../../../environments/environment';
import { Material } from '../../../../core/models/inventory.model';
import { SaleLineDraft, estimateTotals, normalizePhone, paymentProblem } from './sales-form';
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
    expect(paymentProblem({ ...base, method: 'Credit', downPayment: 696 }, 696)).toContain('contado');
    expect(paymentProblem({ ...base, method: 'Credit', downPayment: 0 }, 696)).toBeNull();
    expect(paymentProblem({ ...base, method: 'Credit', downPayment: 100, downPaymentInstrument: 'Card' }, 696)).toContain('referencia');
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

  afterEach(() => http.verify());

  async function create() {
    const fixture = TestBed.createComponent(SalesPage);
    await fixture.whenStable();
    http.expectOne((req) => req.url === `${api}/materials`).flush([material(1), material(2, { isSellable: false })]);
    http.expectOne((req) => req.url === `${api}/warehouses`).flush([{ id: 1, code: 'MTZ', name: 'Matriz', address: '', type: 'Branch', latitude: null, longitude: null }]);
    http.expectOne((req) => req.url === `${api}/suppliers`).flush([]);
    await fixture.whenStable();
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
    expect(request.request.body.payment).toEqual({ method: 'Cash', amountTendered: 500, reference: null, downPayment: null, downPaymentInstrument: null });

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
});
