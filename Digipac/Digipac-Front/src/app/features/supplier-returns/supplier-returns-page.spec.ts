import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../../environments/environment';
import { canAccess } from '../../core/security/access';
import { Auth } from '../../core/services/auth';
import { ReturnableReceiptLine, SupplierReturn, creditNoteVat, maxReturnable } from '../../core/services/supplier-returns';
import { SupplierReturnsPage } from './supplier-returns-page';

const api = environment.apiBaseUrl;
const line = (overrides: Partial<ReturnableReceiptLine> = {}): ReturnableReceiptLine => ({
  purchaseReceiptLineId: 5, materialId: 1, partNumber: 'CEM-50', description: 'Cemento', acceptedQuantity: 10, returnedQuantity: 2, returnableQuantity: 8,
  availableStock: 6, unitCostMxn: 100, ...overrides,
});

describe('Devoluciones a proveedor', () => {
  it('lo devolvible es lo aceptado sin devolver, limitado por la existencia libre', () => {
    expect(maxReturnable(line())).toBe(6);
    expect(maxReturnable(line({ availableStock: 20 }))).toBe(8);
    expect(maxReturnable(line({ returnableQuantity: -1 }))).toBe(0);
    expect(canAccess('Warehouse', 'supplierReturns')).toBe(true);
    expect(canAccess('Sales', 'supplierReturns')).toBe(false);
  });

  it('Almacén captura la devolución con lo elegido y su motivo', async () => {
    await TestBed.configureTestingModule({
      imports: [SupplierReturnsPage],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), provideToastr(), { provide: Auth, useValue: { getRole: () => 'Warehouse' } }],
    }).compileComponents();
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(SupplierReturnsPage);
    fixture.detectChanges();
    http.expectOne(`${api}/supplier-returns`).flush([]);
    const page = fixture.componentInstance;

    page.receiptId = 3;
    page.loadReceipt();
    http.expectOne(`${api}/supplier-returns/receipts/3`).flush({ purchaseReceiptId: 3, receiptFolio: 'MTZ-REC-000003', supplierId: 7, supplierName: 'Cementos',
      warehouseId: 1, currency: 'MXN', invoiceFolio: 'MTZ-FPR-000001', lines: [line()] });
    page.setQuantity(5, 9);
    expect(page.quantities()[5]).toBe(6);
    expect(page.estimate()).toBe(600);
    page.reason = 'Defecto de fábrica en los sacos';
    page.create(page.receipt()!);
    const created = http.expectOne((req) => req.method === 'POST' && req.url === `${api}/supplier-returns`);
    expect(created.request.body).toEqual({ purchaseReceiptId: 3, reason: 'Defecto de fábrica en los sacos', lines: [{ purchaseReceiptLineId: 5, quantity: 6 }] });
    created.flush({ id: 1, folio: 'MTZ-DPR-000001' });
    http.expectOne(`${api}/supplier-returns`).flush([]);
    http.verify();
  });

  it('busca la recepción por folio o proveedor y la elige sin capturar Ids', async () => {
    await TestBed.configureTestingModule({
      imports: [SupplierReturnsPage],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), provideToastr(), { provide: Auth, useValue: { getRole: () => 'Warehouse' } }],
    }).compileComponents();
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(SupplierReturnsPage);
    fixture.detectChanges();
    http.expectOne(`${api}/supplier-returns`).flush([]);
    const page = fixture.componentInstance;

    page.receiptSearch = '  cementos ';
    page.searchReceipts();
    const search = http.expectOne((req) => req.url === `${api}/supplier-returns/receipts`);
    expect(search.request.params.get('search')).toBe('cementos');
    search.flush([{ purchaseReceiptId: 9, receiptFolio: 'MTZ-REC-000009', supplierId: 7, supplierName: 'Cementos', warehouseId: 1, supplierDocument: 'REM-1',
      receivedAtUtc: '2026-11-20T15:00:00Z', invoiceId: 4, invoiceFolio: 'MTZ-FPR-000004', supplierInvoiceFolio: 'A-77', inventoryValueMxn: 1000, pendingQuantity: 10 }]);
    fixture.detectChanges();
    expect(page.receiptResults().length).toBe(1);
    expect(fixture.nativeElement.textContent).toContain('MTZ-REC-000009');

    page.pickReceipt(page.receiptResults()[0]);
    http.expectOne(`${api}/supplier-returns/receipts/9`).flush({ purchaseReceiptId: 9, receiptFolio: 'MTZ-REC-000009', supplierId: 7, supplierName: 'Cementos',
      warehouseId: 1, currency: 'MXN', invoiceFolio: 'MTZ-FPR-000004', lines: [line()] });
    expect(page.receipt()?.purchaseReceiptId).toBe(9);
    http.verify();
  });

  it('Contabilidad aplica la nota de crédito a una factura elegida de la lista, con su IVA', async () => {
    await TestBed.configureTestingModule({
      imports: [SupplierReturnsPage],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), provideToastr(), { provide: Auth, useValue: { getRole: () => 'Accounting' } }],
    }).compileComponents();
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(SupplierReturnsPage);
    fixture.detectChanges();
    http.expectOne((req) => req.url.endsWith('/treasury/accounts')).flush([]);
    const item = { id: 2, folio: 'MTZ-DPR-000002', openCredit: 300, taxRate: 0.16, openCreditVat: 48, sourceInvoiceFolio: 'MTZ-FPR-000004',
      availableActions: ['settle'] } as unknown as SupplierReturn;
    http.expectOne(`${api}/supplier-returns`).flush([]);
    const page = fixture.componentInstance;

    page.startSettle(item);
    http.expectOne(`${api}/supplier-returns/2/invoices`).flush([
      { id: 8, folio: 'MTZ-FPR-000008', supplierFolio: 'B-1', uuid: null, issueDate: '2026-11-01', dueDate: '2026-12-01', total: 500, balance: 500, isSourceInvoice: false },
      { id: 4, folio: 'MTZ-FPR-000004', supplierFolio: 'A-77', uuid: null, issueDate: '2026-11-01', dueDate: '2026-12-01', total: 1160, balance: 1160, isSourceInvoice: true },
    ]);
    expect(page.settleInvoiceId).toBe(4);
    expect(page.settleKind()).toBe('ApplyToInvoice');
    page.settleAmount = 200;
    expect(page.vatFor(item)).toBe(32);
    expect(creditNoteVat(100.05, 0.16)).toBe(16.01);
    page.settleReference = 'NC-1';
    page.settle(item);
    const settle = http.expectOne(`${api}/supplier-returns/2/settle`);
    expect(settle.request.body).toEqual({ kind: 'ApplyToInvoice', supplierInvoiceId: 4, treasuryAccountId: null, amount: 200, reference: 'NC-1' });
    settle.flush({});
    http.expectOne(`${api}/supplier-returns`).flush([]);
    http.verify();
  });
});
