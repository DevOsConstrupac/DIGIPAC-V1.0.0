import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, DestroyRef, OnInit, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Observable } from 'rxjs';
import { toAppError } from '../../../core/errors/app-error';
import { MaterialHold, MaterialHoldList, MaterialHoldStatus, MaterialHoldsService } from '../../../core/services/holds';
import { ToastService } from '../../../core/services/toast';

const BADGES: Record<MaterialHoldStatus, string> = {
  Pending: 'badge--warning', Held: 'badge--info', ReadyForReview: 'badge--accent', Verified: 'badge--success',
  Delivered: 'badge--muted', Released: 'badge--muted', Transferred: 'badge--muted',
};

/**
 * Apartado físico de material: separar en una ubicación/zona, marcar «Listo para revisión o conteo de material» y
 * registrar el conteo. Las cantidades y cierres vienen del kárdex (venta, entrega, cancelación, traspaso).
 */
@Component({
  selector: 'app-material-holds-panel',
  imports: [FormsModule, DatePipe, DecimalPipe],
  template: `
<section class="table-card holds">
  <div class="summary" role="group" aria-label="Apartados abiertos por estatus">
    @for (s of list()?.summary ?? []; track s.status) {
      <button type="button" class="chip" [class.chip--on]="status === s.status" (click)="toggleStatus(s.status)" [attr.aria-pressed]="status === s.status">
        <strong>{{ s.count }}</strong> {{ s.label }} <small>{{ s.quantity | number: '1.0-3' }}</small>
      </button>
    }
  </div>

  <form class="toolbar" (ngSubmit)="load()" aria-label="Filtros de apartados">
    <label class="field field--grow"><span>Buscar folio o ubicación</span>
      <input name="search" [(ngModel)]="search" maxlength="100" placeholder="MER-VENTA-000123 · Andén 2" /></label>
    <label class="check"><input type="checkbox" name="closed" [(ngModel)]="includeClosed" (ngModelChange)="load()" /> Incluir cerrados</label>
    <button type="submit" class="btn" [disabled]="busy()">Buscar</button>
  </form>

  <div class="table-wrap">
    <table class="data-table" aria-label="Apartados de material">
      <thead><tr>
        <th scope="col">Apartado</th><th scope="col">Documento</th><th scope="col">Material</th><th scope="col" class="num">Cantidad</th>
        <th scope="col">Ubicación · responsable</th><th scope="col">Estatus</th><th scope="col">Acción</th>
      </tr></thead>
      <tbody>
        @for (h of list()?.items ?? []; track h.id) {
          <tr>
            <td class="mono">{{ h.folio }}<small>{{ h.warehouseName }}</small></td>
            <td class="mono">{{ h.documentFolio ?? ('Pedido #' + h.deliveryOrderId) }}
              @if (h.source === 'Transfer') { <small>Para traspaso {{ h.transferFolio ?? '' }}</small> }</td>
            <td>{{ h.materialKey }} · {{ h.materialDescription }}</td>
            <td class="num">{{ h.quantity | number: '1.0-3' }} {{ h.unitOfMeasure }}
              @if (h.countedQuantity !== null && h.countedQuantity !== h.quantity) { <small class="warn">Contado {{ h.countedQuantity | number: '1.0-3' }}</small> }</td>
            <td>{{ h.location ?? '—' }}<small>{{ h.responsibleUserId ?? '' }}</small></td>
            <td><span [class]="'badge ' + badge(h.status)">{{ h.statusLabel }}</span>
              <small>{{ (h.closedAtUtc ?? h.verifiedAtUtc ?? h.readyAtUtc ?? h.heldAtUtc ?? h.createdAtUtc) | date: 'dd/MM/yyyy HH:mm' }}</small></td>
            <td class="actions"><div class="cell-actions">
              @if (canWrite()) {
                @if (h.availableActions.includes('place') || h.availableActions.includes('relocate')) {
                  <input class="location" [name]="'loc-' + h.id" [(ngModel)]="locations[h.id]" maxlength="150"
                         [placeholder]="h.location ?? 'Ubicación / zona'" [attr.aria-label]="'Ubicación de ' + h.folio" />
                  <button type="button" class="btn btn--sm" [disabled]="busy() || !(locations[h.id] ?? '').trim()"
                          (click)="h.availableActions.includes('place') ? place(h) : relocate(h)">
                    {{ h.availableActions.includes('place') ? 'Apartar' : 'Reubicar' }}</button>
                }
                @if (h.availableActions.includes('ready')) {
                  <button type="button" class="btn btn--sm btn--primary" [disabled]="busy()" (click)="ready(h)">Listo para revisión</button>
                }
                @if (h.availableActions.includes('verify')) {
                  <input class="count" type="number" min="0" step="0.001" [name]="'count-' + h.id" [(ngModel)]="counts[h.id]"
                         [placeholder]="'' + h.quantity" [attr.aria-label]="'Cantidad contada de ' + h.folio" />
                  <button type="button" class="btn btn--sm btn--primary" [disabled]="busy() || counts[h.id] === null || counts[h.id] === undefined"
                          (click)="verify(h)">Registrar conteo</button>
                }
              }
              <button type="button" class="btn btn--sm btn--ghost" (click)="toggleHistory(h)" [attr.aria-expanded]="history()?.id === h.id">Historial</button>
            </div></td>
          </tr>
          @if (history()?.id === h.id) {
            <tr class="history"><td colspan="7">
              <ol>
                @for (e of history()?.events ?? []; track e.id) {
                  <li>{{ e.createdAtUtc | date: 'dd/MM/yyyy HH:mm' }} · <strong>{{ e.toStatusLabel }}</strong> · {{ e.quantity | number: '1.0-3' }}
                    @if (e.location) { · {{ e.location }} } · {{ e.userId }} @if (e.notes) { — {{ e.notes }} }</li>
                }
              </ol>
            </td></tr>
          }
        } @empty { <tr><td colspan="7" class="empty-row">Sin apartados con ese filtro.</td></tr> }
      </tbody>
    </table>
  </div>
</section>`,
  styles: `
    .holds { display: grid; gap: 12px; }
    .summary { display: flex; flex-wrap: wrap; gap: 8px; }
    .chip { border: 1px solid var(--border, #d0d5dd); border-radius: 999px; padding: 4px 12px; background: transparent; cursor: pointer; }
    .chip--on { background: var(--primary-soft, #e8f0fe); border-color: var(--primary, #1a56db); }
    .chip small { color: var(--text-subtle); margin-left: 4px; }
    .check { display: inline-flex; align-items: center; gap: 6px; }
    .field--grow { flex: 1 1 280px; }
    td small { display: block; color: var(--text-subtle); }
    td small.warn { color: var(--danger, #b42318); }
    .mono { font-family: var(--font-mono, monospace); white-space: nowrap; }
    .actions { display: flex; flex-wrap: wrap; gap: 6px; align-items: center; }
    .actions .location { width: 160px; }
    .actions .count { width: 90px; }
    .history ol { margin: 0; padding-left: 20px; display: grid; gap: 2px; }
  `,
})
export class MaterialHoldsPanel implements OnInit {
  private readonly api = inject(MaterialHoldsService);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  readonly canWrite = input(false);
  readonly list = signal<MaterialHoldList | null>(null);
  readonly history = signal<MaterialHold | null>(null);
  readonly busy = signal(false);
  status: MaterialHoldStatus | null = null;
  search = '';
  includeClosed = false;
  locations: Record<number, string | undefined> = {};
  counts: Record<number, number | null> = {};

  ngOnInit(): void { this.load(); }

  load(): void {
    this.run(this.api.list({ status: this.status, search: this.search, openOnly: !this.includeClosed }), (list) => this.list.set(list));
  }

  toggleStatus(status: MaterialHoldStatus): void {
    this.status = this.status === status ? null : status;
    this.load();
  }

  badge(status: MaterialHoldStatus): string { return BADGES[status]; }

  place(hold: MaterialHold): void {
    const location = (this.locations[hold.id] ?? '').trim();
    this.act(this.api.place(hold.id, location), `${hold.folio} apartado en ${location}.`);
  }

  relocate(hold: MaterialHold): void {
    this.act(this.api.relocate(hold.id, (this.locations[hold.id] ?? '').trim()), `${hold.folio} reubicado.`);
  }

  ready(hold: MaterialHold): void {
    this.act(this.api.ready(hold.id), `${hold.folio} listo para revisión o conteo de material.`);
  }

  verify(hold: MaterialHold): void {
    const counted = Number(this.counts[hold.id]);
    this.run(this.api.verify(hold.id, counted), (updated) => {
      if (updated.status === 'Verified') this.toasts.success(`${hold.folio} verificado: conteo conforme.`);
      else this.toasts.warning(`${hold.folio}: conteo con diferencia (${counted} de ${hold.quantity}). Regresó a «Apartado» para corregir.`);
      this.afterChange(updated);
    });
  }

  toggleHistory(hold: MaterialHold): void {
    if (this.history()?.id === hold.id) {
      this.history.set(null);
      return;
    }
    this.run(this.api.get(hold.id), (detail) => this.history.set(detail));
  }

  private act(request: Observable<MaterialHold>, message: string): void {
    this.run(request, (updated) => {
      this.toasts.success(message);
      this.afterChange(updated);
    });
  }

  private afterChange(updated: MaterialHold): void {
    delete this.locations[updated.id];
    delete this.counts[updated.id];
    if (this.history()?.id === updated.id) this.history.set(updated);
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
