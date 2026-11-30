import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

export type ExtraordinaryKind = 'Extraordinary' | 'Urgent';
export type ExtraordinaryReason = 'CustomerUrgency' | 'MissedDelivery' | 'Replenishment' | 'Rescue' | 'Other';
export type ExtraordinaryApproval = 'Pending' | 'Approved' | 'Rejected';
export type ExtraordinaryStage = 'Requested' | 'Approved' | 'InRoute' | 'Closed' | 'Rejected' | 'Cancelled';

export const extraordinaryReasonLabels: Record<ExtraordinaryReason, string> = {
  CustomerUrgency: 'Urgencia del cliente',
  MissedDelivery: 'Entrega fallida o pendiente',
  Replenishment: 'Resurtido a sucursal u obra',
  Rescue: 'Rescate o unidad averiada',
  Other: 'Otro',
};

export interface ExtraordinaryRouteEvent { stage: ExtraordinaryStage; label: string; atUtc: string; userName: string | null; notes: string | null; }
export interface ExtraordinaryRouteOrder { orderId: number; folio: string | null; customer: string; deliveryAddress: string; weight: number; statusLabel: string; }

export interface ExtraordinaryRoute {
  id: number; folio: string; loadId: number; loadFolio: string;
  kind: ExtraordinaryKind; kindLabel: string; reason: ExtraordinaryReason; reasonLabel: string; justification: string; priority: number;
  warehouseId: number | null; routeDate: string; vehicleId: number; vehicleName: string; driverUserId: string | null; driverName: string | null;
  requestedByUserId: string; requestedByName: string | null; requestedAtUtc: string;
  approvalStatus: ExtraordinaryApproval; approvalLabel: string; approvalDueDate: string;
  /** Urgente que ya salió sin aprobación: falta la aprobación posterior. */
  requiresPostApproval: boolean;
  /** Pendiente después de su fecha límite. */
  approvalOverdue: boolean;
  decidedByName: string | null; decidedAtUtc: string | null; decisionNotes: string | null; decidedAfterDispatch: boolean;
  stage: ExtraordinaryStage; stageLabel: string; loadStatus: string; totalWeight: number;
  estimatedKm: number | null; trackedKm: number | null;
  orders: ExtraordinaryRouteOrder[]; timeline: ExtraordinaryRouteEvent[];
  /** Calculadas para quien consulta: 'approve' | 'reject' (nunca para quien la solicitó). */
  availableActions: ('approve' | 'reject')[];
}

export interface CreateExtraordinaryRouteRequest {
  kind: ExtraordinaryKind; reason: ExtraordinaryReason; justification: string; priority: number; routeDate: string;
  vehicleId: number; driverUserId: string; originWarehouseId: number | null; returnWarehouseId: number; orderIds: number[];
}

export interface ExtraordinaryReasonRow { reason: ExtraordinaryReason; label: string; routes: number; urgent: number; rejected: number; estimatedKm: number; trackedKm: number; }

export interface ExtraordinaryRouteReport {
  from: string; to: string; routes: number; extraordinary: number; urgent: number; pendingApproval: number; overdue: number; rejected: number;
  estimatedKm: number; trackedKm: number; byReason: ExtraordinaryReasonRow[];
}

/** Rutas extraordinarias y urgentes (Logística avanzada · Etapa 2): /api/logistics/extraordinary-routes. */
@Injectable({ providedIn: 'root' })
export class ExtraordinaryRoutesService {
  private readonly http = inject(HttpClient);
  private readonly endpoint = `${environment.apiBaseUrl}/logistics/extraordinary-routes`;

  list(filter: { from?: string | null; to?: string | null; pendingOnly?: boolean } = {}): Observable<ExtraordinaryRoute[]> {
    let params = new HttpParams();
    if (filter.from) params = params.set('from', filter.from);
    if (filter.to) params = params.set('to', filter.to);
    if (filter.pendingOnly) params = params.set('pendingOnly', 'true');
    return this.http.get<ExtraordinaryRoute[]>(this.endpoint, { params });
  }

  get(id: number): Observable<ExtraordinaryRoute> {
    return this.http.get<ExtraordinaryRoute>(`${this.endpoint}/${id}`);
  }

  report(from: string, to: string): Observable<ExtraordinaryRouteReport> {
    return this.http.get<ExtraordinaryRouteReport>(`${this.endpoint}/report`, { params: { from, to } });
  }

  create(request: CreateExtraordinaryRouteRequest): Observable<ExtraordinaryRoute> {
    return this.http.post<ExtraordinaryRoute>(this.endpoint, request);
  }

  approve(id: number, notes: string | null): Observable<ExtraordinaryRoute> {
    return this.http.post<ExtraordinaryRoute>(`${this.endpoint}/${id}/approve`, { notes });
  }

  reject(id: number, reason: string): Observable<ExtraordinaryRoute> {
    return this.http.post<ExtraordinaryRoute>(`${this.endpoint}/${id}/reject`, { reason });
  }
}
