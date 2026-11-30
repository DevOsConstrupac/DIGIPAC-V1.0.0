import { HttpClient, HttpParams, HttpResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { environment } from '../../../environments/environment';
import { silentContext } from '../http/silent-request';
import { TimeClockFilter, TimeClockKpis, TimeClockMe, TimeClockReport, TimeClockStatus, UserSessions } from '../models/time-clock.model';
import { DownloadedFile, fileNameFrom } from './accounting';

/**
 * Reloj checador (TimeClockController). Chequeo completo (report, sessions, export): IT y Administración.
 * KPIs por área: IT, Administración, Dirección, Supervisión (su sucursal) y encargados de departamento (sus áreas).
 */
@Injectable({ providedIn: 'root' })
export class TimeClockService {
  private readonly http = inject(HttpClient);
  private readonly endpoint = `${environment.apiBaseUrl}/time-clock`;

  /** secondsSinceActivity = null: sin actividad desde el latido anterior. Petición de fondo (sin avisos). */
  heartbeat(secondsSinceActivity: number | null): Observable<TimeClockStatus> {
    return this.http.post<TimeClockStatus>(`${this.endpoint}/heartbeat`, { secondsSinceActivity }, { context: silentContext() });
  }

  /** Estado propio para el contador de la barra superior (petición de fondo). */
  current(): Observable<TimeClockStatus> {
    return this.http.get<TimeClockStatus>(`${this.endpoint}/current`, { context: silentContext() });
  }

  kpis(filter: TimeClockFilter = {}): Observable<TimeClockKpis> {
    return this.http.get<TimeClockKpis>(`${this.endpoint}/kpis`, { params: timeClockParams(filter) });
  }

  sessions(userId: string, filter: TimeClockFilter = {}): Observable<UserSessions> {
    return this.http.get<UserSessions>(`${this.endpoint}/sessions`, { params: timeClockParams({ from: filter.from, to: filter.to, userId }) });
  }

  me(filter: TimeClockFilter = {}): Observable<TimeClockMe> {
    return this.http.get<TimeClockMe>(`${this.endpoint}/me`, { params: timeClockParams({ from: filter.from, to: filter.to }) });
  }

  report(filter: TimeClockFilter = {}): Observable<TimeClockReport> {
    return this.http.get<TimeClockReport>(`${this.endpoint}/report`, { params: timeClockParams(filter) });
  }

  exportReport(filter: TimeClockFilter = {}): Observable<DownloadedFile> {
    return this.http.get(`${this.endpoint}/report/export`, { params: timeClockParams(filter), observe: 'response', responseType: 'blob' }).pipe(
      map((response: HttpResponse<Blob>) => ({
        blob: response.body ?? new Blob(),
        fileName: fileNameFrom(response.headers.get('content-disposition'), 'reloj-checador.xlsx'),
      })),
    );
  }
}

/** Solo manda lo capturado: sin fechas la API toma hoy (reporte) o los últimos 7 días (mis días). */
export function timeClockParams(filter: TimeClockFilter): HttpParams {
  let params = new HttpParams();
  if (filter.from) params = params.set('from', filter.from);
  if (filter.to) params = params.set('to', filter.to);
  if (filter.warehouseId) params = params.set('warehouseId', filter.warehouseId);
  if (filter.userId) params = params.set('userId', filter.userId);
  if (filter.departmentId) params = params.set('departmentId', filter.departmentId);
  return params;
}

/** 452 → «07:32» (minutos desde la medianoche, hora local). */
export function formatClockMinutes(minutes: number | null | undefined): string {
  if (minutes === null || minutes === undefined) return '—';
  const total = Math.round(minutes);
  return `${String(Math.floor(total / 60) % 24).padStart(2, '0')}:${String(total % 60).padStart(2, '0')}`;
}

/** Contador de la barra superior: 3725 → «1:02:05». */
export function formatCounter(seconds: number): string {
  const total = Math.max(0, Math.floor(seconds));
  const h = Math.floor(total / 3600);
  const m = Math.floor((total % 3600) / 60);
  const sec = total % 60;
  return `${h}:${String(m).padStart(2, '0')}:${String(sec).padStart(2, '0')}`;
}

export function sessionEndLabel(reason: string | null, live: boolean): string {
  if (live) return 'Activa';
  switch (reason) {
    case 'Logout': return 'Cerró sesión';
    case 'Idle': return 'Por inactividad';
    case 'Limit': return 'Límite de jornada';
    default: return 'Venció sin cerrar';
  }
}

/** 3725 → «1 h 02 min»; menos de un minuto → «0 min». */
export function formatDuration(seconds: number): string {
  const minutes = Math.floor(Math.max(0, seconds) / 60);
  const hours = Math.floor(minutes / 60);
  return hours > 0 ? `${hours} h ${String(minutes % 60).padStart(2, '0')} min` : `${minutes} min`;
}

export function timeClockStateLabel(state: string): string {
  return state === 'Active' ? 'Activo' : state === 'Idle' ? 'Inactivo' : 'Sin entrada';
}

export function closeReasonLabel(reason: string | null): string {
  switch (reason) {
    case 'Logout': return 'Cerró sesión';
    case 'Inactivity': return 'Por inactividad';
    case 'DayChange': return 'Cambio de día';
    default: return 'En curso';
  }
}
