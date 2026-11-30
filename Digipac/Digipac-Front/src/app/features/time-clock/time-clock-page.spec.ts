import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../../environments/environment';
import { TimeClockAccess, TimeClockKpis, TimeClockMe, TimeClockReport } from '../../core/models/time-clock.model';
import { isAllowedForReadOnly } from '../../core/interceptors/read-only.interceptor';
import { canAccess, hasAnyRole, TIME_CLOCK_DETAIL_ROLES, TIME_CLOCK_KPI_ROLES } from '../../core/security/access';
import { Auth } from '../../core/services/auth';
import { closeReasonLabel, formatClockMinutes, formatCounter, formatDuration, sessionEndLabel, timeClockParams } from '../../core/services/time-clock';
import { TimeClockPage } from './time-clock-page';

const api = `${environment.apiBaseUrl}/time-clock`;

const me = (access: TimeClockAccess | null = null): TimeClockMe => ({
  access,
  current: { enabled: true, state: 'Active', entryId: 7, clockInAtUtc: '2026-11-30T14:00:00Z', lastActivityAtUtc: '2026-11-30T15:00:00Z',
    activeSeconds: 3_300, idleSeconds: 600, idleThresholdMinutes: 5 },
  days: [{ userId: 'u1', username: 'ventas@digipac.test', role: 'Sales', warehouseId: 1, warehouseName: 'Matriz', businessDate: '2026-11-30',
    firstClockInAtUtc: '2026-11-30T14:00:00Z', lastClockOutAtUtc: null, open: true, entries: 1, activeSeconds: 3_300, idleSeconds: 600, totalSeconds: 3_900,
    activePercent: 84.6, detail: [], activities: 42, departmentId: null, departmentName: null }],
});

const kpis = (): TimeClockKpis => ({
  from: '2026-11-24', to: '2026-11-30', idleThresholdMinutes: 5, scope: 'Departments', scopeLabel: 'Departamentos a tu cargo',
  summary: { users: 2, days: 3, activeSeconds: 9_000, idleSeconds: 1_000, activePercent: 90, averageActivePerDaySeconds: 3_000,
    averageFirstClockInMinutes: 452, activities: 120, openNow: 1 },
  areas: [{ departmentId: 4, name: 'Recepción', warehouseName: 'Matriz', users: 2, days: 3, activeSeconds: 9_000, idleSeconds: 1_000,
    activePercent: 90, averageActivePerDaySeconds: 3_000, averageFirstClockInMinutes: 452 }],
  users: [{ userId: 'u1', username: 'recepcion@digipac.test', role: 'Sales', departmentName: 'Recepción', warehouseName: 'Matriz', days: 2,
    activeSeconds: 6_000, idleSeconds: 600, activePercent: 90.9, averageActivePerDaySeconds: 3_000, averageFirstClockInMinutes: 450, activities: 80 }],
  daily: [{ date: '2026-11-30', users: 2, activeSeconds: 3_000, idleSeconds: 200, activePercent: 93.8 }],
  departments: [{ id: 4, name: 'Recepción', warehouseName: 'Matriz' }],
});

const report = (): TimeClockReport => ({
  from: '2026-11-30', to: '2026-11-30', idleThresholdMinutes: 5, autoClockOutMinutes: 120,
  summary: { users: 2, days: 2, activeSeconds: 7_200, idleSeconds: 1_800, totalSeconds: 9_000, activePercent: 80, openNow: 1 },
  byUser: [
    { userId: 'u1', username: 'ventas@digipac.test', role: 'Sales', warehouseName: 'Matriz', days: 1, activeSeconds: 3_600, idleSeconds: 0, totalSeconds: 3_600, activePercent: 100,
      activities: 30, departmentName: 'Mostrador' },
    { userId: 'u2', username: 'almacen@digipac.test', role: 'Warehouse', warehouseName: 'Matriz', days: 1, activeSeconds: 3_600, idleSeconds: 1_800, totalSeconds: 5_400, activePercent: 66.7,
      activities: 12, departmentName: null },
  ],
  rows: [
    { userId: 'u2', username: 'almacen@digipac.test', role: 'Warehouse', warehouseId: 1, warehouseName: 'Matriz', businessDate: '2026-11-30',
      firstClockInAtUtc: '2026-11-30T14:00:00Z', lastClockOutAtUtc: '2026-11-30T15:30:00Z', open: false, entries: 1, activeSeconds: 3_600, idleSeconds: 1_800,
      totalSeconds: 5_400, activePercent: 66.7,
      detail: [{ id: 3, clockInAtUtc: '2026-11-30T14:00:00Z', clockOutAtUtc: '2026-11-30T15:30:00Z', lastActivityAtUtc: '2026-11-30T15:30:00Z',
        activeSeconds: 3_600, idleSeconds: 1_800, status: 'Closed', closeReason: 'Logout' }], activities: 12, departmentId: null, departmentName: null },
  ],
});

async function setup(role: string) {
  await TestBed.configureTestingModule({
    imports: [TimeClockPage],
    providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), provideToastr(),
      { provide: Auth, useValue: { getRole: () => role, getSession: () => null } }],
  }).compileComponents();
  const http = TestBed.inject(HttpTestingController);
  const fixture = TestBed.createComponent(TimeClockPage);
  fixture.detectChanges();
  return { http, fixture, page: fixture.componentInstance, text: () => (fixture.nativeElement as HTMLElement).textContent ?? '' };
}

describe('Reloj checador', () => {
  afterEach(() => vi.restoreAllMocks());

  it('todos ven su jornada; el chequeo completo es de IT y Administración; los KPIs, además, de Dirección y Supervisión', () => {
    for (const role of ['Sales', 'Warehouse', 'Driver', 'Accounting', 'Purchasing']) {
      expect(canAccess(role, 'timeClock')).toBe(true);
      expect(hasAnyRole(role, TIME_CLOCK_DETAIL_ROLES)).toBe(false);
      expect(hasAnyRole(role, TIME_CLOCK_KPI_ROLES)).toBe(false);
    }
    for (const role of ['IT', 'Administrator']) expect(hasAnyRole(role, TIME_CLOCK_DETAIL_ROLES)).toBe(true);
    for (const role of ['Direction', 'Supervisor']) {
      expect(hasAnyRole(role, TIME_CLOCK_DETAIL_ROLES)).toBe(false);
      expect(hasAnyRole(role, TIME_CLOCK_KPI_ROLES)).toBe(true);
    }
  });

  it('el latido y la sesión siguen permitidos a los roles de solo lectura', () => {
    expect(isAllowedForReadOnly('POST', `${api}/heartbeat`)).toBe(true);
    expect(isAllowedForReadOnly('POST', `${environment.apiBaseUrl}/Auth/refresh`)).toBe(true);
    expect(isAllowedForReadOnly('POST', `${environment.apiBaseUrl}/Auth/logout`)).toBe(true);
    expect(isAllowedForReadOnly('POST', `${api}/report`)).toBe(false);
  });

  it('formatea duraciones, horas, contador y motivos, y solo manda los filtros capturados', () => {
    expect(formatDuration(3_725)).toBe('1 h 02 min');
    expect(formatDuration(59)).toBe('0 min');
    expect(formatCounter(3_725)).toBe('1:02:05');
    expect(formatCounter(-4)).toBe('0:00:00');
    expect(formatClockMinutes(452)).toBe('07:32');
    expect(formatClockMinutes(null)).toBe('—');
    expect(closeReasonLabel('Inactivity')).toBe('Por inactividad');
    expect(closeReasonLabel(null)).toBe('En curso');
    expect(sessionEndLabel('Limit', false)).toBe('Límite de jornada');
    expect(sessionEndLabel(null, true)).toBe('Activa');
    expect(timeClockParams({ from: '2026-11-01', to: null, warehouseId: null }).keys()).toEqual(['from']);
    expect(timeClockParams({ departmentId: 4 }).get('departmentId')).toBe('4');
  });

  it('Ventas ve solo su jornada (sin pestañas) con el acumulado del día', async () => {
    const { http, fixture, page, text } = await setup('Sales');
    http.expectOne(`${api}/me`).flush(me({ detail: false, kpis: false, kpiScope: null }));
    fixture.detectChanges();

    expect(page.canSeeKpis()).toBe(false);
    expect(page.canSeeDetail()).toBe(false);
    expect(text()).toContain('Activo');
    expect(text()).toContain('55 min');
    expect(text()).toContain('30/11/2026');
    expect(text()).not.toContain('KPIs por área');
    expect(text()).not.toContain('Chequeo de jornada');
    http.verify();
  });

  it('el encargado de un departamento (rol Ventas) ve los KPIs de sus áreas, sin chequeo completo ni selector de sucursal', async () => {
    const { http, fixture, page, text } = await setup('Sales');
    http.expectOne(`${api}/me`).flush(me({ detail: false, kpis: true, kpiScope: 'Departments' }));
    fixture.detectChanges();
    expect(text()).toContain('KPIs por área');
    expect(text()).not.toContain('Chequeo de jornada');

    page.select('kpis');
    const request = http.expectOne((req) => req.url === `${api}/kpis`);
    expect(request.request.params.has('warehouseId')).toBe(false);
    request.flush(kpis());
    fixture.detectChanges();

    expect(page.canPickWarehouse()).toBe(false);
    expect(text()).toContain('Departamentos a tu cargo');
    expect(text()).toContain('Recepción');
    expect(text()).toContain('07:32');
    expect(text()).toContain('90 %');
    http.verify();
  });

  it('Dirección ve KPIs de todas las sucursales pero no el chequeo completo', async () => {
    const { http, fixture, page, text } = await setup('Direction');
    http.expectOne(`${api}/me`).flush(me({ detail: false, kpis: true, kpiScope: 'All' }));
    fixture.detectChanges();
    expect(text()).not.toContain('Chequeo de jornada');

    page.select('kpis');
    http.expectOne((req) => req.url === `${api}/kpis`).flush(kpis());
    http.expectOne((req) => req.url.endsWith('/warehouses')).flush([{ id: 2, code: 'MTZ', name: 'Matriz' }]);
    page.kpiWarehouseId = 2;
    page.kpiDepartmentId = 4;
    page.loadKpis();
    const second = http.expectOne((req) => req.url === `${api}/kpis`);
    expect(second.request.params.get('warehouseId')).toBe('2');
    expect(second.request.params.get('departmentId')).toBe('4');
    second.flush(kpis());
    expect(page.canPickWarehouse()).toBe(true);
    http.verify();
  });

  it('Administración abre el chequeo completo: filtra, ve periodos, consulta sesiones y exporta a Excel', async () => {
    const { http, fixture, page, text } = await setup('Administrator');
    http.expectOne(`${api}/me`).flush(me({ detail: true, kpis: true, kpiScope: 'All' }));
    fixture.detectChanges();
    page.select('detail');
    http.expectOne((req) => req.url === `${api}/report`).flush(report());
    http.expectOne((req) => req.url.endsWith('/warehouses')).flush([{ id: 2, code: 'MTZ', name: 'Matriz' }]);
    fixture.detectChanges();

    expect(text()).toContain('Mostrador');
    page.search.set('mostr');
    expect(page.filteredUsers().map((user) => user.userId)).toEqual(['u1']);
    page.search.set('almac');
    page.toggle(page.filteredRows()[0]);
    fixture.detectChanges();
    expect(text()).toContain('Cerró sesión');

    page.loadSessions(report().byUser[1]);
    const sessions = http.expectOne((req) => req.url === `${api}/sessions`);
    expect(sessions.request.params.get('userId')).toBe('u2');
    sessions.flush({ userId: 'u2', username: 'almacen@digipac.test', role: 'Warehouse', from: '2026-11-30', to: '2026-11-30', sessions: [
      { id: 's1', startedAtUtc: '2026-11-30T14:00:00Z', endedAtUtc: '2026-11-30T15:30:00Z', endReason: 'Logout', tokenExpiresAtUtc: '2026-11-30T16:00:00Z',
        maxExpiresAtUtc: '2026-12-01T00:00:00Z', refreshCount: 3, live: false, ipAddress: '10.0.0.8', userAgent: 'Chrome' }] });
    fixture.detectChanges();
    expect(text()).toContain('Sesiones de almacen@digipac.test');
    expect(text()).toContain('10.0.0.8');

    page.warehouseId = 2;
    const created = vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:demo');
    vi.spyOn(URL, 'revokeObjectURL').mockImplementation(() => undefined);
    page.export();
    const download = http.expectOne((req) => req.url === `${api}/report/export`);
    expect(download.request.params.get('warehouseId')).toBe('2');
    download.flush(new Blob(['x']), { headers: { 'content-disposition': 'attachment; filename=reloj-checador_20261130-20261130.xlsx' } });
    expect(created).toHaveBeenCalled();
    http.verify();
  });

  it('rechaza un periodo invertido sin llamar a la API', async () => {
    const { http, page } = await setup('IT');
    http.expectOne(`${api}/me`).flush(me({ detail: true, kpis: true, kpiScope: 'All' }));
    page.from = '2026-11-30';
    page.to = '2026-11-01';
    page.loadReport();
    page.kpiFrom = '2026-11-30';
    page.kpiTo = '2026-11-01';
    page.loadKpis();
    http.expectNone(`${api}/report`);
    http.expectNone(`${api}/kpis`);
  });
});
