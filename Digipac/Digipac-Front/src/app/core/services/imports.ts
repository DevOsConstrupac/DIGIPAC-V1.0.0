import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ImportKind, ImportReport } from '../models/imports.model';

@Injectable({ providedIn: 'root' })
export class ImportsService {
  private readonly http = inject(HttpClient);
  private readonly endpoint = `${environment.apiBaseUrl}/imports`;

  upload(kind: ImportKind, file: File, dryRun: boolean): Observable<ImportReport> {
    const form = new FormData();
    form.append('file', file, file.name);
    return this.http.post<ImportReport>(`${this.endpoint}/${kind}`, form, {
      params: new HttpParams().set('dryRun', String(dryRun)),
    });
  }

  template(kind: ImportKind): Observable<Blob> {
    return this.http.get(`${this.endpoint}/${kind}/template`, { responseType: 'blob' });
  }
}
