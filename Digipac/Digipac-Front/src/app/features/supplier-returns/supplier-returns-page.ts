import { CurrencyPipe } from '@angular/common';
import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { toAppError } from '../../core/errors/app-error';
import { TreasuryAccount } from '../../core/models/treasury.model';
import { QUARANTINE_WRITE_ROLES, SUPPLIER_RETURN_WRITE_ROLES, TREASURY_READ_ROLES, canWrite, hasAnyRole } from '../../core/security/access';
import { Auth } from '../../core/services/auth';
import {
  QuarantineItem,
  QuarantineStatus,
  CreditTargetInvoice,
  ReturnableReceipt,
  ReturnableReceiptSummary,
  SupplierReturn,
  SupplierReturnsService,
  creditNoteVat,
  maxReturnable,
  quarantineStatusLabels,
  supplierReturnStatusLabels,
} from '../../core/services/supplier-returns';
import { ToastService } from '../../core/services/toast';
import { TreasuryService } from '../../core/services/treasury';
import { UtcDatePipe } from '../../shared/utc-date.pipe';

/** Devoluciones a proveedor (doble autorización y saldo a favor) y cuarentena de devoluciones de cliente dañadas. */
@Component({
  selector: 'app-supplier-returns-page',
  imports: [FormsModule, RouterLink, CurrencyPipe, UtcDatePipe],
  template: `
<div class="page">
  <header class="page-header">
    <div>
      <a class="back-link" routerLink="/dashboard">Panel principal</a>
      <p class="eyebrow">Compras e inventario</p>
      <h1>Devoluciones y cuarentena</h1>
      <p class="page-description">Devuelve al proveedor material de una recepción facturada (lo captura uno y lo autoriza otro) y revisa lo que los clientes devolvieron dañado.</p>
    </div>
  </header>

  <nav class="tabs" role="tablist" aria-label="Secciones">
    <button type="button" role="tab" class="tabs__tab" [class.tabs__tab--active]="tab() === 'returns'" (click)="tab.set('returns'); load()">Devoluciones a proveedor</button>
    <button type="button" role="tab" class="tabs__tab" [class.tabs__tab--active]="tab() === 'quarantine'" (click)="tab.set('quarantine'); loadQuarantine()">Cuarentena</button>
  </nav>

  @if (tab() === 'returns') {
    @if (canCreate) {
      <form class="card panel" (ngSubmit)="searchReceipts()" aria-label="Nueva devolución">
        <h2>Nueva devolución</h2>
        <div class="row"><label class="field grow"><span>Buscar recepción facturada</span>
            <input name="receiptSearch" type="search" maxlength="80" placeholder="Folio REC o de factura, documento del proveedor o razón social" [(ngModel)]="receiptSearch" /></label>
          <button type="submit" class="btn" [disabled]="busy()">Buscar</button></div>
        @if (receiptResults().length) {
          <table class="data-table" aria-label="Recepciones con material por devolver">
            <thead><tr><th scope="col">Recepción</th><th scope="col">Proveedor</th><th scope="col">Factura</th><th scope="col">Recibida</th>
              <th scope="col" class="num">Por devolver</th><th scope="col" class="num">Valor</th><th scope="col"></th></tr></thead>
            <tbody>
              @for (row of receiptResults(); track row.purchaseReceiptId) {
                <tr [class.selected]="receipt()?.purchaseReceiptId === row.purchaseReceiptId">
                  <td><strong>{{ row.receiptFolio }}</strong>@if (row.supplierDocument) { <small class="muted">{{ row.supplierDocument }}</small> }</td>
                  <td>{{ row.supplierName }}</td>
                  <td>{{ row.invoiceFolio }}<small class="muted">{{ row.supplierInvoiceFolio }}</small></td>
                  <td>{{ row.receivedAtUtc | utcDate }}</td>
                  <td>{{ row.pendingQuantity }}</td>
                  <td>{{ row.inventoryValueMxn | currency: 'MXN' }}</td>
                  <td><button type="button" class="btn btn--sm" (click)="pickReceipt(row)" [disabled]="busy()">Elegir</button></td>
                </tr>
              }
            </tbody>
          </table>
        } @else if (searched()) {
          <p class="muted">No hay recepciones facturadas (MXN) con material por devolver que coincidan.</p>
        }
        @if (receipt(); as r) {
          <p class="muted">{{ r.receiptFolio }} · {{ r.supplierName }} · factura {{ r.invoiceFolio ?? 'sin facturar' }}</p>
          <table class="data-table">
            <thead><tr><th scope="col">Partida</th><th scope="col" class="num">Aceptado</th><th scope="col" class="num">Devuelto</th><th scope="col" class="num">Libre</th><th scope="col" class="num">Devolver</th></tr></thead>
            <tbody>
              @for (line of r.lines; track line.purchaseReceiptLineId) {
                <tr><td>{{ line.partNumber }} · {{ line.description }}</td><td>{{ line.acceptedQuantity }}</td><td>{{ line.returnedQuantity }}</td><td>{{ line.availableStock }}</td>
                  <td><input type="number" min="0" [max]="max(line)" step="0.001" [name]="'q' + line.purchaseReceiptLineId" [ngModel]="quantities()[line.purchaseReceiptLineId] || 0"
                    (ngModelChange)="setQuantity(line.purchaseReceiptLineId, +$event)" [attr.aria-label]="'Devolver ' + line.partNumber" /></td></tr>
              }
            </tbody>
          </table>
          <label class="field"><span>Motivo</span><input name="reason" maxlength="500" [(ngModel)]="reason" /></label>
          <p>Saldo a favor estimado: <strong>{{ estimate() | currency: 'MXN' }}</strong></p>
          <div class="row"><button type="button" class="btn btn--primary" (click)="create(r)" [disabled]="busy()">Registrar devolución</button></div>
        }
      </form>
    }

    <div class="card table-wrap">
      <table class="data-table">
        <thead><tr><th scope="col">Folio</th><th scope="col">Proveedor</th><th scope="col">Recepción</th><th scope="col" class="num">Saldo a favor</th>
          <th scope="col" class="num">Pendiente</th><th scope="col" class="center">Estatus</th><th scope="col"></th></tr></thead>
        <tbody>
          @for (item of returns(); track item.id) {
            <tr>
              <td><strong>{{ item.folio }}</strong><small class="muted">{{ item.reason }}</small></td>
              <td>{{ item.supplierName }}</td>
              <td>{{ item.receiptFolio }}</td>
              <td>{{ item.creditAmount | currency: 'MXN' }}</td>
              <td>{{ item.openCredit | currency: 'MXN' }}@if (item.openCreditVat) { <small class="muted">+ IVA {{ item.openCreditVat | currency: 'MXN' }}</small> }</td>
              <td><span class="badge" [class.badge--warning]="item.status === 'Requested'" [class.badge--info]="item.status === 'Approved'"
                [class.badge--success]="item.status === 'Settled'">{{ statusLabels[item.status] }}</span></td>
              <td class="actions"><div class="cell-actions">
                @if (item.availableActions.includes('approve')) { <button type="button" class="btn btn--sm btn--primary" (click)="approve(item)" [disabled]="busy()">Autorizar</button> }
                @if (item.availableActions.includes('cancel') && canCreate) { <button type="button" class="btn btn--sm btn--ghost" (click)="cancel(item)" [disabled]="busy()">Cancelar</button> }
                @if (item.availableActions.includes('settle')) { <button type="button" class="btn btn--sm" (click)="startSettle(item)">Aplicar saldo</button> }
              </div></td>
            </tr>
            @if (settling()?.id === item.id) {
              <tr><td colspan="7">
                <div class="decision" role="group" aria-label="Aplicar saldo a favor">
                  <div class="row">
                    <label class="checkbox"><input type="radio" name="kind" [checked]="settleKind() === 'ApplyToInvoice'" (change)="settleKind.set('ApplyToInvoice')" /> Nota de crédito contra factura</label>
                    <label class="checkbox"><input type="radio" name="kind" [checked]="settleKind() === 'Refund'" (change)="settleKind.set('Refund')" /> Reembolso a tesorería</label>
                  </div>
                  <div class="row">
                    @if (settleKind() === 'ApplyToInvoice') {
                      <label class="field grow"><span>Factura por pagar</span><select name="invoiceId" [(ngModel)]="settleInvoiceId">
                        <option [ngValue]="null">Selecciona…</option>
                        @for (invoice of invoices(); track invoice.id) {
                          <option [ngValue]="invoice.id">{{ invoice.folio }} · {{ invoice.supplierFolio }} · saldo {{ invoice.balance | currency: 'MXN' }}{{ invoice.isSourceInvoice ? ' · de la recepción' : '' }}</option>
                        }
                      </select>
                      @if (!invoices().length) { <small class="muted">El proveedor no tiene facturas por pagar en MXN: registra un reembolso.</small> }</label>
                    } @else {
                      <label class="field"><span>Cuenta</span><select name="account" [(ngModel)]="settleAccountId">
                        <option [ngValue]="null">Selecciona…</option>
                        @for (account of accounts(); track account.id) { <option [ngValue]="account.id">{{ account.name }}</option> }
                      </select></label>
                    }
                    <label class="field"><span>Importe sin IVA</span><input name="amount" type="number" min="0.01" step="0.01" [max]="item.openCredit" [(ngModel)]="settleAmount" /></label>
                    <label class="field"><span>Nota de crédito / referencia</span><input name="reference" maxlength="60" [(ngModel)]="settleReference" /></label>
                  </div>
                  <p class="muted" aria-live="polite">IVA de la nota ({{ (item.taxRate ?? 0) * 100 }} % de {{ item.sourceInvoiceFolio ?? 'la factura de origen' }}):
                    <strong>{{ vatFor(item) | currency: 'MXN' }}</strong> · total de la nota <strong>{{ (settleAmount || 0) + vatFor(item) | currency: 'MXN' }}</strong></p>
                  <div class="row"><button type="button" class="btn btn--ghost" (click)="settling.set(null)">Volver</button>
                    <button type="button" class="btn btn--primary" (click)="settle(item)" [disabled]="busy()">Aplicar</button></div>
                </div>
              </td></tr>
            }
          } @empty { <tr><td colspan="7" class="empty-row">Sin devoluciones a proveedor.</td></tr> }
        </tbody>
      </table>
    </div>
  } @else {
    <div class="card table-wrap">
      <table class="data-table">
        <thead><tr><th scope="col">Material</th><th scope="col">Sucursal</th><th scope="col" class="num">Cantidad</th><th scope="col">Motivo</th>
          <th scope="col" class="center">Estatus</th><th scope="col"></th></tr></thead>
        <tbody>
          @for (item of quarantine(); track item.id) {
            <tr>
              <td>{{ item.partNumber }} · {{ item.materialName }}<small class="muted">{{ item.createdAtUtc | utcDate }}</small></td>
              <td>{{ item.warehouseName }}</td>
              <td>{{ item.quantity }}</td>
              <td>{{ item.reason }} @if (item.resolutionNotes) { <small class="muted">{{ item.resolutionNotes }}</small> }</td>
              <td><span class="badge" [class.badge--warning]="item.status === 'Pending'">{{ quarantineLabels[item.status] }}</span></td>
              <td class="actions"><div class="cell-actions">@if (canResolve && item.status === 'Pending') {
                <button type="button" class="btn btn--sm" (click)="resolve(item, 'Restocked')" [disabled]="busy()">A existencia</button>
                <button type="button" class="btn btn--sm btn--ghost" (click)="resolve(item, 'WrittenOff')" [disabled]="busy()">Merma</button>
                <button type="button" class="btn btn--sm btn--ghost" (click)="resolve(item, 'ReturnedToSupplier')" [disabled]="busy()">Al proveedor</button>
              }</div></td>
            </tr>
          } @empty { <tr><td colspan="6" class="empty-row">No hay material en cuarentena.</td></tr> }
        </tbody>
      </table>
    </div>
  }
</div>`,
  styles: `
    .panel { display: grid; gap: 12px; margin-bottom: 16px; } .panel h2 { margin: 0; }
    .row { display: flex; flex-wrap: wrap; gap: .75rem; align-items: end; } .checkbox { display: flex; gap: .4rem; align-items: center; }
    .decision { display: grid; gap: 8px; padding: 12px; border: 1px solid var(--border); border-radius: 8px; }
    .grow { flex: 1 1 320px; } tr.selected td { background: var(--surface-muted, rgba(0, 0, 0, .04)); }
    .actions { display: flex; flex-wrap: wrap; gap: 4px; } .muted { display: block; color: var(--text-subtle); font-size: 12px; }
    .tabs { display: flex; gap: 4px; margin: 16px 0; border-bottom: 1px solid var(--border); }
    .tabs__tab { padding: 10px 16px; border: 0; border-bottom: 2px solid transparent; background: transparent; font: inherit; font-weight: 600; cursor: pointer; color: var(--text-subtle); }
    .tabs__tab--active { border-bottom-color: var(--primary); color: var(--text); }
  `,
})
export class SupplierReturnsPage implements OnInit {
  private readonly role = inject(Auth).getRole();
  readonly canCreate = canWrite(this.role, SUPPLIER_RETURN_WRITE_ROLES);
  readonly canResolve = canWrite(this.role, QUARANTINE_WRITE_ROLES);
  private readonly api = inject(SupplierReturnsService);
  private readonly treasuryApi = inject(TreasuryService);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  readonly statusLabels = supplierReturnStatusLabels;
  readonly quarantineLabels = quarantineStatusLabels;
  readonly max = maxReturnable;
  readonly tab = signal<'returns' | 'quarantine'>('returns');
  readonly busy = signal(false);
  readonly returns = signal<SupplierReturn[]>([]);
  readonly quarantine = signal<QuarantineItem[]>([]);
  readonly receipt = signal<ReturnableReceipt | null>(null);
  readonly quantities = signal<Record<number, number>>({});
  readonly settling = signal<SupplierReturn | null>(null);
  readonly settleKind = signal<'ApplyToInvoice' | 'Refund'>('ApplyToInvoice');
  readonly accounts = signal<TreasuryAccount[]>([]);
  readonly receiptResults = signal<ReturnableReceiptSummary[]>([]);
  readonly searched = signal(false);
  readonly invoices = signal<CreditTargetInvoice[]>([]);
  readonly estimate = computed(() => {
    const quantities = this.quantities();
    return Math.round((this.receipt()?.lines ?? []).reduce((sum, line) => sum + (quantities[line.purchaseReceiptLineId] ?? 0) * line.unitCostMxn, 0) * 100) / 100;
  });

  receiptId: number | null = null;
  receiptSearch = '';
  reason = '';
  settleInvoiceId: number | null = null;
  settleAccountId: number | null = null;
  settleAmount: number | null = null;
  settleReference = '';

  ngOnInit(): void {
    if (hasAnyRole(this.role, TREASURY_READ_ROLES)) {
      this.treasuryApi.accounts().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: (list) => this.accounts.set(list.filter((item) => item.isActive && item.currency === 'MXN')), error: () => this.accounts.set([]),
      });
    }
    this.load();
  }

  load(): void {
    this.api.list().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ next: (list) => this.returns.set(list), error: (error: unknown) => this.notifyError(error) });
  }

  loadQuarantine(): void {
    this.api.quarantine().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ next: (list) => this.quarantine.set(list), error: (error: unknown) => this.notifyError(error) });
  }

  searchReceipts(): void {
    this.run(this.api.searchReceipts(this.receiptSearch), (list) => {
      this.receiptResults.set(list);
      this.searched.set(true);
    });
  }

  pickReceipt(row: ReturnableReceiptSummary): void {
    this.receiptId = row.purchaseReceiptId;
    this.loadReceipt();
  }

  vatFor(item: SupplierReturn): number {
    return creditNoteVat(Number(this.settleAmount) || 0, item.taxRate);
  }

  loadReceipt(): void {
    if (!this.receiptId) return;
    this.run(this.api.returnable(this.receiptId), (receipt) => {
      this.receipt.set(receipt);
      this.quantities.set({});
      if (!receipt.invoiceFolio) this.toasts.warning('La recepción aún no está facturada: el material se rechaza en la recepción.');
    });
  }

  setQuantity(lineId: number, value: number): void {
    const line = this.receipt()?.lines.find((item) => item.purchaseReceiptLineId === lineId);
    const max = line ? maxReturnable(line) : 0;
    this.quantities.update((current) => ({ ...current, [lineId]: Math.min(Math.max(Number.isFinite(value) ? value : 0, 0), max) }));
  }

  create(receipt: ReturnableReceipt): void {
    const lines = Object.entries(this.quantities()).filter(([, quantity]) => quantity > 0).map(([id, quantity]) => ({ purchaseReceiptLineId: Number(id), quantity }));
    if (lines.length === 0 || this.reason.trim().length < 10) {
      this.toasts.warning('Indica qué se devuelve y el motivo (al menos 10 caracteres).');
      return;
    }
    this.run(this.api.create(receipt.purchaseReceiptId, this.reason.trim(), lines), (created) => {
      this.toasts.success(`${created.folio} registrada: otra persona debe autorizarla.`);
      this.receipt.set(null);
      this.receiptResults.set([]);
      this.searched.set(false);
      this.reason = '';
      this.load();
    });
  }

  approve(item: SupplierReturn): void {
    this.run(this.api.approve(item.id), (updated) => {
      this.toasts.success(`${updated.folio} autorizada: salió del almacén y queda saldo a favor de ${updated.creditAmount.toFixed(2)}.`);
      this.load();
    });
  }

  cancel(item: SupplierReturn): void {
    const reason = window.prompt('¿Por qué se cancela la devolución? (mínimo 10 caracteres)')?.trim();
    if (!reason || reason.length < 10) return;
    this.run(this.api.cancel(item.id, reason), () => this.load());
  }

  startSettle(item: SupplierReturn): void {
    this.settling.set(item);
    this.settleAmount = item.openCredit;
    this.settleReference = '';
    this.settleInvoiceId = null;
    this.invoices.set([]);
    this.api.openInvoices(item.id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (list) => {
        this.invoices.set(list);
        this.settleInvoiceId = list.find((invoice) => invoice.isSourceInvoice)?.id ?? list[0]?.id ?? null;
        this.settleKind.set(list.length ? 'ApplyToInvoice' : 'Refund');
      },
      error: (error: unknown) => this.notifyError(error),
    });
  }

  settle(item: SupplierReturn): void {
    const amount = Number(this.settleAmount) || 0;
    const kind = this.settleKind();
    if (amount <= 0 || this.settleReference.trim().length < 3 || (kind === 'ApplyToInvoice' ? !this.settleInvoiceId : !this.settleAccountId)) {
      this.toasts.warning('Indica la factura o la cuenta, el importe y la referencia.');
      return;
    }
    this.run(this.api.settle(item.id, {
      kind, supplierInvoiceId: kind === 'ApplyToInvoice' ? this.settleInvoiceId : null, treasuryAccountId: kind === 'Refund' ? this.settleAccountId : null,
      amount, reference: this.settleReference.trim(),
    }), () => {
      this.toasts.success('Saldo a favor aplicado.');
      this.settling.set(null);
      this.load();
    });
  }

  resolve(item: QuarantineItem, resolution: Exclude<QuarantineStatus, 'Pending'>): void {
    const notes = window.prompt('Resultado de la revisión (mínimo 10 caracteres)')?.trim();
    if (!notes || notes.length < 10) return;
    this.run(this.api.resolve(item.id, resolution, notes), () => {
      this.toasts.success('Revisión registrada.');
      this.loadQuarantine();
    });
  }

  private run<T>(request: Observable<T>, next: (value: T) => void): void {
    this.busy.set(true);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (value) => { this.busy.set(false); next(value); },
      error: (error: unknown) => { this.busy.set(false); this.notifyError(error); },
    });
  }

  private notifyError(error: unknown): void {
    const appError = toAppError(error);
    if (appError.status >= 500 || appError.status === 0 || appError.status === 401 || appError.status === 429) return;
    this.toasts.error(appError.message);
  }
}
