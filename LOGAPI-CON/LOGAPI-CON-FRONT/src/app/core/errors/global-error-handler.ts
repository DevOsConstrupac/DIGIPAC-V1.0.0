import { ErrorHandler, Injectable, Injector, inject } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { ToastService } from '../services/toast';
import { ErrorReporter, errorLocation } from '../services/error-reporter';

/**
 * Captura errores no controlados de la UI (excepciones en componentes, promesas rechazadas).
 *
 * Causa raíz del aviso recurrente "Ocurrió un problema en la pantalla": en una app zoneless, una
 * excepción dentro de un `computed` o de una plantilla se vuelve a lanzar en CADA ciclo de render
 * (87 veces en una sola visita al dashboard de ventas durante la auditoría) y cada repetición abría
 * un aviso nuevo, apilando toasts y bloqueando la pantalla. Ahora:
 *  - el mismo error se avisa una sola vez por minuto (con un folio para citarlo a soporte),
 *  - se registra en la bitácora técnica de IT con ubicación, stack y versión,
 *  - el ruido conocido del navegador (ResizeObserver, cancelaciones) no alarma al usuario.
 * Los errores HTTP ya los atiende el interceptor.
 */
@Injectable()
export class GlobalErrorHandler implements ErrorHandler {
  private readonly injector = inject(Injector);
  private readonly toasts = inject(ToastService);

  handleError(error: unknown): void {
    const unwrapped = (error as { rejection?: unknown })?.rejection ?? error;

    if (unwrapped instanceof HttpErrorResponse) {
      return;
    }

    console.error(unwrapped);

    const message = unwrapped instanceof Error ? unwrapped.message : String(unwrapped);

    // Los chunks perdidos tras un despliegue se resuelven recargando la aplicación.
    if (/Loading chunk|Failed to fetch dynamically imported module/i.test(message)) {
      this.toasts.show('info', 'Nueva versión disponible', 'Recarga la página para continuar.', null, 0);
      return;
    }

    // Ruido conocido del navegador que no afecta la pantalla.
    if (/ResizeObserver loop|AbortError|The user aborted a request/i.test(message)) {
      return;
    }

    const stack = unwrapped instanceof Error ? unwrapped.stack ?? null : null;
    const folio = (typeof crypto !== 'undefined' && 'randomUUID' in crypto ? crypto.randomUUID() : String(Date.now())).replace(/-/g, '').slice(0, 12);
    const path = typeof location === 'undefined' ? '/' : location.pathname;
    const first = this.injector.get(ErrorReporter).report({
      source: 'Ui',
      location: errorLocation(stack, path),
      message,
      exceptionType: unwrapped instanceof Error ? unwrapped.name : typeof unwrapped,
      stackTrace: stack,
      correlationId: folio,
    });

    if (first) {
      this.toasts.error(
        `Ocurrió un problema en la pantalla y ya se registró para IT (folio ${folio}). Si persiste, recarga la página.`,
        'Error inesperado',
      );
    }
  }
}
