import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  CreateWarehouseTransferRequest,
  ReceiveWarehouseTransferRequest,
  WarehouseTransfer,
  WarehouseTransferKind,
  WarehouseTransferStatus,
} from '../models/purchases.model';

export interface TransferFilter {
  status?: WarehouseTransferStatus | null;
  kind?: WarehouseTransferKind | null;
  /** incoming: llegan a mis almacenes; outgoing: salen de ellos. */
  direction?: 'incoming' | 'outgoing' | null;
}

/** Traspasos de mercancía e insumos: solicitar → aprobar → despachar (en tránsito) → confirmar entrada. */
@Injectable({ providedIn: 'root' })
export class TransfersService {
  private readonly http = inject(HttpClient);
  private readonly endpoint = `${environment.apiBaseUrl}/transfers`;

  getAll(filter: TransferFilter = {}): Observable<WarehouseTransfer[]> {
    let params = new HttpParams();
    if (filter.status) params = params.set('status', filter.status);
    if (filter.kind) params = params.set('kind', filter.kind);
    if (filter.direction) params = params.set('direction', filter.direction);
    return this.http.get<WarehouseTransfer[]>(this.endpoint, { params });
  }

  getById(id: number): Observable<WarehouseTransfer> {
    return this.http.get<WarehouseTransfer>(`${this.endpoint}/${id}`);
  }

  create(request: CreateWarehouseTransferRequest): Observable<WarehouseTransfer> {
    return this.http.post<WarehouseTransfer>(this.endpoint, request);
  }

  approve(id: number): Observable<WarehouseTransfer> {
    return this.http.post<WarehouseTransfer>(`${this.endpoint}/${id}/approve`, {});
  }

  ship(id: number, notes: string | null = null): Observable<WarehouseTransfer> {
    return this.http.post<WarehouseTransfer>(`${this.endpoint}/${id}/ship`, { notes });
  }

  receive(id: number, request: ReceiveWarehouseTransferRequest = { notes: null }): Observable<WarehouseTransfer> {
    return this.http.post<WarehouseTransfer>(`${this.endpoint}/${id}/receive`, request);
  }

  cancel(id: number, reason: string): Observable<WarehouseTransfer> {
    return this.http.post<WarehouseTransfer>(`${this.endpoint}/${id}/cancel`, { reason });
  }
}
