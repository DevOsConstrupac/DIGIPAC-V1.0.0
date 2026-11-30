import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, DestroyRef, ElementRef, OnInit, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { toAppError } from '../../core/errors/app-error';
import { CUSTOMER_WRITE_ROLES, canApproveCredit, canWrite } from '../../core/security/access';
import { Auth } from '../../core/services/auth';
import { CommercialService, CreditLineRequest, CreditReport, CustomerDirectoryItem, UpdateCustomerRequest, frequencyLabel } from '../../core/services/commercial';
import { CreditHistory, CreditHistoryDocumentType, RecordCreditHistoryRequest, creditHistoryDocumentLabels } from '../../core/models/accounting.model';
import { saveFile } from '../../core/services/accounting';
import { ToastService } from '../../core/services/toast';
import { RiskGauge } from '../../shared/risk-gauge/risk-gauge';
import { CustomerQuickCreate } from '../../shared/customer-quick-create/customer-quick-create';
import { ImportDialog } from '../../shared/import-dialog/import-dialog';

const CREDIT_STATUS: Record<CreditLineRequest['status'], string> = {
  Pending: 'Pendiente de validación', Approved: 'Autorizada', Rejected: 'Rechazada', AutoApplied: 'Aplicada (sugerencia)',
};

@Component({
  selector: 'app-customers-page',
  imports: [FormsModule, RouterLink, CurrencyPipe, DatePipe, RiskGauge, CustomerQuickCreate, ImportDialog],
  template: `
<div class="page">
  <header class="page-header">
    <div>
      <a class="back-link" routerLink="/dashboard">Panel principal</a>
      <p class="eyebrow">Comercial</p>
      <h1>Clientes</h1>
      <p class="page-description">
        Catálogo editable. <span class="dot dot--green"></span> verde = cliente frecuente (3+ compras en 180 días o reclasificado);
        <span class="dot dot--red"></span> rojo = no frecuente o nuevo. Un cliente frecuente accede a las listas de precios y ofertas para frecuentes.
        La línea de crédito se calcula con el historial crediticio que entrega el cliente (sin consulta automática al buró);
        si se edita a mano queda pendiente de Dirección.
      </p>
    </div>
    @if (canEdit) {
      <div class="header-actions">
        <button type="button" class="btn" (click)="importing.set(true)">Registrar clientes existentes</button>
        <button type="button" class="btn btn--primary" (click)="creating.set(true)">Nuevo cliente</button>
      </div>
    }
  </header>

  @if (creating()) { <app-customer-quick-create (created)="onCreated($event)" (closed)="creating.set(false)" /> }
  @if (importing()) { <app-import-dialog kind="customers" (imported)="onImported()" (closed)="importing.set(false)" /> }

  @if (isApprover && pending().length > 0) {
    <section class="card approvals" aria-labelledby="approvals-title">
      <h2 id="approvals-title">Líneas de crédito pendientes de validación</h2>
      @for (request of pending(); track request.id) {
        <div class="approval">
          <div>
            <strong>{{ request.customerName }}</strong> · solicita {{ request.requestedLimit | currency: 'MXN' }} a {{ request.requestedDays }} días
            <small>Sugerido {{ request.suggestedLimit | currency: 'MXN' }} a {{ request.suggestedDays }} días · score {{ request.score }} · {{ request.reason }}</small>
            <small>Pidió {{ request.requestedByUserId }} el {{ request.requestedAtUtc | date: 'dd/MM/yyyy HH:mm' }}</small>
          </div>
          <input [name]="'notes' + request.id" placeholder="Notas de la revisión" [(ngModel)]="reviewNotes[request.id]" maxlength="500" />
          <button type="button" class="btn btn--primary btn--sm" (click)="review(request, true)" [disabled]="busy()">Autorizar</button>
          <button type="button" class="btn btn--danger btn--sm" (click)="review(request, false)" [disabled]="busy()">Rechazar</button>
        </div>
      }
    </section>
  }

  <form class="toolbar" (ngSubmit)="load()" aria-label="Buscar clientes">
    <label class="field field--grow"><span>Cliente, clave o RFC</span><input name="search" [(ngModel)]="search" /></label>
    <label class="field"><span>Clasificación</span>
      <select name="classification" [(ngModel)]="classification">
        <option value="">Todos</option><option value="frequent">Frecuentes</option><option value="notfrequent">No frecuentes / nuevos</option>
      </select>
    </label>
    <button type="submit" class="btn" [disabled]="busy()">Buscar</button>
  </form>

  <div class="table-wrap">
    <table class="data-table">
      <thead><tr>
        <th scope="col">Clasificación</th><th scope="col">Cliente</th><th scope="col" class="num">Compras 180 d</th>
        <th scope="col">Crédito</th><th scope="col" class="num">Saldo</th><th scope="col">Último score</th><th scope="col"><span class="sr-only">Acciones</span></th>
      </tr></thead>
      <tbody>
        @for (c of customers(); track c.id) {
          <tr [class.is-selected]="selected()?.id === c.id">
            <td><span class="dot" [class.dot--green]="c.isFrequent" [class.dot--red]="!c.isFrequent" aria-hidden="true"></span>
              <span class="badge" [class.badge--success]="c.isFrequent" [class.badge--danger]="!c.isFrequent">{{ label(c) }}</span></td>
            <td>{{ c.legalName }}<small>{{ c.taxId ?? 'Sin RFC' }} · {{ c.customerCode }} · {{ c.phone }}</small></td>
            <td class="num">{{ c.salesLast180Days }}<small>{{ c.amountLast180Days | currency: 'MXN' }}</small></td>
            <td>@if (c.isCreditCandidate) { {{ c.creditLimit | currency: 'MXN' }} · {{ c.creditDays }} días } @else { Solo contado }
              @if (c.pendingCreditRequestId) { <span class="badge badge--warning">Pendiente de validación</span> }</td>
            <td class="num">{{ c.openBalance | currency: 'MXN' }}</td>
            <td>{{ c.lastBureauScore ?? '—' }}</td>
            <td><button type="button" class="btn btn--ghost btn--sm" (click)="selected()?.id === c.id ? close() : open(c)"
              [attr.aria-expanded]="selected()?.id === c.id" [attr.aria-controls]="'customer-detail-' + c.id">{{ selected()?.id === c.id ? 'Cerrar' : 'Ficha' }}</button></td>
          </tr>
          @if (selected()?.id === c.id) {
            <tr class="detail-row" [id]="'customer-detail-' + c.id"><td colspan="7">
          <article class="card detail" aria-labelledby="customer-title">
            <header class="detail__head">
              <h2 id="customer-title">{{ c.legalName }}</h2>
              <span class="badge" [class.badge--success]="c.isFrequent" [class.badge--danger]="!c.isFrequent">{{ label(c) }}</span>
              <button type="button" class="btn btn--ghost btn--sm" (click)="close()">Cerrar</button>
            </header>

            <form class="grid" (ngSubmit)="save(c)" aria-label="Editar cliente">
              <label class="field field--grow"><span>Razón social</span><input name="legalName" [(ngModel)]="form.legalName" required maxlength="250" [disabled]="!canEdit" /></label>
              <label class="field"><span>Contacto</span><input name="contact" [(ngModel)]="form.contactName" maxlength="200" [disabled]="!canEdit" /></label>
              <label class="field"><span>Teléfono</span><input name="phone" [(ngModel)]="form.phone" maxlength="50" [disabled]="!canEdit" /></label>
              <label class="field"><span>Correo</span><input name="email" type="email" [(ngModel)]="form.email" maxlength="200" [disabled]="!canEdit" /></label>
              <label class="field field--grow"><span>Dirección de entrega</span><input name="address" [(ngModel)]="form.defaultDeliveryAddress" maxlength="500" [disabled]="!canEdit" /></label>
              @if (canEdit) { <button type="submit" class="btn btn--primary" [disabled]="busy()">Guardar</button> }
            </form>

            @if (canEdit) {
              <form class="grid" (ngSubmit)="reclassify(c)" aria-label="Reclasificar cliente">
                <label class="field"><span>Clasificación manual</span>
                  <select name="frequency" [(ngModel)]="frequency">
                    <option value="auto">Automática (por historial)</option><option value="true">Frecuente</option><option value="false">No frecuente</option>
                  </select>
                </label>
                <label class="field field--grow"><span>Motivo (p. ej. cliente antiguo o amigo de la empresa)</span><input name="reason" [(ngModel)]="frequencyReason" maxlength="300" /></label>
                <button type="submit" class="btn" [disabled]="busy()">Reclasificar</button>
              </form>
            }

            <section class="bureau" aria-labelledby="history-title">
              <div class="bureau__head">
                <h3 id="history-title">Historial crediticio y comportamiento</h3>
                @if (canEdit) { <button type="button" class="btn btn--primary" (click)="loadReport(c)" [disabled]="busy()">Calcular línea sugerida</button> }
              </div>
              <p class="muted">No se consulta el buró: el cliente entrega su historial (reporte de Buró o Círculo de Crédito que él obtiene,
                referencias comerciales o estados de cuenta) y aquí se registra la revisión. La línea de crédito la autoriza Dirección.</p>

              @if (histories().length > 0) {
                <div class="table-wrap">
                  <table class="data-table history-table">
                    <thead><tr><th scope="col">Documento</th><th scope="col">Fecha</th><th scope="col" class="num">Score</th><th scope="col">Dictamen</th>
                      <th scope="col">Vigencia</th><th scope="col"><span class="sr-only">PDF</span></th></tr></thead>
                    <tbody>
                      @for (h of histories(); track h.id) {
                        <tr>
                          <td>{{ h.documentTypeLabel }}<small>Folio {{ h.documentReference }} · revisó {{ h.reviewedByUsername ?? h.reviewedByUserId }}</small>
                            @if (h.notes) { <small>{{ h.notes }}</small> }</td>
                          <td>{{ h.reportDate | date: 'dd/MM/yyyy' }}</td>
                          <td class="num">{{ h.score ?? 'Sin score' }}@if (h.scoreBand) { <small>{{ h.scoreBand }}</small> }</td>
                          <td><span class="badge" [class.badge--success]="h.verdict === 'Favorable'" [class.badge--danger]="h.verdict === 'Unfavorable'">{{ h.verdictLabel }}</span></td>
                          <td>@if (h.isCurrent) { <span class="badge badge--success">Vigente</span> } @else { <span class="badge badge--neutral">Vencido</span> }
                            <small>hasta {{ h.expiresAtUtc | date: 'dd/MM/yyyy' }}</small></td>
                          <td>@if (h.hasAttachment) { <button type="button" class="btn btn--ghost btn--sm" (click)="downloadHistory(c, h)">PDF</button> }</td>
                        </tr>
                      }
                    </tbody>
                  </table>
                </div>
              } @else {
                <p class="muted">Sin historial registrado: sin uno vigente no se puede evaluar crédito en Ventas.</p>
              }

              @if (canEdit) {
                <form class="grid history-form" (ngSubmit)="recordHistory(c)" aria-label="Registrar historial crediticio entregado">
                  <strong class="history-form__title">Registrar historial entregado por el cliente</strong>
                  <label class="field field--grow"><span>Documento</span>
                    <select name="hType" [(ngModel)]="historyForm.documentType">
                      @for (t of documentTypes; track t) { <option [value]="t">{{ documentLabels[t] }}</option> }
                    </select>
                  </label>
                  <label class="field"><span>Folio / referencia</span><input name="hRef" [(ngModel)]="historyForm.documentReference" maxlength="100" /></label>
                  <label class="field"><span>Fecha del documento</span><input name="hDate" type="date" [max]="today" [(ngModel)]="historyForm.reportDate" /></label>
                  <label class="field"><span>Score (opcional)</span>
                    <input name="hScore" type="number" min="300" max="850" step="1" class="num" [(ngModel)]="historyForm.score" placeholder="Si lo trae" /></label>
                  <label class="field"><span>Deuda mensual externa</span>
                    <input name="hDebt" type="number" min="0" step="0.01" class="num" [(ngModel)]="historyForm.externalMonthlyDebt" placeholder="0" /></label>
                  <fieldset class="verdict">
                    <legend>Dictamen</legend>
                    <label class="check"><input type="radio" name="hVerdict" value="Favorable" [(ngModel)]="historyForm.verdict" /> Favorable</label>
                    <label class="check"><input type="radio" name="hVerdict" value="Unfavorable" [(ngModel)]="historyForm.verdict" /> Desfavorable</label>
                  </fieldset>
                  <label class="field field--grow"><span>Notas{{ historyForm.verdict === 'Unfavorable' ? ' (obligatorias si es desfavorable)' : '' }}</span>
                    <input name="hNotes" [(ngModel)]="historyForm.notes" maxlength="1000" /></label>
                  <label class="field"><span>PDF del documento (opcional, máx. 10 MB)</span>
                    <input #historyFileInput name="hFile" type="file" accept="application/pdf,.pdf" (change)="pickHistoryFile($event)" /></label>
                  <button type="submit" class="btn" [disabled]="busy()">Registrar historial</button>
                </form>
              }

              @if (report(); as r) {
                <div class="bureau__body">
                  @if (r.score !== null) {
                    <app-risk-gauge [score]="r.score" [minimum]="r.minimumScore" [band]="r.scoreBand" />
                  } @else {
                    <div class="no-score" role="status"><strong>{{ r.scoreBand }}</strong>
                      <small>{{ r.creditHistory ? 'Decide el dictamen: ' + r.creditHistory.verdictLabel : 'Registra el historial que entregó el cliente.' }}</small></div>
                  }
                  <dl class="facts">
                    <div><dt>Compras 12 meses</dt><dd>{{ r.history.sales12Months }} · {{ r.history.purchased12Months | currency: 'MXN' }}</dd></div>
                    <div><dt>Compra mensual promedio</dt><dd>{{ r.history.averageMonthlyPurchases | currency: 'MXN' }}</dd></div>
                    <div><dt>Pagos a tiempo</dt><dd>{{ r.history.paidOnTimePercent }} % de {{ r.history.receivablesPaid }}</dd></div>
                    <div><dt>Saldo / vencido</dt><dd>{{ r.history.openBalance | currency: 'MXN' }} / {{ r.history.overdueBalance | currency: 'MXN' }}</dd></div>
                    <div><dt>Deuda externa (historial)</dt><dd>{{ r.externalDebt | currency: 'MXN' }}</dd></div>
                    <div><dt>Historial vigente</dt><dd>{{ r.creditHistory ? r.creditHistory.documentTypeLabel + ' · ' + r.creditHistory.documentReference : '—' }}</dd></div>
                  </dl>
                </div>
                <div class="alert" role="status" [class.alert--success]="r.suggestion.eligible" [class.alert--danger]="!r.suggestion.eligible">
                  <strong>{{ r.suggestion.eligible ? 'Acreedor a línea de crédito' : 'No es acreedor a crédito' }}</strong>
                  @if (r.suggestion.eligible) { · sugerido {{ r.suggestion.suggestedLimit | currency: 'MXN' }} a {{ r.suggestion.suggestedDays }} días }
                  @for (reason of r.suggestion.reasons; track $index) { <div>{{ reason }}</div> }
                </div>
                @if (canEdit) {
                  <form class="grid" (ngSubmit)="requestLine(c)" aria-label="Solicitar línea de crédito">
                    <label class="field"><span>Monto de la línea</span><input type="number" min="0" step="1000" class="num" name="limit" [(ngModel)]="lineLimit" /></label>
                    <label class="field"><span>Plazo (días)</span><input type="number" min="0" max="180" class="num" name="days" [(ngModel)]="lineDays" /></label>
                    <label class="field field--grow"><span>Motivo (obligatorio si editas la sugerencia)</span><input name="lineReason" [(ngModel)]="lineReason" maxlength="500" /></label>
                    <button type="submit" class="btn btn--primary" [disabled]="busy()">{{ isEdited(r) ? 'Enviar a validación de Dirección' : 'Aplicar sugerencia' }}</button>
                  </form>
                }
              }
            </section>
          </article>
            </td></tr>
          }
        } @empty { <tr><td colspan="7" class="empty">Sin clientes.</td></tr> }
      </tbody>
    </table>
  </div>

</div>`,
  styles: `
    :host { display: block; }
    .header-actions { display: flex; flex-wrap: wrap; align-items: flex-start; gap: 8px; }
    .dot { display: inline-block; width: 10px; height: 10px; margin-right: 6px; border-radius: 50%; vertical-align: middle; }
    .dot--green { background: var(--success-text); }
    .dot--red { background: var(--danger-text); }
    .empty { padding: 28px; text-align: center; color: var(--text-subtle); }
    .detail, .approvals { display: grid; gap: 16px; margin-top: 18px; }
    .approvals { margin: 0 0 18px; }
    .approval { display: flex; flex-wrap: wrap; align-items: center; gap: 10px; padding: 10px 0; border-top: 1px solid var(--border); }
    .approval > div { flex: 1 1 320px; } .approval small { display: block; color: var(--text-subtle); }
    .detail__head, .bureau__head { display: flex; flex-wrap: wrap; align-items: center; gap: 12px; }
    .detail__head h2, .bureau__head h3 { margin: 0; } .detail__head button { margin-left: auto; }
    .grid { display: flex; flex-wrap: wrap; align-items: flex-end; gap: 12px; }
    .bureau { display: grid; gap: 12px; padding-top: 12px; border-top: 1px dashed var(--border); }
    .bureau__body { display: grid; grid-template-columns: minmax(180px, 260px) 1fr; gap: 18px; align-items: center; }
    .facts { display: grid; grid-template-columns: repeat(auto-fit, minmax(170px, 1fr)); gap: 10px 16px; margin: 0; }
    .facts dt { color: var(--text-subtle); font-size: var(--text-2xs); text-transform: uppercase; } .facts dd { margin: 2px 0 0; }
    @media (max-width: 640px) { .bureau__body { grid-template-columns: 1fr; justify-items: center; } }
    /* La ficha se despliega bajo la fila del cliente, en su posición: nunca arriba ni abajo de la página. */
    .detail-row > td { padding: 0 8px 14px; }
    .detail-row .detail { margin-top: 0; }
    .muted { margin: 0; color: var(--text-subtle); font-size: var(--text-sm); }
    .history-table small { display: block; color: var(--text-subtle); }
    .history-form { padding: 12px; border: 1px dashed var(--border); border-radius: var(--radius-md); }
    .history-form__title { flex-basis: 100%; }
    .verdict { display: flex; gap: 12px; align-items: center; margin: 0; padding: 0 0 10px; border: 0; }
    .verdict legend { float: left; margin-right: 6px; color: var(--text-subtle); font-size: var(--text-xs); font-weight: var(--font-weight-semibold); }
    .no-score { display: grid; gap: 4px; padding: 16px; border: 1px dashed var(--border-strong); border-radius: var(--radius-md); text-align: center; }
    .no-score small { color: var(--text-subtle); }
    .sr-only { position: absolute; width: 1px; height: 1px; overflow: hidden; clip: rect(0 0 0 0); white-space: nowrap; }
    .check { display: inline-flex; align-items: center; gap: 6px; }
  `,
})
export class CustomersPage implements OnInit {
  private readonly commercial = inject(CommercialService);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly role = inject(Auth).getRole();

  readonly canEdit = canWrite(this.role, CUSTOMER_WRITE_ROLES);
  readonly isApprover = canApproveCredit(this.role);
  readonly creditStatus = CREDIT_STATUS;
  readonly label = frequencyLabel;

  readonly customers = signal<CustomerDirectoryItem[]>([]);
  readonly pending = signal<CreditLineRequest[]>([]);
  readonly selected = signal<CustomerDirectoryItem | null>(null);
  readonly report = signal<CreditReport | null>(null);
  readonly histories = signal<CreditHistory[]>([]);
  readonly documentTypes = Object.keys(creditHistoryDocumentLabels) as CreditHistoryDocumentType[];
  readonly documentLabels = creditHistoryDocumentLabels;
  /** yyyy-MM-dd local (es el máximo del selector de fecha). */
  readonly today = new Date().toLocaleDateString('en-CA');
  historyForm = emptyHistoryForm(this.today);
  historyFile: File | null = null;
  private readonly historyFileInput = viewChild<ElementRef<HTMLInputElement>>('historyFileInput');
  readonly busy = signal(false);
  readonly creating = signal(false);
  readonly importing = signal(false);

  search = '';
  classification = '';
  form: UpdateCustomerRequest = { legalName: '', contactName: null, phone: null, email: null, defaultDeliveryAddress: null, defaultSector: null, isActive: true };
  frequency = 'auto';
  frequencyReason = '';
  lineLimit: number | null = null;
  lineDays: number | null = null;
  lineReason = '';
  reviewNotes: Record<number, string> = {};

  ngOnInit(): void {
    this.load();
    if (this.isApprover) this.loadPending();
  }

  load(): void {
    this.run(this.commercial.customers(this.search, this.classification), (items) => this.customers.set(items));
  }

  /** El cliente nuevo aparece al inicio de la lista con su ficha abierta, listo para solicitar crédito si aplica. */
  onCreated(customer: CustomerDirectoryItem): void {
    this.creating.set(false);
    this.customers.update((items) => [customer, ...items.filter((item) => item.id !== customer.id)]);
    this.open(customer);
    this.toasts.success(`Cliente ${customer.legalName} registrado con la clave ${customer.customerCode}.`);
  }

  onImported(): void {
    this.load();
    if (this.isApprover) this.loadPending();
  }

  loadPending(): void {
    this.run(this.commercial.creditRequests('Pending'), (items) => this.pending.set(items));
  }

  close(): void {
    this.selected.set(null);
    this.report.set(null);
  }

  open(customer: CustomerDirectoryItem): void {
    this.selected.set(customer);
    this.report.set(null);
    this.histories.set([]);
    this.historyForm = emptyHistoryForm(this.today);
    this.historyFile = null;
    this.commercial.creditHistory(customer.id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (items) => this.histories.set(items),
      error: () => this.histories.set([]),
    });
    this.form = {
      legalName: customer.legalName, contactName: customer.contactName, phone: customer.phone, email: customer.email || null,
      defaultDeliveryAddress: customer.defaultDeliveryAddress, defaultSector: customer.defaultSector, isActive: customer.isActive,
    };
    this.frequency = customer.classificationSource === 'Manual' ? String(customer.isFrequent) : 'auto';
    this.frequencyReason = customer.frequencyOverrideReason ?? '';
  }

  save(customer: CustomerDirectoryItem): void {
    this.run(this.commercial.updateCustomer(customer.id, this.form), (updated) => this.replace(updated, 'Cliente actualizado.'));
  }

  reclassify(customer: CustomerDirectoryItem): void {
    const value = this.frequency === 'auto' ? null : this.frequency === 'true';
    this.run(this.commercial.reclassify(customer.id, value, this.frequencyReason.trim() || null), (updated) => this.replace(updated, `Clasificación: ${frequencyLabel(updated)}.`));
  }

  pickHistoryFile(event: Event): void {
    this.historyFile = (event.target as HTMLInputElement).files?.[0] ?? null;
  }

  recordHistory(customer: CustomerDirectoryItem): void {
    const problem = creditHistoryProblem(this.historyForm, this.historyFile, this.today);
    if (problem) {
      this.toasts.warning(problem);
      return;
    }
    const request: RecordCreditHistoryRequest = {
      ...this.historyForm, documentReference: this.historyForm.documentReference.trim(), notes: this.historyForm.notes.trim() || null,
    };
    this.run(this.commercial.recordCreditHistory(customer.id, request, this.historyFile), (history) => {
      this.histories.update((items) => [history, ...items.map((item) => ({ ...item, isCurrent: false }))]);
      this.historyForm = emptyHistoryForm(this.today);
      this.historyFile = null;
      const input = this.historyFileInput()?.nativeElement;
      if (input) input.value = ''; // El selector nativo no se limpia con el modelo: así no parece que el PDF se reenviará.
      this.report.set(null);
      this.toasts.success(`Historial registrado (${history.verdictLabel}); vigente hasta ${history.expiresAtUtc.slice(0, 10)}.`);
    });
  }

  downloadHistory(customer: CustomerDirectoryItem, history: CreditHistory): void {
    this.run(this.commercial.creditHistoryAttachment(customer.id, history.id), (file) => saveFile(file));
  }

  /** Línea sugerida con el historial vigente (ya no consulta el buró). */
  loadReport(customer: CustomerDirectoryItem): void {
    this.run(this.commercial.creditReport(customer.id), (report) => {
      this.report.set(report);
      this.lineLimit = report.suggestion.suggestedLimit;
      this.lineDays = report.suggestion.suggestedDays;
      this.lineReason = '';
    });
  }

  isEdited(report: CreditReport): boolean {
    return (this.lineLimit ?? 0) !== report.suggestion.suggestedLimit || (this.lineDays ?? 0) !== report.suggestion.suggestedDays;
  }

  requestLine(customer: CustomerDirectoryItem): void {
    this.run(this.commercial.requestCreditLine(customer.id, this.lineLimit, this.lineDays, this.lineReason.trim() || null), (request) => {
      this.toasts.success(`Línea de crédito: ${CREDIT_STATUS[request.status]}.`);
      this.load();
    });
  }

  review(request: CreditLineRequest, approve: boolean): void {
    this.run(this.commercial.reviewCreditRequest(request.id, approve, this.reviewNotes[request.id]?.trim() || null), (result) => {
      this.toasts.success(`${result.customerName}: ${CREDIT_STATUS[result.status]}.`);
      this.loadPending();
      this.load();
    });
  }

  private replace(updated: CustomerDirectoryItem, message: string): void {
    this.customers.update((items) => items.map((item) => (item.id === updated.id ? updated : item)));
    this.selected.set(updated);
    this.toasts.success(message);
  }

  private run<T>(request: Observable<T>, next: (value: T) => void): void {
    this.busy.set(true);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (value) => { this.busy.set(false); next(value); },
      error: (error: unknown) => { this.busy.set(false); this.toasts.error(toAppError(error).message); },
    });
  }
}

type HistoryForm = Omit<RecordCreditHistoryRequest, 'notes'> & { notes: string };

function emptyHistoryForm(today: string): HistoryForm {
  return { documentType: 'CustomerReport', documentReference: '', reportDate: today, score: null, externalMonthlyDebt: null, verdict: 'Favorable', notes: '' };
}

/** Lo que impide registrar el historial (o null). La API vuelve a validar todo. */
export function creditHistoryProblem(form: HistoryForm, file: Pick<File, 'name' | 'size'> | null, today: string): string | null {
  if (form.documentReference.trim().length < 3) return 'Captura el folio o referencia del documento.';
  if (!form.reportDate) return 'Indica la fecha del documento.';
  if (form.reportDate > today) return 'La fecha del documento no puede ser futura.';
  if (form.score !== null && (form.score < 300 || form.score > 850)) return 'El score va de 300 a 850; déjalo vacío si el documento no lo trae.';
  if ((form.externalMonthlyDebt ?? 0) < 0) return 'La deuda mensual externa no puede ser negativa.';
  if (form.verdict === 'Unfavorable' && form.notes.trim().length < 10) return 'Explica en las notas por qué el dictamen es desfavorable.';
  if (file) {
    if (!file.name.toLowerCase().endsWith('.pdf')) return 'El adjunto debe ser un PDF.';
    if (file.size > 10 * 1024 * 1024) return 'El PDF excede 10 MB.';
  }
  return null;
}
