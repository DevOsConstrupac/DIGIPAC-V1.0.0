import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  CreatePurchaseRequest,
  MaterialCostHistory,
  PurchaseDashboard,
  PurchaseOrder,
  PurchaseOrderStatus,
  PurchaseReceipt,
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

  createRequest(request: CreatePurchaseRequest): Observable<PurchaseOrder> {
    return this.http.post<PurchaseOrder>(`${this.endpoint}/requests`, request);
  }

  linkSupplier(id: number, supplierId: number): Observable<PurchaseOrder> {
    return this.http.put<PurchaseOrder>(`${this.endpoint}/${id}/supplier`, { supplierId });
  }

  convertToOrder(id: number): Observable<PurchaseOrder> {
    return this.http.post<PurchaseOrder>(`${this.endpoint}/${id}/convert`, {});
  }

  cancel(id: number, reason: string): Observable<PurchaseOrder> {
    return this.http.post<PurchaseOrder>(`${this.endpoint}/${id}/cancel`, { reason });
  }

  receive(id: number, request: ReceivePurchaseOrderRequest = {}): Observable<PurchaseOrder> {
    return this.http.post<PurchaseOrder>(`${this.endpoint}/${id}/receive`, request);
  }

  getOrderReceipts(id: number): Observable<PurchaseReceipt[]> {
    return this.http.get<PurchaseReceipt[]>(`${this.endpoint}/${id}/receipts`);
  }

  getReceipts(filters: { supplierId?: number | null; from?: string | null; to?: string | null } = {}): Observable<PurchaseReceipt[]> {
    let params = new HttpParams();
    if (filters.supplierId) params = params.set('supplierId', filters.supplierId);
    if (filters.from) params = params.set('from', filters.from);
    if (filters.to) params = params.set('to', filters.to);
    return this.http.get<PurchaseReceipt[]>(`${this.endpoint}/receipts`, { params });
  }

  getCostHistory(materialId: number, supplierId: number | null = null): Observable<MaterialCostHistory> {
    let params = new HttpParams().set('materialId', materialId);
    if (supplierId) params = params.set('supplierId', supplierId);
    return this.http.get<MaterialCostHistory>(`${this.endpoint}/cost-history`, { params });
  }
}
