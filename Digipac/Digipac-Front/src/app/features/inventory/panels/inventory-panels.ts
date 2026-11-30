import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import { Component, DestroyRef, OnInit, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Observable } from 'rxjs';
import { toAppError } from '../../../core/errors/app-error';
import { saveFile } from '../../../core/services/accounting';
import { BulkDeleteResult, CommercialService, InventoryAudit, InventoryTraceMovement, OfficeSupply } from '../../../core/services/commercial';
import { ToastService } from '../../../core/services/toast';

/** Palabra que la API exige para la baja definitiva (MaterialBulkService.ConfirmationWord). */
export const BULK_DELETE_WORD = 'ELIMINAR';

function runWith<T>(destroyRef: DestroyRef, toasts: ToastService, busy: { set(value: boolean): void }, request: Observable<T>, next: (value: T) => void): void {
  busy.set(true);
  request.pipe(takeUntilDestroyed(destroyRef)).subscribe({
    next: (value) => { busy.set(false); next(value); },
    error: (error: unknown) => { busy.set(false); toasts.error(toAppError(error).message); },
  });
}

/** Baja masiva segura: primero vista previa; la baja exige escribir ELIMINAR. Con existencia se bloquea; con historial se retira. */
@Component({
  selector: 'app-bulk-delete-dialog',
  imports: [FormsModule],
  template: `
<div class="backdrop" role="presentation" (click)="closed.emit()"></div>
<section class="dialog card" role="dialog" aria-modal="true" aria-labelledby="bulk-title">
  <h2 id="bulk-title">Baja masiva del catálogo</h2>
  <p class="muted">
    Los materiales con existencia o apartados se bloquean. Los que tienen ventas, compras o kárdex se retiran (inactivos y obsoletos) para
    conservar la trazabilidad; solo los que nunca se usaron se eliminan. Úsalo antes de reemplazar el catálogo con una carga masiva.
  </p>
  <div class="segmented" role="radiogroup" aria-label="Alcance">
    <label class="segmented__option" [class.segmented__option--on]="scope === 'selected'">
      <input type="radio" name="scope" value="selected" [(ngModel)]="scope" (ngModelChange)="preview.set(null)" [disabled]="selectedIds().length === 0" />
      Seleccionados ({{ selectedIds().length }})</label>
    <label class="segmented__option" [class.segmented__option--on]="scope === 'group'">
      <input type="radio" name="scope" value="group" [(ngModel)]="scope" (ngModelChange)="preview.set(null)" /> Por grupo</label>
    <label class="segmented__option" [class.segmented__option--on]="scope === 'all'">
      <input type="radio" name="scope" value="all" [(ngModel)]="scope" (ngModelChange)="preview.set(null)" /> Todo el catálogo</label>
  </div>
  @if (scope === 'group') {
    <label class="field"><span>Grupo</span><input name="group" [(ngModel)]="group" (ngModelChange)="preview.set(null)" maxlength="100" /></label>
  }
  <button type="button" class="btn" (click)="run(true)" [disabled]="busy()">Vista previa</button>

  @if (preview(); as p) {
    <div class="alert" [class.alert--success]="!p.dryRun" [class.alert--warning]="p.dryRun" role="status">
      {{ p.dryRun ? 'Vista previa' : 'Resultado' }}: {{ p.requested }} materiales · {{ p.deleted }} se eliminan · {{ p.deactivated }} se retiran ·
      {{ p.blocked }} bloqueados
      @for (item of p.blockedItems.slice(0, 8); track item.materialId) { <div>{{ item.sourceKey }}: {{ item.reason }}</div> }
      @if (p.blockedItems.length > 8) { <div>… y {{ p.blockedItems.length - 8 }} más</div> }
    </div>
    @if (p.dryRun && (p.deleted + p.deactivated) > 0) {
      <label class="field"><span>Escribe {{ word }} para confirmar</span>
        <input name="confirmation" [(ngModel)]="confirmation" autocomplete="off" /></label>
      <button type="button" class="btn btn--danger" (click)="run(false)" [disabled]="busy() || confirmation.trim().toUpperCase() !== word">Dar de baja</button>
    }
  }
  <button type="button" class="btn btn--ghost" (click)="closed.emit()">Cerrar</button>
</section>`,
  styles: `
    .backdrop { position: fixed; inset: 0; z-index: 40; background: rgb(0 0 0 / 45%); }
    .dialog { position: fixed; z-index: 41; inset: 50% auto auto 50%; transform: translate(-50%, -50%); display: grid; gap: 12px;
      width: min(560px, calc(100vw - 32px)); max-height: calc(100vh - 32px); overflow: auto; }
    .dialog h2 { margin: 0; }
  `,
})
export class BulkDeleteDialog {
  private readonly commercial = inject(CommercialService);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  readonly selectedIds = input<number[]>([]);
  readonly closed = output<void>();
  readonly done = output<BulkDeleteResult>();
  readonly preview = signal<BulkDeleteResult | null>(null);
  readonly busy = signal(false);
  readonly word = BULK_DELETE_WORD;
  scope: 'selected' | 'group' | 'all' = 'group';
  group = '';
  confirmation = '';

  run(dryRun: boolean): void {
    if (this.scope === 'group' && !this.group.trim()) {
      this.toasts.warning('Indica el grupo a dar de baja.');
      return;
    }
    const request = {
      materialIds: this.scope === 'selected' ? this.selectedIds() : [],
      group: this.scope === 'group' ? this.group.trim() : null,
      allMaterials: this.scope === 'all',
      confirmation: dryRun ? null : this.confirmation.trim(),
      dryRun,
    };
    runWith(this.destroyRef, this.toasts, this.busy, this.commercial.bulkDeleteMaterials(request), (result) => {
      this.preview.set(result);
      if (!dryRun) {
        this.confirmation = '';
        this.toasts.success(`Baja masiva: ${result.deleted} eliminados, ${result.deactivated} retirados, ${result.blocked} bloqueados.`);
        this.done.emit(result);
      }
    });
  }
}

/** Auditoría de inventario: trazabilidad (último movimiento y usuario), estatus y hallazgos por almacén. */
@Component({
  selector: 'app-inventory-audit-panel',
  imports: [FormsModule, DatePipe, DecimalPipe, CurrencyPipe],
  template: `
<section class="table-card audit">
  <form class="toolbar" (ngSubmit)="load()" aria-label="Filtros de auditoría">
    <label class="field"><span>Almacén</span><input type="number" min="1" name="warehouse" [(ngModel)]="warehouseId" placeholder="Todos" /></label>
    <label class="field"><span>Desde</span><input type="date" name="from" [(ngModel)]="from" /></label>
    <label class="field"><span>Hasta</span><input type="date" name="to" [(ngModel)]="to" /></label>
    <label class="check"><input type="checkbox" name="onlyFindings" [(ngModel)]="onlyFindings" /> Solo con hallazgos</label>
    <button type="submit" class="btn btn--primary" [disabled]="busy()">Auditar</button>
    <button type="button" class="btn" (click)="export()" [disabled]="busy()">Exportar Excel</button>
  </form>
  <form class="toolbar trace" (ngSubmit)="trace()" aria-label="Trazabilidad por folio">
    <label class="field field--grow"><span>Trazabilidad por folio</span>
      <input name="traceFolio" [(ngModel)]="traceFolio" maxlength="100" autocomplete="off" class="upper"
             placeholder="MER-VENTA-000123 · MER-TR-000045 · MER-OC-000010 · MER-MOV-000981" /></label>
    <button type="submit" class="btn" [disabled]="busy() || traceFolio.trim().length < 3">Rastrear</button>
  </form>
  @if (traced(); as rows) {
    <div class="table-wrap">
      <table class="data-table" aria-label="Movimientos del folio">
        <thead><tr>
          <th scope="col">Movimiento</th><th scope="col">Documento</th><th scope="col">Tipo</th><th scope="col" class="num">Material</th>
          <th scope="col" class="num">Cantidad</th><th scope="col" class="num">Saldo</th><th scope="col">Fecha · usuario</th>
        </tr></thead>
        <tbody>
          @for (m of rows; track m.id) {
            <tr>
              <td class="mono">{{ m.folio }}</td>
              <td class="mono">{{ m.documentFolio ?? '—' }}</td>
              <td>{{ m.movementType }}@if (m.notes) { <small>{{ m.notes }}</small> }</td>
              <td class="num">#{{ m.materialId }}</td>
              <td class="num">{{ m.quantity | number: '1.0-3' }}</td>
              <td class="num">{{ m.previousBalance | number: '1.0-3' }} → {{ m.newBalance | number: '1.0-3' }}</td>
              <td>{{ m.createdAtUtc | date: 'dd/MM/yyyy HH:mm' }}<small>{{ m.userId }}</small></td>
            </tr>
          } @empty { <tr><td colspan="7" class="empty-row">Sin movimientos de kárdex para ese folio en tus sucursales.</td></tr> }
        </tbody>
      </table>
    </div>
  }
  @if (audit(); as a) {
    <p class="muted">{{ a.items }} partidas · {{ a.itemsWithFindings }} con hallazgos · valor {{ a.totalValue | currency: 'MXN' }} ·
      periodo {{ a.from.slice(0, 10) }} a {{ a.to.slice(0, 10) }}</p>
    <div class="table-wrap">
      <table class="data-table">
        <thead><tr>
          <th scope="col">Material</th><th scope="col">Almacén</th><th scope="col" class="num">Existencia</th><th scope="col" class="num">Apartado</th>
          <th scope="col" class="num">Kárdex</th><th scope="col" class="num">Entradas / salidas</th><th scope="col">Último movimiento</th><th scope="col">Estatus</th>
        </tr></thead>
        <tbody>
          @for (row of a.rows; track row.warehouseId + '-' + row.materialId) {
            <tr>
              <td>{{ row.sourceKey }} · {{ row.description }}</td>
              <td>{{ row.warehouseName }}</td>
              <td class="num">{{ row.onHand | number: '1.0-3' }}</td>
              <td class="num">{{ row.reserved | number: '1.0-3' }}</td>
              <td class="num">{{ row.ledgerBalance === null ? '—' : (row.ledgerBalance | number: '1.0-3') }}</td>
              <td class="num">{{ row.entriesInPeriod | number: '1.0-3' }} / {{ row.exitsInPeriod | number: '1.0-3' }}</td>
              <td>@if (row.lastMovementAtUtc) { {{ row.lastMovementAtUtc | date: 'dd/MM/yyyy HH:mm' }}<small>{{ row.lastMovementType }} · {{ row.lastMovementUserId }}</small> } @else { — }</td>
              <td>
                @for (finding of row.findings; track finding) { <span class="badge badge--warning">{{ finding }}</span> }
                @if (row.findings.length === 0) { <span class="badge badge--success">Correcto</span> }
              </td>
            </tr>
          } @empty { <tr><td colspan="8" class="empty-row">Sin partidas para auditar.</td></tr> }
        </tbody>
      </table>
    </div>
  }
</section>`,
  styles: `
    .audit { display: grid; gap: 12px; }
    .check { display: inline-flex; align-items: center; gap: 6px; }
    td small { display: block; color: var(--text-subtle); }
    .badge { margin: 0 4px 4px 0; }
    .trace .field--grow { flex: 1 1 320px; }
    .mono { font-family: var(--font-mono, monospace); white-space: nowrap; }
    .upper { text-transform: uppercase; }
  `,
})
export class InventoryAuditPanel implements OnInit {
  private readonly commercial = inject(CommercialService);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);
  readonly audit = signal<InventoryAudit | null>(null);
  readonly busy = signal(false);
  warehouseId: number | null = null;
  from = '';
  to = '';
  onlyFindings = true;
  traceFolio = '';
  readonly traced = signal<InventoryTraceMovement[] | null>(null);

  ngOnInit(): void { this.load(); }

  trace(): void {
    const folio = this.traceFolio.trim().toUpperCase();
    if (folio.length < 3) return;
    runWith(this.destroyRef, this.toasts, this.busy, this.commercial.traceFolio(folio), (rows) => this.traced.set(rows));
  }

  private filter() {
    return { warehouseId: this.warehouseId || null, from: this.from || undefined, to: this.to || undefined, onlyFindings: this.onlyFindings };
  }

  load(): void { runWith(this.destroyRef, this.toasts, this.busy, this.commercial.inventoryAudit(this.filter()), (audit) => this.audit.set(audit)); }

  export(): void { runWith(this.destroyRef, this.toasts, this.busy, this.commercial.exportInventoryAudit(this.filter()), (file) => saveFile(file)); }
}

/** Inventario de insumos internos de oficina (papelería, limpieza, consumibles): entradas, salidas por área y ajustes. */
@Component({
  selector: 'app-office-supplies-panel',
  imports: [FormsModule, DecimalPipe, DatePipe],
  template: `
<section class="table-card supplies">
  <form class="toolbar" (ngSubmit)="load()" aria-label="Buscar insumos">
    <label class="field field--grow"><span>Insumo</span><input name="search" [(ngModel)]="search" /></label>
    <button type="submit" class="btn">Buscar</button>
    @if (canWrite()) { <button type="button" class="btn btn--primary" (click)="edit(null)">Nuevo insumo</button> }
  </form>

  @if (draft) {
    <form class="toolbar draft" (ngSubmit)="save()" aria-label="Insumo de oficina">
      <label class="field"><span>Clave</span><input name="code" [(ngModel)]="draft.code" required maxlength="40" /></label>
      <label class="field field--grow"><span>Nombre</span><input name="name" [(ngModel)]="draft.name" required maxlength="200" /></label>
      <label class="field"><span>Categoría</span><input name="category" [(ngModel)]="draft.category" maxlength="60" /></label>
      <label class="field"><span>Unidad</span><input name="unit" [(ngModel)]="draft.unitOfMeasure" maxlength="20" /></label>
      <label class="field"><span>Mínimo</span><input type="number" min="0" name="min" class="num" [(ngModel)]="draft.minimumQuantity" /></label>
      <label class="field"><span>Ubicación</span><input name="location" [(ngModel)]="draft.location" maxlength="100" /></label>
      <button type="submit" class="btn btn--primary" [disabled]="busy()">Guardar</button>
      <button type="button" class="btn btn--ghost" (click)="draft = null">Cancelar</button>
    </form>
  }

  <div class="table-wrap">
    <table class="data-table">
      <thead><tr>
        <th scope="col">Insumo</th><th scope="col">Categoría</th><th scope="col" class="num">Existencia</th><th scope="col" class="num">Mínimo</th>
        <th scope="col">Actualizado</th>@if (canWrite()) { <th scope="col">Movimiento</th> }
      </tr></thead>
      <tbody>
        @for (item of supplies(); track item.id) {
          <tr>
            <td>{{ item.code }} · {{ item.name }}<small>{{ item.location ?? '' }}</small></td>
            <td>{{ item.category }}</td>
            <td class="num"><span [class.text-danger]="item.isLow">{{ item.quantity | number: '1.0-3' }} {{ item.unitOfMeasure }}</span>
              @if (item.isLow) { <span class="badge badge--danger">Bajo mínimo</span> }</td>
            <td class="num">{{ item.minimumQuantity | number: '1.0-3' }}</td>
            <td>{{ item.updatedAtUtc | date: 'dd/MM/yyyy' }}</td>
            @if (canWrite()) {
              <td class="move">
                <select [name]="'type' + item.id" [(ngModel)]="moves[item.id].type" aria-label="Tipo de movimiento">
                  <option value="Entry">Entrada</option><option value="Issue">Salida a área</option><option value="Adjustment">Ajuste (conteo)</option>
                </select>
                <input type="number" min="0" class="num" [name]="'qty' + item.id" [(ngModel)]="moves[item.id].quantity" aria-label="Cantidad" />
                @if (moves[item.id].type === 'Issue') { <input [name]="'area' + item.id" [(ngModel)]="moves[item.id].area" placeholder="Área" maxlength="100" aria-label="Área" /> }
                <button type="button" class="btn btn--sm" (click)="move(item)" [disabled]="busy()">Aplicar</button>
                <button type="button" class="btn btn--ghost btn--sm" (click)="edit(item)">Editar</button>
              </td>
            }
          </tr>
        } @empty { <tr><td colspan="6" class="empty-row">Sin insumos registrados.</td></tr> }
      </tbody>
    </table>
  </div>
</section>`,
  styles: `
    .supplies { display: grid; gap: 12px; }
    .draft { padding: 12px; border: 1px dashed var(--border); border-radius: var(--radius, 8px); }
    td small { display: block; color: var(--text-subtle); }
    .move { display: flex; flex-wrap: wrap; gap: 6px; align-items: center; }
    .move input { width: 90px; }
  `,
})
export class OfficeSuppliesPanel implements OnInit {
  private readonly commercial = inject(CommercialService);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);
  readonly canWrite = input(false);
  readonly supplies = signal<OfficeSupply[]>([]);
  readonly busy = signal(false);
  search = '';
  draft: (Omit<Partial<OfficeSupply>, 'id'> & { id: number | null }) | null = null;
  moves: Record<number, { type: 'Entry' | 'Issue' | 'Adjustment'; quantity: number | null; area: string }> = {};

  ngOnInit(): void { this.load(); }

  load(): void {
    runWith(this.destroyRef, this.toasts, this.busy, this.commercial.officeSupplies(this.search), (items) => {
      for (const item of items) this.moves[item.id] ??= { type: 'Entry', quantity: null, area: '' };
      this.supplies.set(items);
    });
  }

  edit(item: OfficeSupply | null): void {
    this.draft = item
      ? { ...item }
      : { id: null, code: '', name: '', category: 'Papelería', unitOfMeasure: 'PZA', minimumQuantity: 0, location: null, isActive: true };
  }

  save(): void {
    const draft = this.draft;
    if (!draft) return;
    const { id, ...body } = draft;
    runWith(this.destroyRef, this.toasts, this.busy, this.commercial.saveOfficeSupply(body, id), (saved) => {
      this.toasts.success(`Insumo ${saved.code} guardado.`);
      this.draft = null;
      this.load();
    });
  }

  move(item: OfficeSupply): void {
    const move = this.moves[item.id];
    if (move.quantity === null || move.quantity < 0 || (move.type !== 'Adjustment' && move.quantity === 0)) {
      this.toasts.warning('Indica la cantidad.');
      return;
    }
    runWith(this.destroyRef, this.toasts, this.busy,
      this.commercial.moveOfficeSupply(item.id, move.type, move.quantity, move.area.trim() || null, null), (updated) => {
        this.supplies.update((items) => items.map((current) => (current.id === updated.id ? updated : current)));
        this.moves[item.id] = { type: 'Entry', quantity: null, area: '' };
        this.toasts.success(`${updated.name}: existencia ${updated.quantity}.`);
      });
  }
}
