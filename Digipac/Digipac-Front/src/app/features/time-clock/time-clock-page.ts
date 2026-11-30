import { DecimalPipe } from '@angular/common';
import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { toAppError } from '../../core/errors/app-error';
import {
  TimeClockAccess, TimeClockDayRow, TimeClockFilter, TimeClockKpis, TimeClockMe, TimeClockReport, TimeClockUserTotal, UserSessions,
} from '../../core/models/time-clock.model';
import { WarehouseSummary } from '../../core/models/warehouses.model';
import { OVERSIGHT_ROLES, TIME_CLOCK_DETAIL_ROLES, TIME_CLOCK_KPI_ROLES, hasAnyRole, roleLabel } from '../../core/security/access';
import { saveFile } from '../../core/services/accounting';
import { Auth } from '../../core/services/auth';
import { SessionKeeper } from '../../core/services/session-keeper';
import {
  TimeClockService, closeReasonLabel, formatClockMinutes, formatDuration, sessionEndLabel, timeClockStateLabel,
} from '../../core/services/time-clock';
import { ToastService } from '../../core/services/toast';
import { WarehousesService } from '../../core/services/warehouses';
import { UtcDatePipe } from '../../shared/utc-date.pipe';

export type TimeClockTab = 'me' | 'kpis' | 'detail';

const iso = (date: Date) =>
  `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;
const daysAgo = (days: number) => { const date = new Date(); date.setDate(date.getDate() - days); return iso(date); };

/**
 * Reloj checador y chequeo de jornada.
 * - «Mi jornada»: todos (lo propio).
 * - «KPIs por área» (RH y gerencia): IT, Administración y Dirección (todas las sucursales), Supervisión (su sucursal) y el
 *   encargado de cada departamento (sus áreas). La API decide el alcance; la página solo lo muestra.
 * - «Chequeo de jornada» (detalle por usuario, periodos, sesiones y Excel): solo IT y Administración.
 * Todo es de consulta, así que funciona igual para los roles de solo lectura.
 */
@Component({
  selector: 'app-time-clock-page',
  imports: [FormsModule, RouterLink, DecimalPipe, UtcDatePipe],
  template: `
<div class="page">
  <header class="page-header">
    <div>
      <a class="back-link" routerLink="/dashboard">Panel principal</a>
      <p class="eyebrow">Administración</p>
      <h1>Reloj checador y chequeo de jornada</h1>
      <p class="page-description">
        La entrada se registra al iniciar sesión y la salida al cerrarla. El tiempo entre dos actividades reales (teclado, ratón,
        navegación u operaciones con la pestaña visible) cuenta como <strong>activo</strong> si no pasa de
        {{ threshold() }} min; si pasa, todo ese intervalo cuenta como <strong>inactivo</strong>. Solo se guardan horas y
        contadores, nunca qué se escribió o se consultó.
      </p>
    </div>
  </header>

  @if (canSeeKpis() || canSeeDetail()) {
    <nav class="tabs" role="tablist" aria-label="Vistas del reloj checador">
      <button type="button" role="tab" class="tabs__tab" [class.tabs__tab--active]="tab() === 'me'" [attr.aria-selected]="tab() === 'me'" (click)="select('me')">Mi jornada</button>
      @if (canSeeKpis()) {
        <button type="button" role="tab" class="tabs__tab" [class.tabs__tab--active]="tab() === 'kpis'" [attr.aria-selected]="tab() === 'kpis'" (click)="select('kpis')">KPIs por área</button>
      }
      @if (canSeeDetail()) {
        <button type="button" role="tab" class="tabs__tab" [class.tabs__tab--active]="tab() === 'detail'" [attr.aria-selected]="tab() === 'detail'" (click)="select('detail')">Chequeo de jornada</button>
      }
    </nav>
  }

  @switch (tab()) {
    @case ('me') {
      @if (me(); as data) {
        <section class="kpis" aria-label="Mi jornada de hoy">
          <div class="kpi card"><span>Estado</span>
            <strong><span class="state" [class]="'state state--' + data.current.state.toLowerCase()">{{ stateLabel(data.current.state) }}</span></strong>
            @if (!data.current.enabled) { <small>El reloj checador está desactivado.</small> }</div>
          <div class="kpi card"><span>Entrada</span><strong>{{ data.current.clockInAtUtc ? (data.current.clockInAtUtc | utcDate: 'HH:mm') : '—' }}</strong>
            <small>Periodo en curso</small></div>
          <div class="kpi card"><span>Tiempo activo hoy</span><strong>{{ duration(liveActive() ?? data.current.todayActiveSeconds ?? data.current.activeSeconds) }}</strong>
            <small>Se actualiza en vivo</small></div>
          <div class="kpi card"><span>Tiempo inactivo hoy</span><strong>{{ duration(data.current.todayIdleSeconds ?? data.current.idleSeconds) }}</strong>
            <small>Más de {{ threshold() }} min sin actividad</small></div>
        </section>
        <h2 class="section-title">Mis últimos días</h2>
        <div class="card table-card">
          <table class="data-table" aria-label="Mis días en el reloj checador">
            <thead><tr><th scope="col">Fecha</th><th scope="col">Entrada</th><th scope="col">Salida</th><th scope="col" class="num">Periodos</th>
              <th scope="col" class="num">Actividades</th><th scope="col" class="num">Activo</th><th scope="col" class="num">Inactivo</th><th scope="col" class="num">% activo</th></tr></thead>
            <tbody>
              @for (row of data.days; track row.businessDate) {
                <tr><td>{{ day(row.businessDate) }}</td><td>{{ row.firstClockInAtUtc | utcDate: 'HH:mm' }}</td>
                  <td>{{ row.open ? 'En curso' : (row.lastClockOutAtUtc | utcDate: 'HH:mm') }}</td><td class="num">{{ row.entries }}</td>
                  <td class="num">{{ row.activities }}</td><td class="num">{{ duration(row.activeSeconds) }}</td><td class="num">{{ duration(row.idleSeconds) }}</td>
                  <td class="num">{{ row.activePercent | number: '1.0-1' }} %</td></tr>
              } @empty { <tr><td colspan="8" class="empty-row">Sin registros en los últimos 7 días.</td></tr> }
            </tbody>
          </table>
        </div>
      } @else if (!busy()) { <p class="empty-row">No se pudo cargar tu jornada.</p> }
    }

    @case ('kpis') {
      <form class="card filters" (ngSubmit)="loadKpis()" aria-label="Filtros de KPIs">
        <label class="field"><span>Desde</span><input name="kfrom" type="date" [(ngModel)]="kpiFrom" required /></label>
        <label class="field"><span>Hasta</span><input name="kto" type="date" [(ngModel)]="kpiTo" required /></label>
        @if (canPickWarehouse()) {
          <label class="field"><span>Sucursal</span>
            <select name="kwarehouse" [(ngModel)]="kpiWarehouseId">
              <option [ngValue]="null">Todas</option>
              @for (warehouse of warehouses(); track warehouse.id) { <option [ngValue]="warehouse.id">{{ warehouse.name }}</option> }
            </select></label>
        }
        <label class="field"><span>Área</span>
          <select name="kdepartment" [(ngModel)]="kpiDepartmentId">
            <option [ngValue]="null">Todas mis áreas</option>
            @for (department of kpis()?.departments ?? []; track department.id) {
              <option [ngValue]="department.id">{{ department.name }}@if (department.warehouseName) { · {{ department.warehouseName }} }</option>
            }
          </select></label>
        <button type="submit" class="btn btn--primary" [disabled]="busy()" [attr.aria-busy]="busy()">Actualizar</button>
      </form>

      @if (kpis(); as k) {
        <p class="hint">Alcance: <strong>{{ k.scopeLabel }}</strong> · del {{ day(k.from) }} al {{ day(k.to) }} · inactivo = más de {{ k.idleThresholdMinutes }} min sin actividad.
          El área es el departamento asignado a cada usuario en «Usuarios y roles».</p>
        <section class="kpis" aria-label="Indicadores del periodo">
          <div class="kpi card"><span>Personas</span><strong>{{ k.summary.users }}</strong><small>{{ k.summary.days }} jornadas</small></div>
          <div class="kpi card"><span>% tiempo activo</span><strong>{{ k.summary.activePercent | number: '1.0-1' }} %</strong>
            <small>{{ duration(k.summary.activeSeconds) }} activo · {{ duration(k.summary.idleSeconds) }} inactivo</small></div>
          <div class="kpi card"><span>Activo promedio por jornada</span><strong>{{ duration(k.summary.averageActivePerDaySeconds) }}</strong></div>
          <div class="kpi card"><span>Entrada promedio</span><strong>{{ clock(k.summary.averageFirstClockInMinutes) }}</strong><small>hora local</small></div>
          <div class="kpi card"><span>Con sesión abierta</span><strong>{{ k.summary.openNow }}</strong><small>ahora</small></div>
        </section>

        <h2 class="section-title">Por área</h2>
        <div class="card table-card">
          <table class="data-table" aria-label="KPIs por área">
            <thead><tr><th scope="col">Área</th><th scope="col">Sucursal</th><th scope="col" class="num">Personas</th><th scope="col" class="num">Jornadas</th>
              <th scope="col" class="num">Activo</th><th scope="col" class="num">Inactivo</th><th scope="col">% activo</th>
              <th scope="col" class="num">Activo / jornada</th><th scope="col" class="num">Entrada prom.</th></tr></thead>
            <tbody>
              @for (area of k.areas; track area.departmentId ?? 0) {
                <tr><td>{{ area.name }}</td><td>{{ area.warehouseName ?? '—' }}</td><td class="num">{{ area.users }}</td><td class="num">{{ area.days }}</td>
                  <td class="num">{{ duration(area.activeSeconds) }}</td><td class="num">{{ duration(area.idleSeconds) }}</td>
                  <td class="pct"><span class="bar" aria-hidden="true"><span [style.width.%]="area.activePercent"></span></span>{{ area.activePercent | number: '1.0-1' }} %</td>
                  <td class="num">{{ duration(area.averageActivePerDaySeconds) }}</td><td class="num">{{ clock(area.averageFirstClockInMinutes) }}</td></tr>
              } @empty { <tr><td colspan="9" class="empty-row">Sin registros en el periodo.</td></tr> }
            </tbody>
          </table>
        </div>

        <h2 class="section-title">Por persona</h2>
        <div class="card table-card">
          <table class="data-table" aria-label="KPIs por persona">
            <thead><tr><th scope="col">Usuario</th><th scope="col">Rol</th><th scope="col">Área</th><th scope="col" class="num">Jornadas</th>
              <th scope="col" class="num">Activo</th><th scope="col" class="num">Inactivo</th><th scope="col">% activo</th>
              <th scope="col" class="num">Activo / jornada</th><th scope="col" class="num">Entrada prom.</th><th scope="col" class="num">Actividades</th></tr></thead>
            <tbody>
              @for (user of k.users; track user.userId) {
                <tr><td class="truncate" [title]="user.username">{{ user.username }}</td><td>{{ role(user.role) }}</td><td>{{ user.departmentName ?? 'Sin departamento' }}</td>
                  <td class="num">{{ user.days }}</td><td class="num">{{ duration(user.activeSeconds) }}</td><td class="num">{{ duration(user.idleSeconds) }}</td>
                  <td class="pct"><span class="bar" aria-hidden="true"><span [style.width.%]="user.activePercent"></span></span>{{ user.activePercent | number: '1.0-1' }} %</td>
                  <td class="num">{{ duration(user.averageActivePerDaySeconds) }}</td><td class="num">{{ clock(user.averageFirstClockInMinutes) }}</td><td class="num">{{ user.activities }}</td></tr>
              } @empty { <tr><td colspan="10" class="empty-row">Sin registros en el periodo.</td></tr> }
            </tbody>
          </table>
        </div>

        <h2 class="section-title">Por día</h2>
        <div class="card table-card">
          <table class="data-table" aria-label="Tendencia por día">
            <thead><tr><th scope="col">Fecha</th><th scope="col" class="num">Personas</th><th scope="col" class="num">Activo</th><th scope="col" class="num">Inactivo</th><th scope="col">% activo</th></tr></thead>
            <tbody>
              @for (d of k.daily; track d.date) {
                <tr><td>{{ day(d.date) }}</td><td class="num">{{ d.users }}</td><td class="num">{{ duration(d.activeSeconds) }}</td><td class="num">{{ duration(d.idleSeconds) }}</td>
                  <td class="pct"><span class="bar" aria-hidden="true"><span [style.width.%]="d.activePercent"></span></span>{{ d.activePercent | number: '1.0-1' }} %</td></tr>
              }
            </tbody>
          </table>
        </div>
      }
    }

    @case ('detail') {
      <form class="card filters" (ngSubmit)="loadReport()" aria-label="Filtros del chequeo de jornada">
        <label class="field"><span>Desde</span><input name="from" type="date" [(ngModel)]="from" required /></label>
        <label class="field"><span>Hasta</span><input name="to" type="date" [(ngModel)]="to" required /></label>
        <label class="field"><span>Sucursal</span>
          <select name="warehouseId" [(ngModel)]="warehouseId">
            <option [ngValue]="null">Todas</option>
            @for (warehouse of warehouses(); track warehouse.id) { <option [ngValue]="warehouse.id">{{ warehouse.name }}</option> }
          </select></label>
        <label class="field"><span>Buscar usuario</span><input name="search" type="search" [ngModel]="search()" (ngModelChange)="search.set($event)" placeholder="Correo, rol o área" /></label>
        <button type="submit" class="btn btn--primary" [disabled]="busy()" [attr.aria-busy]="busy()">Actualizar</button>
        <button type="button" class="btn" (click)="export()" [disabled]="busy() || !report()">Exportar a Excel</button>
      </form>

      @if (report(); as data) {
        <p class="hint">Inactivo = más de {{ data.idleThresholdMinutes }} min sin actividad. Sin actividad por {{ data.autoClockOutMinutes }} min, la salida se registra en la última actividad.</p>
        <section class="kpis" aria-label="Resumen del periodo">
          <div class="kpi card"><span>Usuarios</span><strong>{{ data.summary.users }}</strong><small>{{ data.summary.days }} jornadas</small></div>
          <div class="kpi card"><span>Tiempo activo</span><strong>{{ duration(data.summary.activeSeconds) }}</strong></div>
          <div class="kpi card"><span>Tiempo inactivo</span><strong>{{ duration(data.summary.idleSeconds) }}</strong></div>
          <div class="kpi card"><span>% activo</span><strong>{{ data.summary.activePercent | number: '1.0-1' }} %</strong></div>
          <div class="kpi card"><span>Con sesión abierta</span><strong>{{ data.summary.openNow }}</strong><small>ahora</small></div>
        </section>

        <h2 class="section-title">Por usuario</h2>
        <div class="card table-card">
          <table class="data-table" aria-label="Tiempo activo e inactivo por usuario">
            <thead><tr><th scope="col">Usuario</th><th scope="col">Rol</th><th scope="col">Área</th><th scope="col">Sucursal</th><th scope="col" class="num">Días</th>
              <th scope="col" class="num">Actividades</th><th scope="col" class="num">Activo</th><th scope="col" class="num">Inactivo</th><th scope="col">% activo</th>
              <th scope="col" class="actions"><span class="sr-only">Sesiones</span></th></tr></thead>
            <tbody>
              @for (user of filteredUsers(); track user.userId) {
                <tr [class.is-selected]="sessions()?.userId === user.userId">
                  <td class="truncate" [title]="user.username">{{ user.username }}</td><td>{{ role(user.role) }}</td><td>{{ user.departmentName ?? 'Sin departamento' }}</td>
                  <td>{{ user.warehouseName ?? 'Sin sucursal' }}</td><td class="num">{{ user.days }}</td><td class="num">{{ user.activities }}</td>
                  <td class="num">{{ duration(user.activeSeconds) }}</td><td class="num">{{ duration(user.idleSeconds) }}</td>
                  <td class="pct"><span class="bar" role="img" [attr.aria-label]="user.activePercent + ' % activo'"><span [style.width.%]="user.activePercent"></span></span>{{ user.activePercent | number: '1.0-1' }} %</td>
                  <td class="actions"><div class="cell-actions">
                    <button type="button" class="btn btn--sm btn--ghost" (click)="loadSessions(user)">Sesiones</button></div></td></tr>
              } @empty { <tr><td colspan="10" class="empty-row">Sin registros en el periodo.</td></tr> }
            </tbody>
          </table>
        </div>

        @if (sessions(); as s) {
          <h2 class="section-title" id="sessions-title">Sesiones de {{ s.username }} · {{ role(s.role) }}</h2>
          <div class="card table-card" aria-labelledby="sessions-title">
            <table class="data-table" aria-label="Sesiones del usuario">
              <thead><tr><th scope="col">Inicio</th><th scope="col">Fin</th><th scope="col">Cierre</th><th scope="col" class="num">Renovaciones</th>
                <th scope="col">Límite de jornada</th><th scope="col">IP</th><th scope="col">Navegador</th></tr></thead>
              <tbody>
                @for (session of s.sessions; track session.id) {
                  <tr><td>{{ session.startedAtUtc | utcDate: 'dd/MM/yyyy HH:mm' }}</td>
                    <td>{{ session.endedAtUtc ? (session.endedAtUtc | utcDate: 'HH:mm') : (session.live ? 'En curso' : (session.tokenExpiresAtUtc | utcDate: 'HH:mm')) }}</td>
                    <td><span class="badge" [class.badge--success]="session.live">{{ endLabel(session.endReason, session.live) }}</span></td>
                    <td class="num">{{ session.refreshCount }}</td><td>{{ session.maxExpiresAtUtc | utcDate: 'HH:mm' }}</td>
                    <td class="mono">{{ session.ipAddress ?? '—' }}</td><td class="truncate" [title]="session.userAgent ?? ''">{{ session.userAgent ?? '—' }}</td></tr>
                } @empty { <tr><td colspan="7" class="empty-row">Sin sesiones en el periodo.</td></tr> }
              </tbody>
            </table>
          </div>
        }

        <h2 class="section-title">Por usuario y fecha</h2>
        <div class="card table-card">
          <table class="data-table" aria-label="Detalle por usuario y fecha">
            <thead><tr><th scope="col">Fecha</th><th scope="col">Usuario</th><th scope="col">Entrada</th><th scope="col">Salida</th><th scope="col" class="num">Periodos</th>
              <th scope="col" class="num">Actividades</th><th scope="col" class="num">Activo</th><th scope="col" class="num">Inactivo</th><th scope="col" class="num">% activo</th>
              <th scope="col" class="actions"><span class="sr-only">Detalle</span></th></tr></thead>
            <tbody>
              @for (row of filteredRows(); track row.userId + row.businessDate) {
                <tr><td>{{ day(row.businessDate) }}</td><td class="truncate" [title]="row.username">{{ row.username }}</td><td>{{ row.firstClockInAtUtc | utcDate: 'HH:mm' }}</td>
                  <td>{{ row.open ? 'En curso' : (row.lastClockOutAtUtc | utcDate: 'HH:mm') }}</td><td class="num">{{ row.entries }}</td><td class="num">{{ row.activities }}</td>
                  <td class="num">{{ duration(row.activeSeconds) }}</td><td class="num">{{ duration(row.idleSeconds) }}</td>
                  <td class="num">{{ row.activePercent | number: '1.0-1' }} %</td>
                  <td class="actions"><div class="cell-actions">
                    <button type="button" class="btn btn--sm btn--ghost toggle" (click)="toggle(row)" [attr.aria-expanded]="isExpanded(row)">Periodos</button></div></td></tr>
                @if (isExpanded(row)) {
                  @for (entry of row.detail; track entry.id) {
                    <tr class="detail"><td></td><td colspan="2">{{ entry.clockInAtUtc | utcDate: 'HH:mm' }} → {{ entry.clockOutAtUtc ? (entry.clockOutAtUtc | utcDate: 'HH:mm') : 'en curso' }}</td>
                      <td colspan="3">{{ reasonLabel(entry.closeReason) }}</td><td class="num">{{ duration(entry.activeSeconds) }}</td>
                      <td class="num">{{ duration(entry.idleSeconds) }}</td><td colspan="2">Última actividad {{ entry.lastActivityAtUtc | utcDate: 'HH:mm' }}</td></tr>
                  }
                }
              } @empty { <tr><td colspan="10" class="empty-row">Sin registros en el periodo.</td></tr> }
            </tbody>
          </table>
        </div>
      }
    }
  }
</div>`,
  styles: `
    .filters { display: flex; flex-wrap: wrap; gap: .75rem; align-items: end; padding: 12px 16px; margin-bottom: 8px; }
    .kpis { display: grid; grid-template-columns: repeat(auto-fill, minmax(190px, 1fr)); gap: 12px; margin-bottom: 16px; }
    .kpi { display: grid; gap: 4px; padding: 14px 16px; } .kpi > span { color: var(--text-subtle); font-size: 13px; }
    .kpi strong { font-size: 22px; font-variant-numeric: tabular-nums; } .kpi small { color: var(--text-subtle); font-size: 12px; }
    .state { display: inline-block; padding: 2px 10px; border-radius: 999px; font-size: 15px; }
    .state--active { background: var(--success-soft, rgba(18, 183, 106, .14)); color: var(--success, #067647); }
    .state--idle { background: var(--warning-soft, rgba(247, 144, 9, .16)); color: var(--warning, #b54708); }
    .state--out { background: var(--surface-muted, rgba(102, 112, 133, .14)); color: var(--text-subtle); }
    .section-title { margin: 20px 0 8px; font-size: 16px; } .table-card { overflow-x: auto; margin-bottom: 16px; padding: 0; }
    .hint { color: var(--text-subtle); font-size: 13px; margin: 8px 0; }
    td.pct { white-space: nowrap; min-width: 150px; }
    .bar { display: inline-block; width: 80px; height: 8px; border-radius: 4px; background: var(--surface-muted, rgba(102, 112, 133, .18)); vertical-align: middle; margin-right: 6px; overflow: hidden; }
    .bar > span { display: block; height: 100%; background: var(--primary); }
    tr.detail td { background: var(--surface-muted, rgba(102, 112, 133, .06)); font-size: 13px; }
    td.truncate { max-width: 260px; }
    .mono { font-family: var(--font-mono, monospace); }
    .toggle[aria-expanded='true'] { color: var(--primary); }
    .sr-only { position: absolute; width: 1px; height: 1px; overflow: hidden; clip: rect(0 0 0 0); white-space: nowrap; }
    .tabs { display: flex; flex-wrap: wrap; gap: 4px; margin: 16px 0; border-bottom: 1px solid var(--border); }
    .tabs__tab { padding: 10px 16px; border: 0; border-bottom: 2px solid transparent; background: transparent; font: inherit; font-weight: 600; cursor: pointer; color: var(--text-subtle); }
    .tabs__tab--active { border-bottom-color: var(--primary); color: var(--text); }
  `,
})
export class TimeClockPage implements OnInit {
  private readonly auth = inject(Auth);
  private readonly userRole = this.auth.getRole();
  private readonly api = inject(TimeClockService);
  private readonly warehousesApi = inject(WarehousesService);
  private readonly toasts = inject(ToastService);
  private readonly keeper = inject(SessionKeeper);
  private readonly destroyRef = inject(DestroyRef);

  readonly tab = signal<TimeClockTab>('me');
  readonly busy = signal(false);
  readonly me = signal<TimeClockMe | null>(null);
  readonly kpis = signal<TimeClockKpis | null>(null);
  readonly report = signal<TimeClockReport | null>(null);
  readonly sessions = signal<UserSessions | null>(null);
  readonly warehouses = signal<WarehouseSummary[]>([]);
  readonly search = signal('');
  private readonly expanded = signal<ReadonlySet<string>>(new Set());

  /** Lo decide la API (/time-clock/me); mientras llega, se estima por rol (el encargado de departamento aparece al cargar). */
  private readonly access = computed<TimeClockAccess>(() => this.me()?.access ?? {
    detail: hasAnyRole(this.userRole, TIME_CLOCK_DETAIL_ROLES),
    kpis: hasAnyRole(this.userRole, TIME_CLOCK_KPI_ROLES),
    kpiScope: hasAnyRole(this.userRole, OVERSIGHT_ROLES) ? 'All' : null,
  });
  readonly canSeeDetail = computed(() => this.access().detail);
  readonly canSeeKpis = computed(() => this.access().kpis);
  /** Solo el alcance global elige sucursal; Supervisión ve la suya y los encargados, sus áreas. */
  readonly canPickWarehouse = computed(() => this.access().kpiScope === 'All');
  readonly liveActive = computed(() => this.keeper.workClock()?.activeSeconds ?? null);

  readonly threshold = computed(() =>
    this.report()?.idleThresholdMinutes ?? this.kpis()?.idleThresholdMinutes ?? this.me()?.current.idleThresholdMinutes
      ?? this.auth.getSession()?.timeClock?.idleThresholdMinutes ?? 5);

  readonly filteredUsers = computed(() => {
    const term = this.search().trim().toLowerCase();
    const users = this.report()?.byUser ?? [];
    return term ? users.filter((user) => matches(term, user.username, user.role, user.departmentName)) : users;
  });

  readonly filteredRows = computed(() => {
    const term = this.search().trim().toLowerCase();
    const rows = this.report()?.rows ?? [];
    return term ? rows.filter((row) => matches(term, row.username, row.role, row.departmentName)) : rows;
  });

  readonly duration = formatDuration;
  readonly clock = formatClockMinutes;
  readonly stateLabel = timeClockStateLabel;
  readonly reasonLabel = closeReasonLabel;
  readonly endLabel = sessionEndLabel;

  from = iso(new Date());
  to = iso(new Date());
  warehouseId: number | null = null;
  kpiFrom = daysAgo(6);
  kpiTo = iso(new Date());
  kpiWarehouseId: number | null = null;
  kpiDepartmentId: number | null = null;
  private warehousesLoaded = false;

  ngOnInit(): void {
    this.loadMe();
  }

  select(tab: TimeClockTab): void {
    this.tab.set(tab);
    if (tab === 'me') this.loadMe();
    else if (tab === 'kpis' && !this.kpis()) this.loadKpis();
    else if (tab === 'detail' && !this.report()) this.loadReport();
    if (tab !== 'me') this.loadWarehouses();
  }

  loadMe(): void {
    this.run(this.api.me(), (data) => this.me.set(data));
  }

  filter(): TimeClockFilter {
    return { from: this.from || null, to: this.to || null, warehouseId: this.warehouseId };
  }

  kpiFilter(): TimeClockFilter {
    return {
      from: this.kpiFrom || null, to: this.kpiTo || null, departmentId: this.kpiDepartmentId,
      warehouseId: this.canPickWarehouse() ? this.kpiWarehouseId : null,
    };
  }

  loadKpis(): void {
    if (!this.validRange(this.kpiFrom, this.kpiTo)) return;
    this.run(this.api.kpis(this.kpiFilter()), (data) => this.kpis.set(data));
  }

  loadReport(): void {
    if (!this.validRange(this.from, this.to)) return;
    this.run(this.api.report(this.filter()), (data) => {
      this.expanded.set(new Set());
      this.sessions.set(null);
      this.report.set(data);
    });
  }

  loadSessions(user: TimeClockUserTotal): void {
    this.run(this.api.sessions(user.userId, { from: this.from, to: this.to }), (data) => this.sessions.set(data));
  }

  export(): void {
    this.run(this.api.exportReport(this.filter()), (file) => saveFile(file));
  }

  toggle(row: TimeClockDayRow): void {
    const key = rowKey(row);
    const next = new Set(this.expanded());
    if (!next.delete(key)) next.add(key);
    this.expanded.set(next);
  }

  isExpanded(row: TimeClockDayRow): boolean {
    return this.expanded().has(rowKey(row));
  }

  /** «2026-11-30» (día de calendario) → «30/11/2026», sin conversión de zona. */
  day(value: string): string {
    const [year, month, date] = value.slice(0, 10).split('-');
    return `${date}/${month}/${year}`;
  }

  role(value: string): string {
    return roleLabel(value);
  }

  private validRange(from: string, to: string): boolean {
    if (from && to && from > to) {
      this.toasts.warning('La fecha inicial no puede ser posterior a la final.');
      return false;
    }
    return true;
  }

  private loadWarehouses(): void {
    if (this.warehousesLoaded || !(this.canPickWarehouse() || this.canSeeDetail())) return;
    this.warehousesLoaded = true;
    this.warehousesApi.getAll().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (list) => this.warehouses.set(list), error: () => this.warehouses.set([]),
    });
  }

  private run<T>(request: Observable<T>, next: (value: T) => void): void {
    this.busy.set(true);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (value) => { this.busy.set(false); next(value); },
      error: (error: unknown) => {
        this.busy.set(false);
        const appError = toAppError(error);
        if (appError.status >= 500 || appError.status === 0 || appError.status === 401 || appError.status === 429) return;
        this.toasts.error(appError.message);
      },
    });
  }
}

const rowKey = (row: TimeClockDayRow) => `${row.userId}|${row.businessDate}`;

function matches(term: string, username: string, role: string, area: string | null | undefined): boolean {
  return username.toLowerCase().includes(term) || role.toLowerCase().includes(term) || roleLabel(role).toLowerCase().includes(term)
    || (area ?? '').toLowerCase().includes(term);
}
