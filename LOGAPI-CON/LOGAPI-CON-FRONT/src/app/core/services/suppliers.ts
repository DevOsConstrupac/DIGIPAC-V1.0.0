import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { SupplierSummary } from '../models/suppliers.model';

@Injectable({ providedIn: 'root' })
export class SuppliersService {
  private readonly http = inject(HttpClient);
  private readonly endpoint = `${environment.apiBaseUrl}/suppliers`;

  /** Proveedores activos, ordenados por razón social. */
  getAll(search = ''): Observable<SupplierSummary[]> {
    let params = new HttpParams();
    if (search.trim()) params = params.set('search', search.trim());
    return this.http.get<SupplierSummary[]>(this.endpoint, { params });
  }
}
