import { Component, computed, input } from '@angular/core';
import { scorePercent, scoreTone } from '../../core/models/accounting.model';

/** Barra de score de buró (300–850) con la marca del mínimo aprobatorio. */
@Component({
  selector: 'app-credit-score-bar',
  template: `
    <div class="score" [class]="'score score--' + tone()">
      <div class="score__head">
        <span class="score__label">Score crediticio</span>
        <strong class="score__value">{{ score() }}</strong>
        <span class="score__band">{{ band() }}</span>
      </div>
      <div
        class="score__track"
        role="meter"
        [attr.aria-valuemin]="min()"
        [attr.aria-valuemax]="max()"
        [attr.aria-valuenow]="score()"
        [attr.aria-label]="'Score crediticio ' + score() + ' de ' + max() + ', mínimo ' + minimum()"
      >
        <div class="score__fill" [style.width.%]="percent()"></div>
        <div class="score__minimum" [style.left.%]="minimumPercent()" [title]="'Mínimo aprobatorio: ' + minimum()"></div>
      </div>
      <div class="score__scale">
        <span>{{ min() }}</span>
        <span>Mínimo {{ minimum() }}</span>
        <span>{{ max() }}</span>
      </div>
    </div>
  `,
  styles: `
    .score { display: grid; gap: 8px; padding: 14px 16px; border: 1px solid var(--border); border-radius: var(--radius-md); background: var(--surface); }
    .score__head { display: flex; align-items: baseline; gap: 10px; }
    .score__label { color: var(--text-subtle); font-size: var(--text-2xs); font-weight: var(--font-weight-semibold); letter-spacing: var(--tracking-caps); text-transform: uppercase; }
    .score__value { font-family: var(--font-display); font-size: var(--text-2xl); font-variant-numeric: tabular-nums; }
    .score__band { margin-left: auto; font-weight: var(--font-weight-semibold); }
    .score__track { position: relative; height: 12px; overflow: hidden; border-radius: 999px; background: var(--surface-3); }
    .score__fill { height: 100%; border-radius: inherit; transition: width var(--dur) var(--ease-out); }
    .score__minimum { position: absolute; top: -2px; bottom: -2px; width: 2px; background: var(--text); opacity: 0.6; }
    .score__scale { display: flex; justify-content: space-between; color: var(--text-subtle); font-size: var(--text-2xs); }
    .score--success .score__fill { background: var(--success-text); }
    .score--success .score__band { color: var(--success-text); }
    .score--warning .score__fill { background: var(--warning-text); }
    .score--warning .score__band { color: var(--warning-text); }
    .score--danger .score__fill { background: var(--danger-text); }
    .score--danger .score__band { color: var(--danger-text); }
  `,
})
export class CreditScoreBar {
  readonly score = input.required<number>();
  readonly minimum = input(600);
  readonly band = input('');
  readonly min = input(300);
  readonly max = input(850);

  readonly percent = computed(() => scorePercent(this.score(), this.min(), this.max()));
  readonly minimumPercent = computed(() => scorePercent(this.minimum(), this.min(), this.max()));
  readonly tone = computed(() => scoreTone(this.score(), this.minimum()));
}
