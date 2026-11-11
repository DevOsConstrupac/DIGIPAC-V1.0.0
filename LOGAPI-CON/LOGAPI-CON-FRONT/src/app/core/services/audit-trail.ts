import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuditEntityType, AuditTrail } from '../models/audit-trail.model';

/** Trazabilidad de un registro (quién lo creó, quién lo cambió y cuándo) para las pantallas de negocio. */
@Injectable({ providedIn: 'root' })
export class AuditTrailService {
  private readonly http = inject(HttpClient);
  private readonly endpoint = `${environment.apiBaseUrl}/audit/trail`;

  getTrail(entityType: AuditEntityType, entityKey: string | number): Observable<AuditTrail> {
    const params = new HttpParams().set('entityType', entityType).set('entityKey', String(entityKey));
    return this.http.get<AuditTrail>(this.endpoint, { params });
  }
}
