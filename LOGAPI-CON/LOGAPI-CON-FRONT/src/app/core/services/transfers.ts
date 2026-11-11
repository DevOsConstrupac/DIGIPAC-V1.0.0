import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { WarehouseTransfer, WarehouseTransferStatus } from '../models/purchases.model';

/** Traspasos entre almacenes (api/transfers): consulta, aprobación y recepción. */
@Injectable({ providedIn: 'root' })
export class TransfersService {
  private readonly http = inject(HttpClient);
  private readonly endpoint = `${environment.apiBaseUrl}/transfers`;

  getAll(status: WarehouseTransferStatus | null = null): Observable<WarehouseTransfer[]> {
    let params = new HttpParams();
    if (status) params = params.set('status', status);
    return this.http.get<WarehouseTransfer[]>(this.endpoint, { params });
  }

  getById(id: number): Observable<WarehouseTransfer> {
    return this.http.get<WarehouseTransfer>(`${this.endpoint}/${id}`);
  }

  approve(id: number): Observable<WarehouseTransfer> {
    return this.http.post<WarehouseTransfer>(`${this.endpoint}/${id}/approve`, {});
  }

  receive(id: number, notes: string | null = null): Observable<WarehouseTransfer> {
    return this.http.post<WarehouseTransfer>(`${this.endpoint}/${id}/receive`, { notes });
  }
}
