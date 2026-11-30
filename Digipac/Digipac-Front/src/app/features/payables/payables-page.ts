import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { toAppError } from '../../core/errors/app-error';
import {
  CfdiPreview,
  CreateSupplierInvoiceRequest,
  PAYMENT_METHODS,
  PayablesAging,
  SupplierInvoice,
  SupplierInvoiceStatus,
  SupplierPayment,
  SupplierPaymentMethod,
  UninvoicedReceipt,
  UninvoicedReceipts,
  agingBucketLabels,
  invoiceStatusBadge,
  invoiceStatusLabels,
  matchStatusBadge,
  matchStatusLabels,
  paymentMethodLabels,
} from '../../core/models/payables.model';
import { CURRENCIES, CurrencyCode, SupplierSummary } from '../../core/models/suppliers.model';
import { TreasuryAccount } from '../../core/models/treasury.model';
import { PAYABLES_WRITE_ROLES, TREASURY_READ_ROLES, canApprovePayables, canWrite, hasAnyRole } from '../../core/security/access';
import { TreasuryService } from '../../core/services/treasury';
import { saveFile } from '../../core/services/accounting';
import { Auth } from '../../core/services/auth';
import {
  PayablesService,
  ScheduleGroup,
  allocatePayment,
  buildPaymentSchedule,
  parseCfdiPreview,
  round2,
} from '../../core/services/payables';
import { SuppliersService } from '../../core/services/suppliers';
import { ToastService } from '../../core/services/toast';
import { UtcDatePipe } from '../../shared/utc-date.pipe';

export type PayablesTab = 'invoices' | 'schedule' | 'payments' | 'aging' | 'receipts';

/** Límite de SupplierCfdiReader.MaxCharacters (la API rechaza XML más grandes). */
export const MAX_XML_CHARACTERS = 2_000_000;

/** Fecha local yyyy-MM-dd (toISOString daría el día UTC). */
export function todayLocal(date: Date = new Date()): string {
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;
}

/** «2026-09-20T00:00:00» → «20/09/2026» (fechas de negocio sin zona). */
export function dateOnly(value: string | null | undefined): string {
  if (!value) return '';
  const [year, month, day] = value.slice(0, 10).split('-');
  return `${day}/${month}/${year}`;
}

interface InvoiceDraft {
  supplierId: number | null;
  receiptIds: number[];
  mode: 'xml' | 'manual';
  xml: string | null;
  xmlFileName: string | null;
  manualJustification: string;
  series: string;
  supplierFolio: string;
  issueDate: string;
  dueDate: string;
  currency: CurrencyCode;
  exchangeRate: number | null;
  subtotal: number | null;
  discount: number | null;
  taxAmount: number | null;
  withheldVat: number | null;
  withheldIsr: number | null;
  notes: string;
}

const emptyDraft = (): InvoiceDraft => ({
  supplierId: null, receiptIds: [], mode: 'xml', xml: null, xmlFileName: null, manualJustification: '', series: '', supplierFolio: '',
  issueDate: '', dueDate: '', currency: 'MXN', exchangeRate: null, subtotal: null, discount: null, taxAmount: null, withheldVat: null,
  withheldIsr: null, notes: '',
});

interface PaymentDraft {
  treasuryAccountId: number | null;
  method: SupplierPaymentMethod;
  paymentDate: string;
  exchangeRate: number | null;
  reference: string;
  sourceAccount: string;
  notes: string;
  /** invoiceId → importe a aplicar (moneda de la factura). */
  amounts: Record<number, number>;
}

const emptyPayment = (): PaymentDraft => ({
  treasuryAccountId: null,
  method: 'Transfer', paymentDate: todayLocal(), exchangeRate: null, reference: '', sourceAccount: '', notes: '', amounts: {},
});

/** Motivo pendiente de capturar para una acción con justificación. */
interface PendingDecision {
  kind: 'authorize' | 'reject' | 'cancelInvoice' | 'cancelPayment';
  id: number;
  text: string;
}

const DECISION_MIN = 10;

/**
 * Cuentas por pagar: facturas de proveedor (CFDI XML o captura manual autorizada) con conciliación de 3 vías,
 * programación y registro de pagos, antigüedad de saldos (Excel) y recepciones por facturar (201.02).
 */
@Component({
  selector: 'app-payables-page',
  imports: [FormsModule, RouterLink, CurrencyPipe, DecimalPipe, UtcDatePipe],
  templateUrl: './payables-page.html',
  styleUrl: './payables-page.scss',
})
export class PayablesPage implements OnInit {
  private readonly role = inject(Auth).getRole();
  readonly canEdit = canWrite(this.role, PAYABLES_WRITE_ROLES);
  readonly canApprove = canApprovePayables(this.role);

  /** Solo quien consulta tesorería ve sus cuentas; sin ellas el pago se registra sin movimiento de tesorería. */
  readonly canUseTreasury = hasAnyRole(this.role, TREASURY_READ_ROLES);

  private readonly api = inject(PayablesService);
  private readonly treasuryApi = inject(TreasuryService);
  private readonly suppliersApi = inject(SuppliersService);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  readonly statusLabels = invoiceStatusLabels;
  readonly statusBadge = invoiceStatusBadge;
  readonly matchLabels = matchStatusLabels;
  readonly matchBadge = matchStatusBadge;
  readonly methodLabels = paymentMethodLabels;
  readonly bucketLabels = agingBucketLabels;
  readonly methods = PAYMENT_METHODS;
  readonly currencies = CURRENCIES;
  readonly dateOnly = dateOnly;
  readonly statusFilters: ReadonlyArray<{ value: SupplierInvoiceStatus | 'Payable' | ''; label: string }> = [
    { value: '', label: 'Todas' },
    { value: 'PendingAuthorization', label: 'Por autorizar' },
    { value: 'Payable', label: 'Por pagar' },
    { value: 'Paid', label: 'Pagadas' },
    { value: 'Rejected', label: 'Rechazadas' },
    { value: 'Cancelled', label: 'Canceladas' },
  ];

  readonly tab = signal<PayablesTab>('invoices');
  readonly busy = signal(false);
  readonly loading = signal(false);
  readonly suppliers = signal<SupplierSummary[]>([]);

  // ---- Facturas
  readonly invoices = signal<SupplierInvoice[]>([]);
  readonly statusFilter = signal<SupplierInvoiceStatus | 'Payable' | ''>('');
  readonly supplierFilter = signal<number | null>(null);
  readonly overdueOnly = signal(false);
  readonly search = signal('');
  readonly selected = signal<SupplierInvoice | null>(null);
  readonly decision = signal<PendingDecision | null>(null);

  // ---- Alta de factura
  readonly draft = signal<InvoiceDraft | null>(null);
  readonly draftReceipts = signal<UninvoicedReceipt[]>([]);
  readonly preview = signal<CfdiPreview | null>(null);
  readonly selectedReceiptsTotal = computed(() => {
    const draft = this.draft();
    if (!draft) return 0;
    return round2(this.draftReceipts().filter((item) => draft.receiptIds.includes(item.purchaseReceiptId)).reduce((sum, item) => sum + item.subtotal, 0));
  });

  // ---- Programación y pagos
  readonly payable = signal<SupplierInvoice[]>([]);
  readonly schedule = computed<ScheduleGroup<SupplierInvoice>[]>(() => buildPaymentSchedule(this.payable(), todayLocal()));
  readonly scheduleSelection = signal<number[]>([]);
  readonly paymentDraft = signal<PaymentDraft | null>(null);
  readonly payments = signal<SupplierPayment[]>([]);
  readonly selectedForPayment = computed(() => {
    const ids = this.scheduleSelection();
    return this.payable().filter((invoice) => ids.includes(invoice.id));
  });
  /** Cuentas de tesorería válidas para el pago: activas, de la moneda de las facturas y del tipo que pide la forma de pago. */
  readonly treasuryAccounts = signal<TreasuryAccount[]>([]);
  readonly paymentAccounts = computed(() => {
    const draft = this.paymentDraft();
    const currency = this.selectedForPayment()[0]?.currency;
    if (!draft || !currency) return [];
    return this.treasuryAccounts().filter((account) => account.isActive && account.currency === currency
      && (draft.method === 'Cash' ? account.kind !== 'Bank' : account.kind === 'Bank'));
  });
  readonly paymentTotal = computed(() => {
    const draft = this.paymentDraft();
    if (!draft) return 0;
    return round2(this.selectedForPayment().reduce((sum, invoice) => sum + (Number(draft.amounts[invoice.id]) || 0), 0));
  });

  // ---- Reportes
  readonly aging = signal<PayablesAging | null>(null);
  readonly uninvoiced = signal<UninvoicedReceipts | null>(null);
  readonly ledgerDifference = computed(() => {
    const report = this.uninvoiced();
    return report ? round2(report.ledgerBalanceMxn - report.totalMxn) : 0;
  });

  ngOnInit(): void {
    this.suppliersApi.getAll().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (list) => this.suppliers.set(list.filter((supplier) => supplier.isActive)),
      error: (error: unknown) => this.notifyError(error),
    });
    this.loadInvoices();
    this.loadAging();
  }

  setTab(tab: PayablesTab): void {
    this.tab.set(tab);
    if (tab === 'schedule') this.loadPayable();
    if (tab === 'payments') this.loadPayments();
    if (tab === 'aging') this.loadAging();
    if (tab === 'receipts') this.loadUninvoiced();
  }

  // ================================================================ Facturas

  loadInvoices(): void {
    this.loading.set(true);
    this.api.invoices({
      status: this.statusFilter() || null, supplierId: this.supplierFilter(), overdue: this.overdueOnly(), search: this.search(),
    }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (list) => {
        this.invoices.set(list);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.loading.set(false);
        this.notifyError(error);
      },
    });
  }

  open(invoice: SupplierInvoice): void {
    this.decision.set(null);
    this.api.invoice(invoice.id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (detail) => this.selected.set(detail),
      error: (error: unknown) => this.notifyError(error),
    });
  }

  closeDetail(): void {
    this.selected.set(null);
    this.decision.set(null);
  }

  can(invoice: SupplierInvoice, action: SupplierInvoice['availableActions'][number]): boolean {
    return invoice.availableActions.includes(action);
  }

  downloadXml(invoice: SupplierInvoice): void {
    this.api.invoiceXml(invoice.id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (file) => saveFile(file),
      error: (error: unknown) => this.notifyError(error),
    });
  }

  startDecision(kind: PendingDecision['kind'], id: number): void {
    this.decision.set({ kind, id, text: '' });
  }

  setDecisionText(text: string): void {
    this.decision.update((current) => (current ? { ...current, text } : current));
  }

  confirmDecision(): void {
    const decision = this.decision();
    if (!decision) return;
    const text = decision.text.trim();
    if (text.length < DECISION_MIN) {
      this.toasts.warning(`Indica el motivo (al menos ${DECISION_MIN} caracteres).`);
      return;
    }

    if (decision.kind === 'cancelPayment') {
      this.runPayment(this.api.cancelPayment(decision.id, text), 'Pago cancelado: el saldo de las facturas se restauró.');
      return;
    }

    const request = decision.kind === 'authorize' ? this.api.authorize(decision.id, text)
      : decision.kind === 'reject' ? this.api.reject(decision.id, text)
        : this.api.cancelInvoice(decision.id, text);
    const message = decision.kind === 'authorize' ? 'Factura autorizada: ya puede pagarse.'
      : decision.kind === 'reject' ? 'Factura rechazada: sus recepciones quedan libres para facturarse.'
        : 'Factura cancelada.';
    this.runInvoice(request, message);
  }

  // ================================================================ Alta de factura

  startInvoice(supplierId: number | null = null, receiptId: number | null = null): void {
    this.tab.set('invoices');
    this.selected.set(null);
    this.preview.set(null);
    this.draft.set({ ...emptyDraft(), supplierId, receiptIds: receiptId ? [receiptId] : [] });
    this.draftReceipts.set([]);
    if (supplierId) this.loadDraftReceipts(supplierId);
  }

  cancelDraft(): void {
    this.draft.set(null);
    this.preview.set(null);
  }

  patchDraft(change: Partial<InvoiceDraft>): void {
    this.draft.update((current) => (current ? { ...current, ...change } : current));
  }

  selectDraftSupplier(supplierId: number | null): void {
    this.patchDraft({ supplierId, receiptIds: [] });
    this.draftReceipts.set([]);
    if (supplierId) this.loadDraftReceipts(supplierId);
  }

  toggleReceipt(receiptId: number, checked: boolean): void {
    const draft = this.draft();
    if (!draft) return;
    const ids = checked ? [...new Set([...draft.receiptIds, receiptId])] : draft.receiptIds.filter((id) => id !== receiptId);
    this.patchDraft({ receiptIds: ids });
  }

  async onXmlFile(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;
    const text = await file.text();
    this.acceptXml(text, file.name);
    input.value = '';
  }

  /** Valida lo mínimo en el navegador y muestra la vista previa; la API hace la validación completa. */
  acceptXml(text: string, fileName: string): void {
    if (text.length > MAX_XML_CHARACTERS) {
      this.toasts.warning('El XML excede el tamaño permitido (2 MB).');
      return;
    }
    const preview = parseCfdiPreview(text);
    if (!preview) {
      this.toasts.warning('El archivo no es un CFDI válido (se esperaba un Comprobante sin DTD).');
      return;
    }
    if (!preview.uuid) this.toasts.warning('El CFDI no está timbrado (falta el UUID): la API lo rechazará.');
    this.preview.set(preview);
    this.patchDraft({ xml: text, xmlFileName: fileName, mode: 'xml' });
  }

  clearXml(): void {
    this.preview.set(null);
    this.patchDraft({ xml: null, xmlFileName: null });
  }

  /** Validación previa (la API vuelve a validar y concilia contra OC y recepciones). */
  validateDraft(draft: InvoiceDraft): string | null {
    if (!draft.supplierId) return 'Selecciona el proveedor.';
    if (draft.mode === 'xml') {
      if (!draft.xml) return 'Carga el XML del CFDI del proveedor.';
      const preview = this.preview();
      const supplier = this.suppliers().find((item) => item.id === draft.supplierId);
      if (preview?.issuerRfc && supplier && preview.issuerRfc.toUpperCase() !== supplier.taxId.toUpperCase()) {
        return `El CFDI lo emite ${preview.issuerRfc}, no ${supplier.taxId}.`;
      }
    } else {
      if (draft.manualJustification.trim().length < 20) return 'Justifica la captura manual (al menos 20 caracteres): quedará por autorizar.';
      if (!draft.supplierFolio.trim() || !draft.issueDate || !draft.subtotal) return 'En captura manual indica folio del proveedor, fecha de emisión y subtotal.';
      if (draft.currency !== 'MXN' && !draft.exchangeRate) return `Indica el tipo de cambio para ${draft.currency}.`;
    }
    if (draft.issueDate && draft.dueDate && draft.dueDate < draft.issueDate) return 'El vencimiento no puede ser anterior a la emisión.';
    return null;
  }

  saveInvoice(): void {
    const draft = this.draft();
    if (!draft) return;
    const problem = this.validateDraft(draft);
    if (problem) {
      this.toasts.warning(problem);
      return;
    }

    const text = (value: string) => (value.trim() ? value.trim() : null);
    const request: CreateSupplierInvoiceRequest = draft.mode === 'xml'
      ? { supplierId: draft.supplierId!, receiptIds: draft.receiptIds, xml: draft.xml, dueDate: draft.dueDate || null, notes: text(draft.notes) }
      : {
        supplierId: draft.supplierId!, receiptIds: draft.receiptIds, manualJustification: draft.manualJustification.trim(),
        series: text(draft.series), supplierFolio: draft.supplierFolio.trim(), issueDate: draft.issueDate, dueDate: draft.dueDate || null,
        currency: draft.currency, exchangeRate: draft.currency === 'MXN' ? null : draft.exchangeRate, subtotal: draft.subtotal,
        discount: draft.discount, taxAmount: draft.taxAmount, withheldVat: draft.withheldVat, withheldIsr: draft.withheldIsr, notes: text(draft.notes),
      };

    this.busy.set(true);
    this.api.createInvoice(request).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (invoice) => {
        this.busy.set(false);
        this.draft.set(null);
        this.preview.set(null);
        this.toasts.success(invoice.status === 'PendingAuthorization'
          ? `Factura ${invoice.folio} registrada: queda por autorizar (${invoice.authorizationReason ?? 'excepción'}).`
          : `Factura ${invoice.folio} registrada y provisionada en 201.01.`);
        this.selected.set(invoice);
        this.loadInvoices();
        this.loadAging();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.notifyError(error);
      },
    });
  }

  private loadDraftReceipts(supplierId: number): void {
    this.api.uninvoicedReceipts(supplierId).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (report) => this.draftReceipts.set(report.items),
      error: (error: unknown) => this.notifyError(error),
    });
  }

  // ================================================================ Programación y pagos

  loadPayable(): void {
    this.loading.set(true);
    this.api.invoices({ status: 'Payable' }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (list) => {
        this.payable.set(list);
        const ids = new Set(list.map((invoice) => invoice.id));
        this.scheduleSelection.update((current) => current.filter((id) => ids.has(id)));
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.loading.set(false);
        this.notifyError(error);
      },
    });
  }

  isScheduled(id: number): boolean {
    return this.scheduleSelection().includes(id);
  }

  /** Un pago es de un solo proveedor y una sola moneda (regla de la API): al mezclar se avisa y no se agrega. */
  toggleSchedule(invoice: SupplierInvoice, checked: boolean): void {
    if (!checked) {
      this.scheduleSelection.update((ids) => ids.filter((id) => id !== invoice.id));
      this.paymentDraft.update((draft) => {
        if (!draft) return draft;
        const amounts = { ...draft.amounts };
        delete amounts[invoice.id];
        return { ...draft, amounts };
      });
      return;
    }
    const first = this.selectedForPayment()[0];
    if (first && (first.supplierId !== invoice.supplierId || first.currency !== invoice.currency)) {
      this.toasts.warning('Un pago se aplica a facturas del mismo proveedor y la misma moneda.');
      return;
    }
    this.scheduleSelection.update((ids) => [...ids, invoice.id]);
    this.paymentDraft.update((draft) => (draft ? { ...draft, amounts: { ...draft.amounts, [invoice.id]: invoice.balance } } : draft));
  }

  startPayment(): void {
    const selected = this.selectedForPayment();
    if (selected.length === 0) {
      this.toasts.warning('Selecciona al menos una factura por pagar.');
      return;
    }
    const amounts: Record<number, number> = {};
    for (const invoice of selected) amounts[invoice.id] = invoice.balance;
    this.paymentDraft.set({ ...emptyPayment(), amounts });
    if (this.canUseTreasury) {
      this.treasuryApi.accounts().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: (list) => this.treasuryAccounts.set(list),
        error: () => this.treasuryAccounts.set([]),
      });
    }
  }

  cancelPaymentDraft(): void {
    this.paymentDraft.set(null);
  }

  patchPayment(change: Partial<PaymentDraft>): void {
    this.paymentDraft.update((current) => (current ? { ...current, ...change } : current));
  }

  setAmount(invoiceId: number, amount: number): void {
    this.paymentDraft.update((current) => (current ? { ...current, amounts: { ...current.amounts, [invoiceId]: Number(amount) || 0 } } : current));
  }

  /** Reparte un importe total entre las facturas seleccionadas, de la más antigua a la más reciente. */
  distribute(total: number): void {
    const draft = this.paymentDraft();
    if (!draft) return;
    const amounts: Record<number, number> = {};
    for (const invoice of this.selectedForPayment()) amounts[invoice.id] = 0;
    for (const item of allocatePayment(this.selectedForPayment(), Number(total) || 0)) amounts[item.invoiceId] = item.amount;
    this.patchPayment({ amounts });
  }

  validatePayment(draft: PaymentDraft, invoices: readonly SupplierInvoice[]): string | null {
    if (invoices.length === 0) return 'Selecciona al menos una factura por pagar.';
    for (const invoice of invoices) {
      const amount = Number(draft.amounts[invoice.id]) || 0;
      if (amount <= 0) return `Indica el importe a aplicar a ${invoice.folio}.`;
      if (amount > invoice.balance + 0.005) return `El importe para ${invoice.folio} excede su saldo (${invoice.balance.toFixed(2)}).`;
    }
    if ((draft.method === 'Transfer' || draft.method === 'Check') && !draft.reference.trim()) {
      return 'Captura la clave de rastreo de la transferencia o el número de cheque.';
    }
    if (invoices[0].currency !== 'MXN' && !draft.exchangeRate) return `Indica el tipo de cambio del pago en ${invoices[0].currency}.`;
    if (this.paymentAccounts().length > 0 && !draft.treasuryAccountId) return 'Selecciona la cuenta de tesorería de la que sale el pago.';
    if (draft.paymentDate > todayLocal()) return 'La fecha de pago no puede ser futura.';
    return null;
  }

  savePayment(): void {
    const draft = this.paymentDraft();
    const invoices = this.selectedForPayment();
    if (!draft) return;
    const problem = this.validatePayment(draft, invoices);
    if (problem) {
      this.toasts.warning(problem);
      return;
    }

    const text = (value: string) => (value.trim() ? value.trim() : null);
    const currency = invoices[0].currency;
    this.busy.set(true);
    this.api.createPayment({
      supplierId: invoices[0].supplierId, paymentDate: draft.paymentDate, method: draft.method, currency,
      exchangeRate: currency === 'MXN' ? null : draft.exchangeRate, reference: text(draft.reference), sourceAccount: text(draft.sourceAccount),
      treasuryAccountId: draft.treasuryAccountId,
      notes: text(draft.notes), applications: invoices.map((invoice) => ({ invoiceId: invoice.id, amount: round2(Number(draft.amounts[invoice.id])) })),
    }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (payment) => {
        this.busy.set(false);
        this.paymentDraft.set(null);
        this.scheduleSelection.set([]);
        this.toasts.success(`Pago ${payment.folio} registrado por ${payment.amount.toFixed(2)} ${payment.currency}.`);
        this.loadPayable();
        this.loadInvoices();
        this.loadAging();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.notifyError(error);
      },
    });
  }

  loadPayments(): void {
    this.loading.set(true);
    this.api.payments().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (list) => {
        this.payments.set(list);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.loading.set(false);
        this.notifyError(error);
      },
    });
  }

  // ================================================================ Reportes

  loadAging(): void {
    this.api.aging().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (report) => this.aging.set(report),
      error: (error: unknown) => this.notifyError(error),
    });
  }

  exportAging(): void {
    this.busy.set(true);
    this.api.exportAging().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (file) => {
        this.busy.set(false);
        saveFile(file);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.notifyError(error);
      },
    });
  }

  loadUninvoiced(): void {
    this.api.uninvoicedReceipts().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (report) => this.uninvoiced.set(report),
      error: (error: unknown) => this.notifyError(error),
    });
  }

  // ================================================================ Comunes

  private runInvoice(request: Observable<SupplierInvoice>, success: string): void {
    this.busy.set(true);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (invoice) => {
        this.busy.set(false);
        this.decision.set(null);
        this.selected.set(invoice);
        this.toasts.success(success);
        this.loadInvoices();
        this.loadAging();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.notifyError(error);
      },
    });
  }

  private runPayment(request: Observable<SupplierPayment>, success: string): void {
    this.busy.set(true);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.busy.set(false);
        this.decision.set(null);
        this.toasts.success(success);
        this.loadPayments();
        this.loadInvoices();
        this.loadAging();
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
