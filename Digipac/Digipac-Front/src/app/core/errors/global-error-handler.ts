import { ErrorHandler, Injectable, Injector, inject } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { ToastService } from '../services/toast';
import { ErrorReporter, errorLocation } from '../services/error-reporter';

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
