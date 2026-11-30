import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { environment } from '../../../environments/environment';
import { receivableSemaphore, scorePercent, scoreTone } from '../models/accounting.model';
import { AccountingService, DownloadedFile, fileNameFrom } from './accounting';

const api = `${environment.apiBaseUrl}/accounting`;

describe('accounting model helpers', () => {
  it('computes the receivable semaphore with the 30-day due date rule', () => {
    const today = new Date(2026, 10, 8);
    expect(receivableSemaphore('2026-12-08T00:00:00', today)).toBe('Current');
    expect(receivableSemaphore('2026-11-12T00:00:00', today)).toBe('DueSoon');
    expect(receivableSemaphore('2026-11-08T00:00:00', today)).toBe('DueSoon');
    expect(receivableSemaphore('2026-11-07T00:00:00', today)).toBe('Overdue');
    expect(receivableSemaphore('2026-01-01T00:00:00', today, 'Paid')).toBe('Paid');
  });

  it('places the bureau score on the 300-850 bar and colors it against the minimum', () => {
    expect(scorePercent(300)).toBe(0);
    expect(scorePercent(850)).toBe(100);
    expect(scorePercent(575)).toBe(50);
    expect(scorePercent(1000)).toBe(100);
    expect(scoreTone(540, 600)).toBe('danger');
    expect(scoreTone(640, 600)).toBe('warning');
    expect(scoreTone(720, 600)).toBe('success');
  });

  it('reads the download name from Content-Disposition', () => {
    expect(fileNameFrom('attachment; filename=reporte.pdf; filename*=UTF-8\'\'reporte-fiscal_EKU.pdf', 'x.pdf')).toBe('reporte-fiscal_EKU.pdf');
    expect(fileNameFrom('attachment; filename="A-12.xml"', 'x.xml')).toBe('A-12.xml');
    expect(fileNameFrom(null, 'fallback.pdf')).toBe('fallback.pdf');
  });
});

describe('AccountingService', () => {
  let service: AccountingService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(AccountingService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('downloads the fiscal report as PDF or Excel with the requested period', () => {
    let pdf: DownloadedFile | undefined;
    service.exportFiscalReport({ from: '2026-11-01', to: '2026-11-30', warehouseId: 2 }, 'pdf').subscribe((file) => (pdf = file));

    const request = http.expectOne((req) => req.url === `${api}/reports/fiscal/export`);
    expect(request.request.params.get('format')).toBe('pdf');
    expect(request.request.params.get('from')).toBe('2026-11-01');
    expect(request.request.params.get('to')).toBe('2026-11-30');
    expect(request.request.params.get('warehouseId')).toBe('2');
    expect(request.request.responseType).toBe('blob');
    request.flush(new Blob(['%PDF-1.4'], { type: 'application/pdf' }), {
      headers: { 'Content-Disposition': 'attachment; filename="reporte-fiscal_EKU9003173C9_20261101-20261130.pdf"' },
    });

    expect(pdf?.fileName).toBe('reporte-fiscal_EKU9003173C9_20261101-20261130.pdf');
    expect(pdf?.blob.size).toBeGreaterThan(0);

    service.exportFiscalReport({ warehouseId: null }, 'xlsx').subscribe();
    const excel = http.expectOne((req) => req.url === `${api}/reports/fiscal/export`);
    expect(excel.request.params.get('format')).toBe('xlsx');
    expect(excel.request.params.has('warehouseId')).toBe(false);
    excel.flush(new Blob(['PK']));
  });

  it('stamps immediately with corrected receiver data and cancels with a SAT reason', () => {
    service.stamp(5, { receiverPostalCode: '97000', updateCustomerProfile: true }).subscribe();
    const stamp = http.expectOne(`${api}/invoices/5/stamp`);
    expect(stamp.request.method).toBe('POST');
    expect(stamp.request.body).toEqual({ receiverPostalCode: '97000', updateCustomerProfile: true });
    stamp.flush({});

    service.cancel(5, '03').subscribe();
    const cancel = http.expectOne(`${api}/invoices/5/cancel`);
    expect(cancel.request.body).toEqual({ reason: '03', replacementUuid: null });
    cancel.flush({});
  });

  it('registers a receivable payment that requests the payment complement (REP)', () => {
    service.registerPayment(3, { instrument: 'BankTransfer', amount: 500, amountTendered: null, reference: 'SPEI-1', notes: null, generateComplement: true }).subscribe();
    const request = http.expectOne(`${api}/receivables/3/payments`);
    expect(request.request.body.generateComplement).toBe(true);
    request.flush({});

    service.receivables({ semaphore: 'Overdue', search: '' }).subscribe();
    const list = http.expectOne((req) => req.url === `${api}/receivables`);
    expect(list.request.params.get('semaphore')).toBe('Overdue');
    expect(list.request.params.has('search')).toBe(false);
    list.flush({ items: [], summary: {} });
  });

  it('evaluates credit with the requested amount and declared income', () => {
    service.evaluateCredit({ customerId: 7, requestedAmount: 100_000, declaredMonthlyIncome: 90_000 }).subscribe();
    const request = http.expectOne(`${api}/credit/evaluations`);
    expect(request.request.body).toEqual({ customerId: 7, requestedAmount: 100_000, declaredMonthlyIncome: 90_000 });
    request.flush({});
  });
});
