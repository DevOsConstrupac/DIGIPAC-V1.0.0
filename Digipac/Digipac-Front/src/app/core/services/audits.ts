import { HttpClient, HttpParams, HttpResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { environment } from '../../../environments/environment';

export type AuditOrderType = 'Cycle' | 'Full' | 'OfficeSupply';
export type AuditOrderStatus = 'Scheduled' | 'Counting' | 'InReview' | 'Closed' | 'Cancelled';
export type AuditOrderAction = 'start' | 'count' | 'submit' | 'close' | 'cancel';

export interface AuditLine {
  id: number; materialId: number | null; officeSupplyId: number | null; departmentId: number | null; departmentName: string | null;
  itemKey: string; description: string; unitOfMeasure: string; systemQuantity: number | null; countedQuantity: number | null;
  difference: number | null; findingText: string | null; countedByUserId: string | null; countedAtUtc: string | null;
  findingId: number | null; findingFolio: string | null; adjustedQuantity: number | null;
}

export interface AuditOrder {
  id: number; folio: string; warehouseId: number; warehouseName: string | null; type: AuditOrderType; typeLabel: string; title: string;
  materialGroup: string | null; scheduledDate: string; auditorUserId: string | null; auditorUsername: string | null; status: AuditOrderStatus;
  statusLabel: string; notes: string | null; createdByUserId: string; createdAtUtc: string; startedAtUtc: string | null; submittedAtUtc: string | null;
  closedAtUtc: string | null; closedByUserId: string | null; adjustmentsApplied: boolean; closingNotes: string | null; cancellationReason: string | null;
  totalLines: number; countedLines: number; linesWithDifference: number; linesWithFindingText: number; isOverdue: boolean; blindCount: boolean;
  availableActions: AuditOrderAction[]; lines: AuditLine[] | null;
}

export interface CreateAuditOrder {
  warehouseId: number; type: AuditOrderType; title: string; materialGroup: string | null; materialIds: number[] | null;
  scheduledDate: string; auditorUserId: string | null; notes: string | null;
}

export interface AuditCountLine { lineId: number; countedQuantity: number | null; findingText: string | null; }

export interface InventoryFinding {
  id: number; folio: string; warehouseId: number; warehouseName: string | null; scope: 'Inventory' | 'OfficeSupply'; source: 'Transfer' | 'Audit' | 'Manual';
  sourceId: number | null; sourceFolio: string | null; materialId: number | null; officeSupplyId: number | null; itemKey: string | null; itemName: string | null;
  expectedQuantity: number | null; actualQuantity: number | null; difference: number | null; severity: 'Low' | 'Medium' | 'High'; title: string;
  description: string; status: 'Open' | 'InReview' | 'Resolved' | 'Dismissed'; statusLabel: string; assignedUserId: string | null;
  createdByUserId: string; createdAtUtc: string; resolvedByUserId: string | null; resolvedAtUtc: string | null; resolutionNotes: string | null;
}

export interface FindingReportRow {
  warehouseId: number; warehouseName: string | null; warehousePrefix: string | null; scope: 'Inventory' | 'OfficeSupply'; total: number; open: number;
  inReview: number; resolved: number; dismissed: number; high: number; shortage: number; overage: number;
}

export interface FindingReport { from: string; to: string; total: number; open: number; rows: FindingReportRow[]; items: InventoryFinding[]; }

export interface FindingFilter {
  warehouseId?: number | null; scope?: string | null; status?: string | null; source?: string | null; severity?: string | null;
  from?: string | null; to?: string | null; search?: string | null;
}

export interface CreateFinding {
  warehouseId: number; scope: 'Inventory' | 'OfficeSupply'; severity: 'Low' | 'Medium' | 'High'; title: string; description: string;
  materialId?: number | null; officeSupplyId?: number | null; assignedUserId?: string | null;
}

export interface UpdateFinding {
  status?: string | null; severity?: string | null; assignedUserId?: string | null; resolutionNotes?: string | null; followUpNote?: string | null;
}

/** Órdenes de auditoría/conteo y hallazgos (Etapa 5). */
@Injectable({ providedIn: 'root' })
export class AuditsService {
  private readonly http = inject(HttpClient);
  private readonly orders = `${environment.apiBaseUrl}/inventory/audit-orders`;
  private readonly findingsUrl = `${environment.apiBaseUrl}/inventory/findings`;

  list(openOnly = false): Observable<AuditOrder[]> {
    return this.http.get<AuditOrder[]>(this.orders, { params: new HttpParams().set('openOnly', String(openOnly)) });
  }

  get(id: number): Observable<AuditOrder> { return this.http.get<AuditOrder>(`${this.orders}/${id}`); }

  create(request: CreateAuditOrder): Observable<AuditOrder> { return this.http.post<AuditOrder>(this.orders, request); }

  start(id: number): Observable<AuditOrder> { return this.http.post<AuditOrder>(`${this.orders}/${id}/start`, {}); }

  saveCounts(id: number, lines: AuditCountLine[]): Observable<AuditOrder> {
    return this.http.put<AuditOrder>(`${this.orders}/${id}/counts`, { lines });
  }

  submit(id: number): Observable<AuditOrder> { return this.http.post<AuditOrder>(`${this.orders}/${id}/submit`, {}); }

  close(id: number, applyAdjustments: boolean, notes: string | null): Observable<AuditOrder> {
    return this.http.post<AuditOrder>(`${this.orders}/${id}/close`, { applyAdjustments, notes });
  }

  cancel(id: number, reason: string): Observable<AuditOrder> { return this.http.post<AuditOrder>(`${this.orders}/${id}/cancel`, { reason }); }

  findings(filter: FindingFilter = {}): Observable<FindingReport> {
    return this.http.get<FindingReport>(this.findingsUrl, { params: this.params(filter) });
  }

  exportFindings(filter: FindingFilter = {}): Observable<{ blob: Blob; fileName: string }> {
    return this.http.get(`${this.findingsUrl}/export`, { params: this.params(filter), observe: 'response', responseType: 'blob' }).pipe(
      map((response: HttpResponse<Blob>) => ({ blob: response.body ?? new Blob(), fileName: 'hallazgos.xlsx' })));
  }

  createFinding(request: CreateFinding): Observable<InventoryFinding> { return this.http.post<InventoryFinding>(this.findingsUrl, request); }

  updateFinding(id: number, request: UpdateFinding): Observable<InventoryFinding> {
    return this.http.put<InventoryFinding>(`${this.findingsUrl}/${id}`, request);
  }

  private params(filter: FindingFilter): HttpParams {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(filter)) {
      if (value !== null && value !== undefined && value !== '') params = params.set(key, String(value));
    }
    return params;
  }
}
