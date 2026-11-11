import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuditPage, ErrorLogPage, ErrorSource } from '../models/diagnostics.model';

export interface ErrorFilters {
  source?: ErrorSource | null;
  search?: string | null;
  page?: number;
}

export interface AuditFilters {
  user?: string | null;
  entityType?: string | null;
  action?: string | null;
  page?: number;
}

/** Bitácora técnica de errores y auditoría de acciones (solo IT, Administración y Dirección). */
@Injectable({ providedIn: 'root' })
export class DiagnosticsService {
  private readonly http = inject(HttpClient);
  private readonly endpoint = `${environment.apiBaseUrl}/diagnostics`;

  getErrors(filters: ErrorFilters = {}): Observable<ErrorLogPage> {
    return this.http.get<ErrorLogPage>(`${this.endpoint}/errors`, { params: toParams({ ...filters, pageSize: 50 }) });
  }

  getAudit(filters: AuditFilters = {}): Observable<AuditPage> {
    return this.http.get<AuditPage>(`${this.endpoint}/audit`, { params: toParams({ ...filters, pageSize: 50 }) });
  }

  getAuditEntityTypes(): Observable<string[]> {
    return this.http.get<string[]>(`${this.endpoint}/audit/entity-types`);
  }
}

function toParams(values: Record<string, unknown>): HttpParams {
  let params = new HttpParams();
  for (const [key, value] of Object.entries(values)) {
    if (value !== null && value !== undefined && String(value).trim() !== '') {
      params = params.set(key, String(value).trim());
    }
  }
  return params;
}
