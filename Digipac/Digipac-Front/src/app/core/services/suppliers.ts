import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { SupplierDetail, SupplierSummary, UpsertSupplierRequest } from '../models/suppliers.model';

@Injectable({ providedIn: 'root' })
export class SuppliersService {
  private readonly http = inject(HttpClient);
  private readonly endpoint = `${environment.apiBaseUrl}/suppliers`;

  getAll(search = '', includeInactive = false): Observable<SupplierSummary[]> {
    let params = new HttpParams();
    if (search.trim()) params = params.set('search', search.trim());
    if (includeInactive) params = params.set('includeInactive', 'true');
    return this.http.get<SupplierSummary[]>(this.endpoint, { params });
  }

  getById(id: number): Observable<SupplierDetail> {
    return this.http.get<SupplierDetail>(`${this.endpoint}/${id}`);
  }

  create(request: UpsertSupplierRequest): Observable<SupplierDetail> {
    return this.http.post<SupplierDetail>(this.endpoint, request);
  }

  update(id: number, request: UpsertSupplierRequest): Observable<SupplierDetail> {
    return this.http.put<SupplierDetail>(`${this.endpoint}/${id}`, request);
  }

  deactivate(id: number, reason: string): Observable<SupplierDetail> {
    return this.http.post<SupplierDetail>(`${this.endpoint}/${id}/deactivate`, { reason });
  }

  activate(id: number): Observable<SupplierDetail> {
    return this.http.post<SupplierDetail>(`${this.endpoint}/${id}/activate`, {});
  }
}
