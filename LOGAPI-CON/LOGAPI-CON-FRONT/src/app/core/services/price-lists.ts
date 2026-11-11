import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  PriceListDetail,
  PriceListFilter,
  PriceListSummary,
  PriceQuote,
  PriceQuoteRequest,
  SavePriceListRequest,
} from '../models/price-lists.model';

@Injectable({ providedIn: 'root' })
export class PriceListsService {
  private readonly http = inject(HttpClient);
  private readonly endpoint = `${environment.apiBaseUrl}/price-lists`;

  getAll(filter: PriceListFilter = {}): Observable<PriceListSummary[]> {
    let params = new HttpParams();
    if (filter.search?.trim()) params = params.set('search', filter.search.trim());
    if (filter.warehouseId) params = params.set('warehouseId', filter.warehouseId);
    if (filter.customerId) params = params.set('customerId', filter.customerId);
    if (filter.includeInactive) params = params.set('includeInactive', true);
    return this.http.get<PriceListSummary[]>(this.endpoint, { params });
  }

  getById(id: number): Observable<PriceListDetail> {
    return this.http.get<PriceListDetail>(`${this.endpoint}/${id}`);
  }

  create(request: SavePriceListRequest): Observable<PriceListDetail> {
    return this.http.post<PriceListDetail>(this.endpoint, request);
  }

  update(id: number, request: SavePriceListRequest): Observable<PriceListDetail> {
    return this.http.put<PriceListDetail>(`${this.endpoint}/${id}`, request);
  }

  /** Precio vigente: cliente > almacén > temporada > general; si no hay lista, precio sugerido del material. */
  quote(request: PriceQuoteRequest): Observable<PriceQuote> {
    let params = new HttpParams().set('materialId', request.materialId).set('quantity', request.quantity);
    if (request.warehouseId) params = params.set('warehouseId', request.warehouseId);
    if (request.customerId) params = params.set('customerId', request.customerId);
    if (request.date) params = params.set('date', request.date);
    return this.http.get<PriceQuote>(`${this.endpoint}/quote`, { params });
  }
}
