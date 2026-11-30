import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../../environments/environment';
import { CfdiInvoice } from '../../core/models/accounting.model';
import { Auth } from '../../core/services/auth';
import { AccountingPage, localDate } from './accounting-page';

describe('localDate', () => {
  it('uses the local calendar day, not the UTC one (after 18:00 in Mérida UTC is already tomorrow)', () => {
    expect(localDate(new Date(2026, 10, 17, 23, 30))).toBe('2026-11-17');
    expect(localDate(new Date(2026, 0, 5, 0, 1))).toBe('2026-01-05');
  });
});

const api = environment.apiBaseUrl;

const invoice = (overrides: Partial<CfdiInvoice> = {}): CfdiInvoice => ({
  id: 1, type: 'Income', serie: 'A', folio: '1', deliveryOrderId: 9, orderFolio: 'VENTA-000009', relatedInvoiceId: null,
  paymentMethodCode: 'PUE', paymentFormCode: '04', receiverRfc: 'XAXX010101000', receiverName: 'PUBLICO EN GENERAL',
  receiverFiscalRegime: '616', receiverPostalCode: '42501', cfdiUse: 'S01', subtotal: 1000, discount: 0, ivaAmount: 160,
  iepsAmount: 0, total: 1160, status: 'Stamped', uuid: '6F9619FF-8B86-4D01-B42D-00CF4FC964FF', stampedAtUtc: '2026-11-08T18:00:00Z',
  pacProvider: 'Sandbox', isSandbox: true, stampAttempts: 1, errorKind: 'None', lastError: null, createdAtUtc: '2026-11-08T18:00:00Z',
  cancelledAtUtc: null, cancellationReason: null, warehouseId: 1, ...overrides,
});

describe('AccountingPage', () => {
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AccountingPage],
      providers: [
        provideRouter([]), provideHttpClient(), provideHttpClientTesting(), provideToastr(),
        { provide: Auth, useValue: { getRole: () => 'Accounting' } },
      ],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function create() {
    const fixture = TestBed.createComponent(AccountingPage);
    await fixture.whenStable();
    http.expectOne(`${api}/accounting/catalogs`).flush({
      company: { legalName: 'ESCUELA KEMPER URGATE', rfc: 'EKU9003173C9', fiscalRegime: '601', postalCode: '42501', invoiceSerie: 'A', paymentSerie: 'P' },
      pac: { providerName: 'Sandbox', isSandbox: true },
      fiscalRegimes: [{ code: '601', label: 'General de Ley Personas Morales' }],
      cfdiUses: [{ code: 'G03', label: 'Gastos en general' }],
      cancellationReasons: [{ code: '02', label: 'Comprobante emitido con errores sin relación' }],
    });
    http.expectOne(`${api}/warehouses`).flush([{ id: 1, code: 'MTZ', name: 'Matriz' }]);
    http.expectOne((req) => req.url === `${api}/accounting/invoices`).flush({
      items: [invoice({ orderCancelled: true }), invoice({ id: 2, folio: '2', status: 'Error', uuid: null, errorKind: 'Pac', lastError: 'PAC_UNAVAILABLE: caída' })],
      total: 2,
      counts: { stamped: 1, pending: 0, error: 1, cancelled: 0 },
    });
    await fixture.whenStable();
    return fixture;
  }

  it('shows the fiscal monitor with every SAT status and retries stamping immediately', async () => {
    const fixture = await create();
    const page = fixture.componentInstance;
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(text).toContain('EKU9003173C9');
    expect(text).toContain('PAC en modo Sandbox');
    expect(text).toContain('Timbrada con UUID');
    expect(text).toContain('Error de timbrado');
    expect(text).toContain('6F9619FF-8B86-4D01-B42D-00CF4FC964FF');
    expect(text).toContain('Pedido cancelado');
    expect(page.canWrite).toBe(true);

    const retry = Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('button')).find((button) => button.textContent?.includes('Timbrar ahora'));
    retry!.click();
    const stamp = http.expectOne(`${api}/accounting/invoices/2/stamp`);
    expect(stamp.request.body).toEqual({});
    stamp.flush(invoice({ id: 2, folio: '2', status: 'Stamped', uuid: 'A1B2C3D4-0000-4000-8000-000000000002' }));

    expect(page.invoicePage()?.items[1].status).toBe('Stamped');
  });

  it('opens each CFDI detail inside its own row instead of at the bottom of the page', async () => {
    const fixture = await create();
    const host = fixture.nativeElement as HTMLElement;
    const detailButtons = () => Array.from(host.querySelectorAll('button')).filter((b) => /Detalle|Ocultar/.test(b.textContent ?? ''));

    detailButtons()[1].click();
    await fixture.whenStable();

    const rows = Array.from(host.querySelectorAll('.invoices-table tbody tr'));
    expect(rows).toHaveLength(3);
    expect(rows[2].classList).toContain('detail-row');
    expect(rows[2].textContent).toContain('CFDI A-2');
    expect(rows[2].textContent).toContain('PAC_UNAVAILABLE');
    expect(host.querySelector('section > article.detail')).toBeNull();

    detailButtons()[1].click();
    await fixture.whenStable();
    expect(host.querySelectorAll('.invoices-table .detail-row')).toHaveLength(0);
  });

  it('sends corrected receiver data when stamping from the detail', async () => {
    const fixture = await create();
    const page = fixture.componentInstance;
    const failed = page.invoicePage()!.items[1];

    page.openInvoice(failed);
    page.fix.receiverPostalCode = '97000';
    page.stamp(failed, true);

    const stamp = http.expectOne(`${api}/accounting/invoices/2/stamp`);
    expect(stamp.request.body.receiverPostalCode).toBe('97000');
    expect(stamp.request.body.updateCustomerProfile).toBe(true);
    stamp.flush(invoice({ id: 2, status: 'Stamped' }));
  });

  it('lists receivables with the traffic-light semaphore', async () => {
    const fixture = await create();
    fixture.componentInstance.select('receivables');
    http.expectOne((req) => req.url === `${api}/accounting/receivables`).flush({
      items: [{
        id: 3, deliveryOrderId: 9, orderFolio: 'VENTA-000009', customerId: 7, customerName: 'CONSTRUCTORA DEL SURESTE', customerRfc: 'CSU0101011A1',
        warehouseId: 1, originalAmount: 1160, paidAmount: 160, balance: 1000, issuedAtUtc: '2026-09-01T18:00:00Z', dueDate: '2026-10-01T00:00:00',
        creditDays: 30, daysToDue: -38, daysOverdue: 38, semaphore: 'Overdue', agingBucket: '31-60', status: 'Open', invoiceId: 1,
        invoiceUuid: 'X', invoiceStatus: 'Stamped', payments: [],
      }],
      summary: { totalBalance: 1000, current: 0, dueSoon: 0, overdue: 1000, accounts: 1, overdueAccounts: 1 },
    });
    await fixture.whenStable();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('.semaphore--Overdue')).not.toBeNull();
    expect(element.textContent).toContain('Vencido');
    expect(element.textContent).toContain('38 días vencida');
    expect(element.textContent).toContain('31-60 días');
  });

  it('downloads the fiscal report in PDF and Excel', async () => {
    const createUrl = vi.fn(() => 'blob:report');
    const revokeUrl = vi.fn();
    Object.assign(URL, { createObjectURL: createUrl, revokeObjectURL: revokeUrl });
    const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined);

    const fixture = await create();
    const page = fixture.componentInstance;
    page.select('report');
    http.expectOne((req) => req.url === `${api}/accounting/reports/fiscal`).flush(null);

    page.exportReport('pdf');
    const pdf = http.expectOne((req) => req.url === `${api}/accounting/reports/fiscal/export` && req.params.get('format') === 'pdf');
    pdf.flush(new Blob(['%PDF-1.4']), { headers: { 'Content-Disposition': 'attachment; filename="reporte-fiscal.pdf"' } });

    page.exportReport('xlsx');
    http.expectOne((req) => req.url === `${api}/accounting/reports/fiscal/export` && req.params.get('format') === 'xlsx').flush(new Blob(['PK']));

    expect(createUrl).toHaveBeenCalledTimes(2);
    expect(click).toHaveBeenCalledTimes(2);
    click.mockRestore();
  });
});
