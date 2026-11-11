import { HttpBackend, HttpClient, HttpHeaders } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from '../../../environments/environment';
import { ClientErrorReport } from '../models/diagnostics.model';

const WINDOW_MS = 60_000;
const MAX_PER_WINDOW = 20;

/** Ubicación legible a partir del stack: primer archivo propio (`sales-dashboard-page.ts:80`) + ruta actual. */
export function errorLocation(stack: string | null | undefined, path: string): string {
  const frame = /([\w.-]+\.(?:ts|js)):(\d+)(?::\d+)?/.exec(stack ?? '');
  const file = frame && !/^(core|zone|polyfills|vendor|main|chunk)/.test(frame[1]) ? `${frame[1]}:${frame[2]}` : 'aplicación';
  return `${file} (${path || '/'})`;
}

/** Huella para agrupar: mismo origen + ubicación + mensaje, sin números variables. */
export function errorFingerprint(report: Pick<ClientErrorReport, 'source' | 'location' | 'message'>): string {
  return `${report.source}|${report.location}|${report.message}`.replace(/\d+/g, '#');
}

/**
 * Envía los errores del navegador a la bitácora técnica (Health Dashboard). Usa un HttpClient sin
 * interceptores (un error al reportar nunca genera otro reporte ni un aviso) y agrupa repeticiones:
 * el mismo error se reporta una vez por minuto y como máximo 20 errores por minuto en total.
 */
@Injectable({ providedIn: 'root' })
export class ErrorReporter {
  private readonly http = new HttpClient(inject(HttpBackend));
  private readonly recent = new Map<string, number>();
  private windowStart = 0;
  private sentInWindow = 0;

  /** Devuelve true si es la primera vez en la ventana (sirve para avisar al usuario una sola vez). */
  report(report: Omit<ClientErrorReport, 'appVersion' | 'url'> & { url?: string | null }, now = Date.now()): boolean {
    const key = errorFingerprint(report);
    const last = this.recent.get(key);
    if (last !== undefined && now - last < WINDOW_MS) {
      return false;
    }

    this.recent.set(key, now);
    if (this.recent.size > 200) {
      this.recent.delete(this.recent.keys().next().value as string);
    }

    if (now - this.windowStart >= WINDOW_MS) {
      this.windowStart = now;
      this.sentInWindow = 0;
    }

    if (this.sentInWindow >= MAX_PER_WINDOW) {
      return true;
    }

    this.sentInWindow++;
    const token = typeof sessionStorage === 'undefined' ? null : sessionStorage.getItem('logapi_access_token');
    const headers = token ? new HttpHeaders({ Authorization: `Bearer ${token}` }) : undefined;
    const body: ClientErrorReport = {
      ...report,
      message: report.message.slice(0, 2000),
      stackTrace: report.stackTrace?.slice(0, 8000) ?? null,
      appVersion: environment.appVersion,
      url: (report.url ?? (typeof location === 'undefined' ? null : location.pathname + location.search)) ?? null,
    };

    this.http.post(`${environment.apiBaseUrl}/diagnostics/errors`, body, { headers }).subscribe({ error: () => undefined });
    return true;
  }
}
