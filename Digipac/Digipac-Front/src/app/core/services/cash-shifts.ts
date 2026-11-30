import { HttpClient, HttpParams, HttpResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { environment } from '../../../environments/environment';

/** Espejo de CashShiftContracts.cs (api/cash-shifts). */
export type CashShiftStatus = 'Open' | 'Closed' | 'PendingApproval';
export type CashMovementKind = 'Deposit' | 'Withdrawal';
export type CashShiftAction = 'movement' | 'close' | 'approve';

export interface CashMovement {
  id: number; kind: CashMovementKind; amount: number; reason: string; reference: string | null; treasuryAccountId: number | null;
  treasuryMovementFolio: string | null; createdByUserId: string; createdAtUtc: string;
}

/** Con blind = true (cajero con turno abierto) el esperado y los totales del sistema llegan en null: conteo ciego. */
export interface CashShift {
  id: number; warehouseId: number; warehouseName: string; cashierUserId: string; businessDate: string; sequence: number; status: CashShiftStatus;
  blind: boolean; openingFloat: number; openedAtUtc: string; closedAtUtc: string | null; paymentsCount: number; cashSales: number | null;
  cashRefunds: number | null; deposits: number; withdrawals: number; expectedCash: number | null; countedCash: number | null; cashDifference: number | null;
  systemCard: number | null; declaredCard: number | null; cardDifference: number | null; systemTransfer: number | null; declaredTransfer: number | null;
  transferDifference: number | null; differenceReason: string | null; approvedByUserId: string | null; approvedAtUtc: string | null; notes: string | null;
  denominations: Record<string, number> | null; movements: CashMovement[]; availableActions: CashShiftAction[];
}

export interface CloseCashShiftRequest {
  denominations: Record<string, number>;
  declaredCard: number | null;
  declaredTransfer: number | null;
  reason: string | null;
}

/** Billetes (B) y monedas (M) en MXN; mismas claves que MxnDenominations en la API. */
export const MXN_DENOMINATIONS: ReadonlyArray<{ key: string; value: number; label: string }> = [
  { key: 'B1000', value: 1000, label: 'Billete $1,000' }, { key: 'B500', value: 500, label: 'Billete $500' },
  { key: 'B200', value: 200, label: 'Billete $200' }, { key: 'B100', value: 100, label: 'Billete $100' },
  { key: 'B50', value: 50, label: 'Billete $50' }, { key: 'B20', value: 20, label: 'Billete $20' },
  { key: 'M20', value: 20, label: 'Moneda $20' }, { key: 'M10', value: 10, label: 'Moneda $10' }, { key: 'M5', value: 5, label: 'Moneda $5' },
  { key: 'M2', value: 2, label: 'Moneda $2' }, { key: 'M1', value: 1, label: 'Moneda $1' }, { key: 'M0.50', value: 0.5, label: 'Moneda 50¢' },
];

/** Igual que CashRegister:DifferenceThresholdMxn (solo informativo; la API decide). */
export const CASH_DIFFERENCE_THRESHOLD_MXN = 200;

/** Total del arqueo; ignora claves desconocidas y piezas negativas o no numéricas. */
export function countedTotal(denominations: Record<string, number>): number {
  const total = MXN_DENOMINATIONS.reduce((sum, item) => {
    const pieces = Math.floor(Number(denominations[item.key]) || 0);
    return sum + (pieces > 0 ? pieces * item.value : 0);
  }, 0);
  return Math.round(total * 100) / 100;
}

export const shiftStatusLabels: Record<CashShiftStatus, string> = {
  Open: 'Abierto',
  Closed: 'Cerrado',
  PendingApproval: 'Por aprobar',
};

@Injectable({ providedIn: 'root' })
export class CashShiftsService {
  private readonly http = inject(HttpClient);
  private readonly endpoint = `${environment.apiBaseUrl}/cash-shifts`;

  /** Turno abierto del usuario; null si no tiene (la API responde 204). */
  current(): Observable<CashShift | null> {
    return this.http.get<CashShift>(`${this.endpoint}/current`, { observe: 'response' })
      .pipe(map((response: HttpResponse<CashShift>) => (response.status === 204 ? null : response.body)));
  }

  list(status?: CashShiftStatus | null, warehouseId?: number | null): Observable<CashShift[]> {
    let params = new HttpParams();
    if (status) params = params.set('status', status);
    if (warehouseId) params = params.set('warehouseId', warehouseId);
    return this.http.get<CashShift[]>(this.endpoint, { params });
  }

  open(warehouseId: number, openingFloat: number, notes: string | null): Observable<CashShift> {
    return this.http.post<CashShift>(this.endpoint, { warehouseId, openingFloat, notes });
  }

  movement(id: number, kind: CashMovementKind, amount: number, reason: string, reference: string | null, treasuryAccountId: number | null): Observable<CashShift> {
    return this.http.post<CashShift>(`${this.endpoint}/${id}/movements`, { kind, amount, reason, reference, treasuryAccountId });
  }

  close(id: number, request: CloseCashShiftRequest): Observable<CashShift> {
    return this.http.post<CashShift>(`${this.endpoint}/${id}/close`, request);
  }

  approve(id: number, notes: string): Observable<CashShift> {
    return this.http.post<CashShift>(`${this.endpoint}/${id}/approve`, { notes });
  }
}
