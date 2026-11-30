import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../../environments/environment';
import { PayablesAging, SupplierInvoice } from '../../core/models/payables.model';
import { TreasuryAccount } from '../../core/models/treasury.model';
import { canAccess, canApprovePayables, canWrite, PAYABLES_WRITE_ROLES } from '../../core/security/access';
import { Auth } from '../../core/services/auth';
import { allocatePayment, buildPaymentSchedule, daysBetween, parseCfdiPreview } from '../../core/services/payables';
import { PayablesPage, dateOnly, todayLocal } from './payables-page';

const api = environment.apiBaseUrl;

const CFDI = `<?xml version="1.0" encoding="UTF-8"?>
<cfdi:Comprobante xmlns:cfdi="http://www.sat.gob.mx/cfd/4" xmlns:tfd="http://www.sat.gob.mx/TimbreFiscalDigital" Version="4.0"
  Serie="F" Folio="100" Fecha="2026-11-20T10:00:00" SubTotal="1000.00" Descuento="0.00" Moneda="MXN" Total="1160.00"
  TipoDeComprobante="I" MetodoPago="PPD">
  <cfdi:Emisor Rfc="AAA010101AAA" Nombre="PROVEEDOR DEMO" RegimenFiscal="601"/>
  <cfdi:Receptor Rfc="EKU9003173C9" Nombre="EMPRESA" UsoCFDI="G01"/>
  <cfdi:Complemento><tfd:TimbreFiscalDigital Version="1.1" UUID="6f9619ff-8b86-4d01-b42d-00cf4fc964ff"/></cfdi:Complemento>
</cfdi:Comprobante>`;

const invoice = (overrides: Partial<SupplierInvoice> = {}): SupplierInvoice => ({
  id: 1, folio: 'MTZ-FPR-000001', supplierId: 7, supplierName: 'PROVEEDOR DEMO', warehouseId: 1, warehouseName: 'Matriz', captureMode: 'Xml',
  uuid: '6F9619FF-8B86-4D01-B42D-00CF4FC964FF', series: 'F', supplierFolio: '100', issuerRfc: 'AAA010101AAA', issueDate: '2026-11-20T00:00:00',
  dueDate: '2026-12-20T00:00:00', paymentMethodCode: 'PPD', currency: 'MXN', exchangeRate: 1, subtotal: 1000, discount: 0, taxAmount: 160,
  withheldVat: 0, withheldIsr: 0, total: 1160, totalMxn: 1160, balance: 1160, balanceMxn: 1160, matchStatus: 'Matched', orderedAmount: 1000,
  receivedAmount: 1000, matchVariance: 0, matchVariancePercent: 0, manualJustification: null, authorizationReason: null, reviewedByUserId: null,
  reviewedAtUtc: null, reviewNotes: null, status: 'Open', daysOverdue: 0, agingBucket: 'Current', accountingEntryFolio: 'POL-1', hasXml: true,
  notes: null, createdByUserId: 'conta-1', createdAtUtc: '2026-11-20T16:00:00Z', cancelledAtUtc: null, cancellationReason: null,
  receipts: [{ purchaseReceiptId: 3, receiptFolio: 'MTZ-REC-000003', purchaseOrderFolio: 'MTZ-OC-000002', receivedAtUtc: '2026-11-19T16:00:00Z',
    orderedAmount: 1000, receivedAmount: 1000, receivedAmountMxn: 1000, isActive: true }],
  payments: [], availableActions: ['pay', 'cancel'], ...overrides,
});

const agingRow = { supplierId: 7, supplierName: 'PROVEEDOR DEMO', openInvoices: 1, current: 1160, days1To30: 0, days31To60: 0, days61To90: 0, over90: 0,
  totalMxn: 1160, usdBalance: 0, nextDueDate: '2026-12-20T00:00:00' };
const aging: PayablesAging = { asOf: '2026-11-26T00:00:00', rows: [agingRow], totals: { ...agingRow, supplierId: 0, supplierName: 'Total' },
  pendingAuthorization: 2, dueNext7DaysMxn: 0 };

describe('Cuentas por pagar · ayudas', () => {
  it('lee del CFDI emisor, receptor, UUID e importes y rechaza DTD o documentos que no son comprobantes', () => {
    const preview = parseCfdiPreview(CFDI)!;
    expect(preview.issuerRfc).toBe('AAA010101AAA');
    expect(preview.receiverRfc).toBe('EKU9003173C9');
    expect(preview.uuid).toBe('6F9619FF-8B86-4D01-B42D-00CF4FC964FF');
    expect(preview.total).toBe(1160);
    expect(preview.issueDate).toBe('2026-11-20');
    expect(parseCfdiPreview('<!DOCTYPE x [<!ENTITY a "b">]><x/>')).toBeNull();
    expect(parseCfdiPreview('<Pago/>')).toBeNull();
    expect(parseCfdiPreview('no es xml')).toBeNull();
  });

  it('agrupa la programación por vencimiento y ordena de la más urgente a la menos', () => {
    const items = [
      { id: 1, dueDate: '2026-12-30', balanceMxn: 100 },
      { id: 2, dueDate: '2026-11-20', balanceMxn: 50.5 },
      { id: 3, dueDate: '2026-11-30', balanceMxn: 25 },
      { id: 4, dueDate: '2026-12-10', balanceMxn: 10 },
      { id: 5, dueDate: '2026-11-26', balanceMxn: 1 },
    ];
    const groups = buildPaymentSchedule(items, '2026-11-26');
    expect(groups.map((group) => group.items.map((item) => item.id))).toEqual([[2], [5, 3], [4], [1]]);
    expect(groups[0].totalMxn).toBe(50.5);
    expect(daysBetween('2026-11-26', '2026-12-03')).toBe(7);
  });

  it('reparte un pago de la factura más antigua a la más reciente sin exceder saldos', () => {
    const invoices = [
      { id: 1, balance: 300, dueDate: '2026-12-10' },
      { id: 2, balance: 200, dueDate: '2026-11-10' },
    ];
    expect(allocatePayment(invoices, 350)).toEqual([{ invoiceId: 2, amount: 200 }, { invoiceId: 1, amount: 150 }]);
    expect(allocatePayment(invoices, 1000)).toEqual([{ invoiceId: 2, amount: 200 }, { invoiceId: 1, amount: 300 }]);
    expect(allocatePayment(invoices, 0)).toEqual([]);
  });

  it('formatea fechas de negocio sin zona y usa el día local', () => {
    expect(dateOnly('2026-09-20T00:00:00')).toBe('20/09/2026');
    expect(dateOnly(null)).toBe('');
    expect(todayLocal(new Date(2026, 10, 26, 23, 30))).toBe('2026-11-26');
  });

  it('replica AppPolicies: Contabilidad registra, Compras consulta, Dirección/Administración autorizan', () => {
    expect(canAccess('Accounting', 'payables')).toBe(true);
    expect(canAccess('Purchasing', 'payables')).toBe(true);
    expect(canAccess('Direction', 'payables')).toBe(true);
    expect(canAccess('Sales', 'payables')).toBe(false);
    expect(canAccess('Warehouse', 'payables')).toBe(false);
    expect(canWrite('Accounting', PAYABLES_WRITE_ROLES)).toBe(true);
    expect(canWrite('Purchasing', PAYABLES_WRITE_ROLES)).toBe(false);
    expect(canWrite('Direction', PAYABLES_WRITE_ROLES)).toBe(false);
    expect(canApprovePayables('Direction')).toBe(true);
    expect(canApprovePayables('Administrator')).toBe(true);
    expect(canApprovePayables('IT')).toBe(false);
    expect(canApprovePayables('Accounting')).toBe(false);
  });
});

describe('PayablesPage', () => {
  let http: HttpTestingController;

  async function create(role = 'Accounting') {
    await TestBed.configureTestingModule({
      imports: [PayablesPage],
      providers: [
        provideRouter([]), provideHttpClient(), provideHttpClientTesting(), provideToastr(),
        { provide: Auth, useValue: { getRole: () => role } },
      ],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);

    const fixture = TestBed.createComponent(PayablesPage);
    fixture.detectChanges();
    http.expectOne(`${api}/suppliers`).flush([{ id: 7, supplierCode: 'P-7', legalName: 'PROVEEDOR DEMO', taxId: 'AAA010101AAA', contactName: '',
      phone: '', email: '', isActive: true }]);
    http.expectOne((req) => req.url === `${api}/payables/invoices`).flush([
      invoice(),
      invoice({ id: 2, folio: 'MTZ-FPR-000002', captureMode: 'Manual', uuid: null, status: 'PendingAuthorization', matchStatus: 'Variance',
        matchVariance: 80, matchVariancePercent: 8, authorizationReason: 'Diferencia de 8 % contra lo recibido', availableActions: ['authorize', 'reject', 'cancel'] }),
    ]);
    http.expectOne(`${api}/payables/aging`).flush(aging);
    await fixture.whenStable();
    fixture.detectChanges();
    return fixture;
  }

  afterEach(() => http.verify());

  it('lista facturas con conciliación y estatus y muestra el resumen de saldos', async () => {
    const fixture = await create();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('MTZ-FPR-000001');
    expect(text).toContain('Coincide');
    expect(text).toContain('Con diferencia');
    expect(text).toContain('Por autorizar');
    expect(text).toContain('Registrar factura');
    expect(fixture.componentInstance.canApprove).toBe(false);
  });

  it('Dirección autoriza con motivo y no ve el alta de facturas', async () => {
    const fixture = await create('Direction');
    const page = fixture.componentInstance;
    expect(page.canEdit).toBe(false);
    expect(page.canApprove).toBe(true);

    page.open(page.invoices()[1]);
    http.expectOne(`${api}/payables/invoices/2`).flush(page.invoices()[1]);
    page.startDecision('authorize', 2);
    page.setDecisionText('corto');
    page.confirmDecision();
    http.expectNone(`${api}/payables/invoices/2/authorize`);

    page.setDecisionText('Precio actualizado por el proveedor, aprobado');
    page.confirmDecision();
    const request = http.expectOne(`${api}/payables/invoices/2/authorize`);
    expect(request.request.body).toEqual({ notes: 'Precio actualizado por el proveedor, aprobado' });
    request.flush(invoice({ id: 2, status: 'Open', availableActions: ['pay'] }));
    http.expectOne((req) => req.url === `${api}/payables/invoices`).flush([]);
    http.expectOne(`${api}/payables/aging`).flush(aging);
    expect(page.selected()?.status).toBe('Open');
  });

  it('registra una factura desde el XML con las recepciones seleccionadas y valida el RFC emisor', async () => {
    const fixture = await create();
    const page = fixture.componentInstance;
    page.startInvoice(7);
    http.expectOne((req) => req.url === `${api}/payables/uninvoiced-receipts`).flush({
      items: [{ purchaseReceiptId: 3, receiptFolio: 'MTZ-REC-000003', purchaseOrderFolio: 'MTZ-OC-000002', supplierId: 7, supplierName: 'PROVEEDOR DEMO',
        warehouseId: 1, currency: 'MXN', exchangeRate: 1, subtotal: 1000, subtotalMxn: 1000, orderedAmount: 1000, receivedAtUtc: '2026-11-19T16:00:00Z', ageDays: 7 }],
      totalMxn: 1000, ledgerBalanceMxn: 1000,
    });

    page.saveInvoice();
    http.expectNone(`${api}/payables/invoices`);

    page.toggleReceipt(3, true);
    expect(page.selectedReceiptsTotal()).toBe(1000);
    page.acceptXml(CFDI.replace('Rfc="AAA010101AAA"', 'Rfc="BBB010101BBB"'), 'otro.xml');
    expect(page.validateDraft(page.draft()!)).toContain('BBB010101BBB');

    page.acceptXml(CFDI, 'factura.xml');
    expect(page.preview()?.uuid).toBe('6F9619FF-8B86-4D01-B42D-00CF4FC964FF');
    page.saveInvoice();
    const request = http.expectOne((req) => req.method === 'POST' && req.url === `${api}/payables/invoices`);
    expect(request.request.body).toEqual(expect.objectContaining({ supplierId: 7, receiptIds: [3], xml: CFDI }));
    request.flush(invoice({ id: 3, folio: 'MTZ-FPR-000003' }));
    http.expectOne((req) => req.url === `${api}/payables/invoices`).flush([]);
    http.expectOne(`${api}/payables/aging`).flush(aging);
    expect(page.draft()).toBeNull();
    expect(page.selected()?.folio).toBe('MTZ-FPR-000003');
  });

  it('la captura manual exige justificación, folio, fecha y subtotal', async () => {
    const fixture = await create();
    const page = fixture.componentInstance;
    page.startInvoice();
    page.patchDraft({ supplierId: 7, mode: 'manual' });
    expect(page.validateDraft(page.draft()!)).toContain('Justifica');
    page.patchDraft({ manualJustification: 'Proveedor extranjero sin CFDI, factura comercial' });
    expect(page.validateDraft(page.draft()!)).toContain('folio');
    page.patchDraft({ supplierFolio: 'INV-9', issueDate: '2026-11-20', subtotal: 500, currency: 'USD' });
    expect(page.validateDraft(page.draft()!)).toContain('tipo de cambio');
    page.patchDraft({ exchangeRate: 18.5 });
    expect(page.validateDraft(page.draft()!)).toBeNull();
  });

  it('programa y registra un pago parcial: mismo proveedor y moneda, referencia obligatoria', async () => {
    const fixture = await create();
    const page = fixture.componentInstance;
    page.setTab('schedule');
    const open = invoice({ dueDate: `${todayLocal()}T00:00:00` });
    const usd = invoice({ id: 9, folio: 'MTZ-FPR-000009', currency: 'USD', balance: 100, balanceMxn: 1850 });
    http.expectOne((req) => req.url === `${api}/payables/invoices` && req.params.get('status') === 'Payable').flush([open, usd]);
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Vencen en los próximos 7 días');

    page.toggleSchedule(open, true);
    page.toggleSchedule(usd, true);
    expect(page.scheduleSelection()).toEqual([1]);

    page.startPayment();
    http.expectOne(`${api}/treasury/accounts`).flush([
      { id: 4, code: 'BAN-1', name: 'BBVA operativa', kind: 'Bank', currency: 'MXN', isActive: true, balance: 10_000 },
      { id: 5, code: 'CCH-1', name: 'Caja chica', kind: 'PettyCash', currency: 'MXN', isActive: true, balance: 500 },
    ] as TreasuryAccount[]);
    expect(page.paymentAccounts().map((account) => account.id)).toEqual([4]);
    page.setAmount(1, 500);
    page.savePayment();
    http.expectNone(`${api}/payables/payments`);

    page.patchPayment({ reference: 'SPEI-123456' });
    expect(page.validatePayment(page.paymentDraft()!, page.selectedForPayment())).toContain('tesorería');
    page.patchPayment({ treasuryAccountId: 4 });
    page.savePayment();
    const request = http.expectOne((req) => req.method === 'POST' && req.url === `${api}/payables/payments`);
    expect(request.request.body).toEqual(expect.objectContaining({
      supplierId: 7, method: 'Transfer', currency: 'MXN', exchangeRate: null, reference: 'SPEI-123456', treasuryAccountId: 4,
      applications: [{ invoiceId: 1, amount: 500 }],
    }));
    request.flush({ id: 1, folio: 'MTZ-PPR-000001', amount: 500, currency: 'MXN' });
    http.expectOne((req) => req.url === `${api}/payables/invoices` && req.params.get('status') === 'Payable').flush([]);
    http.expectOne((req) => req.url === `${api}/payables/invoices` && !req.params.has('status')).flush([]);
    http.expectOne(`${api}/payables/aging`).flush(aging);
    expect(page.paymentDraft()).toBeNull();
    expect(page.scheduleSelection()).toEqual([]);
  });

  it('exporta la antigüedad de saldos a Excel', async () => {
    const fixture = await create();
    const page = fixture.componentInstance;
    page.setTab('aging');
    http.expectOne(`${api}/payables/aging`).flush(aging);
    const createUrl = vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:demo');
    page.exportAging();
    const request = http.expectOne(`${api}/payables/aging/export`);
    expect(request.request.responseType).toBe('blob');
    request.flush(new Blob(['PK']), { headers: { 'content-disposition': 'attachment; filename=antiguedad-cxp_20261126.xlsx' } });
    expect(createUrl).toHaveBeenCalled();
    createUrl.mockRestore();
  });
});
