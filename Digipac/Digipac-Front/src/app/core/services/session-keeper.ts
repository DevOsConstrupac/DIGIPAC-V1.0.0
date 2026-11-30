import { HttpInterceptorFn } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { NavigationEnd, Router } from '@angular/router';
import { Subscription, filter } from 'rxjs';
import { environment } from '../../../environments/environment';
import { SILENT_REQUEST } from '../http/silent-request';
import { LogoutReason } from '../models/auth.models';
import { TimeClockStatus } from '../models/time-clock.model';
import { normalizeUtc } from '../../shared/time-ago';
import { Auth } from './auth';
import { TimeClockService } from './time-clock';
import { ToastService } from './toast';

/** Contador de la barra superior. paused: pestaña oculta o sin periodo abierto (la actividad no cuenta). */
export type WorkClockState = 'active' | 'idle' | 'paused';

export interface WorkClock {
  state: WorkClockState;
  /** Tiempo activo acumulado hoy (segundos), en vivo. */
  activeSeconds: number;
  /** Tiempo inactivo acumulado hoy según el último latido. */
  idleSeconds: number;
}

export interface SessionWarning {
  /** idle: vence por inactividad (se puede seguir); limit: termina la jornada de la sesión (no se puede extender). */
  kind: 'idle' | 'limit';
  secondsLeft: number;
}

/** Valores de respaldo para sesiones emitidas por una API anterior a 1.2.0 (sin política en la respuesta). */
const FALLBACK_LIFETIME_MINUTES = 30;
const FALLBACK_WARNING_MINUTES = 2;
/** Por debajo de esto el token ya no se puede alargar: la sesión llegó a su límite de jornada. */
const MIN_EXTENSION_MS = 60_000;
const USER_EVENTS = ['pointerdown', 'keydown', 'wheel', 'touchstart', 'scroll', 'pointermove'] as const;
const MUTATIONS = new Set(['POST', 'PUT', 'PATCH', 'DELETE']);

/**
 * Mantiene la sesión sin cortes mientras se usa el sistema y la cierra limpiamente cuando no:
 * - Actividad real = interacción (teclado, ratón, toque, scroll) con la pestaña visible, navegación y operaciones
 *   (POST/PUT/PATCH/DELETE); las peticiones de fondo (SILENT_REQUEST) no cuentan.
 * - Con actividad, renueva el token en silencio cuando le queda menos de la mitad de su vida, hasta el límite de jornada.
 * - Sin actividad, avisa WarningMinutes antes («Seguir conectado») y al vencer cierra la sesión (motivo Idle).
 * - Al llegar al límite de jornada avisa antes y cierra (motivo Limit): hay que volver a iniciar sesión.
 * - Manda el latido del reloj checador cada HeartbeatSeconds con «hace cuántos segundos hubo actividad».
 */
@Injectable({ providedIn: 'root' })
export class SessionKeeper {
  private readonly auth = inject(Auth);
  private readonly router = inject(Router);
  private readonly timeClock = inject(TimeClockService);
  private readonly toasts = inject(ToastService);

  readonly warning = signal<SessionWarning | null>(null);
  /** null: reloj checador apagado o sin sesión. Se sincroniza con la API en cada latido y avanza solo cada segundo. */
  readonly workClock = signal<WorkClock | null>(null);

  private running = false;
  private lastActivityAt = Date.now();
  private lastHeartbeatAt = Date.now();
  private refreshing = false;
  private expiring = false;
  private limitDismissed = false;
  private tickTimer: ReturnType<typeof setInterval> | null = null;
  private heartbeatTimer: ReturnType<typeof setInterval> | null = null;
  private navigation: Subscription | null = null;
  /** Último estado de la API y cuándo llegó (reloj local). */
  private synced: { status: TimeClockStatus; at: number } | null = null;
  /** Inicio del tramo activo en curso: la primera actividad después de más del umbral sin actividad. */
  private activeSince = Date.now();
  private readonly onUserEvent = () => this.markActivity();
  private readonly onVisibility = () => {
    if (document.visibilityState === 'visible') {
      this.markActivity();
      this.tick();
    }
  };

  /** Idempotente: se llama en cada navegación autenticada. */
  start(): void {
    if (this.running || !this.auth.isAuthenticated()) {
      return;
    }

    this.running = true;
    this.expiring = false;
    this.limitDismissed = false;
    this.lastActivityAt = Date.now();
    this.lastHeartbeatAt = Date.now();
    this.activeSince = Date.now();
    for (const name of USER_EVENTS) {
      document.addEventListener(name, this.onUserEvent, { passive: true, capture: true });
    }
    document.addEventListener('visibilitychange', this.onVisibility);
    this.navigation = this.router.events
      .pipe(filter((event) => event instanceof NavigationEnd))
      .subscribe(() => this.markActivity());

    this.tickTimer = setInterval(() => this.tick(), 1000);
    const policy = this.auth.getSession()?.timeClock;
    if (policy?.enabled) {
      this.heartbeatTimer = setInterval(() => this.heartbeat(), Math.max(30, policy.heartbeatSeconds) * 1000);
      this.timeClock.current().subscribe({ next: (status) => this.sync(status), error: () => undefined });
    }
  }

  stop(): void {
    if (!this.running) {
      return;
    }

    this.running = false;
    for (const name of USER_EVENTS) {
      document.removeEventListener(name, this.onUserEvent, { capture: true });
    }
    document.removeEventListener('visibilitychange', this.onVisibility);
    this.navigation?.unsubscribe();
    this.navigation = null;
    if (this.tickTimer) clearInterval(this.tickTimer);
    if (this.heartbeatTimer) clearInterval(this.heartbeatTimer);
    this.tickTimer = null;
    this.heartbeatTimer = null;
    this.warning.set(null);
    this.synced = null;
    this.workClock.set(null);
  }

  /** Interacción, navegación u operación del usuario (solo con la pestaña visible). */
  markActivity(now = Date.now()): void {
    if (typeof document !== 'undefined' && document.visibilityState === 'hidden') {
      return;
    }

    if (now - this.lastActivityAt > this.idleThresholdMs()) {
      this.activeSince = now; // vuelve de un tramo inactivo: ese hueco cuenta como inactivo
    }
    this.lastActivityAt = now;
    if (this.warning()?.kind === 'idle') {
      this.warning.set(null);
    }
  }

  /** «Seguir conectado» del aviso. */
  keepAlive(): void {
    this.markActivity();
    this.renew(true);
  }

  /** «Cerrar sesión» del aviso o del panel. */
  signOutNow(reason: LogoutReason = 'Logout'): void {
    this.stop();
    this.auth.signOut(reason).subscribe(() => void this.router.navigateByUrl('/login'));
  }

  dismissLimitWarning(): void {
    this.limitDismissed = true;
    this.warning.set(null);
  }

  /** Revisión periódica (cada segundo; pública para las pruebas). */
  tick(now = Date.now()): void {
    const session = this.auth.getSession();
    if (!session || this.expiring) {
      return;
    }

    this.updateWorkClock(now);

    const expiresAt = Date.parse(normalizeUtc(session.expiresAtUtc));
    if (Number.isNaN(expiresAt)) {
      return;
    }

    const lifetimeMs = (session.session?.accessTokenMinutes ?? FALLBACK_LIFETIME_MINUTES) * 60_000;
    const warningMs = (session.session?.warningMinutes ?? FALLBACK_WARNING_MINUTES) * 60_000;
    const limitAt = session.session ? Date.parse(normalizeUtc(session.session.sessionExpiresAtUtc)) : expiresAt;
    const remaining = expiresAt - now;
    const canExtend = session.session != null && limitAt - expiresAt >= MIN_EXTENSION_MS;

    if (remaining <= 1500) {
      this.expire(canExtend || limitAt - now > MIN_EXTENSION_MS ? 'Idle' : 'Limit');
      return;
    }

    // Hubo actividad desde que se emitió el token y ya pasó la mitad de su vida: renovar en silencio.
    const issuedAt = expiresAt - lifetimeMs;
    if (canExtend && this.lastActivityAt > issuedAt && remaining < lifetimeMs / 2) {
      this.renew(false);
    }

    if (remaining <= warningMs) {
      if (!canExtend) {
        this.warning.set(this.limitDismissed && remaining > 60_000 ? null : { kind: 'limit', secondsLeft: Math.ceil(remaining / 1000) });
      } else {
        // Con actividad la renovación ya lo habría alejado; si sigue aquí, no hubo actividad (o la red falló).
        this.warning.set({ kind: 'idle', secondsLeft: Math.ceil(remaining / 1000) });
      }
    } else if (this.warning()) {
      this.warning.set(null);
    }
  }

  /** Latido del reloj checador (público para las pruebas). */
  heartbeat(now = Date.now()): void {
    if (!this.auth.isAuthenticated()) {
      return;
    }

    const secondsSinceActivity = this.lastActivityAt > this.lastHeartbeatAt ? Math.max(0, Math.round((now - this.lastActivityAt) / 1000)) : null;
    this.lastHeartbeatAt = now;
    this.timeClock.heartbeat(secondsSinceActivity).subscribe({ next: (status) => this.sync(status, now), error: () => undefined });
  }

  /** Toma el acumulado de la API como base; el contador avanza localmente con la misma regla de umbral. */
  sync(status: TimeClockStatus, now = Date.now()): void {
    if (!status?.enabled) {
      this.synced = null;
      this.workClock.set(null);
      return;
    }

    this.synced = { status, at: now };
    this.updateWorkClock(now);
  }

  private updateWorkClock(now: number): void {
    const synced = this.synced;
    if (!synced) {
      return;
    }

    const base = synced.status.todayActiveSeconds ?? synced.status.activeSeconds;
    const idle = synced.status.todayIdleSeconds ?? synced.status.idleSeconds;
    const hidden = typeof document !== 'undefined' && document.visibilityState === 'hidden';
    const activeNow = now - this.lastActivityAt <= this.idleThresholdMs();
    // Solo se suma lo posterior a la base y al inicio del tramo activo; sin actividad, se congela en la última actividad.
    const from = Math.max(synced.at, this.activeSince);
    const until = activeNow && !hidden ? now : Math.min(now, this.lastActivityAt);
    const extra = synced.status.state === 'Out' ? 0 : Math.max(0, until - from) / 1000;
    const state: WorkClockState = hidden || synced.status.state === 'Out' ? 'paused' : activeNow ? 'active' : 'idle';
    this.workClock.set({ state, activeSeconds: Math.floor(base + extra), idleSeconds: idle });
  }

  private idleThresholdMs(): number {
    return (this.auth.getSession()?.timeClock?.idleThresholdMinutes ?? 5) * 60_000;
  }

  private renew(force: boolean): void {
    if (this.refreshing || (!force && !this.running)) {
      return;
    }

    this.refreshing = true;
    this.auth.refresh().subscribe({
      next: () => {
        this.refreshing = false;
        this.warning.set(null);
      },
      // Un 401 ya lo maneja el interceptor (cierra la sesión y lleva al login); otros errores se reintentan en el siguiente tick.
      error: () => {
        this.refreshing = false;
      },
    });
  }

  private expire(reason: LogoutReason): void {
    this.expiring = true;
    this.stop();
    this.toasts.show(
      'warning',
      'Sesión finalizada',
      reason === 'Limit'
        ? 'Se alcanzó el límite de la jornada de sesión. Inicia sesión de nuevo para continuar.'
        : 'Se cerró la sesión por inactividad. Inicia sesión de nuevo para continuar.',
    );
    this.auth.signOut(reason).subscribe(() => {
      this.expiring = false;
      void this.router.navigate(['/login'], { queryParams: { returnUrl: this.router.url } });
    });
  }
}

/** Las operaciones del usuario cuentan como actividad (las de fondo no). */
export const sessionActivityInterceptor: HttpInterceptorFn = (request, next) => {
  if (request.url.startsWith(environment.apiBaseUrl) && MUTATIONS.has(request.method) && !request.context.get(SILENT_REQUEST)) {
    inject(SessionKeeper).markActivity();
  }

  return next(request);
};
