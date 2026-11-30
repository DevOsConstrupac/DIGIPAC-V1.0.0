import { Component, computed, input } from '@angular/core';

export type RiskTone = 'Green' | 'Yellow' | 'Red';

/** Ángulo de la aguja (−90° izquierda … 90° derecha) para un score dentro del rango del buró. */
export function needleAngle(score: number, min = 300, max = 850): number {
  const ratio = Math.min(1, Math.max(0, (score - min) / (max - min)));
  return Math.round((ratio * 180 - 90) * 10) / 10;
}

/** Rojo bajo el mínimo, amarillo en los 80 puntos siguientes y verde arriba (mismo criterio que la API). */
export function riskTone(score: number, minimum: number): RiskTone {
  return score < minimum ? 'Red' : score < minimum + 80 ? 'Yellow' : 'Green';
}

const RISK_LABELS: Record<RiskTone, string> = { Green: 'Riesgo bajo', Yellow: 'Riesgo medio', Red: 'Riesgo alto' };

/** Tacómetro de riesgo (semáforo verde / amarillo / rojo) para el score de buró y crédito del cliente. */
@Component({
  selector: 'app-risk-gauge',
  template: `
    <figure class="gauge" [class]="'gauge gauge--' + tone()">
      <svg viewBox="0 0 200 116" role="meter" [attr.aria-valuemin]="min()" [attr.aria-valuemax]="max()" [attr.aria-valuenow]="score()"
        [attr.aria-label]="'Score ' + score() + ': ' + label()">
        <path d="M 20 100 A 80 80 0 0 1 180 100" class="gauge__track" />
        <path [attr.d]="arc(min(), minimum())" class="gauge__zone gauge__zone--red" />
        <path [attr.d]="arc(minimum(), minimum() + 80)" class="gauge__zone gauge__zone--yellow" />
        <path [attr.d]="arc(minimum() + 80, max())" class="gauge__zone gauge__zone--green" />
        <g [attr.transform]="'rotate(' + angle() + ' 100 100)'">
          <line x1="100" y1="100" x2="100" y2="34" class="gauge__needle" />
        </g>
        <circle cx="100" cy="100" r="7" class="gauge__hub" />
      </svg>
      <figcaption>
        <strong>{{ score() }}</strong>
        <span>{{ band() || label() }}</span>
        <small>{{ label() }} · mínimo {{ minimum() }}</small>
      </figcaption>
    </figure>
  `,
  styles: `
    .gauge { display: grid; justify-items: center; gap: 4px; margin: 0; max-width: 260px; }
    svg { width: 100%; height: auto; }
    .gauge__track { fill: none; stroke: var(--surface-3); stroke-width: 16; }
    .gauge__zone { fill: none; stroke-width: 16; }
    .gauge__zone--red { stroke: var(--danger-text); }
    .gauge__zone--yellow { stroke: var(--warning-text); }
    .gauge__zone--green { stroke: var(--success-text); }
    .gauge__needle { stroke: var(--text); stroke-width: 4; stroke-linecap: round; transition: transform var(--dur) var(--ease-out); }
    .gauge__hub { fill: var(--text); }
    figcaption { display: grid; justify-items: center; line-height: 1.2; }
    figcaption strong { font-family: var(--font-display); font-size: var(--text-2xl); font-variant-numeric: tabular-nums; }
    figcaption small { color: var(--text-subtle); }
    .gauge--Green figcaption span { color: var(--success-text); }
    .gauge--Yellow figcaption span { color: var(--warning-text); }
    .gauge--Red figcaption span { color: var(--danger-text); }
  `,
})
export class RiskGauge {
  readonly score = input.required<number>();
  readonly minimum = input(600);
  readonly band = input('');
  readonly min = input(300);
  readonly max = input(850);

  readonly angle = computed(() => needleAngle(this.score(), this.min(), this.max()));
  readonly tone = computed(() => riskTone(this.score(), this.minimum()));
  readonly label = computed(() => RISK_LABELS[this.tone()]);

  /** Arco del semicírculo entre dos scores. */
  arc(from: number, to: number): string {
    const point = (score: number) => {
      const radians = ((needleAngle(score, this.min(), this.max()) - 90) * Math.PI) / 180;
      return `${(100 + 80 * Math.cos(radians)).toFixed(2)} ${(100 + 80 * Math.sin(radians)).toFixed(2)}`;
    };
    return `M ${point(from)} A 80 80 0 0 1 ${point(Math.min(to, this.max()))}`;
  }
}
