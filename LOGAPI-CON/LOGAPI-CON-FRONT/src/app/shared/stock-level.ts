import { Component, computed, input } from '@angular/core';

/** Nivel de existencia para barras de progreso con color semántico. */
export type StockTone = 'success' | 'warning' | 'danger' | 'neutral';

export interface StockLevel {
  /** Relleno de la barra (0–100). */
  percent: number;
  /** Posición de la marca del mínimo dentro de la barra (0–100), o null si no hay mínimo. */
  minimumMarker: number | null;
  tone: StockTone;
  label: string;
}

/**
 * Verde = suficiente, ámbar = en punto de reposición, rojo = crítico (en o debajo del mínimo).
 * La escala usa el máximo configurado; sin máximo, el doble del punto de reposición o del mínimo.
 */
export function stockLevel(available: number, minimum: number, reorderPoint: number, maximum: number): StockLevel {
  const hasThresholds = minimum > 0 || reorderPoint > 0 || maximum > 0;
  const scale = maximum > 0 ? maximum : Math.max(reorderPoint * 2, minimum * 2, available, 1);
  const percent = Math.round(Math.min(100, Math.max(0, (available / scale) * 100)));
  const minimumMarker = minimum > 0 ? Math.min(100, Math.round((minimum / scale) * 100)) : null;

  if (!hasThresholds) {
    return { percent, minimumMarker, tone: 'neutral', label: 'Sin niveles configurados' };
  }

  if (available <= minimum) {
    return { percent, minimumMarker, tone: 'danger', label: available <= 0 ? 'Sin existencia' : 'Debajo del mínimo' };
  }

  if (reorderPoint > 0 && available <= reorderPoint) {
    return { percent, minimumMarker, tone: 'warning', label: 'En punto de reposición' };
  }

  return { percent, minimumMarker, tone: 'success', label: 'Stock suficiente' };
}

/**
 * Barra de progreso de existencia: verde (suficiente), ámbar (reposición), rojo (crítico).
 * La marca vertical indica el mínimo configurado.
 */
@Component({
  selector: 'app-stock-level-bar',
  template: `
    <div class="stock-bar" role="meter" aria-valuemin="0" aria-valuemax="100" [attr.aria-valuenow]="level().percent"
      [attr.aria-label]="level().label + ': ' + level().percent + '%'" [title]="level().label">
      <span class="stock-bar__fill stock-bar__fill--{{ level().tone }}" [style.width.%]="level().percent"></span>
      @if (level().minimumMarker !== null) {
        <i class="stock-bar__min" [style.left.%]="level().minimumMarker"></i>
      }
    </div>
    @if (showLabel()) {
      <small class="stock-bar__label stock-bar__label--{{ level().tone }}">{{ level().label }}</small>
    }
  `,
  styles: `
    :host { display: grid; gap: 4px; min-width: 120px; }
    .stock-bar { position: relative; height: 8px; overflow: hidden; border-radius: 999px; background: var(--surface-3); }
    .stock-bar__fill { display: block; height: 100%; border-radius: inherit; transition: width 0.3s ease; }
    .stock-bar__fill--success { background: var(--success); }
    .stock-bar__fill--warning { background: var(--warning); }
    .stock-bar__fill--danger { background: var(--danger); }
    .stock-bar__fill--neutral { background: var(--border-strong); }
    .stock-bar__min { position: absolute; top: -2px; bottom: -2px; width: 2px; background: var(--text); opacity: 0.55; }
    .stock-bar__label { font-size: calc(11px * var(--font-scale, 1)); font-weight: 600; }
    .stock-bar__label--success { color: var(--success-text); }
    .stock-bar__label--warning { color: var(--warning-text); }
    .stock-bar__label--danger { color: var(--danger-text); }
    .stock-bar__label--neutral { color: var(--text-subtle); }
    @media (prefers-reduced-motion: reduce) { .stock-bar__fill { transition: none; } }
  `,
})
export class StockLevelBar {
  readonly available = input.required<number>();
  readonly minimum = input(0);
  readonly reorderPoint = input(0);
  readonly maximum = input(0);
  readonly showLabel = input(false);

  readonly level = computed(() => stockLevel(this.available(), this.minimum(), this.reorderPoint(), this.maximum()));
}
