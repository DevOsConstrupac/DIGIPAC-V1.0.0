import { Component, HostListener, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { warehouseTypeLabels } from '../../core/models/warehouses.model';
import { ReturnDestinationPrompt } from '../../core/services/return-destination-prompt';

@Component({
  selector: 'app-return-destination-dialog',
  imports: [FormsModule],
  template: `
    @if (prompt.request(); as request) {
      <div class="overlay" (click)="prompt.cancel()"></div>
      <section class="dialog" role="dialog" aria-modal="true" aria-labelledby="return-destination-title">
        <p class="eyebrow">Destino de retorno obligatorio</p>
        <h2 id="return-destination-title">{{ request.title }}</h2>
        <p>{{ request.description }}</p>

        <label for="return-destination-select">Sucursal o almacén de retorno</label>
        <select id="return-destination-select" [disabled]="request.loading" [ngModel]="selected()" (ngModelChange)="selected.set($event)">
          <option [ngValue]="null" disabled>{{ request.loading ? 'Cargando…' : 'Selecciona…' }}</option>
          @for (warehouse of request.warehouses; track warehouse.id) {
            <option [ngValue]="warehouse.id">{{ labels[warehouse.type] }} · {{ warehouse.name }} — {{ warehouse.address }}</option>
          }
        </select>

        @if (request.error) {
          <p class="alert" role="alert">{{ request.error }}</p>
        }

        <div class="actions">
          <button type="button" class="btn btn--ghost" (click)="prompt.cancel()">Cancelar</button>
          <button type="button" class="btn btn--primary" [disabled]="selected() === null" (click)="confirm()">Continuar</button>
        </div>
      </section>
    }
  `,
  styles: `
    .overlay { position: fixed; inset: 0; z-index: calc(var(--z-modal) + 10); background: var(--overlay); }
    .dialog {
      position: fixed; top: 50%; left: 50%; z-index: calc(var(--z-modal) + 11); width: min(520px, calc(100vw - 32px));
      display: flex; flex-direction: column; gap: 10px; padding: 24px; transform: translate(-50%, -50%);
      border: 1px solid var(--glass-border); border-radius: var(--radius-lg); color: var(--text); background: var(--surface-overlay);
      box-shadow: var(--elevation-3); font-family: inherit;
    }
    .eyebrow { margin: 0; color: var(--warning-text); font-size: calc(12px * var(--font-scale, 1)); font-weight: 700; letter-spacing: 0.12em; text-transform: uppercase; }
    h2 { margin: 0; color: var(--text); font-size: calc(20px * var(--font-scale, 1)); }
    p { margin: 0 0 6px; color: var(--text-muted); line-height: 1.5; }
    label { color: var(--text-muted); font-size: calc(13px * var(--font-scale, 1)); font-weight: 700; }
    select { padding: 10px 12px; border: 1px solid var(--border-strong); border-radius: 10px; color: var(--text); background: var(--surface); font: inherit; }
    .alert { padding: 10px 12px; border-radius: 10px; color: var(--danger-text); background: var(--danger-bg); }
    .actions { display: flex; justify-content: flex-end; gap: 10px; margin-top: 6px; }
    select:focus-visible { outline: 2px solid var(--focus); outline-offset: 2px; }
  `,
})
export class ReturnDestinationDialog {
  readonly prompt = inject(ReturnDestinationPrompt);
  readonly labels = warehouseTypeLabels;
  readonly selected = signal<number | null>(null);

  constructor() {
    // Cada vez que se abre el diálogo se preselecciona si solo hay una opción.
    effect(() => {
      const request = this.prompt.request();
      this.selected.set(request && request.warehouses.length === 1 ? request.warehouses[0].id : null);
    });
  }

  confirm(): void {
    const id = this.selected();
    if (id !== null) {
      this.prompt.confirm(id);
    }
  }

  @HostListener('document:keydown.escape')
  onEscape(): void {
    if (this.prompt.request()) {
      this.prompt.cancel();
    }
  }
}
