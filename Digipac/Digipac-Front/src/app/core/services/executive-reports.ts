import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ExecutiveReport, ReportArea } from '../models/executive-report.model';

@Injectable({ providedIn: 'root' })
export class ExecutiveReportsService {
  private readonly http = inject(HttpClient);
  private readonly endpoint = `${environment.apiBaseUrl}/reports`;

  get(area: ReportArea, from?: string | null, to?: string | null): Observable<ExecutiveReport> {
    let params = new HttpParams();
    if (from) params = params.set('from', from);
    if (to) params = params.set('to', to);
    return this.http.get<ExecutiveReport>(`${this.endpoint}/${area}`, { params });
  }
}
