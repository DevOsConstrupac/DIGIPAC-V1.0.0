import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

export type LogisticsIncidentStatus = 'Open' | 'Resolved';

export interface LogisticsIncident {
  id: number; folio: string; type: string; typeLabel: string; status: LogisticsIncidentStatus; statusLabel: string;
  orderId: number | null; orderFolio: string | null; loadId: number | null; loadFolio: string | null; warehouseId: number | null;
  title: string; description: string; raisedByUserId: string; raisedByName: string | null; raisedAtUtc: string;
  resolvedByName: string | null; resolvedAtUtc: string | null; resolutionNotes: string | null;
  /** Calculado para quien consulta: Supervisión/Logística y distinto de quien la levantó. */
  canResolve: boolean;
}

/** Incidencias de logística (entrega sin foto autorizada; retornos en la Etapa 4): /api/logistics/incidents. */
@Injectable({ providedIn: 'root' })
export class LogisticsIncidentsService {
  private readonly http = inject(HttpClient);
  private readonly endpoint = `${environment.apiBaseUrl}/logistics/incidents`;

  list(status: LogisticsIncidentStatus | null = 'Open'): Observable<LogisticsIncident[]> {
    const params = status ? new HttpParams().set('status', status) : new HttpParams();
    return this.http.get<LogisticsIncident[]>(this.endpoint, { params });
  }

  resolve(id: number, notes: string): Observable<LogisticsIncident> {
    return this.http.post<LogisticsIncident>(`${this.endpoint}/${id}/resolve`, { notes });
  }
}
