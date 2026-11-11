import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  AnalyticsRange,
  CreateSalesOrderRequest,
  RegisterSalesPaymentRequest,
  SalesAvailability,
  SalesHeatmap,
  SalesOrder,
  TopMaterials,
  WarehouseComparison,
} from '../models/sales.model';
import { Material } from '../models/inventory.model';

@Injectable({ providedIn: 'root' })
export class SalesService {
  private readonly http = inject(HttpClient);
  private readonly endpoint = `${environment.apiBaseUrl}/sales`;
  private readonly materialsEndpoint = `${environment.apiBaseUrl}/materials`;

  /** Catálogo de venta (sin obsoletos). */
  getMaterials(): Observable<Material[]> {
    return this.http.get<Material[]>(this.materialsEndpoint, { params: { active: 'true' } });
  }

  checkAvailability(materialId: number, warehouseId: number, quantity: number): Observable<SalesAvailability> {
    return this.http.post<SalesAvailability>(`${this.endpoint}/availability`, { materialId, warehouseId, quantity });
  }

  createOrder(request: CreateSalesOrderRequest): Observable<SalesOrder> {
    return this.http.post<SalesOrder>(`${this.endpoint}/orders`, request);
  }

  getSale(id: number): Observable<SalesOrder> {
    return this.http.get<SalesOrder>(`${this.endpoint}/orders/${id}`);
  }

  /** Abono a una venta a crédito o con pagos parciales. */
  registerPayment(id: number, request: RegisterSalesPaymentRequest): Observable<SalesOrder> {
    return this.http.post<SalesOrder>(`${this.endpoint}/orders/${id}/payments`, request);
  }

  topMaterials(range: AnalyticsRange, take = 10): Observable<TopMaterials> {
    return this.http.get<TopMaterials>(`${this.endpoint}/analytics/top-materials`, { params: this.params(range).set('take', take) });
  }

  heatmap(range: AnalyticsRange): Observable<SalesHeatmap> {
    return this.http.get<SalesHeatmap>(`${this.endpoint}/analytics/heatmap`, { params: this.params(range) });
  }

  warehouses(range: AnalyticsRange, coverageDays = 7): Observable<WarehouseComparison> {
    return this.http.get<WarehouseComparison>(`${this.endpoint}/analytics/warehouses`, {
      params: this.params({ from: range.from, to: range.to }).set('coverageDays', coverageDays),
    });
  }

  private params(range: AnalyticsRange): HttpParams {
    let params = new HttpParams();
    if (range.from) params = params.set('from', range.from);
    if (range.to) params = params.set('to', range.to);
    if (range.warehouseId) params = params.set('warehouseId', range.warehouseId);
    return params;
  }
}
