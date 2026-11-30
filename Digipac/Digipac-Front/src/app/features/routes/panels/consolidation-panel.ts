import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, DestroyRef, effect, inject, input, output, signal, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Observable } from 'rxjs';
import { toAppError } from '../../../core/errors/app-error';
import { RoutingZone } from '../../../core/models/routes.model';
import {
  Consolidation,
  ConsolidationStage,
  ConsolidationSuggestion,
  ConsolidationsService,
  SuggestedGroup,
} from '../../../core/services/consolidations';
import { ToastService } from '../../../core/services/toast';

const STAGE_BADGES: Record<ConsolidationStage, string> = {
  Open: 'badge--info', Loaded: 'badge--accent', InRoute: 'badge--warning', Closed: 'badge--success', Cancelled: 'badge--muted',
};

/**
 * Consolidación tipo Mercado Libre en Rutas: pedidos que van al mismo punto (misma dirección, mismo cliente o a pocos
 * metros) se unen en una sola parada que viaja completa en una unidad. Cada pedido conserva su folio y su estatus.
 */
@Component({
  selector: 'app-consolidation-panel',
  imports: [FormsModule, DatePipe, DecimalPipe],
  template: `
<section class="consolidation" aria-labelledby="consolidation-title">
  <div class="head">
    <div>
      <h3 id="consolidation-title">Consolidación de paradas</h3>
      <p class="description">Une en una sola parada los pedidos que se entregan en el mismo punto. Viajan juntos en la misma unidad y cada pedido conserva su folio.</p>
    </div>
    <div class="head__actions">
      @if (canWrite() && selectedOrderIds().length >= 2) {
        <button type="button" class="btn btn--sm" [disabled]="busy()" (click)="createFromSelection()">
          Consolidar {{ selectedOrderIds().length }} elegidos</button>
      }
      <button type="button" class="btn btn--sm btn--primary" [disabled]="busy() || !date()" (click)="analyze()">
        {{ busy() && !suggestion() ? 'Analizando…' : 'Analizar pendientes' }}</button>
    </div>
  </div>

  @if (suggestion(); as s) {
    <div class="kpis" role="status">
      <span><strong>{{ s.ordersConsidered }}</strong> pedidos</span>
      <span><strong>{{ s.stopsBefore }}</strong> → <strong>{{ s.stopsAfter }}</strong> paradas</span>
      <span>Radio {{ s.radiusMeters }} m</span>
    </div>
    @for (note of s.notes; track note) { <p class="note">{{ note }}</p> }

    @if (s.groups.length === 0) {
      <p class="description">No hay pedidos que compartan punto de entrega{{ zone() ? ' en esta zona' : '' }}.</p>
    } @else {
      <ul class="groups" aria-label="Paradas consolidadas sugeridas">
        @for (g of s.groups; track g.key) {
          <li class="group" [class.group--existing]="g.consolidationId !== null">
            <label class="group__title">
              @if (g.consolidationId === null && canWrite()) {
                <input type="checkbox" [checked]="picked.has(g.key)" (change)="togglePick(g.key)" [attr.aria-label]="'Aceptar parada ' + g.customer" />
              }
              <strong>{{ g.consolidationFolio ?? 'Sugerido' }}</strong>
              <span class="badge badge--info">{{ g.reasonLabel }}</span>
              <span>{{ g.customer }} · {{ g.zoneName }} · {{ g.orders.length }} pedidos · {{ g.weight | number: '1.0-0' }} kg</span>
              @if (g.maxDistanceMeters > 0) { <small>hasta {{ g.maxDistanceMeters | number: '1.0-0' }} m entre pedidos</small> }
            </label>
            <small>{{ g.deliveryAddress }}</small>
            <small class="mono">{{ folios(g) }}</small>
          </li>
        }
      </ul>
      @if (canWrite() && newGroups().length > 0) {
        <div class="apply">
          <button type="button" class="btn btn--sm btn--primary" [disabled]="busy()" (click)="apply()">
            {{ picked.size > 0 ? 'Crear ' + picked.size + ' consolidado(s) elegidos' : 'Crear los ' + newGroups().length + ' consolidados sugeridos' }}</button>
        </div>
      }
    }

    @if (s.loads.length > 0) {
      <h4>Cargas propuestas por zona</h4>
      <div class="table-wrap">
        <table class="data-table" aria-label="Cargas propuestas">
          <thead><tr><th scope="col">Unidad</th><th scope="col">Zona</th><th scope="col" class="num">Peso</th><th scope="col" class="num">Uso</th><th scope="col">Paradas</th></tr></thead>
          <tbody>
            @for (l of s.loads; track l.vehicleId) {
              <tr>
                <td>{{ l.vehicleName }}<small>{{ l.capacity | number: '1.0-0' }} kg</small></td>
                <td>{{ l.zoneName }}</td>
                <td class="num">{{ l.weight | number: '1.0-0' }} kg</td>
                <td class="num">{{ l.utilizationPercent | number: '1.0-1' }} %</td>
                <td>{{ l.stops }} parada(s) · {{ l.orders }} pedido(s)
                  <small>{{ l.stopLabels.join(' | ') }}</small></td>
              </tr>
            }
          </tbody>
        </table>
      </div>
      <p class="description">Es una propuesta: la carga se crea al planificar la ruta.</p>
    }
  }

  <h4>Consolidados del día</h4>
  <div class="table-wrap">
    <table class="data-table" aria-label="Consolidados del día">
      <thead><tr><th scope="col">Consolidado</th><th scope="col">Parada</th><th scope="col">Pedidos</th><th scope="col" class="num">Peso</th><th scope="col">Etapa</th><th scope="col">Acción</th></tr></thead>
      <tbody>
        @for (c of consolidations(); track c.id) {
          <tr>
            <td class="mono">{{ c.folio }}<small>{{ c.reasonLabel }} · {{ c.zoneName }}</small></td>
            <td>{{ c.customer }}<small>{{ c.deliveryAddress }}</small></td>
            <td>
              <ul class="members">
                @for (m of c.orders; track m.orderId) {
                  <li [class.removed]="m.removedAtUtc !== null">
                    <span class="mono">{{ m.folio ?? ('#' + m.orderId) }}</span> · {{ m.weight | number: '1.0-0' }} kg · {{ m.statusLabel }}
                    @if (m.removedAtUtc) { <small>Retirado {{ m.removedAtUtc | date: 'dd/MM HH:mm' }} — {{ m.removalReason }}</small> }
                    @else if (canWrite() && c.availableActions.includes('remove-order')) {
                      <button type="button" class="btn btn--sm btn--ghost" [disabled]="busy() || !reason(c.id)" (click)="removeOrder(c, m.orderId)"
                              [attr.aria-label]="'Sacar pedido ' + m.orderId + ' del consolidado'">Sacar</button>
                    }
                  </li>
                }
              </ul>
            </td>
            <td class="num">{{ c.totalWeight | number: '1.0-0' }} kg</td>
            <td><span [class]="'badge ' + badge(c.stage)">{{ c.stageLabel }}</span>
              @if (c.loadFolio) { <small>Carga {{ c.loadFolio }}</small> }
              @if (c.cancellationReason) { <small>{{ c.cancellationReason }}</small> }</td>
            <td class="actions"><div class="cell-actions">
              @if (canWrite() && c.availableActions.length > 0) {
                <input [name]="'reason-' + c.id" [(ngModel)]="reasons[c.id]" maxlength="500" placeholder="Motivo"
                       [attr.aria-label]="'Motivo para ' + c.folio" />
                <button type="button" class="btn btn--sm" [disabled]="busy() || !reason(c.id)" (click)="cancel(c)">Cancelar</button>
              } @else { <span class="description">—</span> }
            </div></td>
          </tr>
        } @empty { <tr><td colspan="6" class="empty-row">Sin consolidados para esta fecha.</td></tr> }
      </tbody>
    </table>
  </div>
</section>`,
  styles: `
    .consolidation { display: grid; gap: 10px; margin-top: 16px; padding-top: 16px; border-top: 1px solid var(--border, #d0d5dd); }
    .head { display: flex; flex-wrap: wrap; gap: 12px; justify-content: space-between; align-items: flex-start; }
    .head__actions, .apply { display: flex; flex-wrap: wrap; gap: 8px; }
    .kpis { display: flex; flex-wrap: wrap; gap: 16px; }
    .note { margin: 0; color: var(--warning-text, #b54708); }
    .groups { list-style: none; margin: 0; padding: 0; display: grid; gap: 8px; }
    .group { border: 1px solid var(--border, #d0d5dd); border-radius: 8px; padding: 8px 12px; display: grid; gap: 2px; }
    .group--existing { border-style: dashed; }
    .group__title { display: flex; flex-wrap: wrap; gap: 8px; align-items: center; }
    .group small, td small { display: block; color: var(--text-subtle); }
    .group__title small { display: inline; }
    .mono { font-family: var(--font-mono, monospace); }
    .members { list-style: none; margin: 0; padding: 0; display: grid; gap: 2px; }
    .members .removed { text-decoration: line-through; color: var(--text-subtle); }
    .members .removed small { text-decoration: none; }
    .actions { display: flex; flex-wrap: wrap; gap: 6px; align-items: center; }
    .actions input { width: 160px; max-width: 100%; }
    h4 { margin: 8px 0 0; }
  `,
})
export class ConsolidationPanel {
  private readonly api = inject(ConsolidationsService);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  /** Fecha de ruta (yyyy-MM-dd). */
  readonly date = input('');
  readonly zone = input<RoutingZone | ''>('');
  readonly canWrite = input(false);
  /** Pedidos marcados en la lista de pendientes, para consolidarlos a mano. */
  readonly selectedOrderIds = input<number[]>([]);
  /** Se emite tras crear, sacar o cancelar: la lista de pendientes debe recargarse. */
  readonly changed = output<void>();

  readonly consolidations = signal<Consolidation[]>([]);
  readonly suggestion = signal<ConsolidationSuggestion | null>(null);
  readonly busy = signal(false);
  readonly picked = new Set<string>();
  reasons: Record<number, string | undefined> = {};

  constructor() {
    // Al cambiar fecha o zona la sugerencia anterior deja de valer.
    effect(() => {
      this.date();
      this.zone();
      untracked(() => {
        this.suggestion.set(null);
        this.picked.clear();
        this.load();
      });
    });
  }

  private get day(): string { return `${this.date()}T00:00:00`; }

  newGroups(): SuggestedGroup[] {
    return this.suggestion()?.groups.filter((group) => group.consolidationId === null) ?? [];
  }

  folios(group: SuggestedGroup): string {
    return group.orders.map((order) => order.folio ?? `#${order.orderId}`).join(' · ');
  }

  badge(stage: ConsolidationStage): string { return STAGE_BADGES[stage]; }

  reason(id: number): string { return (this.reasons[id] ?? '').trim(); }

  togglePick(key: string): void {
    if (this.picked.has(key)) this.picked.delete(key);
    else this.picked.add(key);
  }

  load(): void {
    if (!this.date()) {
      this.consolidations.set([]);
      return;
    }
    this.run(this.api.list(this.day), (items) => this.consolidations.set(items));
  }

  analyze(): void {
    if (!this.date()) return;
    this.run(this.api.suggest(this.day, this.zone() || null), (suggestion) => {
      this.picked.clear();
      this.suggestion.set(suggestion);
    });
  }

  apply(): void {
    const keys = [...this.picked];
    this.run(this.api.apply(this.day, this.zone() || null, keys), (created) => {
      this.toasts.success(created.length === 0
        ? 'No había consolidados nuevos por crear.'
        : `Se crearon ${created.length} consolidado(s): ${created.map((item) => item.folio).join(', ')}.`);
      this.afterChange(true);
    });
  }

  createFromSelection(): void {
    this.run(this.api.create(this.selectedOrderIds(), this.day), (created) => {
      this.toasts.success(`Consolidado ${created.folio} creado con ${created.orders.length} pedidos.`);
      this.afterChange(this.suggestion() !== null);
    });
  }

  removeOrder(consolidation: Consolidation, orderId: number): void {
    this.run(this.api.removeOrder(consolidation.id, orderId, this.reason(consolidation.id)), (updated) => {
      this.toasts.success(updated.stage === 'Cancelled'
        ? `${updated.folio} quedó con menos de 2 pedidos y se canceló.`
        : `Pedido #${orderId} retirado de ${updated.folio}.`);
      this.afterChange(this.suggestion() !== null);
    });
  }

  cancel(consolidation: Consolidation): void {
    this.run(this.api.cancel(consolidation.id, this.reason(consolidation.id)), (updated) => {
      this.toasts.success(`${updated.folio} cancelado: sus pedidos vuelven a ser paradas individuales.`);
      this.afterChange(this.suggestion() !== null);
    });
  }

  private afterChange(reanalyze: boolean): void {
    this.reasons = {};
    this.picked.clear();
    this.load();
    if (reanalyze) this.analyze();
    this.changed.emit();
  }

  private run<T>(request: Observable<T>, next: (value: T) => void): void {
    this.busy.set(true);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (value) => { this.busy.set(false); next(value); },
      error: (error: unknown) => { this.busy.set(false); this.toasts.error(toAppError(error).message); },
    });
  }
}
