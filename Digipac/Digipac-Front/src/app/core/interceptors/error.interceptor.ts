import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { supportFolio, toAppError } from '../errors/app-error';
import { SILENT_REQUEST } from '../http/silent-request';
import { Auth } from '../services/auth';
import { ToastService } from '../services/toast';
import { ErrorReporter } from '../services/error-reporter';

export const errorInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(Auth);
  const router = inject(Router);
  const toasts = inject(ToastService);
  const reporter = inject(ErrorReporter);

  return next(request).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse) || !request.url.startsWith(environment.apiBaseUrl)) {
        return throwError(() => error);
      }

      const appError = toAppError(error);
      const folio = supportFolio(appError);
      const isLogin = request.url.includes('/Auth/login');
      const isLogout = request.url.includes('/Auth/logout');
      // Latidos, renovación y cierre de sesión: sin avisos de red/servidor (se reintentan solos); un 401 sí cierra la sesión.
      const silent = request.context.get(SILENT_REQUEST);

      if (isLogout || (silent && error.status !== 401)) {
        return throwError(() => error);
      }

      if (error.status === 401 && !isLogin) {
        auth.logout();
        toasts.show('warning', 'Sesión finalizada', appError.message);
        void router.navigate(['/login'], { queryParams: { returnUrl: router.url } });
      } else if (error.status === 0) {
        toasts.system('error', 'Sin conexión', appError.message);
        reporter.report({ source: 'Network', location: `${request.method} ${request.url.replace(environment.apiBaseUrl, '/api')}`, message: appError.message, statusCode: 0 });
      } else if (error.status === 429) {
        toasts.system('warning', 'Espera un momento', appError.message);
      } else if (error.status >= 500) {
        toasts.system(
          'error',
          'Error del servidor',
          [
            appError.message,
            folio ? `Folio de rastreo: ${folio}.` : '',
            appError.incidentTicket ? `IT ya recibió el ticket ${appError.incidentTicket}.` : '',
          ].filter(Boolean).join(' '),
        );
      }

      return throwError(() => error);
    }),
  );
};
