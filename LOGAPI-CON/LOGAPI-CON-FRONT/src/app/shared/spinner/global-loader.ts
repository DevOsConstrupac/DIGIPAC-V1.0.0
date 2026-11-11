import { ChangeDetectionStrategy, Component, DestroyRef, effect, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationCancel, NavigationEnd, NavigationError, NavigationStart, Router } from '@angular/router';
import { LoadingService } from '../../core/services/loading';
import { Spinner } from './spinner';

/** Retraso antes de mostrar el velo: las operaciones rápidas nunca producen un parpadeo. */
const SHOW_DELAY_MS = 180;

/**
 * Indicador global: velo tenue con el spinner al centro mientras `LoadingService` tenga operaciones en
 * curso o el router esté resolviendo una navegación (carga diferida de un módulo). Se monta una sola vez
 * en `app.html`.
 */
@Component({
  selector: 'app-global-loader',
  imports: [Spinner],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (visible()) {
      <div class="global-loader" aria-busy="true" animate.leave="global-loader--leaving">
        <div class="global-loader__bar" aria-hidden="true"></div>
        <div class="global-loader__card">
          <app-spinner size="lg" [label]="loading.label()" />
        </div>
      </div>
    }
  `,
  styles: `
    /* Velo: atenúa y desenfoca apenas el fondo; entra y sale con fundido (nunca un corte brusco). */
    .global-loader {
      position: fixed;
      inset: 0;
      z-index: var(--z-toast, 2000);
      display: grid;
      place-items: center;
      background: color-mix(in srgb, var(--bg, #010c1a) 58%, transparent);
      -webkit-backdrop-filter: blur(3px) saturate(120%);
      backdrop-filter: blur(3px) saturate(120%);
      animation: global-loader-fade 220ms var(--ease-out, ease-out) both;
    }

    .global-loader--leaving {
      animation: global-loader-fade 180ms ease-in reverse both;
    }

    .global-loader--leaving .global-loader__card {
      animation: global-loader-card 180ms ease-in reverse both;
    }

    /* Barra indeterminada en el borde superior: avisa del progreso aunque la tarjeta quede fuera de vista. */
    .global-loader__bar {
      position: absolute;
      inset: 0 0 auto;
      height: 2px;
      overflow: hidden;
      background: color-mix(in srgb, var(--primary, #0272ea) 14%, transparent);
    }

    .global-loader__bar::before {
      position: absolute;
      inset: 0 auto 0 0;
      width: 38%;
      background: linear-gradient(90deg, transparent, var(--primary, #0272ea), color-mix(in srgb, var(--primary, #0272ea) 40%, #fff), transparent);
      box-shadow: 0 0 12px var(--primary, #0272ea);
      content: '';
      animation: global-loader-bar 1.25s cubic-bezier(0.65, 0, 0.35, 1) infinite;
    }

    .global-loader__card {
      position: relative;
      min-width: 210px;
      padding: 28px 36px 24px;
      overflow: hidden;
      border: 1px solid color-mix(in srgb, var(--primary, #0272ea) 28%, var(--border, #595452));
      border-radius: var(--radius-lg, 12px);
      background: var(--surface-overlay, #001d3c);
      box-shadow: var(--elevation-3), var(--glow-md, 0 0 24px -6px rgba(2, 114, 234, 0.45));
      text-align: center;
      animation: global-loader-card 320ms cubic-bezier(0.16, 1, 0.3, 1) both;
    }

    /* Línea de luz superior, la misma firma visual de las tarjetas clave. */
    .global-loader__card::before {
      position: absolute;
      inset: 0 18px auto;
      height: 1px;
      background: linear-gradient(90deg, transparent, var(--glow-line, rgba(2, 114, 234, 0.7)), transparent);
      content: '';
    }

    @keyframes global-loader-fade {
      from { opacity: 0; }
    }

    @keyframes global-loader-card {
      from { opacity: 0; transform: translateY(8px) scale(0.96); }
    }

    @keyframes global-loader-bar {
      from { transform: translateX(-100%); }
      to { transform: translateX(270%); }
    }

    @media (prefers-reduced-motion: reduce) {
      .global-loader,
      .global-loader__card,
      .global-loader--leaving,
      .global-loader--leaving .global-loader__card { animation: none; }
      .global-loader__bar::before { animation-duration: 3s; }
    }
  `,
})
export class GlobalLoader {
  protected readonly loading = inject(LoadingService);
  protected readonly visible = signal(false);

  constructor() {
    const router = inject(Router);
    const destroyRef = inject(DestroyRef);
    let navigating = false;

    // Si el componente se destruye a media navegación, el contador global no debe quedar abierto.
    destroyRef.onDestroy(() => {
      if (navigating) this.loading.end();
    });

    router.events.pipe(takeUntilDestroyed(destroyRef)).subscribe((event) => {
      if (event instanceof NavigationStart && !navigating) {
        navigating = true;
        this.loading.begin('Abriendo módulo…');
      } else if (
        navigating &&
        (event instanceof NavigationEnd || event instanceof NavigationCancel || event instanceof NavigationError)
      ) {
        navigating = false;
        this.loading.end();
      }
    });

    effect((onCleanup) => {
      if (!this.loading.active()) {
        this.visible.set(false);
        return;
      }

      const timer = setTimeout(() => this.visible.set(true), SHOW_DELAY_MS);
      onCleanup(() => clearTimeout(timer));
    });
  }
}
