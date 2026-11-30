import { Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Clock3, LucideAngularModule } from 'lucide-angular';
import { SessionKeeper, WorkClockState } from '../../core/services/session-keeper';
import { formatCounter, formatDuration } from '../../core/services/time-clock';

const LABELS: Record<WorkClockState, string> = { active: 'Activo', idle: 'Inactivo', paused: 'Pausado' };

/**
 * Contador de la barra superior (todas las pantallas): tiempo activo acumulado hoy y estado actual.
 * Activo: hubo actividad dentro del umbral; Inactivo: más del umbral sin actividad (el contador se detiene);
 * Pausado: pestaña oculta o sin periodo abierto. Se sincroniza con la API en cada latido.
 */
@Component({
  selector: 'app-work-clock',
  imports: [RouterLink, LucideAngularModule],
  template: `
@if (clock(); as c) {
  <a [class]="'work-clock work-clock--' + c.state" routerLink="/time-clock"
     [attr.aria-label]="'Tiempo activo hoy ' + counter() + ', estado ' + label() + '. Abrir mi jornada'" [title]="tooltip()">
    <lucide-icon [img]="icons.Clock3" [size]="15" aria-hidden="true" />
    <span class="work-clock__time">{{ counter() }}</span>
    <span class="work-clock__state"><span class="work-clock__dot" aria-hidden="true"></span>{{ label() }}</span>
  </a>
}`,
  styles: `
    :host { display: contents; }
    .work-clock {
      display: inline-flex; align-items: center; gap: 8px; height: 32px; padding: 0 10px; border: 1px solid var(--border);
      border-radius: 999px; color: var(--text); background: var(--surface-2, var(--surface)); text-decoration: none;
      font-size: var(--text-xs, 12px); white-space: nowrap; flex: 0 0 auto;
    }
    .work-clock:hover { border-color: var(--border-strong); }
    .work-clock:focus-visible { outline: 2px solid var(--primary); outline-offset: 2px; }
    /* Ancho fijo de los dígitos: el contador no empuja a los demás botones cada segundo. */
    .work-clock__time { min-width: 6.2ch; font-variant-numeric: tabular-nums; font-weight: var(--font-weight-semibold, 600); text-align: right; }
    .work-clock__state { display: inline-flex; align-items: center; gap: 5px; min-width: 7.5ch; color: var(--text-subtle); }
    .work-clock__dot { width: 8px; height: 8px; border-radius: 50%; background: var(--text-subtle); }
    .work-clock--active .work-clock__dot { background: var(--success, #16a34a); box-shadow: 0 0 0 3px color-mix(in srgb, var(--success, #16a34a) 22%, transparent); }
    .work-clock--idle .work-clock__dot { background: var(--warning, #d97706); }
    .work-clock--paused .work-clock__dot { background: var(--text-subtle); }
    @media (max-width: 720px) { .work-clock__state { display: none; } }
  `,
})
export class WorkClockBadge {
  private readonly keeper = inject(SessionKeeper);
  readonly icons = { Clock3 };
  readonly clock = this.keeper.workClock;
  readonly counter = computed(() => formatCounter(this.clock()?.activeSeconds ?? 0));
  readonly label = computed(() => LABELS[this.clock()?.state ?? 'paused']);
  readonly tooltip = computed(() => {
    const c = this.clock();
    if (!c) return '';
    const why = c.state === 'paused' ? ' La pestaña está oculta o no hay un periodo abierto: la actividad no cuenta.' : c.state === 'idle'
      ? ' Sin actividad reciente: el contador se detiene hasta que vuelvas a usar el sistema.' : '';
    return `Tiempo activo hoy. Inactivo hoy: ${formatDuration(c.idleSeconds)}.${why} Se sincroniza cada minuto.`;
  });
}
