import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

export type SpinnerSize = 'sm' | 'md' | 'lg';

const SIZES: Record<SpinnerSize, number> = { sm: 18, md: 36, lg: 56 };

/**
 * Indicador de carga reutilizable (local). Un arco de luz azul con «cola» degradada gira sobre una pista
 * tenue; en la punta lleva un destello y, en md/lg, un segundo arco interior gira en sentido contrario.
 * El conjunto respira con un halo suave del acento (#0272EA) para que la espera se perciba viva, no estática.
 *
 * - `size`: sm (18 px, dentro de botones), md (36 px, secciones) o lg (56 px, pantalla completa).
 * - `label`: texto visible bajo el anillo; siempre se anuncia a lectores de pantalla.
 * - `inline`: coloca el texto a la derecha (barras y botones).
 *
 * Con `prefers-reduced-motion` deja de girar y solo respira la opacidad.
 */
@Component({
  selector: 'app-spinner',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    role: 'status',
    'aria-live': 'polite',
    '[class.spinner-host--inline]': 'inline()',
    '[class.spinner-host--sm]': "size() === 'sm'",
    '[style.--spinner-size]': 'pixels()',
  },
  template: `
    <span class="spinner" aria-hidden="true">
      <span class="spinner__halo"></span>
      <span class="spinner__track"></span>
      <span class="spinner__arc"></span>
      <span class="spinner__orbit"></span>
    </span>
    @if (label() && !hideLabel()) {
      <span class="spinner__label">{{ label() }}</span>
    } @else {
      <span class="spinner__sr">{{ label() || 'Cargando…' }}</span>
    }
  `,
  styles: `
    :host {
      --spinner-accent: var(--primary, #0272ea);
      --spinner-light: color-mix(in srgb, var(--spinner-accent) 45%, #ffffff);
      --spinner-size: 36px;
      --spinner-thickness: max(2px, calc(var(--spinner-size) * 0.085));
      --spinner-speed: 0.9s;

      display: inline-flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      gap: 12px;
      color: var(--text-muted, #aea7a3);
      font-size: calc(13px * var(--font-scale, 1));
      font-weight: 500;
      animation: spinner-appear 240ms cubic-bezier(0.16, 1, 0.3, 1) both;
    }

    :host(.spinner-host--inline) {
      flex-direction: row;
      gap: 10px;
    }

    /* Dentro de botones: hereda el color del texto (blanco sobre el primario) y omite el arco interior. */
    :host(.spinner-host--sm) {
      --spinner-accent: currentColor;
      --spinner-light: currentColor;
      color: inherit;
    }

    :host(.spinner-host--sm) .spinner__orbit,
    :host(.spinner-host--sm) .spinner__halo {
      display: none;
    }

    .spinner {
      position: relative;
      flex: none;
      width: var(--spinner-size);
      height: var(--spinner-size);
    }

    /* Anillo recortado con máscara radial: pista y arco comparten exactamente el mismo grosor. */
    .spinner__track,
    .spinner__arc {
      position: absolute;
      inset: 0;
      border-radius: 50%;
      -webkit-mask: radial-gradient(farthest-side, transparent calc(100% - var(--spinner-thickness) - 0.5px), #000 calc(100% - var(--spinner-thickness)));
      mask: radial-gradient(farthest-side, transparent calc(100% - var(--spinner-thickness) - 0.5px), #000 calc(100% - var(--spinner-thickness)));
    }

    .spinner__track {
      background: color-mix(in srgb, var(--spinner-accent) 16%, transparent);
    }

    /* Cola degradada que termina en la punta brillante (arriba, 0°). */
    .spinner__arc {
      background: conic-gradient(
        from 0deg,
        transparent 0deg 70deg,
        color-mix(in srgb, var(--spinner-accent) 35%, transparent) 160deg,
        var(--spinner-accent) 300deg,
        var(--spinner-light) 360deg
      );
      filter: drop-shadow(0 0 calc(var(--spinner-size) * 0.08) color-mix(in srgb, var(--spinner-accent) 70%, transparent));
      animation: spinner-spin var(--spinner-speed) linear infinite;
    }

    /* Arco interior fino en sentido contrario: da profundidad sin añadir ruido. */
    .spinner__orbit {
      position: absolute;
      inset: 26%;
      border: max(1.5px, calc(var(--spinner-size) * 0.04)) solid transparent;
      border-top-color: color-mix(in srgb, var(--spinner-accent) 70%, transparent);
      border-left-color: color-mix(in srgb, var(--spinner-accent) 25%, transparent);
      border-radius: 50%;
      animation: spinner-spin calc(var(--spinner-speed) * 1.8) cubic-bezier(0.45, 0.05, 0.55, 0.95) infinite reverse;
    }

    .spinner__halo {
      position: absolute;
      inset: -22%;
      border-radius: 50%;
      background: radial-gradient(circle, color-mix(in srgb, var(--spinner-accent) 26%, transparent) 0%, transparent 66%);
      animation: spinner-breathe 2.4s ease-in-out infinite;
    }

    .spinner__label {
      letter-spacing: 0.01em;
      animation: spinner-label 2.4s ease-in-out infinite;
    }

    .spinner__sr {
      position: absolute;
      width: 1px;
      height: 1px;
      overflow: hidden;
      clip: rect(0 0 0 0);
      white-space: nowrap;
    }

    @keyframes spinner-spin {
      to { transform: rotate(360deg); }
    }

    @keyframes spinner-breathe {
      0%, 100% { opacity: 0.35; transform: scale(0.9); }
      50% { opacity: 0.85; transform: scale(1.05); }
    }

    @keyframes spinner-label {
      0%, 100% { opacity: 0.72; }
      50% { opacity: 1; }
    }

    @keyframes spinner-appear {
      from { opacity: 0; transform: scale(0.9); }
    }

    @media (prefers-reduced-motion: reduce) {
      :host { animation: none; }
      .spinner__arc,
      .spinner__orbit { animation: none; }
      .spinner__halo { animation-duration: 4s; }
    }

    @media (forced-colors: active) {
      .spinner__track { background: GrayText; }
      .spinner__arc { background: CanvasText; filter: none; }
      .spinner__orbit,
      .spinner__halo { display: none; }
    }
  `,
})
export class Spinner {
  readonly size = input<SpinnerSize>('md');
  readonly label = input<string>('');
  readonly inline = input(false);
  /** Oculta el texto visible pero lo conserva para lectores de pantalla (p. ej. dentro de un botón). */
  readonly hideLabel = input(false);

  protected readonly pixels = computed(() => `${SIZES[this.size()]}px`);
}
