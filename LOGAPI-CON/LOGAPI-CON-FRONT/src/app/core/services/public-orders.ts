import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { PublicOrderStatus } from '../models/sales.model';

/** Portal de clientes sin sesión: estatus del pedido con celular + número de pedido/folio. */
@Injectable({ providedIn: 'root' })
export class PublicOrdersService {
  private readonly http = inject(HttpClient);
  private readonly endpoint = `${environment.apiBaseUrl}/public/orders`;

  lookup(phone: string, folio: string): Observable<PublicOrderStatus> {
    return this.http.post<PublicOrderStatus>(`${this.endpoint}/lookup`, { phone, folio });
  }
}
