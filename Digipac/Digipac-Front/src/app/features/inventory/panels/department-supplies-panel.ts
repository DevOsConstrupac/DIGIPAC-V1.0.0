import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, DestroyRef, OnInit, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Observable } from 'rxjs';
import { toAppError } from '../../../core/errors/app-error';
import { WarehouseSummary } from '../../../core/models/warehouses.model';
import { CommercialService, OfficeSupply } from '../../../core/services/commercial';
import {
  Department,
  DepartmentManagerCandidate,
  DepartmentSupply,
  DepartmentSupplyRow,
  DepartmentSupplyStatus,
  DepartmentsService,
  SupplyRequest,
} from '../../../core/services/departments';
import { ToastService } from '../../../core/services/toast';
import { WarehousesService } from '../../../core/services/warehouses';

const STATUS_BADGES: Record<DepartmentSupplyStatus, string> = {
  Out: 'badge--danger', Missing: 'badge--danger', Low: 'badge--warning', Ok: 'badge--success',
};

interface LevelsDraft { minimumQuantity: number; reorderPoint: number; targetQuantity: number; location: string; }

/**
 * Insumos por departamento: cada área (con su encargado) tiene existencia, mínimo («hace falta»), punto de reorden
 * («por agotarse») y nivel objetivo; registra su consumo y pide resurtido, que se surte desde la existencia general de
 * la sucursal. La revisión diaria avisa al encargado y deja una solicitud automática.
 */
@Component({
  selector: 'app-department-supplies-panel',
  imports: [FormsModule, DatePipe, DecimalPipe],
  template: `
<section class="table-card departments">
  <header class="head">
    <h3>Insumos por departamento</h3>
    <div class="actions">
      <label class="field"><span>Departamento</span>
        <select name="department" [ngModel]="selectedId()" (ngModelChange)="select($event)">
          <option [ngValue]="null">Selecciona…</option>
          @for (d of departments(); track d.id) {
            <option [ngValue]="d.id">{{ d.name }} · {{ d.warehouseName }}{{ d.missingSupplies ? ' · ' + d.missingSupplies + ' hacen falta' : '' }}</option>
          }
        </select></label>
      @if (canAdmin()) {
        <button type="button" class="btn" (click)="toggleForm()">{{ formOpen() ? 'Cerrar' : 'Nuevo departamento' }}</button>
        <button type="button" class="btn btn--ghost" [disabled]="busy()" (click)="runReview()">Revisar faltantes ahora</button>
      }
    </div>
  </header>

  @if (formOpen()) {
    <form class="card form" (ngSubmit)="saveDepartment()" aria-label="Departamento">
      <label class="field"><span>Clave</span><input name="code" [(ngModel)]="draft.code" maxlength="30" class="upper" placeholder="REC" /></label>
      <label class="field field--grow"><span>Nombre</span><input name="name" [(ngModel)]="draft.name" maxlength="120" placeholder="Recepción" /></label>
      <label class="field"><span>Sucursal</span>
        <select name="warehouse" [(ngModel)]="draft.warehouseId" (ngModelChange)="loadCandidates()">
          <option [ngValue]="0">Selecciona…</option>
          @for (w of warehouses(); track w.id) { <option [ngValue]="w.id">{{ w.folioPrefix ?? w.code }} · {{ w.name }}</option> }
        </select></label>
      <label class="field"><span>Encargado</span>
        <select name="manager" [(ngModel)]="draft.managerUserId">
          <option [ngValue]="null">Sin encargado</option>
          @for (c of candidates(); track c.id) { <option [ngValue]="c.id">{{ c.username }} ({{ c.role }})</option> }
        </select></label>
      <label class="check"><input type="checkbox" name="active" [(ngModel)]="draft.isActive" /> Activo</label>
      <button type="submit" class="btn btn--primary" [disabled]="busy() || !draft.code.trim() || draft.name.trim().length < 3 || !draft.warehouseId">Guardar</button>
    </form>
  }

  @if (stock(); as s) {
    <p class="muted">
      Encargado: <strong>{{ s.department.managerUsername ?? 'sin asignar' }}</strong> ·
      {{ s.department.missingSupplies }} hacen falta · {{ s.department.lowSupplies }} por agotarse · {{ s.department.openRequests }} solicitudes abiertas
    </p>
    <div class="table-wrap">
      <table class="data-table data-table--fixed supplies-table" aria-label="Insumos del departamento">
        <colgroup><col /><col style="width: 8rem" /><col style="width: 13.5rem" /><col style="width: 9.5rem" /><col style="width: 7rem" /><col style="width: 8rem" /><col style="width: 22rem" /></colgroup>
        <thead><tr>
          <th scope="col">Insumo</th><th scope="col" class="num">Existencia</th><th scope="col" class="num">Mínimo · reorden · objetivo</th>
          <th scope="col">Estatus</th><th scope="col" class="num">Sugerido</th><th scope="col" class="num">En sucursal</th><th scope="col">Acción</th>
        </tr></thead>
        <tbody>
          @for (r of s.rows; track r.officeSupplyId) {
            <tr>
              <td>{{ r.code }} · {{ r.name }}@if (r.location) { <small>{{ r.location }}</small> }</td>
              <td class="num">{{ r.quantity | number: '1.0-3' }} {{ r.unitOfMeasure }}</td>
              <td class="num">
                @if (editing() === r.officeSupplyId) {
                  <span class="levels">
                    <input type="number" min="0" [name]="'min-' + r.officeSupplyId" [(ngModel)]="levels.minimumQuantity" aria-label="Mínimo" />
                    <input type="number" min="0" [name]="'reo-' + r.officeSupplyId" [(ngModel)]="levels.reorderPoint" aria-label="Punto de reorden" />
                    <input type="number" min="0" [name]="'tgt-' + r.officeSupplyId" [(ngModel)]="levels.targetQuantity" aria-label="Objetivo" />
                  </span>
                } @else { {{ r.minimumQuantity | number: '1.0-3' }} · {{ r.reorderPoint | number: '1.0-3' }} · {{ r.targetQuantity | number: '1.0-3' }} }
              </td>
              <td><span [class]="'badge ' + badge(r.status)">{{ r.statusLabel }}</span>
                @if (r.pendingInRequests > 0) { <small>{{ r.pendingInRequests | number: '1.0-3' }} ya pedidos</small> }</td>
              <td class="num">{{ r.suggestedQuantity | number: '1.0-3' }}</td>
              <td class="num">{{ r.generalAvailable | number: '1.0-3' }}</td>
              <td class="actions"><div class="cell-actions">
                @if (editing() === r.officeSupplyId) {
                  <button type="button" class="btn btn--sm btn--primary" [disabled]="busy()" (click)="saveLevels(r)">Guardar</button>
                  <button type="button" class="btn btn--sm btn--ghost" (click)="editing.set(null)">Cancelar</button>
                } @else {
                  <input type="number" min="0.001" step="0.001" [name]="'use-' + r.officeSupplyId" [(ngModel)]="consumption[r.officeSupplyId]"
                         placeholder="Uso" [attr.aria-label]="'Consumo de ' + r.name" />
                  <button type="button" class="btn btn--sm" [disabled]="busy() || !consumption[r.officeSupplyId]" (click)="consume(r)">Registrar consumo</button>
                  @if (canAdmin() || isManager()) { <button type="button" class="btn btn--sm btn--ghost" (click)="editLevels(r)">Niveles</button> }
                }
              </div></td>
            </tr>
          } @empty { <tr><td colspan="7" class="empty-row">El departamento aún no controla insumos: agrégalos con sus niveles.</td></tr> }
        </tbody>
      </table>
    </div>

    <div class="actions">
      @if (canAdmin() || isManager()) {
        <select name="addSupply" [(ngModel)]="addSupplyId" aria-label="Insumo a controlar">
          <option [ngValue]="null">Agregar insumo al departamento…</option>
          @for (o of catalog(); track o.id) { <option [ngValue]="o.id">{{ o.code }} · {{ o.name }}</option> }
        </select>
        <button type="button" class="btn btn--sm" [disabled]="!addSupplyId" (click)="startAdd()">Configurar niveles</button>
      }
      <button type="button" class="btn btn--primary" [disabled]="busy() || suggestedLines(s.rows).length === 0" (click)="requestSuggested(s.rows)">
        Pedir resurtido sugerido ({{ suggestedLines(s.rows).length }})</button>
    </div>

    <h4>Solicitudes de resurtimiento</h4>
    <div class="table-wrap">
      <table class="data-table data-table--fixed requests-table" aria-label="Solicitudes de insumos">
        <colgroup><col style="width: 12rem" /><col style="width: 9rem" /><col /><col style="width: 12rem" /><col style="width: 19rem" /></colgroup>
        <thead><tr><th scope="col">Folio</th><th scope="col">Origen</th><th scope="col">Partidas</th><th scope="col">Estatus</th><th scope="col">Acción</th></tr></thead>
        <tbody>
          @for (q of requests(); track q.id) {
            <tr>
              <td class="mono">{{ q.folio }}<small>{{ q.createdAtUtc | date: 'dd/MM/yyyy HH:mm' }}</small></td>
              <td>{{ q.source === 'Automatic' ? 'Revisión diaria' : 'Manual' }}</td>
              <td>@for (l of q.lines; track l.id) { <div>{{ l.name }}: {{ l.fulfilledQuantity | number: '1.0-3' }}/{{ l.quantity | number: '1.0-3' }} · sucursal {{ l.generalAvailable | number: '1.0-3' }}</div> }</td>
              <td>{{ q.statusLabel }}@if (q.decisionNotes) { <small>{{ q.decisionNotes }}</small> }</td>
              <td class="actions"><div class="cell-actions">
                @if (canFulfill() && q.availableActions.includes('fulfill')) { <button type="button" class="btn btn--sm btn--primary" [disabled]="busy()" (click)="fulfill(q)">Surtir</button> }
                @if (canFulfill() && q.availableActions.includes('approve')) { <button type="button" class="btn btn--sm" [disabled]="busy()" (click)="decide(q, 'approve')">Aprobar</button> }
                @if (canFulfill() && q.availableActions.includes('reject')) { <button type="button" class="btn btn--sm btn--ghost" [disabled]="busy()" (click)="decide(q, 'reject')">Rechazar</button> }
                @if ((canFulfill() || isManager()) && q.availableActions.includes('cancel')) { <button type="button" class="btn btn--sm btn--ghost" [disabled]="busy()" (click)="decide(q, 'cancel')">Cancelar</button> }
              </div></td>
            </tr>
          } @empty { <tr><td colspan="5" class="empty-row">Sin solicitudes.</td></tr> }
        </tbody>
      </table>
    </div>
    @if (decisionFor(); as q) {
      <div class="actions">
        <input name="decisionNotes" [(ngModel)]="decisionNotes" maxlength="500" [placeholder]="'Motivo (' + q.folio + ')'" />
        <button type="button" class="btn btn--danger" [disabled]="busy() || decisionNotes.trim().length < 5" (click)="confirmDecision()">Confirmar</button>
        <button type="button" class="btn btn--ghost" (click)="decisionFor.set(null)">Volver</button>
      </div>
    }
  }
</section>`,
  styles: `
    .departments { display: grid; gap: 12px; }
    .head { display: flex; flex-wrap: wrap; justify-content: space-between; gap: 8px; align-items: end; }
    .head h3 { margin: 0; }
    .form { display: flex; flex-wrap: wrap; gap: 10px; align-items: end; padding: 12px; }
    .field--grow { flex: 1 1 220px; }
    .actions { display: flex; flex-wrap: wrap; gap: 6px; align-items: center; }
    .actions input[type=number] { width: 80px; }
    .levels { display: inline-flex; gap: 4px; }
    .levels input { width: 64px; }
    .check { display: inline-flex; align-items: center; gap: 6px; }
    td small { display: block; color: var(--text-subtle); }
    .mono { font-family: var(--font-mono, monospace); white-space: nowrap; }
    .upper { text-transform: uppercase; }
  `,
})
export class DepartmentSuppliesPanel implements OnInit {
  private readonly api = inject(DepartmentsService);
  private readonly commercial = inject(CommercialService);
  private readonly warehousesApi = inject(WarehousesService);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  /** IT/Inventario: alta de departamentos, niveles y revisión manual. */
  readonly canAdmin = input(false);
  /** IT/Inventario/Almacén: surtir, aprobar y rechazar solicitudes. */
  readonly canFulfill = input(false);
  /** Usuario de la sesión: el encargado del departamento lo opera aunque no sea de Inventario. */
  readonly currentUsername = input<string | null>(null);

  readonly departments = signal<Department[]>([]);
  readonly selectedId = signal<number | null>(null);
  readonly stock = signal<DepartmentSupply | null>(null);
  readonly requests = signal<SupplyRequest[]>([]);
  readonly catalog = signal<OfficeSupply[]>([]);
  readonly warehouses = signal<WarehouseSummary[]>([]);
  readonly candidates = signal<DepartmentManagerCandidate[]>([]);
  readonly editing = signal<number | null>(null);
  readonly formOpen = signal(false);
  readonly decisionFor = signal<SupplyRequest | null>(null);
  readonly busy = signal(false);

  draft = { code: '', name: '', warehouseId: 0, managerUserId: null as string | null, isActive: true };
  levels: LevelsDraft = { minimumQuantity: 0, reorderPoint: 0, targetQuantity: 0, location: '' };
  consumption: Record<number, number | null> = {};
  addSupplyId: number | null = null;
  decisionNotes = '';
  private decisionAction: 'reject' | 'cancel' = 'reject';

  ngOnInit(): void {
    this.loadDepartments();
    this.run(this.commercial.officeSupplies(), (list) => this.catalog.set(list.filter((item) => item.isActive)));
  }

  isManager(): boolean {
    const department = this.stock()?.department;
    const username = this.currentUsername()?.toLowerCase();
    return !!department && !!username && department.managerUsername?.toLowerCase() === username;
  }

  badge(status: DepartmentSupplyStatus): string { return STATUS_BADGES[status]; }

  loadDepartments(): void {
    this.run(this.api.list(), (list) => {
      this.departments.set(list);
      if (this.selectedId() === null && list.length === 1) this.select(list[0].id);
    });
  }

  select(id: number | null): void {
    this.selectedId.set(id);
    this.stock.set(null);
    this.requests.set([]);
    this.editing.set(null);
    if (id === null) return;
    this.reload();
  }

  reload(): void {
    const id = this.selectedId();
    if (id === null) return;
    this.run(this.api.supplies(id), (stock) => this.stock.set(stock));
    this.run(this.api.requests(id), (list) => this.requests.set(list));
  }

  // ---- Departamentos

  toggleForm(): void {
    this.formOpen.update((open) => !open);
    if (this.formOpen() && this.warehouses().length === 0) {
      this.run(this.warehousesApi.getAll(), (list) => this.warehouses.set(list));
    }
  }

  loadCandidates(): void {
    this.run(this.api.candidates(this.draft.warehouseId || null), (list) => this.candidates.set(list));
  }

  saveDepartment(): void {
    this.run(this.api.save({ ...this.draft, code: this.draft.code.trim().toUpperCase(), name: this.draft.name.trim() }, null), (saved) => {
      this.toasts.success(`Departamento ${saved.name} registrado.`);
      this.formOpen.set(false);
      this.draft = { code: '', name: '', warehouseId: 0, managerUserId: null, isActive: true };
      this.loadDepartments();
      this.select(saved.id);
    });
  }

  runReview(): void {
    this.run(this.api.runReplenishment(), (result) => {
      this.toasts.success(`Revisión: ${result.notified} aviso(s) y ${result.requestLinesAdded} partida(s) en solicitudes automáticas.`);
      this.loadDepartments();
      this.reload();
    });
  }

  // ---- Existencia

  editLevels(row: DepartmentSupplyRow): void {
    this.levels = { minimumQuantity: row.minimumQuantity, reorderPoint: row.reorderPoint, targetQuantity: row.targetQuantity, location: row.location ?? '' };
    this.editing.set(row.officeSupplyId);
  }

  startAdd(): void {
    const supply = this.catalog().find((item) => item.id === this.addSupplyId);
    const id = this.selectedId();
    if (!supply || id === null) return;
    this.levels = { minimumQuantity: supply.minimumQuantity, reorderPoint: supply.minimumQuantity * 2, targetQuantity: supply.minimumQuantity * 3, location: '' };
    this.save(id, supply.id, `${supply.name} agregado al departamento.`);
    this.addSupplyId = null;
  }

  saveLevels(row: DepartmentSupplyRow): void {
    const id = this.selectedId();
    if (id === null) return;
    this.save(id, row.officeSupplyId, `Niveles de ${row.name} guardados.`);
  }

  consume(row: DepartmentSupplyRow): void {
    const id = this.selectedId();
    const quantity = Number(this.consumption[row.officeSupplyId]);
    if (id === null || !quantity) return;
    this.run(this.api.consume(id, row.officeSupplyId, quantity), (stock) => {
      delete this.consumption[row.officeSupplyId];
      this.stock.set(stock);
      const updated = stock.rows.find((item) => item.officeSupplyId === row.officeSupplyId);
      if (updated && updated.status !== 'Ok') this.toasts.warning(`${row.name}: ${updated.statusLabel.toLowerCase()}.`);
      else this.toasts.success(`Consumo de ${row.name} registrado.`);
    });
  }

  /** Partidas sugeridas que aún no están pedidas en solicitudes abiertas. */
  suggestedLines(rows: DepartmentSupplyRow[]): { officeSupplyId: number; quantity: number }[] {
    return rows
      .map((row) => ({ officeSupplyId: row.officeSupplyId, quantity: Math.round((row.suggestedQuantity - row.pendingInRequests) * 1000) / 1000 }))
      .filter((line) => line.quantity > 0);
  }

  requestSuggested(rows: DepartmentSupplyRow[]): void {
    const id = this.selectedId();
    const lines = this.suggestedLines(rows);
    if (id === null || lines.length === 0) return;
    this.run(this.api.createRequest(id, lines), (created) => {
      this.toasts.success(`Solicitud ${created.folio} enviada a la sucursal.`);
      this.reload();
    });
  }

  // ---- Solicitudes

  fulfill(request: SupplyRequest): void {
    this.run(this.api.fulfill(request.id), (updated) => {
      if (updated.status === 'Fulfilled') this.toasts.success(`${updated.folio} surtida.`);
      else this.toasts.warning(`${updated.folio} surtida en parte: falta existencia general en la sucursal.`);
      this.reload();
    });
  }

  decide(request: SupplyRequest, action: 'approve' | 'reject' | 'cancel'): void {
    if (action === 'approve') {
      this.run(this.api.decide(request.id, 'approve'), () => { this.toasts.success(`${request.folio} aprobada.`); this.reload(); });
      return;
    }

    this.decisionAction = action;
    this.decisionNotes = '';
    this.decisionFor.set(request);
  }

  confirmDecision(): void {
    const request = this.decisionFor();
    if (!request) return;
    this.run(this.api.decide(request.id, this.decisionAction, this.decisionNotes.trim()), (updated) => {
      this.toasts.success(`${updated.folio}: ${updated.statusLabel.toLowerCase()}.`);
      this.decisionFor.set(null);
      this.reload();
    });
  }

  private save(departmentId: number, officeSupplyId: number, message: string): void {
    this.run(this.api.saveLevels(departmentId, {
      officeSupplyId, minimumQuantity: Number(this.levels.minimumQuantity) || 0, reorderPoint: Number(this.levels.reorderPoint) || 0,
      targetQuantity: Number(this.levels.targetQuantity) || 0, location: this.levels.location.trim() || null,
    }), (stock) => {
      this.toasts.success(message);
      this.editing.set(null);
      this.stock.set(stock);
    });
  }

  private run<T>(request: Observable<T>, next: (value: T) => void): void {
    this.busy.set(true);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (value) => { this.busy.set(false); next(value); },
      error: (error: unknown) => { this.busy.set(false); this.toasts.error(toAppError(error).message); },
    });
  }
}
