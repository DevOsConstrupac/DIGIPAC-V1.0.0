import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../../environments/environment';
import { PurchasingDashboard } from '../../core/models/purchasing-reports.model';
import { canAccess } from '../../core/security/access';
import { Auth } from '../../core/services/auth';
import { cashCutStatusLabel, periodParams } from '../../core/services/purchasing-reports';
import { PurchasingReportsPage, monthToDate } from './purchasing-reports-page';

const api = `${environment.apiBaseUrl}/reports/purchasing`;

const dashboard = (overrides: Partial<PurchasingDashboard> = {}): PurchasingDashboard => ({
  from: '2026-11-01', to: '2026-11-08', warehouseId: null, receivedMxn: 2400, receiptsCount: 3, openOrdersCount: 1, openOrdersMxn: 500, pendingOrderApprovals: 0,
  uninvoicedReceiptsMxn: 1300, payablesMxn: 660, overdueMxn: 660, dueNext7DaysMxn: 0, pendingInvoiceAuthorizations: 0, paidToSuppliersMxn: 500, costVarianceAlerts: 1,
  costVarianceTolerancePercent: 5, supplierReturnsPendingApproval: 0, openSupplierCreditMxn: 300, quarantinePending: 0,
  topSuppliers: [{ supplierId: 1, supplierName: 'Cementos del Golfo', taxId: 'CGO010101AAA', receipts: 2, receivedMxn: 2100, invoicedMxn: 1160, paidMxn: 500, returnedMxn: 300,
    openBalanceMxn: 660, overdueMxn: 660, linesOverTolerance: 1, sharePercent: 87.5 }],
  treasury: null,
  ...overrides,
});

async function setup(role: string) {
  await TestBed.configureTestingModule({
    imports: [PurchasingReportsPage],
    providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), provideToastr(), { provide: Auth, useValue: { getRole: () => role } }],
  }).compileComponents();
  const http = TestBed.inject(HttpTestingController);
  const fixture = TestBed.createComponent(PurchasingReportsPage);
  fixture.detectChanges();
  return { http, fixture, page: fixture.componentInstance };
}

describe('Tablero de Compras y Tesorería', () => {
  it('lo ven Compras, Contabilidad, Supervisión y dirección; no Ventas ni Almacén', () => {
    for (const role of ['Purchasing', 'Accounting', 'Supervisor', 'Direction', 'Administrator', 'IT']) expect(canAccess(role, 'purchasingReports')).toBe(true);
    for (const role of ['Sales', 'Warehouse', 'Driver', 'Logistics']) expect(canAccess(role, 'purchasingReports')).toBe(false);
  });

  it('el periodo por omisión va del día 1 del mes a hoy y solo manda los filtros capturados', () => {
    expect(monthToDate(new Date(2026, 10, 29))).toEqual({ from: '2026-11-01', to: '2026-11-29' });
    const params = periodParams({ from: '2026-11-01', to: null, warehouseId: null });
    expect(params.keys()).toEqual(['from']);
    expect(cashCutStatusLabel('PendingApproval')).toBe('Diferencia por aprobar');
  });

  it('Compras ve su resumen sin tesorería, sin selector de sucursal ni pestañas de gastos y cortes', async () => {
    const { http, fixture, page } = await setup('Purchasing');
    const request = http.expectOne((req) => req.url === `${api}/dashboard`);
    expect(request.request.params.has('warehouseId')).toBe(false);
    request.flush(dashboard());
    fixture.detectChanges();

    expect(page.canPickWarehouse).toBe(false);
    expect(page.tabs.map((tab) => tab.id)).toEqual(['summary', 'suppliers', 'variance']);
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Cementos del Golfo');
    expect(text).not.toContain('Tesorería, gastos y caja');
  });

  it('Contabilidad elige sucursal y ve tesorería; la variación manda sus filtros', async () => {
    const { http, fixture, page } = await setup('Accounting');
    http.expectOne((req) => req.url.endsWith('/warehouses')).flush([{ id: 2, code: 'MTZ', name: 'Matriz' }]);
    http.expectOne((req) => req.url === `${api}/dashboard`).flush(dashboard({
      treasury: { banksMxn: 10000, cashMxn: 500, usdBalance: 0, expensesPaidMxn: 0, expensesPendingApproval: 1, expensesPendingApprovalMxn: 800, expensesAwaitingDirection: 0,
        expensesApprovedUnpaidMxn: 0, openShifts: 1, shiftsPendingApproval: 0, cutsWithDifference: 1, cashShortageMxn: 250, cashOverageMxn: 0, accounts: [] },
    }));
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Tesorería, gastos y caja');
    expect(page.tabs.map((tab) => tab.id)).toContain('cash');

    page.warehouseId = 2;
    page.minPercent = 5;
    page.onlyOverTolerance = true;
    page.select('variance');
    const variance = http.expectOne((req) => req.url === `${api}/cost-variance`);
    expect(variance.request.params.get('warehouseId')).toBe('2');
    expect(variance.request.params.get('minPercent')).toBe('5');
    expect(variance.request.params.get('onlyOverTolerance')).toBe('true');
    variance.flush([]);
  });

  it('exporta los cortes con diferencia a Excel', async () => {
    const { http, page } = await setup('Supervisor');
    http.expectOne((req) => req.url === `${api}/dashboard`).flush(dashboard());
    page.onlyDifferences.set(true);
    const save = vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:x');
    page.export('cash');
    const file = http.expectOne((req) => req.url === `${api}/cash-cuts/export`);
    expect(file.request.params.get('onlyDifferences')).toBe('true');
    expect(file.request.responseType).toBe('blob');
    file.flush(new Blob(['xlsx']), { headers: { 'content-disposition': 'attachment; filename=cortes-de-caja_20261101-20261129.xlsx' } });
    expect(save).toHaveBeenCalled();
    save.mockRestore();
  });

  it('rechaza un periodo invertido sin llamar a la API', async () => {
    const { http, page } = await setup('Purchasing');
    http.expectOne((req) => req.url === `${api}/dashboard`).flush(dashboard());
    page.from = '2026-11-20';
    page.to = '2026-11-01';
    page.refresh();
    http.expectNone((req) => req.url.startsWith(api));
  });
});
