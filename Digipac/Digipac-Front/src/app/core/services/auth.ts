import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, finalize, map, of, tap, timeout } from 'rxjs';

import { environment } from '../../../environments/environment';
import { silentContext } from '../http/silent-request';
import {
  LoginRequest,
  LoginResponse,
  LogoutReason,
  CurrentUser,
  PasswordResetAccepted,
  PasswordResetTokenInfo,
} from '../models/auth.models';

@Injectable({
  providedIn: 'root',
})
export class Auth {
  private readonly http = inject(HttpClient);

  private readonly tokenStorageKey = 'digipac_access_token';
  private readonly sessionStorageKey = 'digipac_session';

  login(request: LoginRequest): Observable<LoginResponse> {
    return this.http
      .post<LoginResponse>(
        `${environment.apiBaseUrl}/Auth/login`,
        request,
      )
      .pipe(tap((response) => this.storeSession(response)));
  }

  /** Renovación silenciosa (SessionKeeper la pide solo con actividad reciente). Un 401 cierra la sesión. */
  refresh(): Observable<LoginResponse> {
    return this.http
      .post<LoginResponse>(`${environment.apiBaseUrl}/Auth/refresh`, {}, { context: silentContext() })
      .pipe(tap((response) => this.storeSession(response)));
  }

  /**
   * Cierre limpio: avisa a la API (termina la sesión y registra la salida en el reloj checador) y borra la sesión local
   * pase lo que pase con la red.
   */
  signOut(reason: LogoutReason = 'Logout'): Observable<void> {
    if (!this.getToken()) {
      this.logout();
      return of(undefined);
    }

    return this.http.post<void>(`${environment.apiBaseUrl}/Auth/logout`, { reason }, { context: silentContext() }).pipe(
      timeout(5000),
      catchError(() => of(undefined)),
      map(() => undefined),
      finalize(() => this.logout()),
    );
  }

  private storeSession(response: LoginResponse): void {
    sessionStorage.setItem(this.tokenStorageKey, response.accessToken);
    sessionStorage.setItem(this.sessionStorageKey, JSON.stringify(response));
  }

  me(): Observable<CurrentUser> {
    return this.http.get<CurrentUser>(`${environment.apiBaseUrl}/Auth/me`);
  }

  requestPasswordReset(identifier: string): Observable<PasswordResetAccepted> {
    return this.http.post<PasswordResetAccepted>(`${environment.apiBaseUrl}/Auth/password-reset/request`, { identifier });
  }

  validatePasswordReset(token: string): Observable<PasswordResetTokenInfo> {
    return this.http.post<PasswordResetTokenInfo>(`${environment.apiBaseUrl}/Auth/password-reset/validate`, { token });
  }

  confirmPasswordReset(token: string, newPassword: string): Observable<void> {
    return this.http.post<void>(`${environment.apiBaseUrl}/Auth/password-reset/confirm`, { token, newPassword });
  }

  getToken(): string | null {
    return sessionStorage.getItem(this.tokenStorageKey);
  }

  getSession(): LoginResponse | null {
    const value = sessionStorage.getItem(
      this.sessionStorageKey,
    );

    if (!value) {
      return null;
    }

    try {
      return JSON.parse(value) as LoginResponse;
    } catch {
      this.logout();
      return null;
    }
  }

  isAuthenticated(): boolean {
    const token = this.getToken();

    if (!token) {
      return false;
    }

    const session = this.getSession();

    if (!session) {
      return false;
    }

    const expiration = new Date(
      session.expiresAtUtc,
    ).getTime();

    if (Number.isNaN(expiration)) {
      this.logout();
      return false;
    }

    if (expiration <= Date.now()) {
      this.logout();
      return false;
    }

    return true;
  }

  getRole(): string | null {
    return this.getSession()?.role ?? null;
  }

  logout(): void {
    sessionStorage.removeItem(this.tokenStorageKey);
    sessionStorage.removeItem(this.sessionStorageKey);
    // La sucursal de trabajo es de la sesión: el siguiente usuario empieza sin contexto.
    sessionStorage.removeItem('digipac.branchContext');
  }
}
