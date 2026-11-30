import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

/** MaterialHoldStatus en la API. Los cuatro primeros son abiertos; los demás los cierra el kárdex. */
export type MaterialHoldStatus = 'Pending' | 'Held' | 'ReadyForReview' | 'Verified' | 'Delivered' | 'Released' | 'Transferred';

export type MaterialHoldAction = 'place' | 'ready' | 'verify' | 'relocate';

export interface MaterialHoldEvent {
  id: number; fromStatus: MaterialHoldStatus | null; toStatus: MaterialHoldStatus; toStatusLabel: string; quantity: number;
  location: string | null; userId: string; notes: string | null; createdAtUtc: string;
}

export interface MaterialHold {
  id: number; folio: string; warehouseId: number; warehouseName: string | null;
  materialId: number; materialKey: string | null; materialDescription: string | null; unitOfMeasure: string | null;
  deliveryOrderId: number; documentFolio: string | null; source: 'Sale' | 'Transfer'; warehouseTransferId: number | null; transferFolio: string | null;
  quantity: number; countedQuantity: number | null; status: MaterialHoldStatus; statusLabel: string; isOpen: boolean;
  location: string | null; responsibleUserId: string | null; notes: string | null;
  createdAtUtc: string; heldAtUtc: string | null; readyAtUtc: string | null; verifiedAtUtc: string | null; closedAtUtc: string | null;
  availableActions: MaterialHoldAction[]; events: MaterialHoldEvent[] | null;
}

export interface MaterialHoldSummary { status: MaterialHoldStatus; label: string; count: number; quantity: number; }
export interface MaterialHoldList { summary: MaterialHoldSummary[]; items: MaterialHold[]; }

export interface MaterialHoldFilter {
  warehouseId?: number | null; status?: MaterialHoldStatus | null; orderId?: number | null; search?: string; openOnly?: boolean;
}

/** Apartado físico de material (Etapa 2): /api/inventory/holds. */
@Injectable({ providedIn: 'root' })
export class MaterialHoldsService {
  private readonly http = inject(HttpClient);
  private readonly endpoint = `${environment.apiBaseUrl}/inventory/holds`;

  list(filter: MaterialHoldFilter = {}): Observable<MaterialHoldList> {
    let params = new HttpParams();
    if (filter.warehouseId) params = params.set('warehouseId', String(filter.warehouseId));
    if (filter.status) params = params.set('status', filter.status);
    if (filter.orderId) params = params.set('orderId', String(filter.orderId));
    if (filter.search?.trim()) params = params.set('search', filter.search.trim());
    if (filter.openOnly === false) params = params.set('openOnly', 'false');
    return this.http.get<MaterialHoldList>(this.endpoint, { params });
  }

  get(id: number): Observable<MaterialHold> {
    return this.http.get<MaterialHold>(`${this.endpoint}/${id}`);
  }

  place(id: number, location: string, notes: string | null = null, responsibleUserId: string | null = null): Observable<MaterialHold> {
    return this.http.post<MaterialHold>(`${this.endpoint}/${id}/place`, { location, notes, responsibleUserId });
  }

  ready(id: number, notes: string | null = null): Observable<MaterialHold> {
    return this.http.post<MaterialHold>(`${this.endpoint}/${id}/ready`, { notes });
  }

  verify(id: number, countedQuantity: number, notes: string | null = null): Observable<MaterialHold> {
    return this.http.post<MaterialHold>(`${this.endpoint}/${id}/verify`, { countedQuantity, notes });
  }

  relocate(id: number, location: string, notes: string | null = null): Observable<MaterialHold> {
    return this.http.post<MaterialHold>(`${this.endpoint}/${id}/relocate`, { location, notes });
  }
}
