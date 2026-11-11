import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  CreateTicketRequest,
  ITicket,
  SystemHealthStatus,
  TicketAssignee,
  TicketFilters,
  TicketListResponse,
  UpdateTicketStatusRequest,
} from '../models/it.model';

/** Mesa de ayuda (`/api/tickets`) y diagnóstico (`/api/system/health`). */
@Injectable({ providedIn: 'root' })
export class ItSupportService {
  private readonly http = inject(HttpClient);
  private readonly ticketsUrl = `${environment.apiBaseUrl}/tickets`;
  private readonly healthUrl = `${environment.apiBaseUrl}/system/health`;

  /** Omite los filtros vacíos. */
  listTickets(filters: TicketFilters = {}): Observable<TicketListResponse> {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(filters)) {
      const text = typeof value === 'string' ? value.trim() : '';
      if (text) {
        params = params.set(key, text);
      }
    }
    return this.http.get<TicketListResponse>(this.ticketsUrl, { params });
  }

  createTicket(request: CreateTicketRequest): Observable<ITicket> {
    return this.http.post<ITicket>(this.ticketsUrl, request);
  }

  /** `null` quita la asignación. */
  assignTicket(id: number, assignedToUserId: string | null): Observable<ITicket> {
    return this.http.put<ITicket>(`${this.ticketsUrl}/${id}/assignment`, { assignedToUserId });
  }

  /** Cerrar la etapa actual: el ticket pasa a la siguiente (la última lo archiva). */
  advance(id: number, notes: string | null): Observable<ITicket> {
    return this.http.post<ITicket>(`${this.ticketsUrl}/${id}/advance`, { notes });
  }

  updateStatus(id: number, request: UpdateTicketStatusRequest): Observable<ITicket> {
    return this.http.put<ITicket>(`${this.ticketsUrl}/${id}/status`, request);
  }

  getAssignees(): Observable<TicketAssignee[]> {
    return this.http.get<TicketAssignee[]>(`${this.ticketsUrl}/assignees`);
  }

  getHealth(): Observable<SystemHealthStatus> {
    return this.http.get<SystemHealthStatus>(this.healthUrl);
  }
}
