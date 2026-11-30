import { Component, computed, inject } from '@angular/core';
import { SessionKeeper } from '../../core/services/session-keeper';

/** Aviso previo al vencimiento de la sesión (inactividad) o al límite de jornada. */
@Component({
  selector: 'app-session-warning',
  template: `
    @if (keeper.warning(); as warning) {
      <div class="session-warning" role="alertdialog" aria-live="assertive" aria-labelledby="session-warning-title" aria-describedby="session-warning-text">
        @if (warning.kind === 'idle') {
          <strong id="session-warning-title">¿Sigues ahí?</strong>
          <p id="session-warning-text">Por inactividad, tu sesión se cerrará en <b>{{ countdown() }}</b>. Cualquier acción la mantiene abierta.</p>
          <div class="session-warning__actions">
            <button type="button" class="btn btn--primary" (click)="keeper.keepAlive()">Seguir conectado</button>
            <button type="button" class="btn" (click)="keeper.signOutNow()">Cerrar sesión</button>
          </div>
        } @else {
          <strong id="session-warning-title">Tu jornada de sesión está por terminar</strong>
          <p id="session-warning-text">La sesión llega a su límite en <b>{{ countdown() }}</b>. Guarda lo que estés capturando; después tendrás que iniciar sesión de nuevo.</p>
          <div class="session-warning__actions">
            <button type="button" class="btn" (click)="keeper.dismissLimitWarning()">Entendido</button>
            <button type="button" class="btn btn--primary" (click)="keeper.signOutNow()">Cerrar sesión ahora</button>
          </div>
        }
      </div>
    }
  `,
  styles: `
    .session-warning {
      position: fixed; left: 50%; bottom: 24px; transform: translateX(-50%); z-index: 2000;
      width: min(440px, calc(100vw - 32px)); padding: 16px 18px; border-radius: 12px;
      background: var(--surface, #fff); color: var(--text, #111); border: 1px solid var(--border, #d0d5dd);
      box-shadow: 0 12px 32px rgba(16, 24, 40, .18); display: grid; gap: 8px;
    }
    .session-warning p { margin: 0; color: var(--text-subtle, #475467); font-size: 14px; }
    .session-warning b { font-variant-numeric: tabular-nums; color: var(--text, #111); }
    .session-warning__actions { display: flex; gap: 8px; justify-content: flex-end; flex-wrap: wrap; }
  `,
})
export class SessionWarningBanner {
  readonly keeper = inject(SessionKeeper);

  readonly countdown = computed(() => {
    const seconds = Math.max(0, this.keeper.warning()?.secondsLeft ?? 0);
    return `${Math.floor(seconds / 60)}:${String(seconds % 60).padStart(2, '0')}`;
  });
}
