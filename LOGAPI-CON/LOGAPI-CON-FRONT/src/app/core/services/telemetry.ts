import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  TelemetryIngestResult,
  TelemetryStatus,
  VehiclePosition,
  VehiclePositionReading,
} from '../models/telemetry.model';

@Injectable({ providedIn: 'root' })
export class TelemetryService {
  private readonly http = inject(HttpClient);
  private readonly endpoint = `${environment.apiBaseUrl}/telemetry`;

  getStatus(): Observable<TelemetryStatus> {
    return this.http.get<TelemetryStatus>(`${this.endpoint}/status`);
  }

  getLatest(sinceHours = 24): Observable<VehiclePosition[]> {
    return this.http.get<VehiclePosition[]>(`${this.endpoint}/latest`, {
      params: new HttpParams().set('sinceHours', sinceHours),
    });
  }

  getTrack(vehicleId: number, hours = 12): Observable<VehiclePosition[]> {
    return this.http.get<VehiclePosition[]>(`${this.endpoint}/vehicles/${vehicleId}/track`, {
      params: new HttpParams().set('hours', hours),
    });
  }

  /** Envío desde la app del chofer (usuario autenticado); los equipos GPS usan la cabecera X-Telemetry-Key. */
  sendPositions(readings: VehiclePositionReading[]): Observable<TelemetryIngestResult> {
    return this.http.post<TelemetryIngestResult>(`${this.endpoint}/positions`, { readings });
  }
}
