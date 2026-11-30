import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { RoutingZone } from '../models/routes.model';

/** Etapa visible del consolidado: Abierto → En carga → En ruta → Cerrado (o Cancelado). */
export type ConsolidationStage = 'Open' | 'Loaded' | 'InRoute' | 'Closed' | 'Cancelled';
export type ConsolidationReason = 'SameAddress' | 'SameCustomer' | 'Nearby';
export type ConsolidationAction = 'remove-order' | 'cancel';

export interface ConsolidationOrder {
  orderId: number; folio: string | null; customer: string; deliveryAddress: string; weight: number;
  status: string; statusLabel: string; addedAtUtc: string; addedByUserId: string;
  removedAtUtc: string | null; removalReason: string | null;
}

export interface Consolidation {
  id: number; folio: string; warehouseId: number | null; routeDate: string; zone: string; zoneName: string;
  reason: ConsolidationReason; reasonLabel: string; customer: string; deliveryAddress: string;
  latitude: number | null; longitude: number | null; totalWeight: number;
  status: 'Open' | 'Cancelled'; stage: ConsolidationStage; stageLabel: string;
  loadId: number | null; loadFolio: string | null; notes: string | null;
  createdAtUtc: string; createdByUserId: string; cancelledAtUtc: string | null; cancellationReason: string | null;
  orders: ConsolidationOrder[]; availableActions: ConsolidationAction[];
}

export interface SuggestedOrder {
  orderId: number; folio: string | null; customer: string; deliveryAddress: string; weight: number; isPriority: boolean; priorityLevel: number;
}

/** Parada consolidada propuesta; con consolidationId si ya existe. */
export interface SuggestedGroup {
  key: string; consolidationId: number | null; consolidationFolio: string | null;
  reason: ConsolidationReason; reasonLabel: string; zone: string; zoneName: string; warehouseId: number | null;
  customer: string; deliveryAddress: string; weight: number; maxDistanceMeters: number; orders: SuggestedOrder[];
}

export interface ProposedLoad {
  vehicleId: number; vehicleName: string; capacity: number; zone: string; zoneName: string; weight: number;
  utilizationPercent: number; stops: number; orders: number; stopLabels: string[]; orderIds: number[];
}

export interface ConsolidationSuggestion {
  date: string; radiusMeters: number; ordersConsidered: number; stopsBefore: number; stopsAfter: number;
  groups: SuggestedGroup[]; loads: ProposedLoad[]; unassignedOrderIds: number[]; notes: string[];
}

/** Consolidación tipo Mercado Libre (Logística avanzada · Etapa 1): /api/logistics/consolidations. */
@Injectable({ providedIn: 'root' })
export class ConsolidationsService {
  private readonly http = inject(HttpClient);
  private readonly endpoint = `${environment.apiBaseUrl}/logistics/consolidations`;

  list(date: string | null, stage: ConsolidationStage | null = null): Observable<Consolidation[]> {
    let params = new HttpParams();
    if (date) params = params.set('date', date);
    if (stage) params = params.set('stage', stage);
    return this.http.get<Consolidation[]>(this.endpoint, { params });
  }

  get(id: number): Observable<Consolidation> {
    return this.http.get<Consolidation>(`${this.endpoint}/${id}`);
  }

  forOrder(orderId: number): Observable<Consolidation[]> {
    return this.http.get<Consolidation[]>(`${this.endpoint}/by-order/${orderId}`);
  }

  /** No guarda nada: paradas consolidadas sugeridas y cargas propuestas por zona. */
  suggest(date: string, zone: RoutingZone | null = null): Observable<ConsolidationSuggestion> {
    let params = new HttpParams().set('date', date);
    if (zone) params = params.set('zone', zone);
    return this.http.get<ConsolidationSuggestion>(`${this.endpoint}/suggestions`, { params });
  }

  /** Crea los consolidados sugeridos; sin claves, todos los nuevos. */
  apply(date: string, zone: RoutingZone | null, groupKeys: string[]): Observable<Consolidation[]> {
    return this.http.post<Consolidation[]>(`${this.endpoint}/suggestions/apply`, { date, zone, groupKeys });
  }

  create(orderIds: number[], routeDate: string, notes: string | null = null): Observable<Consolidation> {
    return this.http.post<Consolidation>(this.endpoint, { orderIds, routeDate, notes });
  }

  removeOrder(id: number, orderId: number, reason: string): Observable<Consolidation> {
    return this.http.post<Consolidation>(`${this.endpoint}/${id}/orders/${orderId}/remove`, { reason });
  }

  cancel(id: number, reason: string): Observable<Consolidation> {
    return this.http.post<Consolidation>(`${this.endpoint}/${id}/cancel`, { reason });
  }
}
