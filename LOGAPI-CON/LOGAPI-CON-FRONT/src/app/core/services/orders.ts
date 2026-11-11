import { LogisticsBoardResponse } from '../models/logistics.model';
import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  CreateDeliveryOrderRequest,
  DeliveryOrder,
  PagedOrdersResponse,
  UpdateDeliveryOrderRequest,
} from '../models/orders.model';

@Injectable({
  providedIn: 'root',
})
export class OrdersService {
  private readonly http = inject(HttpClient);

  private readonly endpoint = `${environment.apiBaseUrl}/Orders`;

  getAll(): Observable<DeliveryOrder[]> {
    return this.http.get<DeliveryOrder[]>(this.endpoint);
  }

  getPending(page = 1, search = ''): Observable<PagedOrdersResponse> {
    return this.http.get<PagedOrdersResponse>(`${this.endpoint}/pending`, {
      params: { page, search },
    });
  }

  getHistory(page = 1, search = ''): Observable<PagedOrdersResponse> {
    return this.http.get<PagedOrdersResponse>(`${this.endpoint}/history`, {
      params: { page, search },
    });
  }

  /** Tablero logístico: pendientes de ruteo, en ruta, entregados recientes e incidencias. */
  getLogisticsBoard(deliveredDays = 7): Observable<LogisticsBoardResponse> {
    return this.http.get<LogisticsBoardResponse>(`${this.endpoint}/logistics-board`, { params: { deliveredDays } });
  }

  getById(id: number): Observable<DeliveryOrder> {
    return this.http.get<DeliveryOrder>(`${this.endpoint}/${id}`);
  }

  create(request: CreateDeliveryOrderRequest): Observable<DeliveryOrder> {
    return this.http.post<DeliveryOrder>(this.endpoint, request);
  }

  update(id: number, request: UpdateDeliveryOrderRequest): Observable<DeliveryOrder> {
    return this.http.put<DeliveryOrder>(`${this.endpoint}/${id}`, request);
  }

  // Los cambios de estatus se hacen con las acciones del flujo (WorkflowService.execute).
}
