import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ZoneQuote } from '../models/zones.model';

@Injectable({ providedIn: 'root' })
export class ZonesService {
  private readonly http = inject(HttpClient);

  quote(location: string): Observable<ZoneQuote> {
    return this.http.post<ZoneQuote>(`${environment.apiBaseUrl}/zones/quote`, { location });
  }
}
