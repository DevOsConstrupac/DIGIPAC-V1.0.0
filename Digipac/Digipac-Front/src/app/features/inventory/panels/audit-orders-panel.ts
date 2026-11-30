import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, DestroyRef, OnInit, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Observable } from 'rxjs';
import { toAppError } from '../../../core/errors/app-error';
import { WarehouseSummary } from '../../../core/models/warehouses.model';
import { saveFile } from '../../../core/services/accounting';
import { AuditOrder, AuditOrderType, AuditsService, FindingFilter, FindingReport, InventoryFinding } from '../../../core/services/audits';
import { DepartmentManagerCandidate, DepartmentsService } from '../../../core/services/departments';
import { ToastService } from '../../../core/services/toast';
import { WarehousesService } from '../../../core/services/warehouses';

interface LineDraft { counted: number | null; text: string; }

/**
 * Auditorías y conteos: programar (con recordatorio al auditor), contar a ciegas capturando cantidad y texto del hallazgo
 * por partida, revisar y cerrar (hallazgos automáticos; ajustes con cuatro ojos). Abajo, el reporte de hallazgos por
 * sucursal y por inventario, con seguimiento y exportación a Excel.
 */
@Component({
  selector: 'app-audit-orders-panel',
  imports: [FormsModule, DatePipe, DecimalPipe],
  template: `
<section class="table-card audits">
  <header class="head">
    <h3>Órdenes de auditoría y conteo</h3>
    <div class="actions">
      <label class="check"><input type="checkbox" name="openOnly" [(ngModel)]="openOnly" (ngModelChange)="load()" /> Solo abiertas</label>
      @if (canPlan()) { <button type="button" class="btn" (click)="toggleCreate()">{{ creating() ? 'Cerrar' : 'Programar auditoría' }}</button> }
    </div>
  </header>

  @if (creating()) {
    <form class="card form" (ngSubmit)="create()" aria-label="Programar auditoría">
      <label class="field"><span>Almacén</span>
        <select name="warehouse" [(ngModel)]="draft.warehouseId" (ngModelChange)="loadAuditors()">
          <option [ngValue]="0">Selecciona…</option>
          @for (w of warehouses(); track w.id) { <option [ngValue]="w.id">{{ w.folioPrefix ?? w.code }} · {{ w.name }}</option> }
        </select></label>
      <label class="field"><span>Tipo</span>
        <select name="type" [(ngModel)]="draft.type">
          <option ngValue="Cycle">Conteo cíclico (grupo)</option>
          <option ngValue="Full">Inventario total</option>
          <option ngValue="OfficeSupply">Insumos de oficina</option>
        </select></label>
      @if (draft.type === 'Cycle') { <label class="field"><span>Grupo</span><input name="group" [(ngModel)]="draft.materialGroup" maxlength="100" placeholder="Cementos" /></label> }
      <label class="field field--grow"><span>Título</span><input name="title" [(ngModel)]="draft.title" maxlength="150" /></label>
      <label class="field"><span>Fecha</span><input type="date" name="date" [(ngModel)]="draft.scheduledDate" /></label>
      <label class="field"><span>Auditor</span>
        <select name="auditor" [(ngModel)]="draft.auditorUserId">
          <option [ngValue]="null">Inventario/Almacén de la sucursal</option>
          @for (c of auditors(); track c.id) { <option [ngValue]="c.id">{{ c.username }} ({{ c.role }})</option> }
        </select></label>
      <button type="submit" class="btn btn--primary" [disabled]="busy() || !draft.warehouseId || draft.title.trim().length < 3 || !draft.scheduledDate">Programar</button>
    </form>
  }

  <div class="table-wrap">
    <table class="data-table" aria-label="Órdenes de auditoría">
      <thead><tr><th scope="col">Folio</th><th scope="col">Auditoría</th><th scope="col">Fecha</th><th scope="col" class="num">Avance</th>
        <th scope="col">Estatus</th><th scope="col">Acción</th></tr></thead>
      <tbody>
        @for (o of orders(); track o.id) {
          <tr [class.selected]="selected()?.id === o.id">
            <td class="mono">{{ o.folio }}<small>{{ o.warehouseName }}</small></td>
            <td>{{ o.title }}<small>{{ o.typeLabel }}{{ o.auditorUsername ? ' · ' + o.auditorUsername : '' }}</small></td>
            <td>{{ o.scheduledDate | date: 'dd/MM/yyyy' }}@if (o.isOverdue) { <span class="badge badge--danger">Vencida</span> }</td>
            <td class="num">{{ o.countedLines }}/{{ o.totalLines }}@if (o.linesWithDifference) { <small>{{ o.linesWithDifference }} con diferencia</small> }</td>
            <td>{{ o.statusLabel }}@if (o.adjustmentsApplied) { <small>Con ajustes</small> }</td>
            <td class="actions"><div class="cell-actions">
              @if (canCount() && o.availableActions.includes('start')) { <button type="button" class="btn btn--sm btn--primary" [disabled]="busy()" (click)="start(o)">Iniciar conteo</button> }
              <button type="button" class="btn btn--sm btn--ghost" (click)="open(o)">{{ selected()?.id === o.id ? 'Cerrar' : 'Abrir' }}</button>
            </div></td>
          </tr>
        } @empty { <tr><td colspan="6" class="empty-row">Sin auditorías.</td></tr> }
      </tbody>
    </table>
  </div>

  @if (selected(); as o) {
    <div class="card detail">
      <h4>{{ o.folio }} · {{ o.title }} <small>{{ o.statusLabel }}{{ o.blindCount ? ' · conteo ciego (la existencia del sistema se muestra al enviar a revisión)' : '' }}</small></h4>
      <div class="table-wrap">
        <table class="data-table" aria-label="Partidas de la auditoría">
          <thead><tr><th scope="col">Partida</th>@if (!o.blindCount) { <th scope="col" class="num">Sistema</th> }<th scope="col" class="num">Contado</th>
            @if (!o.blindCount) { <th scope="col" class="num">Diferencia</th> }<th scope="col">Hallazgo (texto)</th></tr></thead>
          <tbody>
            @for (l of o.lines ?? []; track l.id) {
              <tr [class.diff]="(l.difference ?? 0) !== 0">
                <td>{{ l.itemKey }} · {{ l.description }}<small>{{ l.unitOfMeasure }}@if (l.findingFolio) { · {{ l.findingFolio }} }</small></td>
                @if (!o.blindCount) { <td class="num">{{ l.systemQuantity === null ? '—' : (l.systemQuantity | number: '1.0-3') }}</td> }
                <td class="num">
                  @if (editable(o)) {
                    <input type="number" min="0" step="0.001" [name]="'c-' + l.id" [(ngModel)]="drafts[l.id].counted" [attr.aria-label]="'Contado de ' + l.itemKey" />
                  } @else { {{ l.countedQuantity === null ? '—' : (l.countedQuantity | number: '1.0-3') }} }
                </td>
                @if (!o.blindCount) { <td class="num">{{ l.difference === null ? '—' : (l.difference | number: '1.0-3') }}</td> }
                <td>
                  @if (editable(o)) {
                    <textarea [name]="'t-' + l.id" [(ngModel)]="drafts[l.id].text" maxlength="1000" rows="1" placeholder="Observación o hallazgo"
                              [attr.aria-label]="'Hallazgo de ' + l.itemKey"></textarea>
                  } @else { {{ l.findingText ?? '' }} }
                </td>
              </tr>
            }
          </tbody>
        </table>
      </div>
      <div class="actions">
        @if (editable(o)) { <button type="button" class="btn" [disabled]="busy()" (click)="saveCounts(o)">Guardar conteo</button> }
        @if (canCount() && o.availableActions.includes('submit')) { <button type="button" class="btn btn--primary" [disabled]="busy()" (click)="submit(o)">Enviar a revisión</button> }
        @if (canPlan() && o.availableActions.includes('close')) {
          <label class="check"><input type="checkbox" name="adjust" [(ngModel)]="applyAdjustments" /> Ajustar existencias con lo contado</label>
          <input name="closeNotes" [(ngModel)]="closeNotes" maxlength="1000" placeholder="Notas de cierre" />
          <button type="button" class="btn btn--primary" [disabled]="busy()" (click)="close(o)">Cerrar auditoría</button>
        }
        @if (canPlan() && o.availableActions.includes('cancel')) {
          <input name="cancelReason" [(ngModel)]="cancelReason" maxlength="500" placeholder="Motivo para cancelar" />
          <button type="button" class="btn btn--ghost" [disabled]="busy() || cancelReason.trim().length < 5" (click)="cancel(o)">Cancelar</button>
        }
      </div>
    </div>
  }

  <header class="head">
    <h3>Hallazgos por sucursal e inventario</h3>
    <form class="actions" (ngSubmit)="loadFindings()" aria-label="Filtros de hallazgos">
      <select name="scope" [(ngModel)]="findingFilter.scope" (ngModelChange)="loadFindings()" aria-label="Inventario">
        <option [ngValue]="null">Mercancía e insumos</option><option ngValue="Inventory">Mercancía</option><option ngValue="OfficeSupply">Insumos</option>
      </select>
      <select name="status" [(ngModel)]="findingFilter.status" (ngModelChange)="loadFindings()" aria-label="Estatus">
        <option [ngValue]="null">Todos</option><option ngValue="Open">Abiertos</option><option ngValue="InReview">En revisión</option>
        <option ngValue="Resolved">Resueltos</option><option ngValue="Dismissed">Descartados</option>
      </select>
      <input type="date" name="from" [(ngModel)]="findingFilter.from" aria-label="Desde" />
      <input type="date" name="to" [(ngModel)]="findingFilter.to" aria-label="Hasta" />
      <button type="submit" class="btn btn--sm">Filtrar</button>
      <button type="button" class="btn btn--sm" [disabled]="busy()" (click)="exportFindings()">Exportar Excel</button>
    </form>
  </header>
  @if (report(); as r) {
    <p class="muted">{{ r.total }} hallazgos · {{ r.open }} abiertos · {{ r.from | date: 'dd/MM/yyyy' }} a {{ r.to | date: 'dd/MM/yyyy' }}</p>
    <div class="table-wrap">
      <table class="data-table" aria-label="Hallazgos por sucursal">
        <thead><tr><th scope="col">Sucursal</th><th scope="col">Inventario</th><th scope="col" class="num">Total</th><th scope="col" class="num">Abiertos</th>
          <th scope="col" class="num">Resueltos</th><th scope="col" class="num">Alta</th><th scope="col" class="num">Faltante</th><th scope="col" class="num">Sobrante</th></tr></thead>
        <tbody>
          @for (row of r.rows; track row.warehouseId + row.scope) {
            <tr><td>{{ row.warehousePrefix ?? '' }} {{ row.warehouseName }}</td><td>{{ row.scope === 'OfficeSupply' ? 'Insumos' : 'Mercancía' }}</td>
              <td class="num">{{ row.total }}</td><td class="num">{{ row.open + row.inReview }}</td><td class="num">{{ row.resolved + row.dismissed }}</td>
              <td class="num">{{ row.high }}</td><td class="num">{{ row.shortage | number: '1.0-3' }}</td><td class="num">{{ row.overage | number: '1.0-3' }}</td></tr>
          } @empty { <tr><td colspan="8" class="empty-row">Sin hallazgos en el periodo.</td></tr> }
        </tbody>
      </table>
    </div>
    <ul class="findings">
      @for (f of r.items; track f.id) {
        <li>
          <span class="mono">{{ f.folio }}</span> <span class="badge" [class.badge--danger]="f.severity === 'High'">{{ f.severity }}</span>
          {{ f.title }} <small>{{ f.statusLabel }} · {{ f.sourceFolio ?? 'manual' }}</small>
          @if (canPlan() && (f.status === 'Open' || f.status === 'InReview')) {
            <input [name]="'res-' + f.id" [(ngModel)]="resolutions[f.id]" maxlength="2000" placeholder="Resolución" [attr.aria-label]="'Resolución de ' + f.folio" />
            <button type="button" class="btn btn--sm" [disabled]="busy() || (resolutions[f.id] ?? '').trim().length < 5" (click)="resolve(f)">Resolver</button>
          }
        </li>
      }
    </ul>
  }
</section>`,
  styles: `
    .audits { display: grid; gap: 12px; }
    .head { display: flex; flex-wrap: wrap; justify-content: space-between; gap: 8px; align-items: center; }
    .head h3, .detail h4 { margin: 0; }
    .form { display: flex; flex-wrap: wrap; gap: 10px; align-items: end; padding: 12px; }
    .field--grow { flex: 1 1 220px; }
    .actions { display: flex; flex-wrap: wrap; gap: 6px; align-items: center; }
    .check { display: inline-flex; gap: 6px; align-items: center; }
    .detail { display: grid; gap: 8px; padding: 12px; }
    .detail input[type=number] { width: 100px; }
    .detail textarea { width: 100%; min-width: 220px; resize: vertical; }
    tr.diff td { background: var(--warning-soft, #fff7e6); }
    tr.selected td { font-weight: 600; }
    td small, li small { display: block; color: var(--text-subtle); }
    .mono { font-family: var(--font-mono, monospace); white-space: nowrap; }
    .findings { margin: 0; padding-left: 18px; display: grid; gap: 6px; }
  `,
})
export class AuditOrdersPanel implements OnInit {
  private readonly api = inject(AuditsService);
  private readonly departmentsApi = inject(DepartmentsService);
  private readonly warehousesApi = inject(WarehousesService);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  /** IT/Inventario: programar, cerrar, cancelar y dar seguimiento a hallazgos. */
  readonly canPlan = input(false);
  /** IT/Inventario/Almacén: iniciar, contar y enviar a revisión. */
  readonly canCount = input(false);

  readonly orders = signal<AuditOrder[]>([]);
  readonly selected = signal<AuditOrder | null>(null);
  readonly report = signal<FindingReport | null>(null);
  readonly warehouses = signal<WarehouseSummary[]>([]);
  readonly auditors = signal<DepartmentManagerCandidate[]>([]);
  readonly creating = signal(false);
  readonly busy = signal(false);

  openOnly = true;
  draft = { warehouseId: 0, type: 'Cycle' as AuditOrderType, title: '', materialGroup: '', scheduledDate: '', auditorUserId: null as string | null };
  drafts: Record<number, LineDraft> = {};
  applyAdjustments = false;
  closeNotes = '';
  cancelReason = '';
  findingFilter: FindingFilter = { scope: null, status: null, from: null, to: null };
  resolutions: Record<number, string | undefined> = {};

  ngOnInit(): void {
    this.load();
    this.loadFindings();
  }

  load(): void { this.run(this.api.list(this.openOnly), (list) => this.orders.set(list)); }

  loadFindings(): void { this.run(this.api.findings(this.findingFilter), (report) => this.report.set(report)); }

  editable(order: AuditOrder): boolean { return this.canCount() && order.availableActions.includes('count'); }

  toggleCreate(): void {
    this.creating.update((open) => !open);
    if (this.creating() && this.warehouses().length === 0) this.run(this.warehousesApi.getAll(), (list) => this.warehouses.set(list));
  }

  loadAuditors(): void {
    this.run(this.departmentsApi.candidates(this.draft.warehouseId || null), (list) => this.auditors.set(list));
  }

  create(): void {
    const d = this.draft;
    this.run(this.api.create({
      warehouseId: d.warehouseId, type: d.type, title: d.title.trim(), materialGroup: d.type === 'Cycle' ? d.materialGroup.trim() || null : null,
      materialIds: null, scheduledDate: d.scheduledDate, auditorUserId: d.auditorUserId, notes: null,
    }), (created) => {
      this.toasts.success(`Auditoría ${created.folio} programada con ${created.totalLines} partida(s).`);
      this.creating.set(false);
      this.load();
    });
  }

  start(order: AuditOrder): void {
    this.run(this.api.start(order.id), (started) => { this.toasts.success(`${started.folio}: conteo iniciado.`); this.show(started); this.load(); });
  }

  open(order: AuditOrder): void {
    if (this.selected()?.id === order.id) { this.selected.set(null); return; }
    this.run(this.api.get(order.id), (full) => this.show(full));
  }

  /** Solo se envían las partidas que cambiaron (cantidad o texto). */
  saveCounts(order: AuditOrder): void {
    const lines = (order.lines ?? []).flatMap((line) => {
      const draft = this.drafts[line.id];
      const raw = draft.counted as unknown;
      const counted = raw === null || raw === undefined || raw === '' ? null : Number(raw);
      const countChanged = counted !== null && counted !== line.countedQuantity;
      const textChanged = draft.text.trim() !== (line.findingText ?? '');
      return countChanged || textChanged ? [{ lineId: line.id, countedQuantity: countChanged ? counted : null, findingText: textChanged ? draft.text : null }] : [];
    });
    if (lines.length === 0) { this.toasts.info('No hay cambios por guardar.'); return; }
    this.run(this.api.saveCounts(order.id, lines), (saved) => { this.toasts.success(`Conteo de ${saved.folio} guardado.`); this.show(saved); this.load(); });
  }

  submit(order: AuditOrder): void {
    this.run(this.api.submit(order.id), (saved) => { this.toasts.success(`${saved.folio} enviada a revisión.`); this.show(saved); this.load(); });
  }

  close(order: AuditOrder): void {
    this.run(this.api.close(order.id, this.applyAdjustments, this.closeNotes.trim() || null), (closed) => {
      this.toasts.success(`${closed.folio} cerrada${closed.adjustmentsApplied ? ' con ajustes' : ''}.`);
      this.show(closed);
      this.load();
      this.loadFindings();
    });
  }

  cancel(order: AuditOrder): void {
    this.run(this.api.cancel(order.id, this.cancelReason.trim()), (cancelled) => { this.toasts.success(`${cancelled.folio} cancelada.`); this.show(cancelled); this.load(); });
  }

  resolve(finding: InventoryFinding): void {
    this.run(this.api.updateFinding(finding.id, { status: 'Resolved', resolutionNotes: (this.resolutions[finding.id] ?? '').trim() }), (updated) => {
      delete this.resolutions[finding.id];
      this.toasts.success(`${updated.folio} resuelto.`);
      this.loadFindings();
    });
  }

  exportFindings(): void { this.run(this.api.exportFindings(this.findingFilter), (file) => saveFile(file)); }

  private show(order: AuditOrder): void {
    this.drafts = Object.fromEntries((order.lines ?? []).map((line) => [line.id, { counted: line.countedQuantity, text: line.findingText ?? '' }]));
    this.applyAdjustments = false;
    this.closeNotes = '';
    this.cancelReason = '';
    this.selected.set(order);
  }

  private run<T>(request: Observable<T>, next: (value: T) => void): void {
    this.busy.set(true);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (value) => { this.busy.set(false); next(value); },
      error: (error: unknown) => { this.busy.set(false); this.toasts.error(toAppError(error).message); },
    });
  }
}
