import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../../environments/environment';
import { canAccess } from '../../core/security/access';
import { Auth } from '../../core/services/auth';
import { CashShift, countedTotal } from '../../core/services/cash-shifts';
import { CashRegisterPage } from './cash-register-page';

const api = environment.apiBaseUrl;

const shift = (overrides: Partial<CashShift> = {}): CashShift => ({
  id: 7, warehouseId: 1, warehouseName: 'Matriz', cashierUserId: 'cajero-1', businessDate: '2026-11-26T00:00:00', sequence: 1, status: 'Open', blind: true,
  openingFloat: 500, openedAtUtc: '2026-11-26T15:00:00Z', closedAtUtc: null, paymentsCount: 3, cashSales: null, cashRefunds: null, deposits: 0, withdrawals: 0,
  expectedCash: null, countedCash: null, cashDifference: null, systemCard: null, declaredCard: null, cardDifference: null, systemTransfer: null,
  declaredTransfer: null, transferDifference: null, differenceReason: null, approvedByUserId: null, approvedAtUtc: null, notes: null, denominations: null,
  movements: [], availableActions: ['movement', 'close'], ...overrides,
});

describe('Caja por turno · ayudas', () => {
  it('suma el arqueo por denominación e ignora claves desconocidas o piezas negativas', () => {
    expect(countedTotal({ B500: 3, B50: 1, M20: 1, M10: 2 })).toBe(1590);
    expect(countedTotal({ 'M0.50': 3 })).toBe(1.5);
    expect(countedTotal({ B300: 4, B100: -2 })).toBe(0);
  });

  it('Ventas, Contabilidad y Supervisor entran a Caja; Almacén no', () => {
    expect(canAccess('Sales', 'cashRegister')).toBe(true);
    expect(canAccess('Supervisor', 'cashRegister')).toBe(true);
    expect(canAccess('Accounting', 'cashRegister')).toBe(true);
    expect(canAccess('Warehouse', 'cashRegister')).toBe(false);
  });
});

describe('CashRegisterPage', () => {
  let http: HttpTestingController;

  async function create(role: string) {
    await TestBed.configureTestingModule({
      imports: [CashRegisterPage],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), provideToastr(), { provide: Auth, useValue: { getRole: () => role } }],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(CashRegisterPage);
    fixture.detectChanges();
    http.expectOne((req) => req.url === `${api}/warehouses`).flush([{ id: 1, code: 'MTZ', name: 'Matriz' }]);
    return fixture;
  }

  afterEach(() => http.verify());

  it('el cajero abre su turno, no ve lo esperado y entrega su arqueo por denominación', async () => {
    const fixture = await create('Sales');
    const page = fixture.componentInstance;
    http.expectOne(`${api}/cash-shifts/current`).flush(null, { status: 204, statusText: 'No Content' });
    http.expectOne((req) => req.url === `${api}/cash-shifts`).flush([]);

    page.open();
    http.expectNone(`${api}/cash-shifts`);
    page.openWarehouseId = 1;
    page.openingFloat = 500;
    page.open();
    const opened = http.expectOne((req) => req.method === 'POST' && req.url === `${api}/cash-shifts`);
    expect(opened.request.body).toEqual({ warehouseId: 1, openingFloat: 500, notes: null });
    opened.flush(shift());
    http.expectOne(`${api}/cash-shifts/current`).flush(shift());
    http.expectOne((req) => req.method === 'GET' && req.url === `${api}/cash-shifts`).flush([shift()]);
    fixture.detectChanges();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Conteo ciego');
    expect(text).not.toContain('Efectivo esperado');

    page.setPieces('B500', 3);
    page.setPieces('M10', 2);
    expect(page.countTotal()).toBe(1520);
    page.declaredCard = 800;
    page.close(page.current()!);
    const closed = http.expectOne(`${api}/cash-shifts/7/close`);
    expect(closed.request.body).toEqual({ denominations: { B500: 3, M10: 2 }, declaredCard: 800, declaredTransfer: null, reason: null });
    closed.flush(shift({ status: 'Closed', blind: false, expectedCash: 1600, countedCash: 1520, cashDifference: -80, availableActions: [] }));
    http.expectOne(`${api}/cash-shifts/current`).flush(null, { status: 204, statusText: 'No Content' });
    http.expectOne((req) => req.url === `${api}/cash-shifts`).flush([]);
    expect(page.current()).toBeNull();
    expect(page.lastClosed()?.cashDifference).toBe(-80);
  });

  it('el Supervisor aprueba con motivo un cierre con diferencia', async () => {
    const fixture = await create('Supervisor');
    const page = fixture.componentInstance;
    http.expectOne(`${api}/cash-shifts/current`).flush(null, { status: 204, statusText: 'No Content' });
    const pending = shift({ status: 'PendingApproval', blind: false, cashDifference: -500, differenceReason: 'Faltante por devolución', availableActions: ['approve'] });
    http.expectOne((req) => req.url === `${api}/cash-shifts`).flush([pending]);

    page.approving.set(7);
    page.approveNotes = 'corto';
    page.approve(pending);
    http.expectNone(`${api}/cash-shifts/7/approve`);
    page.approveNotes = 'Se revisó el ticket de devolución';
    page.approve(pending);
    const approved = http.expectOne(`${api}/cash-shifts/7/approve`);
    expect(approved.request.body).toEqual({ notes: 'Se revisó el ticket de devolución' });
    approved.flush({ ...pending, status: 'Closed', availableActions: [] });
    http.expectOne(`${api}/cash-shifts/current`).flush(null, { status: 204, statusText: 'No Content' });
    http.expectOne((req) => req.url === `${api}/cash-shifts`).flush([]);
    expect(page.approving()).toBeNull();
  });
});
