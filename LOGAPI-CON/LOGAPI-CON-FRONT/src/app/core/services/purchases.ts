import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  CreatePurchaseRequest,
  PurchaseDashboard,
  PurchaseOrder,
  PurchaseOrderStatus,
  ReceivePurchaseOrderRequest,
} from '../models/purchases.model';

@Injectable({ providedIn: 'root' })
export class PurchasesService {
  private readonly http = inject(HttpClient);
  private readonly endpoint = `${environment.apiBaseUrl}/purchases`;

  getDashboard(): Observable<PurchaseDashboard> {
    return this.http.get<PurchaseDashboard>(`${this.endpoint}/dashboard`);
  }

  getAll(status: PurchaseOrderStatus | null = null): Observable<PurchaseOrder[]> {
    let params = new HttpParams();
    if (status) params = params.set('status', status);
    return this.http.get<PurchaseOrder[]>(this.endpoint, { params });
  }

  getById(id: number): Observable<PurchaseOrder> {
    return this.http.get<PurchaseOrder>(`${this.endpoint}/${id}`);
  }

  approve(id: number): Observable<PurchaseOrder> {
    return this.http.post<PurchaseOrder>(`${this.endpoint}/${id}/approve`, {});
  }

  /** Nueva solicitud de compra (SOL-…); el proveedor puede vincularse después. */
  createRequest(request: CreatePurchaseRequest): Observable<PurchaseOrder> {
    return this.http.post<PurchaseOrder>(`${this.endpoint}/requests`, request);
  }

  linkSupplier(id: number, supplierId: number): Observable<PurchaseOrder> {
    return this.http.put<PurchaseOrder>(`${this.endpoint}/${id}/supplier`, { supplierId });
  }

  /** Solicitud → orden de compra pendiente de aprobación (SOL-… → OC-…). */
  convertToOrder(id: number): Observable<PurchaseOrder> {
    return this.http.post<PurchaseOrder>(`${this.endpoint}/${id}/convert`, {});
  }

  cancel(id: number, reason: string): Observable<PurchaseOrder> {
    return this.http.post<PurchaseOrder>(`${this.endpoint}/${id}/cancel`, { reason });
  }

  /** Recepción total (sin líneas) o parcial por líneas. */
  receive(id: number, request: ReceivePurchaseOrderRequest = {}): Observable<PurchaseOrder> {
    return this.http.post<PurchaseOrder>(`${this.endpoint}/${id}/receive`, request);
  }
}
