import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

/** Espejo de ReturnsContracts.cs (api/supplier-returns y api/quarantine). */
export type SupplierReturnStatus = 'Requested' | 'Approved' | 'Settled' | 'Cancelled';
export type SupplierReturnAction = 'approve' | 'cancel' | 'settle';
export type QuarantineStatus = 'Pending' | 'Restocked' | 'WrittenOff' | 'ReturnedToSupplier';

export interface ReturnableReceiptLine {
  purchaseReceiptLineId: number; materialId: number; partNumber: string; description: string; acceptedQuantity: number; returnedQuantity: number;
  returnableQuantity: number; availableStock: number; unitCostMxn: number;
}
export interface ReturnableReceipt {
  purchaseReceiptId: number; receiptFolio: string; supplierId: number; supplierName: string; warehouseId: number; currency: string; invoiceFolio: string | null;
  lines: ReturnableReceiptLine[];
}
export interface SupplierReturn {
  id: number; folio: string; supplierId: number; supplierName: string; warehouseId: number; purchaseReceiptId: number; receiptFolio: string; reason: string;
  status: SupplierReturnStatus; creditAmount: number; settledAmount: number; openCredit: number; requestedByUserId: string; requestedAtUtc: string;
  approvedByUserId: string | null; approvedAtUtc: string | null; cancellationReason: string | null; accountingEntryFolio: string | null;
  lines: Array<{ id: number; purchaseReceiptLineId: number; materialId: number; partNumber: string; description: string; quantity: number; unitCostMxn: number; totalMxn: number }>;
  settlements: Array<{ id: number; kind: 'ApplyToInvoice' | 'Refund'; supplierInvoiceId: number | null; invoiceFolio: string | null; treasuryMovementFolio: string | null; amount: number; reference: string | null }>;
  availableActions: SupplierReturnAction[];
  /** Factura de la recepción: su tasa de IVA se aplica a la nota de crédito. */
  sourceInvoiceId?: number | null; sourceInvoiceFolio?: string | null; sourceInvoiceStatus?: string | null; taxRate?: number; openCreditVat?: number;
}
export interface ReturnableReceiptSummary {
  purchaseReceiptId: number; receiptFolio: string; supplierId: number; supplierName: string; warehouseId: number; supplierDocument: string | null;
  receivedAtUtc: string; invoiceId: number; invoiceFolio: string; supplierInvoiceFolio: string; inventoryValueMxn: number; pendingQuantity: number;
}
export interface CreditTargetInvoice {
  id: number; folio: string; supplierFolio: string; uuid: string | null; issueDate: string; dueDate: string; total: number; balance: number; isSourceInvoice: boolean;
}

/** IVA de la nota de crédito por un neto, a la tasa de la factura de origen (redondeo a centavos). */
export function creditNoteVat(net: number, taxRate: number | undefined): number {
  return Math.round((net || 0) * (taxRate ?? 0) * 100) / 100;
}
export interface QuarantineItem {
  id: number; warehouseId: number; warehouseName: string | null; materialId: number; partNumber: string | null; materialName: string | null; quantity: number;
  unitCost: number; reason: string; status: QuarantineStatus; resolutionNotes: string | null; resolvedByUserId: string | null; resolvedAtUtc: string | null; createdAtUtc: string;
}
export interface SettleSupplierReturnRequest {
  kind: 'ApplyToInvoice' | 'Refund'; supplierInvoiceId: number | null; treasuryAccountId: number | null; amount: number; reference: string;
}

export const supplierReturnStatusLabels: Record<SupplierReturnStatus, string> = {
  Requested: 'Por autorizar', Approved: 'Saldo a favor', Settled: 'Aplicada', Cancelled: 'Cancelada',
};
export const quarantineStatusLabels: Record<QuarantineStatus, string> = {
  Pending: 'Por revisar', Restocked: 'Regresó a existencia', WrittenOff: 'Merma', ReturnedToSupplier: 'Devuelto al proveedor',
};

/** Cantidad máxima a devolver de una partida: lo aceptado sin devolver y la existencia libre. */
export function maxReturnable(line: ReturnableReceiptLine): number {
  return Math.max(0, Math.min(line.returnableQuantity, line.availableStock));
}

@Injectable({ providedIn: 'root' })
export class SupplierReturnsService {
  private readonly http = inject(HttpClient);
  private readonly api = environment.apiBaseUrl;

  list(status?: SupplierReturnStatus | null): Observable<SupplierReturn[]> {
    const params = status ? new HttpParams().set('status', status) : new HttpParams();
    return this.http.get<SupplierReturn[]>(`${this.api}/supplier-returns`, { params });
  }

  /** Recepciones facturadas con material por devolver; busca por folio de recepción/factura, documento o proveedor. */
  searchReceipts(search?: string | null, supplierId?: number | null): Observable<ReturnableReceiptSummary[]> {
    let params = new HttpParams();
    if (search?.trim()) params = params.set('search', search.trim());
    if (supplierId) params = params.set('supplierId', supplierId);
    return this.http.get<ReturnableReceiptSummary[]>(`${this.api}/supplier-returns/receipts`, { params });
  }

  /** Facturas por pagar del proveedor de la devolución (la de origen primero). */
  openInvoices(id: number): Observable<CreditTargetInvoice[]> {
    return this.http.get<CreditTargetInvoice[]>(`${this.api}/supplier-returns/${id}/invoices`);
  }

  returnable(receiptId: number): Observable<ReturnableReceipt> {
    return this.http.get<ReturnableReceipt>(`${this.api}/supplier-returns/receipts/${receiptId}`);
  }

  create(purchaseReceiptId: number, reason: string, lines: Array<{ purchaseReceiptLineId: number; quantity: number }>): Observable<SupplierReturn> {
    return this.http.post<SupplierReturn>(`${this.api}/supplier-returns`, { purchaseReceiptId, reason, lines });
  }

  approve(id: number): Observable<SupplierReturn> { return this.http.post<SupplierReturn>(`${this.api}/supplier-returns/${id}/approve`, {}); }

  cancel(id: number, reason: string): Observable<SupplierReturn> {
    return this.http.post<SupplierReturn>(`${this.api}/supplier-returns/${id}/cancel`, { reason });
  }

  settle(id: number, request: SettleSupplierReturnRequest): Observable<SupplierReturn> {
    return this.http.post<SupplierReturn>(`${this.api}/supplier-returns/${id}/settle`, request);
  }

  quarantine(status?: QuarantineStatus | null): Observable<QuarantineItem[]> {
    const params = status ? new HttpParams().set('status', status) : new HttpParams();
    return this.http.get<QuarantineItem[]>(`${this.api}/quarantine`, { params });
  }

  resolve(id: number, resolution: Exclude<QuarantineStatus, 'Pending'>, notes: string): Observable<QuarantineItem> {
    return this.http.post<QuarantineItem>(`${this.api}/quarantine/${id}/resolve`, { resolution, notes });
  }
}
