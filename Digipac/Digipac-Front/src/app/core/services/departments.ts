import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface Department {
  id: number; code: string; name: string; warehouseId: number; warehouseName: string | null; managerUserId: string | null;
  managerUsername: string | null; isActive: boolean; trackedSupplies: number; missingSupplies: number; lowSupplies: number; openRequests: number;
}

export interface SaveDepartmentRequest { code: string; name: string; warehouseId: number; managerUserId: string | null; isActive: boolean; }

export interface DepartmentManagerCandidate { id: string; username: string; role: string; warehouseId: number | null; }

/** Out = agotado, Missing = hace falta, Low = por agotarse, Ok = suficiente. */
export type DepartmentSupplyStatus = 'Out' | 'Missing' | 'Low' | 'Ok';

export interface DepartmentSupplyRow {
  officeSupplyId: number; code: string; name: string; category: string; unitOfMeasure: string; quantity: number; minimumQuantity: number;
  reorderPoint: number; targetQuantity: number; location: string | null; status: DepartmentSupplyStatus; statusLabel: string;
  suggestedQuantity: number; generalAvailable: number; pendingInRequests: number;
}

export interface DepartmentSupply { department: Department; rows: DepartmentSupplyRow[]; }

export interface SupplyLevels { officeSupplyId: number; minimumQuantity: number; reorderPoint: number; targetQuantity: number; location: string | null; }

export type SupplyRequestStatus = 'Requested' | 'Approved' | 'PartiallyFulfilled' | 'Fulfilled' | 'Rejected' | 'Cancelled';
export type SupplyRequestAction = 'approve' | 'reject' | 'fulfill' | 'cancel';

export interface SupplyRequestLine {
  id: number; officeSupplyId: number; code: string | null; name: string | null; unitOfMeasure: string | null; quantity: number;
  fulfilledQuantity: number; pendingQuantity: number; generalAvailable: number;
}

export interface SupplyRequest {
  id: number; folio: string; departmentId: number; departmentName: string | null; warehouseId: number; warehouseName: string | null;
  status: SupplyRequestStatus; statusLabel: string; source: 'Manual' | 'Automatic'; notes: string | null; requestedByUserId: string;
  createdAtUtc: string; decidedByUserId: string | null; decidedAtUtc: string | null; decisionNotes: string | null; fulfilledAtUtc: string | null;
  lines: SupplyRequestLine[]; availableActions: SupplyRequestAction[];
}

export interface ReplenishmentRun { departmentsChecked: number; notified: number; requestsCreated: number; requestLinesAdded: number; }

/** Departamentos con encargado e insumos por departamento (Etapa 4): /api/departments. */
@Injectable({ providedIn: 'root' })
export class DepartmentsService {
  private readonly http = inject(HttpClient);
  private readonly endpoint = `${environment.apiBaseUrl}/departments`;

  list(includeInactive = false): Observable<Department[]> {
    return this.http.get<Department[]>(this.endpoint, { params: new HttpParams().set('includeInactive', String(includeInactive)) });
  }

  candidates(warehouseId: number | null): Observable<DepartmentManagerCandidate[]> {
    let params = new HttpParams();
    if (warehouseId) params = params.set('warehouseId', String(warehouseId));
    return this.http.get<DepartmentManagerCandidate[]>(`${this.endpoint}/manager-candidates`, { params });
  }

  save(request: SaveDepartmentRequest, id: number | null): Observable<Department> {
    return id === null ? this.http.post<Department>(this.endpoint, request) : this.http.put<Department>(`${this.endpoint}/${id}`, request);
  }

  supplies(id: number): Observable<DepartmentSupply> {
    return this.http.get<DepartmentSupply>(`${this.endpoint}/${id}/supplies`);
  }

  saveLevels(id: number, levels: SupplyLevels): Observable<DepartmentSupply> {
    return this.http.put<DepartmentSupply>(`${this.endpoint}/${id}/supplies/levels`, levels);
  }

  consume(id: number, officeSupplyId: number, quantity: number, notes: string | null = null): Observable<DepartmentSupply> {
    return this.http.post<DepartmentSupply>(`${this.endpoint}/${id}/supplies/consume`, { officeSupplyId, quantity, notes });
  }

  requests(departmentId: number | null, openOnly = false): Observable<SupplyRequest[]> {
    let params = new HttpParams().set('openOnly', String(openOnly));
    if (departmentId) params = params.set('departmentId', String(departmentId));
    return this.http.get<SupplyRequest[]>(`${this.endpoint}/requests`, { params });
  }

  createRequest(departmentId: number, lines: { officeSupplyId: number; quantity: number }[], notes: string | null = null): Observable<SupplyRequest> {
    return this.http.post<SupplyRequest>(`${this.endpoint}/requests`, { departmentId, lines, notes });
  }

  decide(id: number, action: Exclude<SupplyRequestAction, 'fulfill'>, notes: string | null = null): Observable<SupplyRequest> {
    return this.http.post<SupplyRequest>(`${this.endpoint}/requests/${id}/${action}`, { notes });
  }

  fulfill(id: number, notes: string | null = null): Observable<SupplyRequest> {
    return this.http.post<SupplyRequest>(`${this.endpoint}/requests/${id}/fulfill`, { notes });
  }

  runReplenishment(): Observable<ReplenishmentRun> {
    return this.http.post<ReplenishmentRun>(`${this.endpoint}/replenishment/run`, {});
  }
}
