import { DatePipe } from '@angular/common';
import { Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { toAppError } from '../../../core/errors/app-error';
import { LogisticsIncident, LogisticsIncidentsService } from '../../../core/services/logistics-incidents';
import { ToastService } from '../../../core/services/toast';

/**
 * Incidencias de logística en Rutas: excepciones autorizadas (p. ej. entrega cerrada sin foto) que Supervisión o
 * Logística revisan y resuelven con notas. Quien levantó la incidencia no la resuelve.
 */
@Component({
  selector: 'app-incidents-panel',
  imports: [FormsModule, DatePipe, RouterLink],
  template: `
<section class="incidents" aria-labelledby="incidents-title">
  <div class="head">
    <div>
      <h3 id="incidents-title">Incidencias de logística</h3>
      <p class="description">Excepciones autorizadas para revisión: entregas cerradas sin foto (y retornos fuera de rango).</p>
    </div>
    <label class="check"><input type="checkbox" name="all" [(ngModel)]="showResolved" (ngModelChange)="load()" /> Incluir resueltas</label>
  </div>
  <div class="table-wrap">
    <table class="data-table" aria-label="Incidencias de logística">
      <thead><tr><th scope="col">Incidencia</th><th scope="col">Pedido · carga</th><th scope="col">Detalle</th><th scope="col">Estatus</th><th scope="col">Acción</th></tr></thead>
      <tbody>
        @for (i of incidents(); track i.id) {
          <tr>
            <td class="mono">{{ i.folio }}<small>{{ i.typeLabel }}</small><small>{{ i.raisedAtUtc | date: 'dd/MM/yyyy HH:mm' }}</small></td>
            <td>@if (i.orderId) { <a [routerLink]="['/orders', i.orderId]" class="mono">{{ i.orderFolio }}</a> }<small>{{ i.loadFolio ?? '' }}</small></td>
            <td>{{ i.description }}<small>Levantó {{ i.raisedByName ?? i.raisedByUserId }}</small></td>
            <td><span [class]="'badge ' + (i.status === 'Open' ? 'badge--warning' : 'badge--success')">{{ i.statusLabel }}</span>
              @if (i.resolutionNotes) { <small>{{ i.resolvedByName }} · {{ i.resolutionNotes }}</small> }</td>
            <td class="actions"><div class="cell-actions">
              @if (i.canResolve) {
                <input [name]="'notes-' + i.id" [(ngModel)]="notes[i.id]" maxlength="1000" placeholder="Revisión / acción tomada"
                       [attr.aria-label]="'Notas para ' + i.folio" />
                <button type="button" class="btn btn--sm" [disabled]="busy() || note(i.id).length < 5" (click)="resolve(i)">Resolver</button>
              } @else { <span class="description">—</span> }
            </div></td>
          </tr>
        } @empty { <tr><td colspan="5" class="empty-row">{{ showResolved ? 'Sin incidencias.' : 'Sin incidencias abiertas.' }}</td></tr> }
      </tbody>
    </table>
  </div>
</section>`,
  styles: `
    .incidents { display: grid; gap: 10px; margin-top: 16px; padding-top: 16px; border-top: 1px solid var(--border, #d0d5dd); }
    .head { display: flex; flex-wrap: wrap; gap: 12px; justify-content: space-between; align-items: flex-start; }
    .check { display: inline-flex; align-items: center; gap: 6px; }
    td small { display: block; color: var(--text-subtle); }
    .mono { font-family: var(--font-mono, monospace); }
    .actions { display: flex; flex-wrap: wrap; gap: 6px; align-items: center; }
    .actions input { width: 180px; max-width: 100%; }
  `,
})
export class IncidentsPanel implements OnInit {
  private readonly api = inject(LogisticsIncidentsService);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  readonly incidents = signal<LogisticsIncident[]>([]);
  readonly busy = signal(false);
  showResolved = false;
  notes: Record<number, string | undefined> = {};

  ngOnInit(): void { this.load(); }

  note(id: number): string { return (this.notes[id] ?? '').trim(); }

  load(): void {
    this.run(this.api.list(this.showResolved ? null : 'Open'), (items) => this.incidents.set(items));
  }

  resolve(incident: LogisticsIncident): void {
    this.run(this.api.resolve(incident.id, this.note(incident.id)), (updated) => {
      this.toasts.success(`Incidencia ${updated.folio} resuelta.`);
      delete this.notes[incident.id];
      this.load();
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
