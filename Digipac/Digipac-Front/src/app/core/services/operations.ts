import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

// ---- Devoluciones y notas de crédito
export type RefundMethod = 'Cash' | 'BankTransfer' | 'CardReversal' | 'CreditToReceivable';

export const refundMethodLabels: Record<RefundMethod, string> = {
  Cash: 'Efectivo en caja',
  BankTransfer: 'Transferencia / SPEI',
  CardReversal: 'Reverso a la tarjeta',
  CreditToReceivable: 'Aplicar al saldo (CxC)',
};

export interface ReturnableLine {
  salesOrderLineId: number; materialId: number; sourceKey: string; description: string; unitOfMeasure: string;
  sold: number; returned: number; returnable: number; unitPrice: number; taxRate: number;
}
export interface SalesReturnLine {
  salesOrderLineId: number; materialId: number; sourceKey: string; description: string; quantity: number; unitPrice: number;
  subtotal: number; taxAmount: number; total: number; restockedQuantity: number; releasedQuantity: number;
}
export interface SalesReturn {
  id: number; folio: string; deliveryOrderId: number; orderFolio: string | null; warehouseId: number; kind: 'Partial' | 'Total'; reason: string;
  subtotal: number; taxAmount: number; iepsAmount: number; total: number; appliedToReceivable: number; refundAmount: number;
  refundMethod: RefundMethod; refundReference: string | null; creditNoteInvoiceId: number | null; creditNoteStatus: string | null;
  creditNoteUuid: string | null; relatedUuid: string | null; createdAtUtc: string; createdByUserId: string; lines: SalesReturnLine[];
}
export interface ReturnableSale {
  deliveryOrderId: number; folio: string | null; customer: string; total: number; amountPaid: number; returnedAmount: number;
  refundedAmount: number; balanceDue: number; invoiceStatus: string | null; invoiceUuid: string | null; isCredit: boolean;
  lines: ReturnableLine[]; returns: SalesReturn[];
}
export type ReturnCondition = 'Good' | 'Damaged';

/** Catálogo ReturnReasonCodes de la API. */
export const RETURN_REASON_CODES: ReadonlyArray<{ code: string; label: string }> = [
  { code: 'Defective', label: 'Material defectuoso' }, { code: 'WrongItem', label: 'Material equivocado' },
  { code: 'DamagedInTransit', label: 'Dañado en la entrega' }, { code: 'CustomerChangedMind', label: 'El cliente ya no lo requiere' },
  { code: 'Surplus', label: 'Sobrante de obra' }, { code: 'Other', label: 'Otro' },
];

export interface CreateSalesReturnRequest {
  reason: string; refundMethod: RefundMethod; refundReference: string | null; returnAll: boolean;
  /** Dañado = va a cuarentena en lugar de regresar a existencia. */
  lines: Array<{ salesOrderLineId: number; quantity: number; condition?: ReturnCondition }>;
  reasonCode?: string | null;
}

/**
 * Lo que se reembolsaría: lo devuelto primero reduce lo que el cliente aún debe y solo lo cobrado de más se regresa
 * (mismo cálculo que SalesReturnService).
 */
export function estimateRefund(sale: Pick<ReturnableSale, 'total' | 'amountPaid' | 'returnedAmount' | 'refundedAmount'>, returnTotal: number): number {
  const netPaid = sale.amountPaid - sale.refundedAmount;
  const netTotalAfter = sale.total - sale.returnedAmount - returnTotal;
  return Math.round(Math.min(Math.max(netPaid - netTotalAfter, 0), returnTotal) * 100) / 100;
}

/** Importe aproximado (con IVA) de devolver las cantidades indicadas. */
export function estimateReturnTotal(lines: readonly ReturnableLine[], quantities: Readonly<Record<number, number | undefined>>): number {
  return Math.round(lines.reduce((sum, line) => sum + (quantities[line.salesOrderLineId] ?? 0) * line.unitPrice * (1 + line.taxRate / 100), 0) * 100) / 100;
}

// ---- Conciliación bancaria
export interface BankStatementLine { date: string; description: string; reference: string | null; amount: number; }
export interface BankLine {
  id: number; bankAccount: string; postedDate: string; description: string; reference: string | null; amount: number;
  status: 'Unmatched' | 'Matched' | 'Ignored'; difference: number; notes: string | null; salesPaymentIds: number[];
  matchedAtUtc: string | null; matchedByUserId: string | null;
  /** Movimientos de tesorería conciliados (pagos a proveedor, gastos, traspasos). */
  treasuryMovementIds?: number[];
}
/** Movimiento de una cuenta bancaria de tesorería en el periodo (CONCILIACIONESTESORERIA). */
export interface ReconcilableTreasuryMovement {
  id: number; folio: string; treasuryAccountId: number; accountName: string; movementDate: string; kind: string; amount: number;
  reference: string | null; description: string; bankStatementLineId: number | null;
}
export interface ReconcilablePayment {
  salesPaymentId: number; deliveryOrderId: number; orderFolio: string | null; warehouseId: number | null; instrument: string; amount: number;
  reference: string | null; receivedAtUtc: string; isRefund: boolean; bankStatementLineId: number | null;
}
export interface PeriodClose {
  year: number; month: number; closedAtUtc: string; closedByUserId: string; reconciledPayments: number; reconciledAmount: number;
  bankDifferences: number; notes: string | null;
}
export interface Reconciliation {
  from: string; to: string;
  summary: { electronicPayments: number; reconciled: number; pending: number; electronicAmount: number; reconciledAmount: number;
    pendingAmount: number; unmatchedBankLines: number; unmatchedBankAmount: number; bankDifferences: number };
  bankLines: BankLine[]; payments: ReconcilablePayment[]; periodClose: PeriodClose | null;
  treasuryMovements?: ReconcilableTreasuryMovement[];
}

const HEADER_HINTS = ['fecha', 'date', 'concepto', 'descripcion', 'descripción', 'importe', 'monto', 'amount'];

/**
 * Lee el CSV del estado de cuenta: fecha, descripción, referencia (opcional) e importe, separados por «,» o «;».
 * Los abonos van positivos y los cargos negativos; las filas sin fecha o importe se omiten.
 */
export function parseBankCsv(text: string): BankStatementLine[] {
  const rows = text.split(/\r?\n/).map((line) => line.trim()).filter(Boolean);
  if (rows.length === 0) return [];
  const separator = rows[0].split(';').length > rows[0].split(',').length ? ';' : ',';
  const split = (row: string) => {
    const cells: string[] = [];
    let current = '';
    let quoted = false;
    for (const char of row) {
      if (char === '"') quoted = !quoted;
      else if (char === separator && !quoted) { cells.push(current.trim()); current = ''; }
      else current += char;
    }
    cells.push(current.trim());
    return cells;
  };
  const first = split(rows[0]).map((cell) => cell.toLowerCase());
  const body = first.some((cell) => HEADER_HINTS.includes(cell)) ? rows.slice(1) : rows;

  return body.map(split).flatMap((cells) => {
    if (cells.length < 3) return [];
    const [date, description, ...rest] = cells;
    const rawAmount = rest[rest.length - 1].replace(/[$\s]/g, '');
    const normalized = /,\d{1,2}$/.test(rawAmount) && !rawAmount.includes('.') ? rawAmount.replace(',', '.') : rawAmount.replace(/,/g, '');
    const amount = Number(normalized);
    if (!date || !Number.isFinite(amount) || amount === 0) return [];
    const reference = rest.length > 1 ? rest[0] || null : null;
    return [{ date, description: description || 'Movimiento', reference, amount: Math.round(amount * 100) / 100 }];
  });
}

// ---- Autorización de buró
export interface BureauConsent {
  id: number; customerId: number; reference: string; channel: 'Signed' | 'Digital'; grantedAtUtc: string; capturedByUserId: string;
  expiresAtUtc: string; isValid: boolean;
}
export interface BureauConsentRequest { granted: boolean; reference: string; channel: 'Signed' | 'Digital'; }

@Injectable({ providedIn: 'root' })
export class OperationsService {
  private readonly http = inject(HttpClient);
  private readonly api = environment.apiBaseUrl;

  returnable(orderId: number): Observable<ReturnableSale> { return this.http.get<ReturnableSale>(`${this.api}/sales/orders/${orderId}/returnable`); }
  createReturn(orderId: number, request: CreateSalesReturnRequest): Observable<SalesReturn> {
    return this.http.post<SalesReturn>(`${this.api}/sales/orders/${orderId}/returns`, request);
  }
  returns(): Observable<SalesReturn[]> { return this.http.get<SalesReturn[]>(`${this.api}/sales/returns`); }

  reconciliation(from: string | null, to: string | null): Observable<Reconciliation> {
    let params = new HttpParams();
    if (from) params = params.set('from', from);
    if (to) params = params.set('to', to);
    return this.http.get<Reconciliation>(`${this.api}/accounting/bank/reconciliation`, { params });
  }
  importStatement(bankAccount: string, lines: BankStatementLine[]): Observable<{ imported: number; duplicates: number; skipped: number; autoMatched: number }> {
    return this.http.post<{ imported: number; duplicates: number; skipped: number; autoMatched: number }>(`${this.api}/accounting/bank/statements`, { bankAccount, lines });
  }
  autoMatch(): Observable<{ matched: number }> { return this.http.post<{ matched: number }>(`${this.api}/accounting/bank/auto-match`, {}); }
  match(lineId: number, salesPaymentIds: number[], notes: string | null): Observable<BankLine> {
    return this.http.post<BankLine>(`${this.api}/accounting/bank/lines/${lineId}/match`, { salesPaymentIds, notes });
  }
  matchTreasury(lineId: number, movementIds: number[], notes: string | null): Observable<BankLine> {
    return this.http.post<BankLine>(`${this.api}/accounting/bank/lines/${lineId}/match-treasury`, { movementIds, notes });
  }
  unmatch(lineId: number): Observable<BankLine> { return this.http.post<BankLine>(`${this.api}/accounting/bank/lines/${lineId}/unmatch`, {}); }
  ignore(lineId: number, notes: string): Observable<BankLine> { return this.http.post<BankLine>(`${this.api}/accounting/bank/lines/${lineId}/ignore`, { notes }); }
  closePeriod(year: number, month: number, notes: string | null): Observable<PeriodClose> {
    return this.http.post<PeriodClose>(`${this.api}/accounting/bank/periods/close`, { year, month, notes });
  }

  bureauConsent(customerId: number): Observable<BureauConsent | null> {
    return this.http.get<BureauConsent | null>(`${this.api}/customer-directory/${customerId}/bureau-consent`);
  }
  recordBureauConsent(customerId: number, request: BureauConsentRequest): Observable<BureauConsent> {
    return this.http.post<BureauConsent>(`${this.api}/customer-directory/${customerId}/bureau-consent`, request);
  }
}
