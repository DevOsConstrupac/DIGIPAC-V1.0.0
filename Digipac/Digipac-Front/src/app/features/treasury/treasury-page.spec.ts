import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../../environments/environment';
import { Expense, TreasuryAccount, TreasuryMovement } from '../../core/models/treasury.model';
import { EXPENSE_WRITE_ROLES, canAccess, canWrite, hasAnyRole, TREASURY_READ_ROLES } from '../../core/security/access';
import { Auth } from '../../core/services/auth';
import { expectedApproval, expenseTotal } from '../../core/services/treasury';
import { TreasuryPage, isReversible } from './treasury-page';

const api = environment.apiBaseUrl;

const account = (overrides: Partial<TreasuryAccount> = {}): TreasuryAccount => ({
  id: 1, code: 'BAN-1', name: 'BBVA operativa', kind: 'Bank', warehouseId: null, warehouseName: null, currency: 'MXN', bankName: 'BBVA',
  maskedBankAccount: '**************9719', ledgerAccountCode: '102.01', ledgerAccountName: 'Bancos nacionales', fundAmount: 0, balance: 20_000,
  suggestedReplenishment: 0, custodianUserId: null, notes: null, isActive: true, lastMovementDate: '2026-11-20T00:00:00', unreconciledMovements: 2,
  ...overrides,
});

const movement = (overrides: Partial<TreasuryMovement> = {}): TreasuryMovement => ({
  id: 10, folio: 'TES-000010', treasuryAccountId: 1, accountName: 'BBVA operativa', movementDate: '2026-11-20T00:00:00', kind: 'Withdrawal', amount: -116,
  balanceAfter: 19_884, currency: 'MXN', reference: 'COM', description: 'Comisión', counterpartAccountCode: '701.10', sourceType: 'Manual', sourceId: null,
  transferGroup: null, reversalOfId: null, isReversed: false, bankStatementLineId: null, accountingEntryFolio: 'PD-000001', createdByUserId: 'conta-1',
  createdAtUtc: '2026-11-20T16:00:00Z', ...overrides,
});

const expense = (overrides: Partial<Expense> = {}): Expense => ({
  id: 3, folio: 'MTZ-GTO-000003', warehouseId: 1, warehouseName: 'Matriz', departmentId: null, departmentName: null, categoryId: 2, categoryName: 'Combustibles',
  description: 'Gasolina reparto', expenseDate: '2026-11-20T00:00:00', payeeName: 'Gasolinera Centro', payeeRfc: null, currency: 'MXN', exchangeRate: 1,
  subtotal: 862.07, taxAmount: 137.93, withheldVat: 0, withheldIsr: 0, total: 1000, totalMxn: 1000, voucherKind: 'Ticket', uuid: null, hasXml: false,
  hasAttachment: true, attachmentFileName: 'ticket.png', isDeductible: false, status: 'Submitted', requiredApproval: 'Manager', submittedAtUtc: '2026-11-20T17:00:00Z',
  submittedByUserId: 'conta-1', reviewedByUserId: null, reviewedAtUtc: null, reviewNotes: null, treasuryAccountId: null, treasuryAccountName: null,
  paymentReference: null, paidAtUtc: null, treasuryMovementFolio: null, accountingEntryFolio: null, notes: null, createdByUserId: 'conta-1',
  createdAtUtc: '2026-11-20T16:00:00Z', cancellationReason: null, availableActions: ['approve', 'reject'], ...overrides,
});

describe('Tesorería · ayudas', () => {
  it('solo los manuales y traspasos vigentes y sin conciliar se revierten desde tesorería', () => {
    expect(isReversible(movement())).toBe(true);
    expect(isReversible(movement({ sourceType: 'Transfer', kind: 'TransferOut' }))).toBe(true);
    expect(isReversible(movement({ isReversed: true }))).toBe(false);
    expect(isReversible(movement({ bankStatementLineId: 7 }))).toBe(false);
    expect(isReversible(movement({ sourceType: 'Expense', kind: 'Expense' }))).toBe(false);
    expect(isReversible(movement({ kind: 'OpeningBalance' }))).toBe(false);
  });

  it('calcula el total del gasto y el nivel de aprobación por umbral', () => {
    expect(expenseTotal(1000, 160, 0, 100)).toBe(1060);
    expect(expenseTotal(null, null, null, null)).toBe(0);
    expect(expectedApproval(5000)).toBe('Manager');
    expect(expectedApproval(5000.01)).toBe('Direction');
  });

  it('replica AppPolicies: Contabilidad opera tesorería, Supervisor solo entra a aprobar', () => {
    expect(canAccess('Accounting', 'treasury')).toBe(true);
    expect(canAccess('Supervisor', 'treasury')).toBe(true);
    expect(canAccess('Direction', 'treasury')).toBe(true);
    expect(canAccess('Sales', 'treasury')).toBe(false);
    expect(hasAnyRole('Supervisor', TREASURY_READ_ROLES)).toBe(false);
    expect(canWrite('Accounting', EXPENSE_WRITE_ROLES)).toBe(true);
    expect(canWrite('Direction', EXPENSE_WRITE_ROLES)).toBe(false);
  });
});

describe('TreasuryPage', () => {
  let http: HttpTestingController;

  async function create(role: string) {
    await TestBed.configureTestingModule({
      imports: [TreasuryPage],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), provideToastr(), { provide: Auth, useValue: { getRole: () => role } }],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(TreasuryPage);
    fixture.detectChanges();
    http.expectOne((req) => req.url === `${api}/warehouses`).flush([{ id: 1, code: 'MTZ', name: 'Matriz' }]);
    http.expectOne((req) => req.url === `${api}/departments`).flush([]);
    http.expectOne((req) => req.url === `${api}/expenses/categories`).flush([
      { id: 2, code: 'COMBUSTIBLE', name: 'Combustibles', ledgerAccountCode: '601.84', ledgerAccountName: 'Otros gastos generales', isDeductible: true, isActive: true },
    ]);
    return fixture;
  }

  afterEach(() => http.verify());

  it('Contabilidad ve sus cuentas y repone la caja chica desde el banco con el importe sugerido', async () => {
    const fixture = await create('Accounting');
    const page = fixture.componentInstance;
    const petty = account({ id: 2, code: 'CCH-1', name: 'Caja chica matriz', kind: 'PettyCash', warehouseId: 1, fundAmount: 3000, balance: 1200,
      suggestedReplenishment: 1800, unreconciledMovements: 0 });
    http.expectOne((req) => req.url === `${api}/treasury/accounts`).flush([account(), petty]);
    fixture.detectChanges();
    expect(page.totals().banks).toBe(20_000);
    expect(page.totals().replenish).toBe(1800);
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Caja chica matriz');

    page.openAccount(page.accounts()[1]);
    http.expectOne((req) => req.url === `${api}/treasury/accounts/2/ledger`).flush({
      account: petty, from: '2026-11-01T00:00:00', to: '2026-11-26T00:00:00', openingBalance: 0, inflows: 3000, outflows: 1800, closingBalance: 1200, movements: [],
    });
    page.startMovement('transfer', true);
    expect(page.movementDraft()?.amount).toBe(1800);
    expect(page.movementDraft()?.otherAccountId).toBe(1);
    page.saveMovement();
    const request = http.expectOne(`${api}/treasury/transfers`);
    expect(request.request.body).toEqual(expect.objectContaining({ fromAccountId: 1, toAccountId: 2, amount: 1800 }));
    request.flush({ out: movement({ kind: 'TransferOut' }), in: movement({ id: 11, kind: 'Replenishment', amount: 1800 }) });
    http.expectOne((req) => req.url === `${api}/treasury/accounts`).flush([account(), { ...petty, balance: 3000, suggestedReplenishment: 0 }]);
    http.expectOne((req) => req.url === `${api}/treasury/accounts/2/ledger`).flush({
      account: petty, from: '2026-11-01T00:00:00', to: '2026-11-26T00:00:00', openingBalance: 0, inflows: 4800, outflows: 1800, closingBalance: 3000, movements: [],
    });
    expect(page.movementDraft()).toBeNull();
  });

  it('registra un gasto con ticket, valida lo mínimo y lo paga con una cuenta de su moneda', async () => {
    const fixture = await create('Accounting');
    const page = fixture.componentInstance;
    http.expectOne((req) => req.url === `${api}/treasury/accounts`).flush([account(), account({ id: 9, code: 'BAN-USD', name: 'Dólares', currency: 'USD' })]);

    page.setTab('expenses');
    http.expectOne((req) => req.url === `${api}/expenses`).flush([]);
    page.startExpense();
    expect(page.validateExpense(page.expenseDraft()!)).toContain('sucursal');
    page.patchExpense({ warehouseId: 1, categoryId: 2, description: 'Gasolina reparto', payeeName: 'Gasolinera Centro', subtotal: 862.07, taxAmount: 137.93 });
    expect(page.draftTotal()).toBe(1000);
    expect(page.draftApproval()).toBe('Manager');
    page.saveExpense();
    const created = http.expectOne((req) => req.method === 'POST' && req.url === `${api}/expenses`);
    expect(created.request.body).toEqual(expect.objectContaining({ warehouseId: 1, categoryId: 2, subtotal: 862.07, taxAmount: 137.93, xml: null }));
    created.flush(expense({ status: 'Approved', availableActions: ['pay', 'cancel'] }));
    http.expectOne((req) => req.url === `${api}/expenses`).flush([]);

    expect(page.payableAccounts().map((item) => item.id)).toEqual([1]);
    page.pay(page.selectedExpense()!);
    http.expectNone(`${api}/expenses/3/pay`);
    page.payAccountId.set(1);
    page.payReference = 'EFECTIVO';
    page.pay(page.selectedExpense()!);
    const paid = http.expectOne(`${api}/expenses/3/pay`);
    expect(paid.request.body).toEqual({ treasuryAccountId: 1, paymentReference: 'EFECTIVO', paymentDate: null });
    paid.flush(expense({ status: 'Paid', treasuryMovementFolio: 'TES-000020', availableActions: ['cancel'] }));
    http.expectOne((req) => req.url === `${api}/expenses`).flush([]);
    http.expectOne((req) => req.url === `${api}/treasury/accounts`).flush([account()]);
    expect(page.selectedExpense()?.status).toBe('Paid');
  });

  it('Supervisor solo ve gastos y aprobaciones, y aprueba lo que la API le permite', async () => {
    const fixture = await create('Supervisor');
    const page = fixture.componentInstance;
    expect(page.canReadTreasury).toBe(false);
    expect(page.tab()).toBe('approvals');
    http.expectOne(`${api}/expenses/approvals`).flush([expense()]);
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).not.toContain('Bancos (MXN)');

    page.openExpense(page.approvals()[0]);
    http.expectOne(`${api}/expenses/3`).flush(expense());
    page.startDecision('approve', 3);
    page.confirmDecision();
    const approve = http.expectOne(`${api}/expenses/3/approve`);
    expect(approve.request.body).toEqual({ notes: null });
    approve.flush(expense({ status: 'Approved', availableActions: [] }));
    http.expectOne(`${api}/expenses/approvals`).flush([]);
    expect(page.selectedExpense()?.status).toBe('Approved');
  });
});
