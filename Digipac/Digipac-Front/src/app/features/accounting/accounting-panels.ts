import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, DestroyRef, OnInit, computed, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Observable } from 'rxjs';
import { toAppError } from '../../core/errors/app-error';
import {
  BankLine, OperationsService, RETURN_REASON_CODES, Reconciliation, RefundMethod, ReturnableSale, SalesReturn, estimateRefund, estimateReturnTotal,
  parseBankCsv, refundMethodLabels,
} from '../../core/services/operations';
import { ToastService } from '../../core/services/toast';

function runWith<T>(destroyRef: DestroyRef, toasts: ToastService, busy: { set(value: boolean): void }, request: Observable<T>, next: (value: T) => void): void {
  busy.set(true);
  request.pipe(takeUntilDestroyed(destroyRef)).subscribe({
    next: (value) => { busy.set(false); next(value); },
    error: (error: unknown) => { busy.set(false); toasts.error(toAppError(error).message); },
  });
}

/** Devoluciones parciales o totales con nota de crédito (CFDI E) y reembolso. */
@Component({
  selector: 'app-returns-panel',
  imports: [FormsModule, CurrencyPipe, DatePipe],
  template: `
<section class="returns" aria-labelledby="returns-title">
  <h2 id="returns-title" class="sr-only">Devoluciones y notas de crédito</h2>
  <form class="toolbar" (ngSubmit)="find()" aria-label="Buscar venta a devolver">
    <label class="field"><span>Número de pedido</span><input type="number" min="1" class="num" name="orderId" [(ngModel)]="orderId" /></label>
    <button type="submit" class="btn" [disabled]="busy()">Buscar venta</button>
  </form>

  @if (sale(); as s) {
    <article class="card">
      <header class="head">
        <h3>{{ s.folio ?? '#' + s.deliveryOrderId }} · {{ s.customer }}</h3>
        <span>Total {{ s.total | currency: 'MXN' }} · cobrado {{ s.amountPaid - s.refundedAmount | currency: 'MXN' }} · devuelto {{ s.returnedAmount | currency: 'MXN' }} · saldo {{ s.balanceDue | currency: 'MXN' }}</span>
        <span class="badge" [class.badge--success]="s.invoiceStatus === 'Stamped'" [class.badge--warning]="s.invoiceStatus !== 'Stamped'">Factura {{ s.invoiceStatus ?? 'sin emitir' }}</span>
      </header>
      <div class="table-wrap">
        <table class="data-table">
          <thead><tr><th scope="col">Material</th><th scope="col" class="num">Vendido</th><th scope="col" class="num">Devuelto</th><th scope="col" class="num">A devolver</th></tr></thead>
          <tbody>
            @for (line of s.lines; track line.salesOrderLineId) {
              <tr>
                <td>{{ line.sourceKey }} · {{ line.description }}</td>
                <td class="num">{{ line.sold }} {{ line.unitOfMeasure }}</td>
                <td class="num">{{ line.returned }}</td>
                <td class="num"><input type="number" min="0" [max]="line.returnable" step="0.001" class="num" [name]="'q' + line.salesOrderLineId"
                  [ngModel]="quantities()[line.salesOrderLineId] ?? 0" (ngModelChange)="setQuantity(line.salesOrderLineId, +$event, line.returnable)"
                  [disabled]="line.returnable <= 0" [attr.aria-label]="'Cantidad a devolver de ' + line.description" />
                  <label class="damaged"><input type="checkbox" [checked]="!!damaged()[line.salesOrderLineId]" [disabled]="line.returnable <= 0"
                    (change)="toggleDamaged(line.salesOrderLineId)" [attr.aria-label]="'Dañado: ' + line.description" /> Dañado</label></td>
              </tr>
            }
          </tbody>
        </table>
      </div>
      <form class="grid" (ngSubmit)="submit(s)" aria-label="Registrar devolución">
        <label class="field"><span>Tipo de motivo</span>
          <select name="reasonCode" [(ngModel)]="reasonCode">
            <option [ngValue]="null">Sin clasificar</option>
            @for (code of reasonCodes; track code.code) { <option [ngValue]="code.code">{{ code.label }}</option> }
          </select>
        </label>
        <label class="field field--grow"><span>Motivo</span><input name="reason" [(ngModel)]="reason" maxlength="500" required /></label>
        <label class="field"><span>Reembolso</span>
          <select name="method" [(ngModel)]="method">
            @for (m of methods; track m) { <option [value]="m">{{ methodLabels[m] }}</option> }
          </select>
        </label>
        @if (method === 'BankTransfer' || method === 'CardReversal') {
          <label class="field"><span>{{ method === 'BankTransfer' ? 'Clave de rastreo SPEI' : 'Folio del reverso' }}</span><input name="ref" [(ngModel)]="reference" maxlength="60" /></label>
        }
        <div class="field"><span>Nota de crédito</span><strong>{{ estimatedTotal() | currency: 'MXN' }}</strong>
          <small>Reembolso estimado {{ estimatedRefund(s) | currency: 'MXN' }} · a la CxC {{ estimatedTotal() - estimatedRefund(s) | currency: 'MXN' }}</small></div>
        @if (canWrite()) {
          <button type="button" class="btn" (click)="returnAll(s)" [disabled]="busy()">Devolver todo (cancelar venta cobrada)</button>
          <button type="submit" class="btn btn--primary" [disabled]="busy() || estimatedTotal() <= 0">Registrar devolución</button>
        }
      </form>
    </article>
  }

  <div class="table-wrap">
    <table class="data-table">
      <thead><tr><th scope="col">Folio</th><th scope="col">Venta</th><th scope="col" class="num">Total</th><th scope="col">Reembolso</th>
        <th scope="col">Nota de crédito</th><th scope="col">Fecha</th></tr></thead>
      <tbody>
        @for (r of history(); track r.id) {
          <tr>
            <td class="mono">{{ r.folio }}<small>{{ r.kind === 'Total' ? 'Total' : 'Parcial' }} · {{ r.reason }}</small></td>
            <td>{{ r.orderFolio ?? '#' + r.deliveryOrderId }}</td>
            <td class="num">{{ r.total | currency: 'MXN' }}</td>
            <td>{{ r.refundAmount | currency: 'MXN' }} · {{ methodLabels[r.refundMethod] }}@if (r.appliedToReceivable > 0) { <small>CxC {{ r.appliedToReceivable | currency: 'MXN' }}</small> }</td>
            <td><span class="badge" [class.badge--success]="r.creditNoteStatus === 'Stamped'" [class.badge--warning]="r.creditNoteStatus !== 'Stamped'">{{ r.creditNoteStatus ?? '—' }}</span>
              <small class="mono">{{ r.creditNoteUuid ?? '' }}</small><small>Relacionada: {{ r.relatedUuid ?? '—' }}</small></td>
            <td>{{ r.createdAtUtc | date: 'dd/MM/yyyy HH:mm' }}</td>
          </tr>
        } @empty { <tr><td colspan="6" class="empty">Sin devoluciones registradas.</td></tr> }
      </tbody>
    </table>
  </div>
</section>`,
  styles: `
    .returns, .card { display: grid; gap: 12px; }
    .head { display: flex; flex-wrap: wrap; align-items: center; gap: 10px 16px; } .head h3 { margin: 0; }
    .grid { display: flex; flex-wrap: wrap; align-items: flex-end; gap: 12px; }
    td small, .field small { display: block; color: var(--text-subtle); }
    td input { width: 110px; }
    .empty { padding: 24px; text-align: center; color: var(--text-subtle); }
  `,
})
export class ReturnsPanel implements OnInit {
  private readonly operations = inject(OperationsService);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);
  readonly canWrite = input(false);
  readonly methodLabels = refundMethodLabels;
  readonly methods: RefundMethod[] = ['Cash', 'BankTransfer', 'CardReversal', 'CreditToReceivable'];

  readonly sale = signal<ReturnableSale | null>(null);
  readonly history = signal<SalesReturn[]>([]);
  readonly quantities = signal<Record<number, number | undefined>>({});
  readonly damaged = signal<Record<number, boolean>>({});
  readonly reasonCodes = RETURN_REASON_CODES;
  reasonCode: string | null = null;

  toggleDamaged(lineId: number): void {
    this.damaged.update((current) => ({ ...current, [lineId]: !current[lineId] }));
  }
  readonly busy = signal(false);
  readonly estimatedTotal = computed(() => estimateReturnTotal(this.sale()?.lines ?? [], this.quantities()));
  orderId: number | null = null;
  reason = '';
  method: RefundMethod = 'Cash';
  reference = '';

  ngOnInit(): void { this.loadHistory(); }

  loadHistory(): void { runWith(this.destroyRef, this.toasts, this.busy, this.operations.returns(), (items) => this.history.set(items)); }

  find(): void {
    if (!this.orderId) return;
    runWith(this.destroyRef, this.toasts, this.busy, this.operations.returnable(this.orderId), (sale) => {
      this.sale.set(sale);
      this.quantities.set({});
      this.method = sale.isCredit && sale.balanceDue > 0 ? 'CreditToReceivable' : 'Cash';
    });
  }

  setQuantity(lineId: number, value: number, max: number): void {
    this.quantities.update((current) => ({ ...current, [lineId]: Math.min(Math.max(Number.isFinite(value) ? value : 0, 0), max) }));
  }

  estimatedRefund(sale: ReturnableSale): number { return estimateRefund(sale, this.estimatedTotal()); }

  returnAll(sale: ReturnableSale): void {
    this.quantities.set(Object.fromEntries(sale.lines.map((line) => [line.salesOrderLineId, line.returnable])));
    this.send(sale, true);
  }

  submit(sale: ReturnableSale): void { this.send(sale, false); }

  private send(sale: ReturnableSale, all: boolean): void {
    if (this.reason.trim().length < 5) {
      this.toasts.warning('Describe el motivo de la devolución (mínimo 5 caracteres).');
      return;
    }

    const damaged = this.damaged();
    const lines = Object.entries(this.quantities()).filter((entry): entry is [string, number] => (entry[1] ?? 0) > 0)
      .map(([id, quantity]) => ({ salesOrderLineId: Number(id), quantity, condition: damaged[Number(id)] ? 'Damaged' as const : 'Good' as const }));
    // Con algo marcado como dañado se mandan las partidas una por una para conservar su condición.
    const sendAll = all && !Object.values(damaged).some(Boolean);
    runWith(this.destroyRef, this.toasts, this.busy, this.operations.createReturn(sale.deliveryOrderId, {
      reason: this.reason.trim(), refundMethod: this.method, refundReference: this.reference.trim() || null, returnAll: sendAll,
      lines: sendAll ? [] : lines, reasonCode: this.reasonCode,
    }), (created) => {
      this.damaged.set({});
      this.reasonCode = null;
      this.toasts.success(`${created.folio}: nota de crédito ${created.creditNoteStatus === 'Stamped' ? 'timbrada' : 'pendiente de timbrar'} · reembolso ${created.refundAmount.toFixed(2)}.`);
      this.reason = '';
      this.reference = '';
      this.find();
      this.loadHistory();
    });
  }
}

/** Conciliación de tarjeta y SPEI contra el estado de cuenta, y cierre del periodo. */
@Component({
  selector: 'app-bank-reconciliation-panel',
  imports: [FormsModule, CurrencyPipe, DatePipe],
  template: `
<section class="bank" aria-labelledby="bank-title">
  <h2 id="bank-title" class="sr-only">Conciliación bancaria</h2>
  <form class="toolbar" (ngSubmit)="load()" aria-label="Periodo de conciliación">
    <label class="field"><span>Desde</span><input type="date" name="from" [(ngModel)]="from" /></label>
    <label class="field"><span>Hasta</span><input type="date" name="to" [(ngModel)]="to" /></label>
    <button type="submit" class="btn" [disabled]="busy()">Consultar</button>
    @if (canWrite()) {
      <label class="field"><span>Cuenta bancaria</span><input name="account" [(ngModel)]="account" maxlength="40" placeholder="BBVA 0123" /></label>
      <label class="btn file-button">Importar estado de cuenta (CSV)
        <input type="file" accept=".csv,text/csv" (change)="importFile($event)" [disabled]="busy()" /></label>
      <button type="button" class="btn" (click)="autoMatch()" [disabled]="busy()">Conciliar automáticamente</button>
    }
  </form>

  @if (data(); as d) {
    <dl class="summary">
      <div><dt>Cobros electrónicos</dt><dd>{{ d.summary.electronicPayments }} · {{ d.summary.electronicAmount | currency: 'MXN' }}</dd></div>
      <div><dt>Conciliados</dt><dd>{{ d.summary.reconciled }} · {{ d.summary.reconciledAmount | currency: 'MXN' }}</dd></div>
      <div [class.warn]="d.summary.pending > 0"><dt>Pendientes</dt><dd>{{ d.summary.pending }} · {{ d.summary.pendingAmount | currency: 'MXN' }}</dd></div>
      <div [class.warn]="d.summary.unmatchedBankLines > 0"><dt>Depósitos sin identificar</dt><dd>{{ d.summary.unmatchedBankLines }} · {{ d.summary.unmatchedBankAmount | currency: 'MXN' }}</dd></div>
      <div><dt>Diferencias (comisiones)</dt><dd>{{ d.summary.bankDifferences | currency: 'MXN' }}</dd></div>
    </dl>
    @if (d.periodClose; as c) {
      <div class="alert alert--success" role="status">Periodo {{ c.month }}/{{ c.year }} cerrado el {{ c.closedAtUtc | date: 'dd/MM/yyyy HH:mm' }} por {{ c.closedByUserId }}.</div>
    } @else if (canWrite()) {
      <form class="toolbar" (ngSubmit)="closePeriod()" aria-label="Cerrar periodo">
        <label class="field"><span>Periodo (AAAA-MM)</span><input type="month" name="period" [(ngModel)]="period" required /></label>
        <button type="submit" class="btn btn--primary" [disabled]="busy()">Cerrar periodo</button>
        <small class="muted">Solo se cierra con todos los cobros electrónicos y depósitos conciliados o excluidos.</small>
      </form>
    }

    <h3>Movimientos del banco</h3>
    <div class="table-wrap">
      <table class="data-table">
        <thead><tr><th scope="col">Fecha</th><th scope="col">Descripción</th><th scope="col" class="num">Importe</th><th scope="col">Estado</th><th scope="col"><span class="sr-only">Acciones</span></th></tr></thead>
        <tbody>
          @for (line of d.bankLines; track line.id) {
            <tr [class.is-selected]="selectedLine()?.id === line.id">
              <td>{{ line.postedDate.slice(0, 10) }}</td>
              <td>{{ line.description }}<small>{{ line.bankAccount }} · ref. {{ line.reference ?? '—' }}</small></td>
              <td class="num">{{ line.amount | currency: 'MXN' }}</td>
              <td><span class="badge" [class.badge--success]="line.status === 'Matched'" [class.badge--warning]="line.status === 'Unmatched'" [class.badge--neutral]="line.status === 'Ignored'">{{ statusLabels[line.status] }}</span>
                @if (line.difference !== 0) { <small>Diferencia {{ line.difference | currency: 'MXN' }}</small> }
                @if (line.notes) { <small>{{ line.notes }}</small> }</td>
              <td class="row-actions"><div class="cell-actions">
                @if (canWrite() && line.status === 'Unmatched') {
                  <button type="button" class="btn btn--sm" (click)="selectLine(line)">Conciliar</button>
                  <button type="button" class="btn btn--ghost btn--sm" (click)="ignore(line)">Excluir</button>
                } @else if (canWrite() && !d.periodClose) {
                  <button type="button" class="btn btn--ghost btn--sm" (click)="unmatch(line)">Deshacer</button>
                }
              </div></td>
            </tr>
          } @empty { <tr><td colspan="5" class="empty">Importa el estado de cuenta del periodo.</td></tr> }
        </tbody>
      </table>
    </div>

    @if (selectedLine(); as line) {
      <form class="card match" (ngSubmit)="match(line)" aria-label="Conciliar movimiento">
        <div class="head"><h3>Conciliar {{ line.amount | currency: 'MXN' }} del {{ line.postedDate.slice(0, 10) }}</h3>
          <button type="button" class="btn btn--ghost btn--sm" (click)="selectedLine.set(null)">Cerrar</button></div>
        <p class="muted">Selecciona los cobros que forman el depósito (p. ej. el lote diario de la terminal) o, para un cargo, los pagos, gastos o traspasos de tesorería. Seleccionado: {{ selectedTotal() | currency: 'MXN' }} · diferencia {{ line.amount - selectedTotal() | currency: 'MXN' }}</p>
        <label class="field field--grow"><span>Notas (obligatorias si hay diferencia)</span><input name="notes" [(ngModel)]="matchNotes" maxlength="500" /></label>
        <button type="submit" class="btn btn--primary" [disabled]="busy() || (selectedPayments().length === 0 && selectedTreasury().length === 0)">Conciliar</button>
      </form>
    }

    <h3>Movimientos de tesorería (pagos a proveedor, gastos y traspasos)</h3>
    <div class="table-wrap">
      <table class="data-table">
        <thead><tr>@if (selectedLine()) { <th scope="col"><span class="sr-only">Elegir</span></th> }<th scope="col">Fecha</th><th scope="col">Folio</th><th scope="col">Cuenta</th><th scope="col" class="num">Importe</th><th scope="col">Estado</th></tr></thead>
        <tbody>
          @for (m of d.treasuryMovements ?? []; track m.id) {
            <tr>
              @if (selectedLine()) {
                <td>@if (!m.bankStatementLineId) { <input type="checkbox" [checked]="selectedTreasury().includes(m.id)" (change)="toggleTreasury(m.id)" [attr.aria-label]="'Elegir movimiento ' + m.folio" /> }</td>
              }
              <td>{{ m.movementDate.slice(0, 10) }}</td>
              <td>{{ m.folio }}<small>{{ m.description }}</small></td>
              <td>{{ m.accountName }}<small>ref. {{ m.reference ?? '—' }}</small></td>
              <td class="num">{{ m.amount | currency: 'MXN' }}</td>
              <td><span class="badge" [class.badge--success]="!!m.bankStatementLineId" [class.badge--warning]="!m.bankStatementLineId">{{ m.bankStatementLineId ? 'Conciliado' : 'Pendiente' }}</span></td>
            </tr>
          } @empty { <tr><td colspan="6" class="empty">Sin movimientos de cuentas bancarias de tesorería en el periodo.</td></tr> }
        </tbody>
      </table>
    </div>

    <h3>Cobros con tarjeta y transferencia</h3>
    <div class="table-wrap">
      <table class="data-table">
        <thead><tr>@if (selectedLine()) { <th scope="col"><span class="sr-only">Elegir</span></th> }<th scope="col">Fecha</th><th scope="col">Venta</th><th scope="col">Instrumento</th><th scope="col" class="num">Importe</th><th scope="col">Estado</th></tr></thead>
        <tbody>
          @for (p of d.payments; track p.salesPaymentId) {
            <tr>
              @if (selectedLine()) {
                <td>@if (!p.bankStatementLineId) { <input type="checkbox" [checked]="selectedPayments().includes(p.salesPaymentId)" (change)="togglePayment(p.salesPaymentId)" [attr.aria-label]="'Elegir cobro ' + p.salesPaymentId" /> }</td>
              }
              <td>{{ p.receivedAtUtc | date: 'dd/MM/yyyy HH:mm' }}</td>
              <td>{{ p.orderFolio ?? '#' + p.deliveryOrderId }}@if (p.isRefund) { <small>Reembolso</small> }</td>
              <td>{{ p.instrument }}<small>ref. {{ p.reference ?? '—' }}</small></td>
              <td class="num">{{ p.amount | currency: 'MXN' }}</td>
              <td><span class="badge" [class.badge--success]="!!p.bankStatementLineId" [class.badge--warning]="!p.bankStatementLineId">{{ p.bankStatementLineId ? 'Conciliado' : 'Pendiente' }}</span></td>
            </tr>
          } @empty { <tr><td colspan="6" class="empty">Sin cobros electrónicos en el periodo.</td></tr> }
        </tbody>
      </table>
    </div>
  }
</section>`,
  styles: `
    .bank { display: grid; gap: 12px; } h3 { margin: 8px 0 0; }
    .summary { display: grid; grid-template-columns: repeat(auto-fit, minmax(170px, 1fr)); gap: 10px; margin: 0; }
    .summary div { padding: 10px 12px; border: 1px solid var(--border); border-radius: var(--radius-md); }
    .summary .warn { border-color: var(--warning-text); }
    .summary dt { color: var(--text-subtle); font-size: var(--text-2xs); text-transform: uppercase; } .summary dd { margin: 2px 0 0; font-variant-numeric: tabular-nums; }
    .match, .head { display: flex; flex-wrap: wrap; align-items: flex-end; gap: 12px; justify-content: space-between; } .head h3 { margin: 0; }
    td small { display: block; color: var(--text-subtle); }
    .file-button input { display: none; }
    .empty { padding: 24px; text-align: center; color: var(--text-subtle); }
  `,
})
export class BankReconciliationPanel implements OnInit {
  private readonly operations = inject(OperationsService);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);
  readonly canWrite = input(false);
  readonly statusLabels: Record<BankLine['status'], string> = { Unmatched: 'Sin conciliar', Matched: 'Conciliado', Ignored: 'Excluido' };

  readonly data = signal<Reconciliation | null>(null);
  readonly selectedLine = signal<BankLine | null>(null);
  readonly selectedPayments = signal<number[]>([]);
  readonly selectedTreasury = signal<number[]>([]);
  readonly busy = signal(false);
  readonly selectedTotal = computed(() => {
    const ids = this.selectedPayments();
    const treasury = this.selectedTreasury();
    const payments = (this.data()?.payments ?? []).filter((item) => ids.includes(item.salesPaymentId)).reduce((sum, item) => sum + item.amount, 0);
    const movements = (this.data()?.treasuryMovements ?? []).filter((item) => treasury.includes(item.id)).reduce((sum, item) => sum + item.amount, 0);
    return Math.round((payments + movements) * 100) / 100;
  });
  from = '';
  to = '';
  account = '';
  period = '';
  matchNotes = '';

  ngOnInit(): void { this.load(); }

  load(): void {
    runWith(this.destroyRef, this.toasts, this.busy, this.operations.reconciliation(this.from || null, this.to || null), (data) => {
      this.data.set(data);
      this.from ||= data.from.slice(0, 10);
      this.to ||= data.to.slice(0, 10);
      this.period ||= data.from.slice(0, 7);
    });
  }

  async importFile(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (!file) return;
    if (this.account.trim().length < 2) {
      this.toasts.warning('Indica la cuenta bancaria del estado de cuenta.');
      return;
    }

    const lines = parseBankCsv(await file.text());
    if (lines.length === 0) {
      this.toasts.warning('El archivo no trae movimientos reconocibles (fecha, descripción, referencia, importe).');
      return;
    }

    runWith(this.destroyRef, this.toasts, this.busy, this.operations.importStatement(this.account.trim(), lines), (result) => {
      this.toasts.success(`${result.imported} movimientos importados (${result.duplicates} repetidos, ${result.autoMatched} conciliados automáticamente).`);
      this.load();
    });
  }

  autoMatch(): void {
    runWith(this.destroyRef, this.toasts, this.busy, this.operations.autoMatch(), (result) => {
      this.toasts.info(`${result.matched} movimientos conciliados automáticamente.`);
      this.load();
    });
  }

  selectLine(line: BankLine): void {
    this.selectedLine.set(line);
    this.selectedPayments.set([]);
    this.selectedTreasury.set([]);
    this.matchNotes = '';
  }

  togglePayment(id: number): void {
    this.selectedPayments.update((ids) => (ids.includes(id) ? ids.filter((item) => item !== id) : [...ids, id]));
  }

  toggleTreasury(id: number): void {
    this.selectedTreasury.update((ids) => (ids.includes(id) ? ids.filter((item) => item !== id) : [...ids, id]));
  }

  /** Un renglón se concilia contra cobros de venta o contra movimientos de tesorería, no ambos a la vez. */
  match(line: BankLine): void {
    if (this.selectedPayments().length > 0 && this.selectedTreasury().length > 0) {
      this.toasts.warning('Concilia el movimiento contra cobros de venta o contra movimientos de tesorería, no ambos.');
      return;
    }

    const request = this.selectedTreasury().length > 0
      ? this.operations.matchTreasury(line.id, this.selectedTreasury(), this.matchNotes.trim() || null)
      : this.operations.match(line.id, this.selectedPayments(), this.matchNotes.trim() || null);
    runWith(this.destroyRef, this.toasts, this.busy, request, () => {
      this.toasts.success('Movimiento conciliado.');
      this.selectedLine.set(null);
      this.load();
    });
  }

  unmatch(line: BankLine): void {
    runWith(this.destroyRef, this.toasts, this.busy, this.operations.unmatch(line.id), () => this.load());
  }

  ignore(line: BankLine): void {
    const notes = window.prompt('¿Por qué se excluye este movimiento? (p. ej. traspaso entre cuentas propias)')?.trim();
    if (!notes) return;
    runWith(this.destroyRef, this.toasts, this.busy, this.operations.ignore(line.id, notes), () => this.load());
  }

  closePeriod(): void {
    const [year, month] = this.period.split('-').map(Number);
    if (!year || !month) return;
    runWith(this.destroyRef, this.toasts, this.busy, this.operations.closePeriod(year, month, null), (close) => {
      this.toasts.success(`Periodo ${close.month}/${close.year} cerrado: ${close.reconciledPayments} cobros conciliados.`);
      this.load();
    });
  }
}
