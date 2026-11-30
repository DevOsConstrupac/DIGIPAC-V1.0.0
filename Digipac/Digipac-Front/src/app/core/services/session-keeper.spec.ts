import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { of } from 'rxjs';
import { LoginResponse } from '../models/auth.models';
import { TimeClockStatus } from '../models/time-clock.model';
import { Auth } from './auth';
import { SessionKeeper } from './session-keeper';
import { TimeClockService } from './time-clock';
import { ToastService } from './toast';

const T0 = Date.parse('2026-11-30T15:00:00Z');
const min = 60_000;

function session(expiresAt: number, limitAt: number, overrides: Partial<LoginResponse> = {}): LoginResponse {
  return {
    accessToken: 'token', tokenType: 'Bearer', expiresAtUtc: new Date(expiresAt).toISOString(), username: 'ventas@digipac.test', role: 'Sales',
    session: { accessTokenMinutes: 60, warningMinutes: 5, maxSessionHours: 10, sessionExpiresAtUtc: new Date(limitAt).toISOString() },
    timeClock: { enabled: true, heartbeatSeconds: 60, idleThresholdMinutes: 5 },
    ...overrides,
  };
}

function setup(current: { value: LoginResponse | null }) {
  const auth = {
    getSession: () => current.value,
    isAuthenticated: () => current.value !== null,
    refresh: vi.fn(() => {
      current.value = session(Date.now() + 60 * min, Date.parse(current.value!.session!.sessionExpiresAtUtc));
      return of(current.value);
    }),
    signOut: vi.fn(() => of(undefined)),
  };
  const heartbeat = vi.fn((_seconds: number | null) => of(status({ todayActiveSeconds: 700 })));
  const currentStatus = vi.fn(() => of(status()));
  const toasts = { show: vi.fn() };
  const router = { url: '/sales', events: of(), navigate: vi.fn(() => Promise.resolve(true)), navigateByUrl: vi.fn(() => Promise.resolve(true)) };
  TestBed.configureTestingModule({
    providers: [
      { provide: Auth, useValue: auth },
      { provide: TimeClockService, useValue: { heartbeat, current: currentStatus } },
      { provide: ToastService, useValue: toasts },
      { provide: Router, useValue: router },
    ],
  });
  return { keeper: TestBed.inject(SessionKeeper), auth, heartbeat, currentStatus, toasts, router };
}

function status(overrides: Partial<TimeClockStatus> = {}): TimeClockStatus {
  return {
    enabled: true, state: 'Active', entryId: 1, clockInAtUtc: '2026-11-30T14:00:00Z', lastActivityAtUtc: '2026-11-30T15:00:00Z',
    activeSeconds: 600, idleSeconds: 60, idleThresholdMinutes: 5, todayActiveSeconds: 600, todayIdleSeconds: 60, ...overrides,
  };
}

describe('SessionKeeper (renovación silenciosa y aviso previo)', () => {
  afterEach(() => vi.restoreAllMocks());

  it('con actividad renueva en silencio pasada la mitad de la vida del token, nunca sin actividad', () => {
    const current = { value: session(T0 + 60 * min, T0 + 10 * 60 * min) as LoginResponse | null };
    const { keeper, auth } = setup(current);
    keeper.start();

    keeper.tick(T0 + 20 * min);              // a 40 min del vencimiento: todavía no
    keeper.markActivity(T0 + 25 * min);
    keeper.tick(T0 + 25 * min);
    expect(auth.refresh).not.toHaveBeenCalled();

    keeper.markActivity(T0 + 35 * min);      // menos de la mitad (25 min) y hubo actividad
    keeper.tick(T0 + 35 * min);
    expect(auth.refresh).toHaveBeenCalledTimes(1);
    keeper.stop();
  });

  it('sin actividad avisa 5 minutos antes, «Seguir conectado» renueva y al vencer cierra por inactividad', () => {
    vi.spyOn(Date, 'now').mockReturnValue(T0);
    const current = { value: session(T0 + 60 * min, T0 + 10 * 60 * min) as LoginResponse | null };
    const { keeper, auth, toasts, router } = setup(current);
    keeper.start();

    keeper.tick(T0 + 54 * min);
    expect(keeper.warning()).toBeNull();
    keeper.tick(T0 + 56 * min);
    expect(keeper.warning()).toEqual({ kind: 'idle', secondsLeft: 240 });

    keeper.keepAlive();
    expect(auth.refresh).toHaveBeenCalledTimes(1);
    expect(keeper.warning()).toBeNull();

    keeper.tick(Date.parse(current.value!.expiresAtUtc) - 1_000);
    expect(auth.signOut).toHaveBeenCalledWith('Idle');
    expect(toasts.show).toHaveBeenCalledWith('warning', 'Sesión finalizada', expect.stringContaining('inactividad'));
    expect(router.navigate).toHaveBeenCalledWith(['/login'], { queryParams: { returnUrl: '/sales' } });
  });

  it('al acercarse el límite de jornada avisa sin ofrecer extender y cierra con motivo Limit', () => {
    const limit = T0 + 10 * 60 * min;
    const current = { value: session(limit, limit) as LoginResponse | null };
    const { keeper, auth } = setup(current);
    keeper.start();

    keeper.markActivity(limit - 20 * min);
    keeper.tick(limit - 20 * min);
    expect(auth.refresh).not.toHaveBeenCalled(); // ya no se puede alargar
    keeper.tick(limit - 3 * min);
    expect(keeper.warning()?.kind).toBe('limit');

    keeper.tick(limit - 500);
    expect(auth.signOut).toHaveBeenCalledWith('Limit');
  });

  it('el latido manda hace cuántos segundos hubo actividad, o null si no la hubo', () => {
    const current = { value: session(T0 + 60 * min, T0 + 10 * 60 * min) as LoginResponse | null };
    const { keeper, heartbeat } = setup(current);
    vi.spyOn(Date, 'now').mockReturnValue(T0);
    keeper.start();

    keeper.markActivity(T0 + 30_000);
    keeper.heartbeat(T0 + 60_000);
    expect(heartbeat).toHaveBeenLastCalledWith(30);
    keeper.heartbeat(T0 + 120_000);
    expect(heartbeat).toHaveBeenLastCalledWith(null);
    keeper.stop();
  });

  it('el contador de la barra avanza con actividad, se detiene sin ella y se pausa con la pestaña oculta', () => {
    vi.spyOn(Date, 'now').mockReturnValue(T0);
    const current = { value: session(T0 + 60 * min, T0 + 10 * 60 * min) as LoginResponse | null };
    const { keeper, currentStatus } = setup(current);
    keeper.start();
    expect(currentStatus).toHaveBeenCalledTimes(1);           // estado inicial sin esperar al primer latido
    expect(keeper.workClock()).toEqual({ state: 'active', activeSeconds: 600, idleSeconds: 60 });

    keeper.markActivity(T0 + 60_000);
    keeper.tick(T0 + 90_000);
    expect(keeper.workClock()).toEqual({ state: 'active', activeSeconds: 690, idleSeconds: 60 });

    keeper.tick(T0 + 60_000 + 6 * min);                       // más de 5 min sin actividad: inactivo y congelado
    expect(keeper.workClock()).toEqual({ state: 'idle', activeSeconds: 660, idleSeconds: 60 });

    const visibility = vi.spyOn(document, 'visibilityState', 'get').mockReturnValue('hidden');
    keeper.tick(T0 + 60_000 + 7 * min);
    expect(keeper.workClock()?.state).toBe('paused');
    visibility.mockRestore();
    keeper.stop();
    expect(keeper.workClock()).toBeNull();
  });

  it('el latido toma el acumulado del día de la API como nueva base; reloj apagado = sin contador', () => {
    vi.spyOn(Date, 'now').mockReturnValue(T0);
    const current = { value: session(T0 + 60 * min, T0 + 10 * 60 * min) as LoginResponse | null };
    const { keeper } = setup(current);
    keeper.start();
    keeper.markActivity(T0 + 10_000);
    keeper.heartbeat(T0 + 20_000);
    expect(keeper.workClock()?.activeSeconds).toBe(700);

    keeper.sync(status({ state: 'Out' }), T0 + 30_000);
    expect(keeper.workClock()?.state).toBe('paused');
    keeper.sync(status({ enabled: false }), T0 + 40_000);
    expect(keeper.workClock()).toBeNull();
    keeper.stop();
  });

  it('la actividad con la pestaña oculta no cuenta', () => {
    const current = { value: session(T0 + 60 * min, T0 + 10 * 60 * min) as LoginResponse | null };
    const { keeper, heartbeat } = setup(current);
    vi.spyOn(Date, 'now').mockReturnValue(T0);
    keeper.start();
    const visibility = vi.spyOn(document, 'visibilityState', 'get').mockReturnValue('hidden');

    keeper.markActivity(T0 + 30_000);
    keeper.heartbeat(T0 + 60_000);
    expect(heartbeat).toHaveBeenLastCalledWith(null);
    visibility.mockRestore();
    keeper.stop();
  });
});
