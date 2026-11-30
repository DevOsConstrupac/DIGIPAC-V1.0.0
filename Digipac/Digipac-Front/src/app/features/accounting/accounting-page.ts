import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { toAppError } from '../../core/errors/app-error';
import {
  AccountingCatalogs,
  AccountingEntry,
  CfdiInvoice,
  CfdiInvoicePage,
  CfdiStatus,
  CreditEvaluation,
  DailyCashSummary,
  FiscalCustomer,
  FiscalReport,
  Receivable,
  ReceivablePage,
  ReportFormat,
  UpsertFiscalCustomerRequest,
  cfdiStatusBadge,
  cfdiStatusLabels,
  decisionLabels,
  riskLabels,
  semaphoreBadge,
  semaphoreLabels,
} from '../../core/models/accounting.model';
import { PaymentInstrument, paymentInstrumentLabels } from '../../core/models/sales.model';
import { WarehouseSummary } from '../../core/models/warehouses.model';
import { ACCOUNTING_WRITE_ROLES, CREDIT_EVALUATION_ROLES, RECEIVABLES_WRITE_ROLES, canWrite, SALES_RETURN_ROLES } from '../../core/security/access';
import { AccountingService, DownloadedFile, saveFile } from '../../core/services/accounting';
import { Auth } from '../../core/services/auth';
import { ToastService } from '../../core/services/toast';
import { WarehousesService } from '../../core/services/warehouses';
import { CreditScoreBar } from '../../shared/credit-score-bar/credit-score-bar';
import { RiskGauge } from '../../shared/risk-gauge/risk-gauge';
import { Pager, paginate } from '../../shared/pager/pager';
import { BankReconciliationPanel, ReturnsPanel } from './accounting-panels';

export type AccountingTab = 'monitor' | 'receivables' | 'cash' | 'entries' | 'report' | 'customers' | 'returns' | 'bank';

export type CustomerSort = 'name' | 'balance' | 'overdue';

/** Orden estable: ante empate, por Id, para que las filas no salten al recargar o paginar. */
export function sortCustomers<T extends { id: number; legalName: string; openBalance: number; overdueBalance: number }>(items: readonly T[], sort: CustomerSort): T[] {
  const key = (item: T) => (sort === 'balance' ? -item.openBalance : sort === 'overdue' ? -item.overdueBalance : 0);
  return [...items].sort((a, b) => key(a) - key(b) || (sort === 'name' ? a.legalName.localeCompare(b.legalName, 'es') : 0) || a.id - b.id);
}

/** Fecha local (yyyy-MM-dd). toISOString() daría el día UTC: en Mérida, desde las 18:00 ya sería «mañana». */
export function localDate(date: Date = new Date()): string {
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;
}

const today = () => localDate();
const monthStart = () => `${today().slice(0, 8)}01`;

const emptyCustomer = (): UpsertFiscalCustomerRequest => ({
  customerCode: null, legalName: '', taxId: '', fiscalRegime: '601', cfdiUse: 'G03', fiscalPostalCode: '', contactName: null,
  phone: null, email: null, defaultDeliveryAddress: null, isCreditCandidate: false, creditLimit: null, creditDays: 30, declaredMonthlyIncome: null,
});

@Component({
  selector: 'app-accounting-page',
  imports: [FormsModule, RouterLink, CurrencyPipe, DatePipe, CreditScoreBar, RiskGauge, Pager, ReturnsPanel, BankReconciliationPanel],
  templateUrl: './accounting-page.html',
  styleUrl: './accounting-page.scss',
})
export class AccountingPage implements OnInit {
  private readonly accounting = inject(AccountingService);
  private readonly warehousesService = inject(WarehousesService);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly role = inject(Auth).getRole();

  readonly canWrite = canWrite(this.role, ACCOUNTING_WRITE_ROLES);
  readonly canReturn = canWrite(this.role, SALES_RETURN_ROLES);
  readonly canCollect = canWrite(this.role, RECEIVABLES_WRITE_ROLES);
  readonly canEvaluate = canWrite(this.role, CREDIT_EVALUATION_ROLES);

  readonly statusLabels = cfdiStatusLabels;
  readonly statusBadge = cfdiStatusBadge;
  readonly semaphoreLabels = semaphoreLabels;
  readonly semaphoreBadge = semaphoreBadge;
  readonly riskLabels = riskLabels;
  readonly decisionLabels = decisionLabels;
  readonly instrumentLabels = paymentInstrumentLabels;
  readonly instruments: PaymentInstrument[] = ['Cash', 'BankTransfer', 'CreditCard', 'DebitCard', 'ElectronicWallet'];

  readonly tabs: ReadonlyArray<{ id: AccountingTab; label: string }> = [
    { id: 'monitor', label: 'Monitor fiscal SAT' },
    { id: 'receivables', label: 'Cuentas por cobrar' },
    { id: 'cash', label: 'Corte de caja' },
    { id: 'entries', label: 'Pólizas' },
    { id: 'report', label: 'Reporte fiscal' },
    { id: 'customers', label: 'Clientes y crédito' },
    { id: 'returns', label: 'Devoluciones y notas de crédito' },
    { id: 'bank', label: 'Conciliación bancaria' },
  ];
  readonly tab = signal<AccountingTab>('monitor');

  readonly catalogs = signal<AccountingCatalogs | null>(null);
  readonly warehouses = signal<WarehouseSummary[]>([]);
  readonly busy = signal(false);

  // ---- Monitor fiscal
  readonly invoiceFilter = { status: '' as CfdiStatus | '', type: '', from: monthStart(), to: today(), search: '' };
  readonly invoicePage = signal<CfdiInvoicePage | null>(null);
  readonly selectedInvoice = signal<CfdiInvoice | null>(null);
  fix = { receiverRfc: '', receiverName: '', receiverFiscalRegime: '', receiverPostalCode: '', cfdiUse: '', updateCustomerProfile: true };
  cancelReason = '02';
  replacementUuid = '';

  // ---- Cuentas por cobrar
  readonly receivableFilter = { status: '', semaphore: '', search: '' };
  readonly receivablePage = signal<ReceivablePage | null>(null);
  readonly selectedReceivable = signal<Receivable | null>(null);
  payment = { instrument: 'Cash' as PaymentInstrument, amount: null as number | null, amountTendered: null as number | null, reference: '', generateComplement: true };

  // ---- Corte de caja y pólizas
  readonly cashRange = { from: today(), to: today(), warehouseId: null as number | null };
  readonly cashSummary = signal<DailyCashSummary | null>(null);
  readonly counted = signal<Record<number, number | null>>({});
  readonly entryRange = { from: monthStart(), to: today(), sourceType: '' };
  readonly entries = signal<AccountingEntry[]>([]);
  readonly expandedEntry = signal<number | null>(null);

  // ---- Reporte
  readonly reportRange = { from: monthStart(), to: today(), warehouseId: null as number | null };
  readonly report = signal<FiscalReport | null>(null);

  // ---- Clientes y crédito
  customerSearch = '';
  readonly customers = signal<FiscalCustomer[]>([]);
  readonly editingCustomerId = signal<number | null>(null);
  customerForm: UpsertFiscalCustomerRequest = emptyCustomer();
  readonly showCustomerForm = signal(false);
  readonly customerSort = signal<CustomerSort>('name');
  readonly customerPage = signal(1);
  readonly customerPageSize = signal(25);
  readonly pagedCustomers = computed(() => paginate(sortCustomers(this.customers(), this.customerSort()), this.customerPage(), this.customerPageSize()));
  creditRequest = { customerId: null as number | null, requestedAmount: null as number | null, declaredMonthlyIncome: null as number | null };
  readonly evaluation = signal<CreditEvaluation | null>(null);

  instrumentLabel(code: string): string {
    return (this.instrumentLabels as Record<string, string>)[code] ?? code;
  }

  readonly invoiceCounts = computed(() => this.invoicePage()?.counts ?? { stamped: 0, pending: 0, error: 0, cancelled: 0 });

  ngOnInit(): void {
    this.accounting.catalogs().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (catalogs) => this.catalogs.set(catalogs),
      error: () => this.catalogs.set(null),
    });
    this.warehousesService.getAll().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (items) => this.warehouses.set(items),
      error: () => this.warehouses.set([]),
    });
    this.loadInvoices();
  }

  select(tab: AccountingTab): void {
    this.tab.set(tab);
    if (tab === 'monitor' && !this.invoicePage()) this.loadInvoices();
    if (tab === 'receivables' && !this.receivablePage()) this.loadReceivables();
    if (tab === 'cash' && !this.cashSummary()) this.loadCash();
    if (tab === 'entries' && this.entries().length === 0) this.loadEntries();
    if (tab === 'report' && !this.report()) this.loadReport();
    if (tab === 'customers' && this.customers().length === 0) this.loadCustomers();
  }

  // ---- Monitor fiscal
  loadInvoices(): void {
    this.run(this.accounting.invoices({ ...this.invoiceFilter, type: this.invoiceFilter.type as '' }), (page) => this.invoicePage.set(page));
  }

  /** Abre el detalle dentro de la fila del comprobante (o lo cierra si ya estaba abierto). */
  toggleInvoice(invoice: CfdiInvoice): void {
    if (this.selectedInvoice()?.id === invoice.id) this.selectedInvoice.set(null);
    else this.openInvoice(invoice);
  }

  openInvoice(invoice: CfdiInvoice): void {
    this.selectedInvoice.set(invoice);
    this.fix = {
      receiverRfc: invoice.receiverRfc, receiverName: invoice.receiverName, receiverFiscalRegime: invoice.receiverFiscalRegime,
      receiverPostalCode: invoice.receiverPostalCode, cfdiUse: invoice.cfdiUse, updateCustomerProfile: true,
    };
  }

  stamp(invoice: CfdiInvoice, withFix = false): void {
    this.run(this.accounting.stamp(invoice.id, withFix ? this.fix : null), (updated) => {
      this.replaceInvoice(updated);
      if (updated.status === 'Stamped') this.toasts.success(`CFDI ${updated.serie}-${updated.folio} timbrado: ${updated.uuid}`);
      else this.toasts.error(updated.lastError ?? 'El CFDI no se pudo timbrar.');
    });
  }

  cancelInvoice(invoice: CfdiInvoice): void {
    this.run(this.accounting.cancel(invoice.id, this.cancelReason, this.replacementUuid.trim() || null), (updated) => {
      this.replaceInvoice(updated);
      this.toasts.success(`CFDI ${updated.serie}-${updated.folio} cancelado (motivo ${updated.cancellationReason}).`);
    });
  }

  downloadXml(invoice: CfdiInvoice): void {
    this.save(this.accounting.invoiceXml(invoice.id));
  }

  downloadPdf(invoice: CfdiInvoice): void {
    this.save(this.accounting.invoicePdf(invoice.id));
  }

  // ---- Cuentas por cobrar
  loadReceivables(): void {
    this.run(this.accounting.receivables(this.receivableFilter), (page) => this.receivablePage.set(page));
  }

  openReceivable(receivable: Receivable): void {
    this.selectedReceivable.set(receivable);
    this.payment = { instrument: 'Cash', amount: receivable.balance > 0 ? receivable.balance : null, amountTendered: null, reference: '', generateComplement: true };
  }

  registerPayment(receivable: Receivable): void {
    const amount = this.payment.amount ?? 0;
    if (!(amount > 0) || amount > receivable.balance) {
      this.toasts.warning('El abono debe ser mayor que cero y no exceder el saldo.');
      return;
    }

    this.run(
      this.accounting.registerPayment(receivable.id, {
        instrument: this.payment.instrument,
        amount,
        amountTendered: this.payment.instrument === 'Cash' ? this.payment.amountTendered : null,
        reference: this.payment.reference.trim() || null,
        notes: null,
        generateComplement: this.payment.generateComplement,
      }),
      (updated) => {
        this.selectedReceivable.set(updated);
        this.toasts.success(updated.balance > 0 ? `Abono registrado. Saldo: ${updated.balance.toFixed(2)}` : 'Cuenta liquidada.');
        this.loadReceivables();
      },
    );
  }

  generateComplement(paymentId: number): void {
    this.run(this.accounting.generateComplement(paymentId), (rep) => {
      this.toasts.success(`Complemento de pago ${rep.serie}-${rep.folio}: ${this.statusLabels[rep.status]}`);
      const current = this.selectedReceivable();
      if (current) this.run(this.accounting.receivable(current.id), (updated) => this.selectedReceivable.set(updated));
    });
  }

  // ---- Corte de caja y pólizas
  loadCash(): void {
    this.run(this.accounting.cashCuts(this.cashRange), (summary) => this.cashSummary.set(summary));
  }

  closeCut(id: number): void {
    const counted = this.counted()[id];
    if (counted === null || counted === undefined || counted < 0) {
      this.toasts.warning('Captura el efectivo contado en caja.');
      return;
    }

    this.run(this.accounting.closeCashCut(id, counted, null), (cut) => {
      this.toasts.success(`Corte cerrado. Diferencia de efectivo: ${(cut.cashDifference ?? 0).toFixed(2)}`);
      this.loadCash();
    });
  }

  setCounted(id: number, value: number | null): void {
    this.counted.update((current) => ({ ...current, [id]: value }));
  }

  loadEntries(): void {
    this.run(this.accounting.entries(this.entryRange), (entries) => this.entries.set(entries));
  }

  toggleEntry(id: number): void {
    this.expandedEntry.update((current) => (current === id ? null : id));
  }

  // ---- Reporte
  loadReport(): void {
    this.run(this.accounting.fiscalReport(this.reportRange), (report) => this.report.set(report));
  }

  exportReport(format: ReportFormat): void {
    this.save(this.accounting.exportFiscalReport(this.reportRange, format));
  }

  // ---- Clientes y crédito
  loadCustomers(): void {
    this.run(this.accounting.customers(this.customerSearch), (customers) => this.customers.set(customers));
  }

  sortCustomersBy(sort: CustomerSort): void {
    this.customerSort.set(sort);
    this.customerPage.set(1);
  }

  closeCustomerForm(): void {
    this.showCustomerForm.set(false);
    this.editingCustomerId.set(null);
  }

  newCustomer(): void {
    this.customerForm = emptyCustomer();
    this.editingCustomerId.set(null);
    this.showCustomerForm.set(true);
  }

  editCustomer(customer: FiscalCustomer): void {
    this.customerForm = {
      customerCode: customer.customerCode, legalName: customer.legalName, taxId: customer.taxId ?? '', fiscalRegime: customer.fiscalRegime ?? '601',
      cfdiUse: customer.cfdiUse ?? 'G03', fiscalPostalCode: customer.fiscalPostalCode ?? '', contactName: customer.contactName, phone: customer.phone,
      email: customer.email || null, defaultDeliveryAddress: customer.defaultDeliveryAddress, isCreditCandidate: customer.isCreditCandidate,
      creditLimit: customer.creditLimit, creditDays: customer.creditDays, declaredMonthlyIncome: customer.declaredMonthlyIncome,
    };
    this.editingCustomerId.set(customer.id);
    this.showCustomerForm.set(true);
  }

  saveCustomer(): void {
    this.run(this.accounting.saveCustomer({ ...this.customerForm, taxId: this.customerForm.taxId.trim().toUpperCase() }, this.editingCustomerId()), (saved) => {
      this.toasts.success(`Cliente ${saved.legalName} guardado.`);
      this.showCustomerForm.set(false);
      this.loadCustomers();
    });
  }

  evaluateCredit(): void {
    const { customerId, requestedAmount, declaredMonthlyIncome } = this.creditRequest;
    if (!customerId || !requestedAmount || requestedAmount <= 0) {
      this.toasts.warning('Selecciona el cliente y el monto a financiar.');
      return;
    }

    this.run(this.accounting.evaluateCredit({ customerId, requestedAmount, declaredMonthlyIncome }), (result) => this.evaluation.set(result));
  }

  private replaceInvoice(updated: CfdiInvoice): void {
    this.selectedInvoice.set(updated);
    this.invoicePage.update((page) => page && { ...page, items: page.items.map((item) => (item.id === updated.id ? updated : item)) });
  }

  private save(request: Observable<DownloadedFile>): void {
    this.run(request, (file) => saveFile(file));
  }

  private run<T>(request: Observable<T>, next: (value: T) => void): void {
    this.busy.set(true);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (value) => {
        this.busy.set(false);
        next(value);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.toasts.error(toAppError(error).message);
      },
    });
  }
}
