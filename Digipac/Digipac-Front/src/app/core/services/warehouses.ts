import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { FolioPrefixSuggestion, SaveWarehouseRequest, WarehouseDetail, WarehouseSummary, WarehouseType } from '../models/warehouses.model';

@Injectable({ providedIn: 'root' })
export class WarehousesService {
  private readonly http = inject(HttpClient);
  private readonly endpoint = `${environment.apiBaseUrl}/warehouses`;

  getAll(type: WarehouseType | null = null): Observable<WarehouseSummary[]> {
    let params = new HttpParams();
    if (type) params = params.set('type', type);
    return this.http.get<WarehouseSummary[]>(this.endpoint, { params });
  }

  getAdminList(search = '', isActive: boolean | null = null): Observable<WarehouseDetail[]> {
    let params = new HttpParams();
    if (search.trim()) params = params.set('search', search.trim());
    if (isActive !== null) params = params.set('isActive', String(isActive));
    return this.http.get<WarehouseDetail[]>(`${this.endpoint}/admin`, { params });
  }

  getById(id: number): Observable<WarehouseDetail> {
    return this.http.get<WarehouseDetail>(`${this.endpoint}/${id}`);
  }

  create(request: SaveWarehouseRequest): Observable<WarehouseDetail> {
    return this.http.post<WarehouseDetail>(this.endpoint, request);
  }

  update(id: number, request: SaveWarehouseRequest): Observable<WarehouseDetail> {
    return this.http.put<WarehouseDetail>(`${this.endpoint}/${id}`, request);
  }

  /** Prefijo de folios libre sugerido para una clave (excluye el propio almacén al editar). */
  suggestPrefix(code: string, excludeId: number | null = null): Observable<FolioPrefixSuggestion> {
    let params = new HttpParams().set('code', code.trim());
    if (excludeId !== null) params = params.set('excludeId', String(excludeId));
    return this.http.get<FolioPrefixSuggestion>(`${this.endpoint}/prefix-suggestion`, { params });
  }
}
