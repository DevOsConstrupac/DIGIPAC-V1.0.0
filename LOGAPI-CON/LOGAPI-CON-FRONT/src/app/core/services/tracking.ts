import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Load } from '../models/loads.model';
import { DeliveryOrder } from '../models/orders.model';
import { Vehicle } from '../models/vehicles.model';

/** Respuesta de GET /api/tracking (para el chofer ya viene acotada a sus cargas). */
export interface TrackingSnapshot {
  orders: DeliveryOrder[];
  loads: Load[];
  vehicles: Vehicle[];
}

@Injectable({ providedIn: 'root' })
export class TrackingService {
  private readonly http = inject(HttpClient);
  private readonly endpoint = `${environment.apiBaseUrl}/tracking`;

  getSnapshot(): Observable<TrackingSnapshot> {
    return this.http.get<TrackingSnapshot>(this.endpoint);
  }
}
