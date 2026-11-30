import { HttpClient, HttpParams, HttpResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { environment } from '../../../environments/environment';
import { SalesOrder, SalesPaymentRequest, SalesOrderLineRequest } from '../models/sales.model';
import { DownloadedFile, fileNameFrom } from './accounting';
import { CfdiStatus, CreditHistory, RecordCreditHistoryRequest } from '../models/accounting.model';

// ---- Cotizaciones
export interface QuoteLine {
  lineNumber: number; materialId: number; sourceKey: string; description: string; unitOfMeasure: string; quantity: number;
  unitPrice: number; discountAmount: number; taxRate: number; subtotal: number; taxAmount: number; total: number; availableInWarehouse: number | null;
}
export interface Quote {
  id: number; folio: string; customerId: number; customerName: string; customerPhone: string | null; warehouseId: number;
  status: 'Draft' | 'Converted' | 'Expired' | 'Cancelled'; validUntil: string; isExpired: boolean; notes: string | null;
  subtotal: number; discountAmount: number; taxAmount: number; total: number; createdAtUtc: string; createdByUserId: string;
  convertedOrderId: number | null; convertedOrderFolio: string | null; invoiceId: number | null; invoiceStatus: CfdiStatus | null; invoiceUuid: string | null;
  lines: QuoteLine[];
}
export interface CreateQuoteRequest {
  customerId: number; warehouseId: number; validDays: number; notes: string | null;
  lines: Array<{ materialId: number; quantity: number; unitPrice: number | null; discountAmount: number | null }>;
}
export interface ConvertQuoteRequest {
  customer: string; customerPhone: string | null; weight: number; deliveryAddress: string; sector: string; scheduledDate: string | null;
  deliveryLatitude?: number | null; deliveryLongitude?: number | null; destinationWarehouseId: number | null;
  payment: SalesPaymentRequest; fulfillment: SalesOrderLineRequest[];
}

// ---- Clientes
export interface CustomerDirectoryItem {
  id: number; customerCode: string; legalName: string; taxId: string | null; contactName: string; phone: string; email: string;
  defaultDeliveryAddress: string; defaultSector: string | null; isActive: boolean; salesLast180Days: number; amountLast180Days: number;
  lastSaleAtUtc: string | null; isFrequent: boolean; classificationSource: 'Automatic' | 'Manual'; frequencyOverrideReason: string | null;
  isCreditCandidate: boolean; creditLimit: number | null; creditDays: number; openBalance: number; lastBureauScore: number | null;
  lastBureauAtUtc: string | null; pendingCreditRequestId: number | null;
}
/** Alta rápida: solo el nombre es obligatorio. Con RFC, régimen y CP fiscal también (uso de CFDI por omisión G03). */
export interface CreateCustomerRequest {
  legalName: string; customerCode: string | null; taxId: string | null; fiscalRegime: string | null; fiscalPostalCode: string | null;
  cfdiUse: string | null; contactName: string | null; phone: string | null; email: string | null; defaultDeliveryAddress: string | null;
  defaultSector: string | null;
}

export interface UpdateCustomerRequest {
  legalName: string; contactName: string | null; phone: string | null; email: string | null; defaultDeliveryAddress: string | null;
  defaultSector: string | null; isActive: boolean;
}
/**
 * Línea sugerida con el historial crediticio que entregó el cliente (ya no se consulta el buró).
 * score null = el documento no traía score; creditHistory null = no hay historial vigente.
 */
export interface CreditReport {
  customerId: number; customerName: string; rfc: string | null; score: number | null; scoreBand: string; risk: 'Green' | 'Yellow' | 'Red';
  minimumScore: number; creditHistory: CreditHistory | null; externalDebt: number;
  history: { sales12Months: number; purchased12Months: number; averageMonthlyPurchases: number; receivablesPaid: number;
    paidOnTimePercent: number; openBalance: number; overdueBalance: number; maxDaysOverdue: number };
  suggestion: { eligible: boolean; suggestedLimit: number; suggestedDays: number; reasons: string[] };
  currentCreditLimit: number | null; currentCreditDays: number; currentIsCandidate: boolean; generatedAtUtc: string;
}
export interface CreditLineRequest {
  id: number; customerId: number; customerName: string; score: number; eligible: boolean; suggestedLimit: number; suggestedDays: number;
  requestedLimit: number; requestedDays: number; status: 'Pending' | 'Approved' | 'Rejected' | 'AutoApplied'; reason: string | null;
  requestedByUserId: string; requestedAtUtc: string; reviewedByUserId: string | null; reviewedAtUtc: string | null; reviewNotes: string | null;
}

// ---- Inventario
export interface BulkDeleteResult {
  requested: number; deleted: number; deactivated: number; blocked: number; dryRun: boolean;
  blockedItems: Array<{ materialId: number; sourceKey: string; reason: string }>;
}
export interface InventoryAuditRow {
  warehouseId: number; warehouseName: string; materialId: number; sourceKey: string; description: string; unitOfMeasure: string;
  onHand: number; reserved: number; available: number; minimumStock: number; averageUnitCost: number; stockValue: number;
  lastMovementAtUtc: string | null; lastMovementType: string | null; lastMovementUserId: string | null; movementsInPeriod: number;
  entriesInPeriod: number; exitsInPeriod: number; ledgerBalance: number | null; findings: string[];
}
/** Movimiento de kárdex con trazabilidad (InventoryMovement en la API). */
export interface InventoryTraceMovement {
  id: number; folio: string; warehouseId: number; warehousePrefix: string | null; materialId: number; movementType: string;
  quantity: number; unitCost: number; previousBalance: number; newBalance: number; referenceType: string | null; referenceId: string | null;
  documentFolio: string | null; userId: string; notes: string | null; createdAtUtc: string;
}
export interface InventoryAudit { from: string; to: string; generatedAtUtc: string; items: number; itemsWithFindings: number; totalValue: number; rows: InventoryAuditRow[]; }
export interface OfficeSupply {
  id: number; code: string; name: string; category: string; unitOfMeasure: string; quantity: number; minimumQuantity: number;
  location: string | null; isActive: boolean; isLow: boolean; updatedAtUtc: string;
  /** Existencia sin almacén asignado (anterior a la Etapa 3). */
  unassignedQuantity?: number;
  stocks?: OfficeSupplyStock[] | null;
}
export interface OfficeSupplyStock {
  warehouseId: number; warehouseName: string | null; quantity: number; quantityInTransit: number; minimumQuantity: number; location: string | null; isLow: boolean;
}
export interface WarehouseStockItem { materialId: number; onHand: number; reserved: number; available: number; }

/** Verde = frecuente, rojo = no frecuente o nuevo. */
export const frequencyLabel = (customer: Pick<CustomerDirectoryItem, 'isFrequent' | 'classificationSource'>) =>
  `${customer.isFrequent ? 'Frecuente' : 'No frecuente / nuevo'}${customer.classificationSource === 'Manual' ? ' (manual)' : ''}`;

@Injectable({ providedIn: 'root' })
export class CommercialService {
  private readonly http = inject(HttpClient);
  private readonly api = environment.apiBaseUrl;

  // Cotizaciones
  quotes(filter: { status?: string; warehouseId?: number | null } = {}): Observable<Quote[]> {
    return this.http.get<Quote[]>(`${this.api}/sales/quotes`, { params: this.params(filter) });
  }
  createQuote(request: CreateQuoteRequest): Observable<Quote> { return this.http.post<Quote>(`${this.api}/sales/quotes`, request); }
  convertQuote(id: number, request: ConvertQuoteRequest): Observable<SalesOrder> { return this.http.post<SalesOrder>(`${this.api}/sales/quotes/${id}/convert`, request); }
  cancelQuote(id: number): Observable<Quote> { return this.http.post<Quote>(`${this.api}/sales/quotes/${id}/cancel`, {}); }
  warehouseStock(warehouseId: number): Observable<WarehouseStockItem[]> {
    return this.http.get<WarehouseStockItem[]>(`${this.api}/sales/stock`, { params: { warehouseId } });
  }

  // Clientes
  customers(search = '', classification = ''): Observable<CustomerDirectoryItem[]> {
    return this.http.get<CustomerDirectoryItem[]>(`${this.api}/customer-directory`, { params: this.params({ search, classification }) });
  }
  createCustomer(request: CreateCustomerRequest): Observable<CustomerDirectoryItem> {
    return this.http.post<CustomerDirectoryItem>(`${this.api}/customer-directory`, request);
  }
  updateCustomer(id: number, request: UpdateCustomerRequest): Observable<CustomerDirectoryItem> {
    return this.http.put<CustomerDirectoryItem>(`${this.api}/customer-directory/${id}`, request);
  }
  reclassify(id: number, isFrequent: boolean | null, reason: string | null): Observable<CustomerDirectoryItem> {
    return this.http.post<CustomerDirectoryItem>(`${this.api}/customer-directory/${id}/classification`, { isFrequent, reason });
  }
  creditReport(id: number): Observable<CreditReport> { return this.http.post<CreditReport>(`${this.api}/customer-directory/${id}/credit-report`, {}); }

  // Historial crediticio entregado por el cliente (Contabilidad o Ventas lo registran; PDF opcional).
  creditHistory(customerId: number): Observable<CreditHistory[]> {
    return this.http.get<CreditHistory[]>(`${this.api}/customer-directory/${customerId}/credit-history`);
  }
  recordCreditHistory(customerId: number, request: RecordCreditHistoryRequest, attachment: File | null): Observable<CreditHistory> {
    const form = new FormData();
    for (const [key, value] of Object.entries(request)) {
      if (value !== null && value !== undefined && value !== '') form.append(key, String(value));
    }
    if (attachment) form.append('attachment', attachment, attachment.name);
    return this.http.post<CreditHistory>(`${this.api}/customer-directory/${customerId}/credit-history`, form);
  }
  creditHistoryAttachment(customerId: number, reviewId: number): Observable<DownloadedFile> {
    return this.http.get(`${this.api}/customer-directory/${customerId}/credit-history/${reviewId}/attachment`, { responseType: 'blob', observe: 'response' }).pipe(
      map((response: HttpResponse<Blob>) => ({ blob: response.body ?? new Blob(), fileName: fileNameFrom(response.headers.get('content-disposition'), `historial-${reviewId}.pdf`) })),
    );
  }
  requestCreditLine(id: number, limit: number | null, days: number | null, reason: string | null): Observable<CreditLineRequest> {
    return this.http.post<CreditLineRequest>(`${this.api}/customer-directory/${id}/credit-line`, { limit, days, reason });
  }
  creditRequests(status = ''): Observable<CreditLineRequest[]> {
    return this.http.get<CreditLineRequest[]>(`${this.api}/credit-lines`, { params: this.params({ status }) });
  }
  reviewCreditRequest(id: number, approve: boolean, notes: string | null): Observable<CreditLineRequest> {
    return this.http.post<CreditLineRequest>(`${this.api}/credit-lines/${id}/${approve ? 'approve' : 'reject'}`, { notes });
  }

  // Inventario
  bulkDeleteMaterials(request: { materialIds?: number[]; group?: string | null; allMaterials?: boolean; confirmation?: string | null; dryRun: boolean }): Observable<BulkDeleteResult> {
    return this.http.post<BulkDeleteResult>(`${this.api}/materials/bulk-delete`, request);
  }
  /** Movimientos de kárdex de un documento (MER-VENTA-000123, MER-TR-000045…) o un movimiento por su folio (MER-MOV-000981). */
  traceFolio(folio: string): Observable<InventoryTraceMovement[]> {
    return this.http.get<InventoryTraceMovement[]>(`${this.api}/inventory/trace`, { params: { folio: folio.trim() } });
  }
  inventoryAudit(filter: { warehouseId?: number | null; from?: string; to?: string; onlyFindings?: boolean }): Observable<InventoryAudit> {
    return this.http.get<InventoryAudit>(`${this.api}/inventory/audit`, { params: this.params(filter) });
  }
  exportInventoryAudit(filter: { warehouseId?: number | null; from?: string; to?: string; onlyFindings?: boolean }): Observable<DownloadedFile> {
    return this.http.get(`${this.api}/inventory/audit/export`, { params: this.params(filter), observe: 'response', responseType: 'blob' }).pipe(
      map((response: HttpResponse<Blob>) => ({ blob: response.body ?? new Blob(), fileName: fileNameFrom(response.headers.get('content-disposition'), 'auditoria-inventario.xlsx') })),
    );
  }
  officeSupplies(search = '', warehouseId: number | null = null): Observable<OfficeSupply[]> {
    return this.http.get<OfficeSupply[]>(`${this.api}/office-supplies`, { params: this.params({ search, warehouseId }) });
  }
  saveOfficeSupply(request: Partial<OfficeSupply>, id: number | null): Observable<OfficeSupply> {
    return id === null ? this.http.post<OfficeSupply>(`${this.api}/office-supplies`, request) : this.http.put<OfficeSupply>(`${this.api}/office-supplies/${id}`, request);
  }
  moveOfficeSupply(id: number, type: 'Entry' | 'Issue' | 'Adjustment', quantity: number, area: string | null, notes: string | null): Observable<OfficeSupply> {
    return this.http.post<OfficeSupply>(`${this.api}/office-supplies/${id}/movements`, { type, quantity, area, notes });
  }

  private params(values: object): HttpParams {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(values)) {
      if (value !== null && value !== undefined && value !== '') params = params.set(key, String(value));
    }
    return params;
  }
}
