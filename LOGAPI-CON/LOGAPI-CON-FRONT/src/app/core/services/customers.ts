import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { CustomerSummary } from '../models/customers.model';

@Injectable({ providedIn: 'root' })
export class CustomersService {
  private readonly http = inject(HttpClient);
  private readonly endpoint = `${environment.apiBaseUrl}/customers`;

  getAll(search = '', includeInactive = false): Observable<CustomerSummary[]> {
    let params = new HttpParams();
    if (search.trim()) params = params.set('search', search.trim());
    if (includeInactive) params = params.set('includeInactive', true);
    return this.http.get<CustomerSummary[]>(this.endpoint, { params });
  }
}
