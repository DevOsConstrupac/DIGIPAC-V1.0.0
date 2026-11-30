import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, DestroyRef, OnInit, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Observable } from 'rxjs';
import { toAppError } from '../../../core/errors/app-error';
import { WarehouseStock } from '../../../core/models/inventory.model';
import {
  WarehouseTransfer,
  WarehouseTransferKind,
  WarehouseTransferStatus,
  warehouseTransferStatusLabels,
} from '../../../core/models/purchases.model';
import { WarehouseSummary } from '../../../core/models/warehouses.model';
import { CommercialService, OfficeSupply } from '../../../core/services/commercial';
import { InventoryService } from '../../../core/services/inventory';
import { ToastService } from '../../../core/services/toast';
import { TransferFilter, TransfersService } from '../../../core/services/transfers';
import { WarehousesService } from '../../../core/services/warehouses';

interface DraftLine { itemId: number | null; quantity: number | null; }

/** Opción del selector de partidas: material (existencia disponible) o insumo (existencia del almacén origen). */
export interface TransferItemOption { id: number; label: string; unit: string; available: number; }

const STATUS_BADGES: Record<WarehouseTransferStatus, string> = {
  Requested: 'badge--warning', Approved: 'badge--info', InTransit: 'badge--accent', Received: 'badge--success', Cancelled: 'badge--muted',
};

/**
 * Traspasos entre almacenes/sucursales de mercancía e insumos: solicitar con validación de la existencia del origen,
 * aprobar, despachar (desde ese momento es inventario del destino en tránsito) y confirmar la entrada con lo que
 * realmente llegó; una diferencia se registra y levanta un hallazgo.
 */
@Component({
  selector: 'app-transfers-panel',
  imports: [FormsModule, DatePipe, DecimalPipe],
  template: `
<section class="table-card transfers">
  <form class="toolbar" (ngSubmit)="load()" aria-label="Filtros de traspasos">
    <label class="field"><span>Dirección</span>
      <select name="direction" [(ngModel)]="filter.direction" (ngModelChange)="load()">
        <option [ngValue]="null">Entrantes y salientes</option>
        <option ngValue="incoming">Por recibir en mis almacenes</option>
        <option ngValue="outgoing">Salen de mis almacenes</option>
      </select></label>
    <label class="field"><span>Tipo</span>
      <select name="kind" [(ngModel)]="filter.kind" (ngModelChange)="load()">
        <option [ngValue]="null">Mercancía e insumos</option>
        <option ngValue="Inventory">Mercancía</option>
        <option ngValue="OfficeSupply">Insumos de oficina</option>
      </select></label>
    <label class="field"><span>Estatus</span>
      <select name="status" [(ngModel)]="filter.status" (ngModelChange)="load()">
        <option [ngValue]="null">Todos</option>
        @for (s of statuses; track s) { <option [ngValue]="s">{{ statusLabels[s] }}</option> }
      </select></label>
    @if (canOperate()) {
      <button type="button" class="btn btn--primary" (click)="toggleCreate()">{{ creating() ? 'Cerrar' : 'Nuevo traspaso' }}</button>
    }
  </form>

  @if (creating()) {
    <form class="create card" (ngSubmit)="create()" aria-label="Nuevo traspaso">
      <div class="grid">
        <label class="field"><span>Tipo</span>
          <select name="newKind" [(ngModel)]="draftKind" (ngModelChange)="loadOptions()">
            <option ngValue="Inventory">Mercancía</option>
            <option ngValue="OfficeSupply">Insumos de oficina</option>
          </select></label>
        <label class="field"><span>Sale de</span>
          <select name="source" [(ngModel)]="draftSource" (ngModelChange)="loadOptions()">
            <option [ngValue]="null">Selecciona…</option>
            @for (w of warehouses(); track w.id) { <option [ngValue]="w.id">{{ w.folioPrefix ?? w.code }} · {{ w.name }}</option> }
          </select></label>
        <label class="field"><span>Llega a</span>
          <select name="destination" [(ngModel)]="draftDestination">
            <option [ngValue]="null">Selecciona…</option>
            @for (w of warehouses(); track w.id) {
              @if (w.id !== draftSource) { <option [ngValue]="w.id">{{ w.folioPrefix ?? w.code }} · {{ w.name }}</option> }
            }
          </select></label>
        <label class="field field--grow"><span>Notas</span><input name="notes" [(ngModel)]="draftNotes" maxlength="500" /></label>
      </div>

      @for (line of draftLines; track $index) {
        <div class="line">
          <select [name]="'item-' + $index" [(ngModel)]="line.itemId" [attr.aria-label]="'Partida ' + ($index + 1)">
            <option [ngValue]="null">{{ draftSource ? 'Selecciona ' + (draftKind === 'Inventory' ? 'material' : 'insumo') + '…' : 'Elige primero el origen' }}</option>
            @for (o of options(); track o.id) { <option [ngValue]="o.id">{{ o.label }} — disponible {{ o.available | number: '1.0-3' }} {{ o.unit }}</option> }
          </select>
          <input type="number" min="0.001" step="0.001" [name]="'qty-' + $index" [(ngModel)]="line.quantity" placeholder="Cantidad"
                 [attr.aria-label]="'Cantidad de la partida ' + ($index + 1)" />
          @if (lineProblem(line); as problem) { <small class="warn">{{ problem }}</small> }
          <button type="button" class="btn btn--sm btn--ghost" (click)="removeLine($index)" [disabled]="draftLines.length === 1">Quitar</button>
        </div>
      }
      <div class="actions">
        <button type="button" class="btn btn--sm" (click)="addLine()">Agregar partida</button>
        <button type="submit" class="btn btn--primary" [disabled]="busy() || !!draftProblem()">Solicitar traspaso</button>
        @if (draftProblem(); as problem) { <small class="warn">{{ problem }}</small> }
      </div>
    </form>
  }

  <div class="table-wrap">
    <table class="data-table data-table--fixed transfers-table" aria-label="Traspasos">
      <colgroup><col style="width: 11rem" /><col style="width: 7rem" /><col /><col style="width: 6.5rem" /><col style="width: 13rem" /><col style="width: 19rem" /></colgroup>
      <thead><tr>
        <th scope="col">Folio</th><th scope="col">Tipo</th><th scope="col">Origen → destino</th><th scope="col" class="num">Partidas</th>
        <th scope="col">Estatus</th><th scope="col">Acción</th>
      </tr></thead>
      <tbody>
        @for (t of transfers(); track t.id) {
          <tr>
            <td class="mono">{{ t.folio }}@if (t.deliveryOrderId) { <small>Pedido #{{ t.deliveryOrderId }}</small> }</td>
            <td>{{ t.kind === 'OfficeSupply' ? 'Insumos' : 'Mercancía' }}</td>
            <td>{{ t.sourceWarehouseName }} → {{ t.destinationWarehouseName }}</td>
            <td class="num">{{ t.lines.length }}</td>
            <td><span [class]="'badge ' + statusBadge(t.status)">{{ statusLabels[t.status] }}</span>
              @if (t.hasDiscrepancies) { <span class="badge badge--danger">Con diferencias</span> }
              <small>{{ (t.receivedAtUtc ?? t.shippedAtUtc ?? t.approvedAtUtc ?? t.createdAtUtc) | date: 'dd/MM/yyyy HH:mm' }}</small></td>
            <td class="actions"><div class="cell-actions">
              @if (canApprove() && has(t, 'approve')) { <button type="button" class="btn btn--sm" [disabled]="busy()" (click)="approve(t)">Aprobar</button> }
              @if (canOperate() && has(t, 'ship')) { <button type="button" class="btn btn--sm btn--primary" [disabled]="busy()" (click)="ship(t)">Despachar</button> }
              @if (canOperate() && has(t, 'receive')) { <button type="button" class="btn btn--sm btn--primary" [disabled]="busy()" (click)="openDetail(t, true)">Confirmar entrada</button> }
              @if (canApprove() && has(t, 'cancel')) { <button type="button" class="btn btn--sm btn--ghost" [disabled]="busy()" (click)="openDetail(t, false, true)">Cancelar</button> }
              <button type="button" class="btn btn--sm btn--ghost" (click)="openDetail(t)" [attr.aria-expanded]="detail()?.id === t.id">Detalle</button>
            </div></td>
          </tr>
          @if (detail()?.id === t.id) {
            @let d = detail()!;
            <tr class="detail"><td colspan="6">
              @if (d.notes) { <p class="muted">{{ d.notes }}</p> }
              <table class="data-table lines" aria-label="Partidas del traspaso">
                <thead><tr><th scope="col">Partida</th><th scope="col" class="num">Solicitado</th><th scope="col" class="num">Despachado</th>
                  <th scope="col" class="num">Recibido</th>@if (receiving()) { <th scope="col">Llegó</th> }</tr></thead>
                <tbody>
                  @for (l of d.lines; track l.id) {
                    <tr>
                      <td>{{ l.partNumber }} · {{ l.description }}@if (l.discrepancyNotes) { <small class="warn">{{ l.discrepancyNotes }}</small> }</td>
                      <td class="num">{{ l.quantity | number: '1.0-3' }}</td>
                      <td class="num">{{ l.shippedQuantity === null || l.shippedQuantity === undefined ? '—' : (l.shippedQuantity | number: '1.0-3') }}</td>
                      <td class="num">{{ l.receivedQuantity === null || l.receivedQuantity === undefined ? '—' : (l.receivedQuantity | number: '1.0-3') }}</td>
                      @if (receiving()) {
                        <td><div class="arrival">
                          <input type="number" min="0" step="0.001" [name]="'arrived-' + l.id" [(ngModel)]="arrived[l.id]"
                                 [attr.aria-label]="'Cantidad que llegó de ' + l.partNumber" />
                          @if (arrived[l.id] !== (l.shippedQuantity ?? l.quantity)) {
                            <input [name]="'arrival-notes-' + l.id" [(ngModel)]="arrivalNotes[l.id]" maxlength="500" placeholder="Motivo de la diferencia" />
                          }
                        </div></td>
                      }
                    </tr>
                  }
                </tbody>
              </table>
              @if (receiving()) {
                <div class="actions">
                  <input name="receiveNotes" [(ngModel)]="receiveNotes" maxlength="500" placeholder="Notas de recepción (opcional)" />
                  <button type="button" class="btn btn--primary" [disabled]="busy()" (click)="receive(d)">Confirmar entrada</button>
                  @if (pendingDifferences(d) > 0) { <small class="warn">{{ pendingDifferences(d) }} partida(s) con diferencia: se registrará lo que llegó y se levantará un hallazgo.</small> }
                </div>
              }
              @if (cancelling()) {
                <div class="actions">
                  <input name="cancelReason" [(ngModel)]="cancelReason" maxlength="500" placeholder="Motivo de la cancelación" />
                  <button type="button" class="btn btn--danger" [disabled]="busy() || cancelReason.trim().length < 5" (click)="cancel(d)">Cancelar traspaso</button>
                </div>
              }
              @if (d.findings?.length) {
                <h4>Hallazgos</h4>
                <ul class="findings">
                  @for (f of d.findings; track f.id) {
                    <li><span class="mono">{{ f.folio }}</span> · <span class="badge" [class.badge--danger]="f.severity === 'High'">{{ f.severity }}</span> {{ f.title }}</li>
                  }
                </ul>
              }
            </td></tr>
          }
        } @empty { <tr><td colspan="6" class="empty-row">Sin traspasos con ese filtro.</td></tr> }
      </tbody>
    </table>
  </div>
</section>`,
  styles: `
    .transfers { display: grid; gap: 12px; }
    .create { display: grid; gap: 10px; padding: 12px; }
    .grid { display: flex; flex-wrap: wrap; gap: 10px; }
    .field--grow { flex: 1 1 240px; }
    .line, .actions { display: flex; flex-wrap: wrap; gap: 8px; align-items: center; }
    .line select { flex: 1 1 320px; min-width: 0; }
    .line input[type=number] { width: 120px; }
    td small { display: block; color: var(--text-subtle); }
    .warn { color: var(--danger, #b42318); }
    .mono { font-family: var(--font-mono, monospace); white-space: nowrap; }
    .badge { margin-right: 4px; }
    .detail .lines { margin: 8px 0; }
    .arrival { display: grid; gap: 4px; }
    .arrival input[type=number] { width: 110px; }
    .findings { margin: 0; padding-left: 18px; }
  `,
})
export class TransfersPanel implements OnInit {
  private readonly api = inject(TransfersService);
  private readonly inventory = inject(InventoryService);
  private readonly commercial = inject(CommercialService);
  private readonly warehousesApi = inject(WarehousesService);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  readonly canOperate = input(false);
  readonly canApprove = input(false);

  readonly transfers = signal<WarehouseTransfer[]>([]);
  readonly warehouses = signal<WarehouseSummary[]>([]);
  readonly options = signal<TransferItemOption[]>([]);
  readonly detail = signal<WarehouseTransfer | null>(null);
  readonly receiving = signal(false);
  readonly cancelling = signal(false);
  readonly creating = signal(false);
  readonly busy = signal(false);

  readonly statusLabels = warehouseTransferStatusLabels;
  readonly statuses = Object.keys(warehouseTransferStatusLabels) as WarehouseTransferStatus[];
  filter: TransferFilter = { direction: null, kind: null, status: null };

  draftKind: WarehouseTransferKind = 'Inventory';
  draftSource: number | null = null;
  draftDestination: number | null = null;
  draftNotes = '';
  draftLines: DraftLine[] = [{ itemId: null, quantity: null }];

  arrived: Record<number, number | null> = {};
  arrivalNotes: Record<number, string | undefined> = {};
  receiveNotes = '';
  cancelReason = '';

  ngOnInit(): void {
    this.load();
    this.warehousesApi.getAll().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ next: (list) => this.warehouses.set(list), error: () => {} });
  }

  load(): void { this.run(this.api.getAll(this.filter), (list) => this.transfers.set(list)); }

  statusBadge(status: WarehouseTransferStatus): string { return STATUS_BADGES[status]; }

  has(transfer: WarehouseTransfer, action: string): boolean { return (transfer.availableActions ?? []).includes(action as never); }

  // ---- Alta

  toggleCreate(): void {
    this.creating.update((open) => !open);
    if (this.creating()) this.resetDraft();
  }

  loadOptions(): void {
    this.options.set([]);
    this.draftLines = this.draftLines.map(() => ({ itemId: null, quantity: null }));
    const source = this.draftSource;
    if (!source) return;
    if (this.draftDestination === source) this.draftDestination = null;

    if (this.draftKind === 'Inventory') {
      this.run(this.inventory.getStocks(source), (stocks: WarehouseStock[]) => this.options.set(stocks
        .filter((stock) => stock.availableQuantity > 0)
        .map((stock) => ({ id: stock.materialId, label: stock.materialDescription, unit: stock.unitOfMeasure, available: stock.availableQuantity }))));
    } else {
      this.run(this.commercial.officeSupplies('', source), (supplies: OfficeSupply[]) => this.options.set(supplies
        .filter((supply) => supply.isActive && supply.quantity > 0)
        .map((supply) => ({ id: supply.id, label: `${supply.code} · ${supply.name}`, unit: supply.unitOfMeasure, available: supply.quantity }))));
    }
  }

  addLine(): void { this.draftLines = [...this.draftLines, { itemId: null, quantity: null }]; }

  removeLine(index: number): void { this.draftLines = this.draftLines.filter((_, i) => i !== index); }

  /** Validación previa contra la existencia del origen (la API vuelve a validar al solicitar, aprobar y despachar). */
  lineProblem(line: DraftLine): string | null {
    if (line.itemId === null || !line.quantity) return null;
    const option = this.options().find((item) => item.id === line.itemId);
    const requested = this.draftLines.filter((item) => item.itemId === line.itemId).reduce((sum, item) => sum + (Number(item.quantity) || 0), 0);
    return option && requested > option.available ? `Solo hay ${option.available} ${option.unit} disponibles en el origen.` : null;
  }

  draftProblem(): string | null {
    if (!this.draftSource || !this.draftDestination) return 'Elige origen y destino.';
    if (this.draftSource === this.draftDestination) return 'El origen y el destino deben ser distintos.';
    const lines = this.draftLines.filter((line) => line.itemId !== null && (line.quantity ?? 0) > 0);
    if (lines.length === 0) return 'Agrega al menos una partida con cantidad.';
    return this.draftLines.some((line) => this.lineProblem(line)) ? 'Hay partidas que superan la existencia disponible.' : null;
  }

  create(): void {
    if (this.draftProblem()) return;
    const lines = this.draftLines.filter((line) => line.itemId !== null && (line.quantity ?? 0) > 0).map((line) =>
      this.draftKind === 'Inventory'
        ? { materialId: line.itemId, quantity: Number(line.quantity) }
        : { officeSupplyId: line.itemId, quantity: Number(line.quantity) });
    this.run(this.api.create({
      kind: this.draftKind, sourceWarehouseId: this.draftSource!, destinationWarehouseId: this.draftDestination!,
      notes: this.draftNotes.trim() || null, lines,
    }), (created) => {
      this.toasts.success(`Traspaso ${created.folio} solicitado. El almacén origen debe aprobarlo y despacharlo.`);
      this.creating.set(false);
      this.load();
    });
  }

  // ---- Flujo

  approve(transfer: WarehouseTransfer): void { this.act(this.api.approve(transfer.id), `Traspaso ${transfer.folio} aprobado.`); }

  ship(transfer: WarehouseTransfer): void {
    this.act(this.api.ship(transfer.id), `Traspaso ${transfer.folio} despachado: ya es inventario del destino en tránsito.`);
  }

  openDetail(transfer: WarehouseTransfer, receive = false, cancel = false): void {
    if (this.detail()?.id === transfer.id && !receive && !cancel) {
      this.detail.set(null);
      return;
    }

    this.run(this.api.getById(transfer.id), (full) => {
      this.detail.set(full);
      this.receiving.set(receive && (full.availableActions ?? []).includes('receive'));
      this.cancelling.set(cancel && (full.availableActions ?? []).includes('cancel'));
      this.arrived = Object.fromEntries(full.lines.map((line) => [line.id, line.shippedQuantity ?? line.quantity]));
      this.arrivalNotes = {};
      this.receiveNotes = '';
      this.cancelReason = '';
    });
  }

  pendingDifferences(transfer: WarehouseTransfer): number {
    return transfer.lines.filter((line) => Number(this.arrived[line.id]) !== (line.shippedQuantity ?? line.quantity)).length;
  }

  receive(transfer: WarehouseTransfer): void {
    const lines = transfer.lines.map((line) => ({
      lineId: line.id, receivedQuantity: Number(this.arrived[line.id] ?? 0), notes: this.arrivalNotes[line.id]?.trim() || null,
    }));
    this.run(this.api.receive(transfer.id, { notes: this.receiveNotes.trim() || null, lines }), (updated) => {
      if (updated.hasDiscrepancies) this.toasts.warning(`Entrada de ${updated.folio} registrada con diferencias: se levantó un hallazgo.`);
      else this.toasts.success(`Entrada de ${updated.folio} confirmada.`);
      this.afterChange(updated);
    });
  }

  cancel(transfer: WarehouseTransfer): void {
    this.act(this.api.cancel(transfer.id, this.cancelReason.trim()), `Traspaso ${transfer.folio} cancelado.`);
  }

  private resetDraft(): void {
    this.draftKind = 'Inventory';
    this.draftSource = null;
    this.draftDestination = null;
    this.draftNotes = '';
    this.draftLines = [{ itemId: null, quantity: null }];
    this.options.set([]);
  }

  private act(request: Observable<WarehouseTransfer>, message: string): void {
    this.run(request, (updated) => {
      this.toasts.success(message);
      this.afterChange(updated);
    });
  }

  private afterChange(updated: WarehouseTransfer): void {
    this.receiving.set(false);
    this.cancelling.set(false);
    if (this.detail()?.id === updated.id) this.detail.set(updated);
    this.load();
  }

  private run<T>(request: Observable<T>, next: (value: T) => void): void {
    this.busy.set(true);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (value) => { this.busy.set(false); next(value); },
      error: (error: unknown) => { this.busy.set(false); this.toasts.error(toAppError(error).message); },
    });
  }
}
