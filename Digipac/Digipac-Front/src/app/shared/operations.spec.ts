import { provideHttpClient, withInterceptors, HttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../environments/environment';
import { isAllowedForReadOnly } from '../core/interceptors/read-only.interceptor';
import { FiscalCustomer } from '../core/models/accounting.model';
import { SALES_RETURN_ROLES, canAccess, canWrite } from '../core/security/access';
import { Auth } from '../core/services/auth';
import { BRANCH_CONTEXT_HEADER, BranchContext, branchContextInterceptor } from '../core/services/branches';
import { CustomerDirectoryItem } from '../core/services/commercial';
import { estimateRefund, estimateReturnTotal, parseBankCsv } from '../core/services/operations';
import { AccountingPage, sortCustomers } from '../features/accounting/accounting-page';
import { branchProblem } from '../features/branches/branches-page';
import { CustomersPage, creditHistoryProblem } from '../features/customers/customers-page';

const api = environment.apiBaseUrl;

describe('Sucursales', () => {
  it('valida la sucursal antes de enviarla (ubicación para ruteo y serie fiscal)', () => {
    const base = { code: 'PTE', name: 'Poniente', address: 'Calle 50 #100', city: null, state: null, postalCode: null, latitude: 21, longitude: -89.7,
      invoiceSerie: 'PTE', mainWarehouseId: null, createMainWarehouse: true, isActive: true };
    expect(branchProblem(base)).toBeNull();
    expect(branchProblem({ ...base, latitude: null })).toContain('Ubica la sucursal');
    expect(branchProblem({ ...base, invoiceSerie: 'serie con espacios' })).toContain('serie fiscal');
  });

  it('solo IT, Administración y Dirección entran al módulo; Administración y Dirección pueden guardar sucursales', () => {
    expect(['IT', 'Administrator', 'Direction'].every((role) => canAccess(role, 'branches'))).toBe(true);
    expect(['Accounting', 'Sales', 'Logistics'].some((role) => canAccess(role, 'branches'))).toBe(false);
    expect(isAllowedForReadOnly('POST', `${api}/branches`)).toBe(true);
    expect(isAllowedForReadOnly('PUT', `${api}/branches/4`)).toBe(true);
    expect(isAllowedForReadOnly('POST', `${api}/sales/orders`)).toBe(false);
  });

  function setup(role: string) {
    sessionStorage.removeItem('digipac.branchContext');
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withInterceptors([branchContextInterceptor])), provideHttpClientTesting(), { provide: Auth, useValue: { getRole: () => role } }],
    });
    return { http: TestBed.inject(HttpClient), mock: TestBed.inject(HttpTestingController), context: TestBed.inject(BranchContext) };
  }

  it('un rol global trabaja dentro de la sucursal elegida: el encabezado viaja en cada petición', () => {
    const { http, mock, context } = setup('Direction');
    context.select({ id: 3, code: 'NTE', name: 'Norte', operatingWarehouseId: 3, isActive: true });
    http.get(`${api}/sales/quotes`).subscribe();
    expect(mock.expectOne(`${api}/sales/quotes`).request.headers.get(BRANCH_CONTEXT_HEADER)).toBe('3');
    context.select(null);
    http.get(`${api}/sales/quotes`).subscribe();
    expect(mock.expectOne(`${api}/sales/quotes`).request.headers.has(BRANCH_CONTEXT_HEADER)).toBe(false);
    mock.verify();
  });

  it('un rol de sucursal nunca envía contexto aunque haya uno guardado', () => {
    const { http, mock, context } = setup('Sales');
    context.select({ id: 3, code: 'NTE', name: 'Norte', operatingWarehouseId: 3, isActive: true });
    http.get(`${api}/sales/quotes`).subscribe();
    expect(mock.expectOne(`${api}/sales/quotes`).request.headers.has(BRANCH_CONTEXT_HEADER)).toBe(false);
    mock.verify();
    context.select(null);
  });
});

describe('Devoluciones y conciliación', () => {
  it('estima la nota de crédito y el reembolso como la API', () => {
    const lines = [{ salesOrderLineId: 1, materialId: 1, sourceKey: 'CEM', description: 'Cemento', unitOfMeasure: 'SACO', sold: 10, returned: 0, returnable: 10, unitPrice: 100, taxRate: 16 }];
    const total = estimateReturnTotal(lines, { 1: 4 });
    expect(total).toBe(464);
    expect(estimateRefund({ total: 1160, amountPaid: 1160, returnedAmount: 0, refundedAmount: 0 }, total)).toBe(464);
    expect(estimateRefund({ total: 1160, amountPaid: 0, returnedAmount: 0, refundedAmount: 0 }, total)).toBe(0);
    expect(estimateRefund({ total: 1160, amountPaid: 900, returnedAmount: 0, refundedAmount: 0 }, total)).toBe(204);
    expect(canWrite('Accounting', SALES_RETURN_ROLES) && canWrite('Sales', SALES_RETURN_ROLES)).toBe(true);
    expect(canWrite('Direction', SALES_RETURN_ROLES)).toBe(false);
  });

  it('lee el CSV del estado de cuenta con encabezado, «;» y comillas', () => {
    const csv = 'Fecha;Descripción;Referencia;Importe\n2026-10-16;"DEP TERMINAL; LOTE 12";883421;116.00\n16/10/2026;SPEI RECIBIDO;SPEI-77;1,230.50\n2026-10-17;COMISION;;0\n';
    expect(parseBankCsv(csv)).toEqual([
      { date: '2026-10-16', description: 'DEP TERMINAL; LOTE 12', reference: '883421', amount: 116 },
      { date: '16/10/2026', description: 'SPEI RECIBIDO', reference: 'SPEI-77', amount: 1230.5 },
    ]);
    expect(parseBankCsv('2026-10-16,Cargo por reembolso,-58.00')).toEqual([{ date: '2026-10-16', description: 'Cargo por reembolso', reference: null, amount: -58 }]);
  });
});

const fiscalCustomer = (id: number, name: string, balance = 0): FiscalCustomer => ({
  id, customerCode: `C-${id}`, legalName: name, taxId: null, fiscalRegime: '601', cfdiUse: 'G03', fiscalPostalCode: '97000', contactName: '', phone: '',
  email: '', defaultDeliveryAddress: '', isCreditCandidate: false, creditLimit: null, creditDays: 30, declaredMonthlyIncome: null, openBalance: balance,
  overdueBalance: 0, fiscalProblems: [],
} as unknown as FiscalCustomer);

describe('Contabilidad · Clientes y crédito', () => {
  it('ordena de forma estable: ante empate conserva el orden por Id', () => {
    const items = [fiscalCustomer(3, 'Beta', 10), fiscalCustomer(1, 'Alfa', 10), fiscalCustomer(2, 'Alfa', 50)];
    expect(sortCustomers(items, 'name').map((item) => item.id)).toEqual([1, 2, 3]);
    expect(sortCustomers(items, 'balance').map((item) => item.id)).toEqual([2, 1, 3]);
    expect(sortCustomers(sortCustomers(items, 'balance'), 'balance').map((item) => item.id)).toEqual([2, 1, 3]);
  });

  it('el editor se abre bajo la fila del cliente, con botón Cerrar, y la paginación no reordena filas', async () => {
    await TestBed.configureTestingModule({
      imports: [AccountingPage],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), provideToastr(), { provide: Auth, useValue: { getRole: () => 'Accounting' } }],
    }).compileComponents();
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(AccountingPage);
    await fixture.whenStable();
    http.match(() => true).forEach((req) => req.flush(req.request.url.endsWith('/invoices') ? { items: [], total: 0, counts: { stamped: 0, pending: 0, error: 0, cancelled: 0 } } : null));

    const page = fixture.componentInstance;
    page.select('customers');
    http.expectOne((req) => req.url === `${api}/accounting/customers`)
      .flush(Array.from({ length: 30 }, (_, index) => fiscalCustomer(index + 1, `Cliente ${String(index + 1).padStart(2, '0')}`)));
    await fixture.whenStable();

    const root = fixture.nativeElement as HTMLElement;
    const rows = () => Array.from(root.querySelectorAll('.customers-table tbody tr'));
    expect(rows().length).toBe(25);
    expect(root.querySelector('.customers-table table')?.querySelector('colgroup')).not.toBeNull();

    page.editCustomer(page.pagedCustomers()[2]);
    await fixture.whenStable();
    const all = rows();
    const editedIndex = all.findIndex((row) => row.textContent?.includes('Cliente 03'));
    expect(all[editedIndex + 1].classList.contains('detail-row')).toBe(true);
    const closeButton = all[editedIndex + 1].querySelector<HTMLButtonElement>('button[aria-label="Cerrar el formulario del cliente"]');
    expect(closeButton).not.toBeNull();
    closeButton!.click();
    await fixture.whenStable();
    expect(root.querySelector('.customers-table .detail-row')).toBeNull();

    page.customerPage.set(2);
    await fixture.whenStable();
    expect(page.pagedCustomers().map((item) => item.id)).toEqual([26, 27, 28, 29, 30]);
    page.customerPage.set(1);
    await fixture.whenStable();
    expect(page.pagedCustomers()[0].id).toBe(1);
    http.match(() => true).forEach((req) => req.flush(null));
  });
});

const directoryItem = (id: number, name: string): CustomerDirectoryItem => ({
  id, customerCode: `C-${id}`, legalName: name, taxId: 'CEE101010AA1', contactName: '', phone: '9991234567', email: '', defaultDeliveryAddress: 'Calle 1',
  defaultSector: null, isActive: true, salesLast180Days: 0, amountLast180Days: 0, lastSaleAtUtc: null, isFrequent: false, classificationSource: 'Automatic',
  frequencyOverrideReason: null, isCreditCandidate: false, creditLimit: null, creditDays: 30, openBalance: 0, lastBureauScore: null, lastBureauAtUtc: null,
  pendingCreditRequestId: null,
});

describe('Clientes · ficha contextual', () => {
  it('despliega la ficha directamente debajo de la fila elegida con el historial crediticio entregado', async () => {
    await TestBed.configureTestingModule({
      imports: [CustomersPage],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), provideToastr(), { provide: Auth, useValue: { getRole: () => 'Sales' } }],
    }).compileComponents();
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(CustomersPage);
    await fixture.whenStable();
    http.expectOne((req) => req.url === `${api}/customer-directory`).flush([directoryItem(1, 'Alfa'), directoryItem(2, 'Beta'), directoryItem(3, 'Gamma')]);
    await fixture.whenStable();

    const root = fixture.nativeElement as HTMLElement;
    const beta = Array.from(root.querySelectorAll('tbody tr')).find((row) => row.textContent?.includes('Beta'))!;
    beta.querySelector<HTMLButtonElement>('button')!.click();
    // Ya no se pide la autorización para consultar el buró: se cargan los historiales que entregó el cliente.
    http.expectOne(`${api}/customer-directory/2/credit-history`).flush([]);
    http.expectNone(`${api}/customer-directory/2/bureau-consent`);
    await fixture.whenStable();

    const rows = Array.from(root.querySelectorAll(':scope table > tbody > tr'));
    const betaIndex = rows.findIndex((row) => row.textContent?.includes('Beta') && !row.classList.contains('detail-row'));
    expect(rows[betaIndex + 1].classList.contains('detail-row')).toBe(true);
    expect(rows[betaIndex + 1].textContent).toContain('Historial crediticio y comportamiento');
    expect(rows[betaIndex + 1].textContent).toContain('No se consulta el buró');
    expect(rows[betaIndex + 2].textContent).toContain('Gamma'); // el resto de la tabla queda debajo de la ficha
    expect(rows[betaIndex + 1].textContent).toContain('Registrar historial');
    expect(rows[betaIndex + 1].textContent).not.toContain('Consultar buró');
    http.verify();
  });

  it('registra el historial entregado con score opcional y PDF, y muestra el vigente', async () => {
    await TestBed.configureTestingModule({
      imports: [CustomersPage],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), provideToastr(), { provide: Auth, useValue: { getRole: () => 'Accounting' } }],
    }).compileComponents();
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(CustomersPage);
    await fixture.whenStable();
    http.expectOne((req) => req.url === `${api}/customer-directory`).flush([directoryItem(2, 'Beta')]);
    const page = fixture.componentInstance;
    const customer = page.customers()[0];
    page.open(customer);
    http.expectOne(`${api}/customer-directory/2/credit-history`).flush([]);

    // Validación local: desfavorable sin explicación no se envía.
    page.historyForm = { ...page.historyForm, documentType: 'CommercialReferences', documentReference: 'REF-114', verdict: 'Unfavorable', notes: '' };
    page.recordHistory(customer);
    http.expectNone(`${api}/customer-directory/2/credit-history`);

    page.historyForm = { ...page.historyForm, verdict: 'Favorable', score: null, externalMonthlyDebt: 5000 };
    page.historyFile = new File(['%PDF-1.4'], 'referencias.pdf', { type: 'application/pdf' });
    page.recordHistory(customer);
    const post = http.expectOne((req) => req.method === 'POST' && req.url === `${api}/customer-directory/2/credit-history`);
    const form = post.request.body as FormData;
    expect([form.get('documentType'), form.get('documentReference'), form.get('verdict'), form.get('externalMonthlyDebt')])
      .toEqual(['CommercialReferences', 'REF-114', 'Favorable', '5000']);
    expect(form.get('score')).toBeNull(); // sin score: el documento no lo traía
    expect((form.get('attachment') as File).name).toBe('referencias.pdf');
    post.flush({ id: 9, customerId: 2, documentType: 'CommercialReferences', documentTypeLabel: 'Referencias comerciales', documentReference: 'REF-114',
      reportDate: '2026-11-20T00:00:00', score: null, scoreBand: null, externalMonthlyDebt: 5000, verdict: 'Favorable', verdictLabel: 'Favorable', notes: null,
      hasAttachment: true, attachmentFileName: 'referencias.pdf', attachmentSizeBytes: 8, reviewedByUserId: 'conta', reviewedAtUtc: '2026-11-23T18:00:00',
      expiresAtUtc: '2027-02-21T18:00:00', isCurrent: true });
    await fixture.whenStable();

    expect(page.histories().map((item) => [item.id, item.isCurrent])).toEqual([[9, true]]);
    expect(page.historyForm.documentReference).toBe('');
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Vigente');
    http.verify();
  });
});

describe('creditHistoryProblem', () => {
  const form = { documentType: 'CustomerReport' as const, documentReference: 'BC-1', reportDate: '2026-11-20', score: null as number | null,
    externalMonthlyDebt: null as number | null, verdict: 'Favorable' as const, notes: '' };

  it('acepta un historial sin score y valida fecha, rango, dictamen y PDF', () => {
    expect(creditHistoryProblem(form, null, '2026-11-23')).toBeNull();
    expect(creditHistoryProblem({ ...form, documentReference: 'x' }, null, '2026-11-23')).toContain('folio');
    expect(creditHistoryProblem({ ...form, reportDate: '2026-11-24' }, null, '2026-11-23')).toContain('futura');
    expect(creditHistoryProblem({ ...form, score: 900 }, null, '2026-11-23')).toContain('300 a 850');
    expect(creditHistoryProblem({ ...form, verdict: 'Unfavorable' as never, notes: 'mal' }, null, '2026-11-23')).toContain('desfavorable');
    expect(creditHistoryProblem(form, { name: 'foto.jpg', size: 10 }, '2026-11-23')).toContain('PDF');
    expect(creditHistoryProblem(form, { name: 'buro.pdf', size: 11 * 1024 * 1024 }, '2026-11-23')).toContain('10 MB');
  });
});
