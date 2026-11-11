import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  BulkTransitionOptionsResponse,
  BulkTransitionRequest,
  BulkTransitionResponse,
  OrderWorkDetail,
  WorkflowActionRequest,
  WorkflowInboxResponse,
} from '../models/workflow.model';

export interface InboxQuery {
  department?: string | null;
  search?: string;
  mine?: boolean;
  page?: number;
}

@Injectable({ providedIn: 'root' })
export class WorkflowService {
  private readonly http = inject(HttpClient);
  private readonly endpoint = `${environment.apiBaseUrl}/workflow`;

  getInbox(query: InboxQuery): Observable<WorkflowInboxResponse> {
    let params = new HttpParams().set('page', String(query.page ?? 1));
    if (query.department) params = params.set('department', query.department);
    if (query.search?.trim()) params = params.set('search', query.search.trim());
    if (query.mine) params = params.set('mine', 'true');
    return this.http.get<WorkflowInboxResponse>(`${this.endpoint}/inbox`, { params });
  }

  getDetail(orderId: number): Observable<OrderWorkDetail> {
    return this.http.get<OrderWorkDetail>(`${this.endpoint}/orders/${orderId}`);
  }

  claim(orderId: number): Observable<OrderWorkDetail> {
    return this.http.post<OrderWorkDetail>(`${this.endpoint}/orders/${orderId}/claim`, {});
  }

  release(orderId: number): Observable<OrderWorkDetail> {
    return this.http.post<OrderWorkDetail>(`${this.endpoint}/orders/${orderId}/release`, {});
  }

  /** Destinos comunes a todas las órdenes seleccionadas. Solo Administración, Dirección e IT. */
  getBulkOptions(orderIds: readonly number[]): Observable<BulkTransitionOptionsResponse> {
    return this.http.post<BulkTransitionOptionsResponse>(`${this.endpoint}/orders/bulk/options`, { orderIds });
  }

  /** Mueve todas las órdenes al mismo estatus en una sola transacción; si una no puede, no cambia ninguna. */
  bulkTransition(request: BulkTransitionRequest): Observable<BulkTransitionResponse> {
    return this.http.post<BulkTransitionResponse>(`${this.endpoint}/orders/bulk/transition`, request);
  }

  execute(orderId: number, actionCode: string, request: WorkflowActionRequest): Observable<OrderWorkDetail> {
    return this.http.post<OrderWorkDetail>(
      `${this.endpoint}/orders/${orderId}/actions/${encodeURIComponent(actionCode)}`,
      request,
    );
  }
}
