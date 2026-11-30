import { ApplicationConfig, ErrorHandler, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { TitleStrategy, provideRouter, withComponentInputBinding } from '@angular/router';
import { DigipacTitleStrategy } from './core/routing/digipac-title-strategy';
import { provideToastr } from 'ngx-toastr';
import { routes } from './app.routes';
import { authInterceptor } from './core/interceptors/auth.interceptor';
import { errorInterceptor } from './core/interceptors/error.interceptor';
import { readOnlyInterceptor } from './core/interceptors/read-only.interceptor';
import { branchContextInterceptor } from './core/services/branches';
import { sessionActivityInterceptor } from './core/services/session-keeper';
import { GlobalErrorHandler } from './core/errors/global-error-handler';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes, withComponentInputBinding()),
    { provide: TitleStrategy, useClass: DigipacTitleStrategy },
    provideHttpClient(withInterceptors([readOnlyInterceptor, branchContextInterceptor, authInterceptor, sessionActivityInterceptor, errorInterceptor])),
    { provide: ErrorHandler, useClass: GlobalErrorHandler },
    provideToastr({
      positionClass: 'toast-bottom-right',
      newestOnTop: true,
      maxOpened: 4,
      closeButton: true,
      progressBar: true,
      tapToDismiss: true,
      easeTime: 180,
    }),
  ],
};
