import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { DeliveryEvidence, EvidenceCapture, EvidenceType, EvidenceWaiver } from '../models/delivery-evidence.model';

/**
 * Posición del dispositivo al tomar la foto. Si no hay permiso, GPS o respuesta a tiempo devuelve null: la foto se
 * sube igual (la API la guarda sin coordenadas) para no frenar la entrega.
 */
export function readDeviceLocation(timeoutMs = 8000): Promise<GeolocationCoordinates | null> {
  if (typeof navigator === 'undefined' || !navigator.geolocation) return Promise.resolve(null);
  return new Promise((resolve) => {
    navigator.geolocation.getCurrentPosition(
      (position) => resolve(position.coords),
      () => resolve(null),
      { enableHighAccuracy: true, timeout: timeoutMs, maximumAge: 60_000 },
    );
  });
}

@Injectable({
  providedIn: 'root',
})
export class DeliveryEvidenceService {
  private readonly http = inject(HttpClient);

  private readonly endpoint =
    `${environment.apiBaseUrl}/orders`;

  getAll(orderId: number): Observable<DeliveryEvidence[]> {
    return this.http.get<DeliveryEvidence[]>(
      `${this.endpoint}/${orderId}/evidence`,
    );
  }

  upload(
    orderId: number,
    file: File,
    comments: string,
    evidenceType: EvidenceType = 'Delivery',
    capture: EvidenceCapture | null = null,
  ): Observable<DeliveryEvidence> {
    const formData = new FormData();

    formData.append('file', file);
    formData.append('evidenceType', evidenceType);
    formData.append('comments', comments);
    if (capture?.latitude != null && capture.longitude != null) {
      formData.append('latitude', String(capture.latitude));
      formData.append('longitude', String(capture.longitude));
      if (capture.accuracyMeters != null) formData.append('accuracyMeters', String(Math.round(capture.accuracyMeters * 100) / 100));
    }
    if (capture?.capturedAt) formData.append('capturedAt', capture.capturedAt);

    return this.http.post<DeliveryEvidence>(
      `${this.endpoint}/${orderId}/evidence`,
      formData,
    );
  }

  /** Supervisor: autoriza cerrar la entrega sin foto (motivo obligatorio; levanta una incidencia). */
  waive(orderId: number, reason: string): Observable<EvidenceWaiver> {
    return this.http.post<EvidenceWaiver>(`${this.endpoint}/${orderId}/evidence/waiver`, { reason });
  }

  download(
    orderId: number,
    evidenceId: number,
  ): Observable<Blob> {
    return this.http.get(
      `${this.endpoint}/${orderId}/evidence/` +
      `${evidenceId}/file`,
      {
        responseType: 'blob',
      },
    );
  }
}
