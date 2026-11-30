import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { toAppError } from '../../core/errors/app-error';
import { CURRENCIES, CurrencyCode } from '../../core/models/suppliers.model';
import {
  Expense,
  ExpenseCategory,
  ExpenseStatus,
  TreasuryAccount,
  TreasuryAccountKind,
  TreasuryLedger,
  TreasuryMovement,
  UpsertExpenseRequest,
  UpsertTreasuryAccountRequest,
  accountKindLabels,
  approvalLabels,
  expenseStatusBadge,
  expenseStatusLabels,
  movementKindLabels,
  voucherLabels,
} from '../../core/models/treasury.model';
import { WarehouseSummary } from '../../core/models/warehouses.model';
import { EXPENSE_WRITE_ROLES, TREASURY_READ_ROLES, TREASURY_WRITE_ROLES, canWrite, hasAnyRole } from '../../core/security/access';
import { saveFile } from '../../core/services/accounting';
import { Auth } from '../../core/services/auth';
import { Department, DepartmentsService } from '../../core/services/departments';
import { parseCfdiPreview } from '../../core/services/payables';
import { ToastService } from '../../core/services/toast';
import { TreasuryService, expectedApproval, expenseTotal } from '../../core/services/treasury';
import { WarehousesService } from '../../core/services/warehouses';
import { MAX_XML_CHARACTERS, dateOnly, todayLocal } from '../payables/payables-page';

export type TreasuryTab = 'accounts' | 'expenses' | 'approvals' | 'categories';

/** Movimientos que se revierten desde tesorería (los pagos y gastos se revierten cancelando su documento). */
export function isReversible(movement: TreasuryMovement): boolean {
  return !movement.isReversed && movement.kind !== 'Reversal' && movement.kind !== 'OpeningBalance'
    && (movement.sourceType === 'Manual' || movement.sourceType === 'Transfer') && movement.bankStatementLineId === null;
}

interface AccountDraft {
  code: string;
  name: string;
  kind: TreasuryAccountKind;
  warehouseId: number | null;
  currency: CurrencyCode;
  bankName: string;
  bankAccount: string;
  fundAmount: number;
  custodianUserId: string;
  openingBalance: number | null;
  openingDate: string;
}

const emptyAccount = (): AccountDraft => ({
  code: '', name: '', kind: 'Bank', warehouseId: null, currency: 'MXN', bankName: '', bankAccount: '', fundAmount: 0, custodianUserId: '',
  openingBalance: null, openingDate: todayLocal(),
});

interface MovementDraft {
  mode: 'manual' | 'transfer';
  kind: 'Deposit' | 'Withdrawal';
  amount: number | null;
  date: string;
  exchangeRate: number | null;
  reference: string;
  description: string;
  counterpartCode: string;
  counterpartName: string;
  otherAccountId: number | null;
}

interface ExpenseDraft {
  id: number | null;
  warehouseId: number | null;
  departmentId: number | null;
  categoryId: number | null;
  description: string;
  mode: 'xml' | 'manual';
  xml: string | null;
  xmlFileName: string | null;
  expenseDate: string;
  payeeName: string;
  payeeRfc: string;
  currency: CurrencyCode;
  exchangeRate: number | null;
  subtotal: number | null;
  taxAmount: number | null;
  withheldVat: number | null;
  withheldIsr: number | null;
  notes: string;
}

const emptyExpense = (): ExpenseDraft => ({
  id: null, warehouseId: null, departmentId: null, categoryId: null, description: '', mode: 'manual', xml: null, xmlFileName: null,
  expenseDate: todayLocal(), payeeName: '', payeeRfc: '', currency: 'MXN', exchangeRate: null, subtotal: null, taxAmount: null, withheldVat: null,
  withheldIsr: null, notes: '',
});

interface Decision {
  kind: 'approve' | 'reject' | 'cancel' | 'reverse';
  id: number;
  text: string;
}

/**
 * Tesorería y gastos: cuentas (bancos, caja chica, fondo de caja) con su libro, traspasos y reposición de caja chica;
 * gastos con comprobante (CFDI o foto), aprobación por monto y pago desde tesorería; categorías de gasto.
 */
@Component({
  selector: 'app-treasury-page',
  imports: [FormsModule, RouterLink, CurrencyPipe, DecimalPipe],
  templateUrl: './treasury-page.html',
  styleUrl: './treasury-page.scss',
})
export class TreasuryPage implements OnInit {
  private readonly role = inject(Auth).getRole();
  readonly canReadTreasury = hasAnyRole(this.role, TREASURY_READ_ROLES);
  readonly canWriteTreasury = canWrite(this.role, TREASURY_WRITE_ROLES);
  readonly canWriteExpenses = canWrite(this.role, EXPENSE_WRITE_ROLES);

  private readonly api = inject(TreasuryService);
  private readonly warehousesApi = inject(WarehousesService);
  private readonly departmentsApi = inject(DepartmentsService);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  readonly kindLabels = accountKindLabels;
  readonly movementLabels = movementKindLabels;
  readonly statusLabels = expenseStatusLabels;
  readonly statusBadge = expenseStatusBadge;
  readonly voucherLabels = voucherLabels;
  readonly approvalLabels = approvalLabels;
  readonly currencies = CURRENCIES;
  readonly kinds: TreasuryAccountKind[] = ['Bank', 'PettyCash', 'CashFund'];
  readonly dateOnly = dateOnly;
  readonly isReversible = isReversible;
  readonly expenseStatuses: ReadonlyArray<{ value: ExpenseStatus | ''; label: string }> = [
    { value: '', label: 'Todos' }, { value: 'Draft', label: 'Borradores' }, { value: 'Submitted', label: 'Por aprobar' },
    { value: 'Approved', label: 'Aprobados' }, { value: 'Paid', label: 'Pagados' }, { value: 'Rejected', label: 'Rechazados' },
    { value: 'Cancelled', label: 'Cancelados' },
  ];

  readonly tab = signal<TreasuryTab>(this.canReadTreasury ? 'accounts' : 'approvals');
  readonly busy = signal(false);
  readonly warehouses = signal<WarehouseSummary[]>([]);
  readonly departments = signal<Department[]>([]);
  readonly categories = signal<ExpenseCategory[]>([]);
  readonly decision = signal<Decision | null>(null);

  // ---- Cuentas
  readonly accounts = signal<TreasuryAccount[]>([]);
  readonly selectedAccount = signal<TreasuryAccount | null>(null);
  readonly ledger = signal<TreasuryLedger | null>(null);
  readonly accountDraft = signal<AccountDraft | null>(null);
  readonly movementDraft = signal<MovementDraft | null>(null);
  ledgerFrom = '';
  ledgerTo = '';
  readonly totals = computed(() => {
    const active = this.accounts().filter((item) => item.isActive && item.currency === 'MXN');
    return {
      banks: active.filter((item) => item.kind === 'Bank').reduce((sum, item) => sum + item.balance, 0),
      cash: active.filter((item) => item.kind !== 'Bank').reduce((sum, item) => sum + item.balance, 0),
      replenish: active.reduce((sum, item) => sum + item.suggestedReplenishment, 0),
      unreconciled: this.accounts().reduce((sum, item) => sum + item.unreconciledMovements, 0),
    };
  });

  // ---- Gastos
  readonly expenses = signal<Expense[]>([]);
  readonly approvals = signal<Expense[]>([]);
  readonly selectedExpense = signal<Expense | null>(null);
  readonly expenseDraft = signal<ExpenseDraft | null>(null);
  readonly statusFilter = signal<ExpenseStatus | ''>('');
  readonly search = signal('');
  readonly payAccountId = signal<number | null>(null);
  payReference = '';
  readonly draftTotal = computed(() => {
    const draft = this.expenseDraft();
    return draft ? expenseTotal(draft.subtotal, draft.taxAmount, draft.withheldVat, draft.withheldIsr) : 0;
  });
  readonly draftApproval = computed(() => {
    const draft = this.expenseDraft();
    return draft ? expectedApproval(this.draftTotal() * (draft.currency === 'MXN' ? 1 : draft.exchangeRate ?? 0)) : 'Manager';
  });
  readonly draftDepartments = computed(() => {
    const warehouseId = this.expenseDraft()?.warehouseId;
    return this.departments().filter((item) => item.isActive !== false && (!warehouseId || item.warehouseId === warehouseId));
  });
  /** Cuentas con las que se puede pagar el gasto seleccionado (activas y de su moneda). */
  readonly payableAccounts = computed(() => {
    const expense = this.selectedExpense();
    return expense ? this.accounts().filter((item) => item.isActive && item.currency === expense.currency) : [];
  });

  // ---- Categorías
  readonly categoryDraft = signal<(Omit<ExpenseCategory, 'id'> & { id: number | null }) | null>(null);

  ngOnInit(): void {
    this.warehousesApi.getAll().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (list) => this.warehouses.set(list),
      error: () => this.warehouses.set([]),
    });
    this.departmentsApi.list().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (list) => this.departments.set(list),
      error: () => this.departments.set([]),
    });
    this.loadCategories();
    this.setTab(this.tab());
  }

  setTab(tab: TreasuryTab): void {
    this.tab.set(tab);
    this.decision.set(null);
    if (tab === 'accounts' && this.canReadTreasury) this.loadAccounts();
    if (tab === 'expenses') this.loadExpenses();
    if (tab === 'approvals') this.loadApprovals();
    if (tab === 'categories') this.loadCategories(true);
  }

  // ================================================================ Cuentas

  loadAccounts(): void {
    this.api.accounts(true).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (list) => {
        this.accounts.set(list);
        const selected = this.selectedAccount();
        if (selected) this.selectedAccount.set(list.find((item) => item.id === selected.id) ?? null);
      },
      error: (error: unknown) => this.notifyError(error),
    });
  }

  openAccount(account: TreasuryAccount): void {
    this.selectedAccount.set(account);
    this.accountDraft.set(null);
    this.movementDraft.set(null);
    this.loadLedger();
  }

  loadLedger(): void {
    const account = this.selectedAccount();
    if (!account) return;
    this.api.ledger(account.id, this.ledgerFrom || null, this.ledgerTo || null).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (ledger) => {
        this.ledger.set(ledger);
        this.ledgerFrom ||= ledger.from.slice(0, 10);
        this.ledgerTo ||= ledger.to.slice(0, 10);
      },
      error: (error: unknown) => this.notifyError(error),
    });
  }

  startAccount(): void {
    this.selectedAccount.set(null);
    this.ledger.set(null);
    this.accountDraft.set(emptyAccount());
  }

  patchAccount(change: Partial<AccountDraft>): void {
    this.accountDraft.update((current) => (current ? { ...current, ...change } : current));
  }

  validateAccount(draft: AccountDraft): string | null {
    if (draft.code.trim().length < 2) return 'Captura la clave de la cuenta.';
    if (draft.name.trim().length < 3) return 'Captura el nombre de la cuenta.';
    if (draft.kind !== 'Bank' && !draft.warehouseId) return 'Indica la sucursal de la caja.';
    if (draft.kind !== 'Bank' && draft.currency !== 'MXN') return 'La caja chica y el fondo de caja se manejan en MXN.';
    return null;
  }

  saveAccount(): void {
    const draft = this.accountDraft();
    if (!draft) return;
    const problem = this.validateAccount(draft);
    if (problem) {
      this.toasts.warning(problem);
      return;
    }

    const text = (value: string) => (value.trim() ? value.trim() : null);
    const request: UpsertTreasuryAccountRequest = {
      code: draft.code.trim(), name: draft.name.trim(), kind: draft.kind, warehouseId: draft.warehouseId, currency: draft.currency,
      bankName: draft.kind === 'Bank' ? text(draft.bankName) : null, bankAccount: draft.kind === 'Bank' ? text(draft.bankAccount.replace(/\s/g, '')) : null,
      ledgerAccountCode: null, ledgerAccountName: null, fundAmount: draft.kind === 'Bank' ? 0 : Number(draft.fundAmount) || 0,
      custodianUserId: text(draft.custodianUserId), notes: null, openingBalance: draft.openingBalance || null, openingDate: draft.openingDate || null,
    };
    this.run(this.api.createAccount(request), (account) => {
      this.toasts.success(`Cuenta ${account.code} dada de alta.`);
      this.accountDraft.set(null);
      this.loadAccounts();
      this.openAccount(account);
    });
  }

  startMovement(mode: MovementDraft['mode'], replenish = false): void {
    const account = this.selectedAccount();
    if (!account) return;
    const bank = this.accounts().find((item) => item.isActive && item.kind === 'Bank' && item.currency === account.currency && item.id !== account.id);
    this.movementDraft.set({
      mode, kind: 'Deposit', amount: replenish ? account.suggestedReplenishment || null : null, date: todayLocal(), exchangeRate: null, reference: '',
      description: replenish ? `Reposición de ${account.name}` : '', counterpartCode: '', counterpartName: '',
      otherAccountId: replenish ? bank?.id ?? null : null,
    });
  }

  patchMovement(change: Partial<MovementDraft>): void {
    this.movementDraft.update((current) => (current ? { ...current, ...change } : current));
  }

  /** En la reposición el destino es la caja chica seleccionada y el origen la otra cuenta; en un traspaso normal, al revés. */
  saveMovement(): void {
    const account = this.selectedAccount();
    const draft = this.movementDraft();
    if (!account || !draft) return;
    const amount = Number(draft.amount) || 0;
    if (amount <= 0) {
      this.toasts.warning('Indica un importe mayor que cero.');
      return;
    }

    const text = (value: string) => (value.trim() ? value.trim() : null);
    if (draft.mode === 'transfer') {
      if (!draft.otherAccountId) {
        this.toasts.warning('Selecciona la otra cuenta del traspaso.');
        return;
      }

      const incoming = account.kind === 'PettyCash';
      this.run(this.api.transfer({
        fromAccountId: incoming ? draft.otherAccountId : account.id, toAccountId: incoming ? account.id : draft.otherAccountId, amount,
        movementDate: draft.date || null, reference: text(draft.reference), description: text(draft.description),
      }), () => this.afterMovement(incoming ? 'Reposición registrada.' : 'Traspaso registrado.'));
      return;
    }

    if (draft.description.trim().length < 5) {
      this.toasts.warning('Describe el movimiento (al menos 5 caracteres).');
      return;
    }
    if (draft.counterpartCode.trim().length < 3 || draft.counterpartName.trim().length < 3) {
      this.toasts.warning('Indica la cuenta contable de contrapartida (código y nombre).');
      return;
    }
    if (account.currency !== 'MXN' && !draft.exchangeRate) {
      this.toasts.warning(`Indica el tipo de cambio para ${account.currency}.`);
      return;
    }

    this.run(this.api.manual(account.id, {
      kind: draft.kind, amount, movementDate: draft.date || null, exchangeRate: account.currency === 'MXN' ? null : draft.exchangeRate,
      reference: text(draft.reference), description: draft.description.trim(), counterpartAccountCode: draft.counterpartCode.trim(),
      counterpartAccountName: draft.counterpartName.trim(),
    }), () => this.afterMovement(draft.kind === 'Deposit' ? 'Depósito registrado.' : 'Retiro registrado.'));
  }

  transferTargets(): TreasuryAccount[] {
    const account = this.selectedAccount();
    return account ? this.accounts().filter((item) => item.isActive && item.id !== account.id && item.currency === account.currency) : [];
  }

  toggleActive(account: TreasuryAccount): void {
    this.run(this.api.setActive(account.id, !account.isActive), (updated) => {
      this.toasts.success(updated.isActive ? 'Cuenta reactivada.' : 'Cuenta dada de baja.');
      this.loadAccounts();
    });
  }

  private afterMovement(message: string): void {
    this.toasts.success(message);
    this.movementDraft.set(null);
    this.loadAccounts();
    this.loadLedger();
  }

  // ================================================================ Gastos

  loadExpenses(): void {
    this.api.expenses({ status: this.statusFilter() || null, search: this.search() }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (list) => this.expenses.set(list),
      error: (error: unknown) => this.notifyError(error),
    });
  }

  loadApprovals(): void {
    this.api.approvals().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (list) => this.approvals.set(list),
      error: (error: unknown) => this.notifyError(error),
    });
  }

  openExpense(expense: Expense): void {
    this.expenseDraft.set(null);
    this.decision.set(null);
    this.payAccountId.set(null);
    this.payReference = '';
    this.api.expense(expense.id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (detail) => this.selectedExpense.set(detail),
      // Un gerente de otro rol no ve el detalle (ExpensesRead): basta con lo que trae la lista de aprobación.
      error: () => this.selectedExpense.set(expense),
    });
  }

  can(expense: Expense, action: Expense['availableActions'][number]): boolean {
    return expense.availableActions.includes(action);
  }

  startExpense(): void {
    this.selectedExpense.set(null);
    this.expenseDraft.set(emptyExpense());
  }

  editExpense(expense: Expense): void {
    this.selectedExpense.set(null);
    this.expenseDraft.set({
      id: expense.id, warehouseId: expense.warehouseId, departmentId: expense.departmentId, categoryId: expense.categoryId, description: expense.description,
      mode: expense.voucherKind === 'Cfdi' ? 'xml' : 'manual', xml: null, xmlFileName: null, expenseDate: expense.expenseDate.slice(0, 10),
      payeeName: expense.payeeName, payeeRfc: expense.payeeRfc ?? '', currency: expense.currency, exchangeRate: expense.currency === 'MXN' ? null : expense.exchangeRate,
      subtotal: expense.subtotal, taxAmount: expense.taxAmount, withheldVat: expense.withheldVat, withheldIsr: expense.withheldIsr, notes: expense.notes ?? '',
    });
  }

  patchExpense(change: Partial<ExpenseDraft>): void {
    this.expenseDraft.update((current) => (current ? { ...current, ...change } : current));
  }

  async onExpenseXml(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (!file) return;
    const text = await file.text();
    if (text.length > MAX_XML_CHARACTERS || !parseCfdiPreview(text)) {
      this.toasts.warning('El archivo no es un CFDI válido (o excede 2 MB).');
      return;
    }
    const preview = parseCfdiPreview(text)!;
    this.patchExpense({ xml: text, xmlFileName: file.name, mode: 'xml', payeeName: preview.issuerName ?? '', payeeRfc: preview.issuerRfc ?? '',
      subtotal: (preview.subtotal ?? 0) - (preview.discount ?? 0), taxAmount: (preview.total ?? 0) - ((preview.subtotal ?? 0) - (preview.discount ?? 0)) });
  }

  validateExpense(draft: ExpenseDraft): string | null {
    if (!draft.warehouseId) return 'Selecciona la sucursal.';
    if (!draft.categoryId) return 'Selecciona la categoría.';
    if (draft.description.trim().length < 5) return 'Describe el gasto (al menos 5 caracteres).';
    if (draft.mode === 'xml') return draft.xml || draft.id ? null : 'Carga el XML del CFDI.';
    if (!draft.payeeName.trim()) return 'Indica a quién se pagó.';
    if (!draft.subtotal || draft.subtotal <= 0) return 'Captura el importe del gasto.';
    if (draft.currency !== 'MXN' && !draft.exchangeRate) return `Indica el tipo de cambio para ${draft.currency}.`;
    if (expenseTotal(draft.subtotal, draft.taxAmount, draft.withheldVat, draft.withheldIsr) <= 0) return 'El total del gasto debe ser mayor que cero.';
    if (draft.expenseDate > todayLocal()) return 'La fecha del gasto no puede ser futura.';
    return null;
  }

  saveExpense(): void {
    const draft = this.expenseDraft();
    if (!draft) return;
    const problem = this.validateExpense(draft);
    if (problem) {
      this.toasts.warning(problem);
      return;
    }

    const text = (value: string) => (value.trim() ? value.trim() : null);
    const manual = draft.mode === 'manual';
    const request: UpsertExpenseRequest = {
      warehouseId: draft.warehouseId!, departmentId: draft.departmentId, categoryId: draft.categoryId!, description: draft.description.trim(),
      expenseDate: manual ? draft.expenseDate : null, payeeName: manual ? draft.payeeName.trim() : null, payeeRfc: manual ? text(draft.payeeRfc) : null,
      currency: draft.currency, exchangeRate: draft.currency === 'MXN' ? null : draft.exchangeRate, subtotal: manual ? draft.subtotal : null,
      taxAmount: manual ? draft.taxAmount : null, withheldVat: manual ? draft.withheldVat : null, withheldIsr: manual ? draft.withheldIsr : null,
      xml: manual ? null : draft.xml, notes: text(draft.notes),
    };
    if (!manual && !draft.xml && draft.id) {
      this.toasts.warning('Vuelve a cargar el XML para guardar los cambios del gasto con CFDI.');
      return;
    }

    this.run(draft.id ? this.api.updateExpense(draft.id, request) : this.api.createExpense(request), (expense) => {
      this.toasts.success(`Gasto ${expense.folio} guardado como borrador${expense.voucherKind === 'Cfdi' ? '' : ': adjunta la foto o PDF del comprobante'}.`);
      this.expenseDraft.set(null);
      this.selectedExpense.set(expense);
      this.loadExpenses();
    });
  }

  attach(event: Event): void {
    const expense = this.selectedExpense();
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (!expense || !file) return;
    if (file.size > 10 * 1024 * 1024) {
      this.toasts.warning('El comprobante excede 10 MB.');
      return;
    }
    this.run(this.api.attach(expense.id, file), (updated) => {
      this.toasts.success('Comprobante adjunto.');
      this.selectedExpense.set(updated);
      this.loadExpenses();
    });
  }

  submit(expense: Expense): void {
    this.run(this.api.submit(expense.id), (updated) => {
      this.toasts.success(`Gasto enviado: lo aprueba ${approvalLabels[updated.requiredApproval]}.`);
      this.selectedExpense.set(updated);
      this.loadExpenses();
    });
  }

  pay(expense: Expense): void {
    const accountId = this.payAccountId();
    if (!accountId) {
      this.toasts.warning('Selecciona la cuenta con la que se paga.');
      return;
    }
    this.run(this.api.pay(expense.id, accountId, this.payReference.trim() || null, null), (updated) => {
      this.toasts.success(`Gasto ${updated.folio} pagado (${updated.treasuryMovementFolio}).`);
      this.selectedExpense.set(updated);
      this.loadExpenses();
      if (this.canReadTreasury) this.loadAccounts();
    });
  }

  download(expense: Expense, kind: 'attachment' | 'xml'): void {
    (kind === 'xml' ? this.api.xml(expense.id) : this.api.attachment(expense.id)).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (file) => saveFile(file),
      error: (error: unknown) => this.notifyError(error),
    });
  }

  // ================================================================ Decisiones con motivo

  startDecision(kind: Decision['kind'], id: number): void {
    this.decision.set({ kind, id, text: '' });
  }

  setDecisionText(text: string): void {
    this.decision.update((current) => (current ? { ...current, text } : current));
  }

  confirmDecision(): void {
    const decision = this.decision();
    if (!decision) return;
    const text = decision.text.trim();
    if (decision.kind !== 'approve' && text.length < 10) {
      this.toasts.warning('Indica el motivo (al menos 10 caracteres).');
      return;
    }

    if (decision.kind === 'reverse') {
      this.run(this.api.reverse(decision.id, text), () => this.afterMovement('Movimiento revertido.'));
      this.decision.set(null);
      return;
    }

    const request = decision.kind === 'approve' ? this.api.approve(decision.id, text || null)
      : decision.kind === 'reject' ? this.api.reject(decision.id, text) : this.api.cancel(decision.id, text);
    this.run(request, (updated) => {
      this.toasts.success(decision.kind === 'approve' ? 'Gasto aprobado.' : decision.kind === 'reject' ? 'Gasto rechazado.' : 'Gasto cancelado.');
      this.decision.set(null);
      this.selectedExpense.set(updated);
      this.loadApprovals();
      if (this.tab() === 'expenses') this.loadExpenses();
      if (decision.kind === 'cancel' && this.canReadTreasury) this.loadAccounts();
    });
  }

  // ================================================================ Categorías

  loadCategories(includeInactive = false): void {
    this.api.categories(includeInactive).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (list) => this.categories.set(list),
      error: (error: unknown) => this.notifyError(error),
    });
  }

  editCategory(category: ExpenseCategory | null): void {
    this.categoryDraft.set(category ? { ...category }
      : { id: null, code: '', name: '', ledgerAccountCode: '601.84', ledgerAccountName: 'Otros gastos generales', isDeductible: true, isActive: true });
  }

  patchCategory(change: Partial<ExpenseCategory>): void {
    this.categoryDraft.update((current) => (current ? { ...current, ...change } : current));
  }

  saveCategory(): void {
    const draft = this.categoryDraft();
    if (!draft) return;
    if (draft.code.trim().length < 2 || draft.name.trim().length < 3 || draft.ledgerAccountCode.trim().length < 3) {
      this.toasts.warning('Captura clave, nombre y cuenta contable de la categoría.');
      return;
    }
    const { id, ...request } = draft;
    this.run(this.api.saveCategory(id, request), () => {
      this.toasts.success('Categoría guardada.');
      this.categoryDraft.set(null);
      this.loadCategories(true);
    });
  }

  // ================================================================ Comunes

  private run<T>(request: Observable<T>, next: (value: T) => void): void {
    this.busy.set(true);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (value) => {
        this.busy.set(false);
        next(value);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.notifyError(error);
      },
    });
  }

  /** 5xx, sin conexión, 401 y 429 ya los avisa el interceptor. */
  private notifyError(error: unknown): void {
    const appError = toAppError(error);
    if (appError.status >= 500 || appError.status === 0 || appError.status === 401 || appError.status === 429) return;
    this.toasts.error(appError.message);
  }
}
