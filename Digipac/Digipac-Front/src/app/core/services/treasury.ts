import { HttpClient, HttpParams, HttpResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  EXPENSE_DIRECTION_THRESHOLD_MXN,
  Expense,
  ExpenseApprovalLevel,
  ExpenseCategory,
  ExpenseFilter,
  ManualTreasuryMovementRequest,
  TreasuryAccount,
  TreasuryLedger,
  TreasuryMovement,
  TreasuryTransferRequest,
  UpsertExpenseRequest,
  UpsertTreasuryAccountRequest,
} from '../models/treasury.model';
import { DownloadedFile, fileNameFrom } from './accounting';

/** Tesorería (TreasuryController) y gastos (ExpensesController / ExpenseApprovalsController). */
@Injectable({ providedIn: 'root' })
export class TreasuryService {
  private readonly http = inject(HttpClient);
  private readonly treasury = `${environment.apiBaseUrl}/treasury`;
  private readonly expensesUrl = `${environment.apiBaseUrl}/expenses`;

  // ---- Cuentas y libro
  accounts(includeInactive = false): Observable<TreasuryAccount[]> {
    const params = includeInactive ? new HttpParams().set('includeInactive', 'true') : new HttpParams();
    return this.http.get<TreasuryAccount[]>(`${this.treasury}/accounts`, { params });
  }

  createAccount(request: UpsertTreasuryAccountRequest): Observable<TreasuryAccount> {
    return this.http.post<TreasuryAccount>(`${this.treasury}/accounts`, request);
  }

  updateAccount(id: number, request: UpsertTreasuryAccountRequest): Observable<TreasuryAccount> {
    return this.http.put<TreasuryAccount>(`${this.treasury}/accounts/${id}`, request);
  }

  setActive(id: number, active: boolean): Observable<TreasuryAccount> {
    return this.http.post<TreasuryAccount>(`${this.treasury}/accounts/${id}/${active ? 'activate' : 'deactivate'}`, {});
  }

  ledger(id: number, from?: string | null, to?: string | null): Observable<TreasuryLedger> {
    let params = new HttpParams();
    if (from) params = params.set('from', from);
    if (to) params = params.set('to', to);
    return this.http.get<TreasuryLedger>(`${this.treasury}/accounts/${id}/ledger`, { params });
  }

  manual(accountId: number, request: ManualTreasuryMovementRequest): Observable<TreasuryMovement> {
    return this.http.post<TreasuryMovement>(`${this.treasury}/accounts/${accountId}/movements`, request);
  }

  transfer(request: TreasuryTransferRequest): Observable<{ out: TreasuryMovement; in: TreasuryMovement }> {
    return this.http.post<{ out: TreasuryMovement; in: TreasuryMovement }>(`${this.treasury}/transfers`, request);
  }

  reverse(movementId: number, reason: string): Observable<TreasuryMovement[]> {
    return this.http.post<TreasuryMovement[]>(`${this.treasury}/movements/${movementId}/reverse`, { reason });
  }

  // ---- Gastos
  expenses(filter: ExpenseFilter = {}): Observable<Expense[]> {
    let params = new HttpParams();
    if (filter.status) params = params.set('status', filter.status);
    if (filter.warehouseId) params = params.set('warehouseId', filter.warehouseId);
    if (filter.categoryId) params = params.set('categoryId', filter.categoryId);
    if (filter.from) params = params.set('from', filter.from);
    if (filter.to) params = params.set('to', filter.to);
    if (filter.search?.trim()) params = params.set('search', filter.search.trim());
    return this.http.get<Expense[]>(this.expensesUrl, { params });
  }

  approvals(): Observable<Expense[]> {
    return this.http.get<Expense[]>(`${this.expensesUrl}/approvals`);
  }

  expense(id: number): Observable<Expense> {
    return this.http.get<Expense>(`${this.expensesUrl}/${id}`);
  }

  categories(includeInactive = false): Observable<ExpenseCategory[]> {
    const params = includeInactive ? new HttpParams().set('includeInactive', 'true') : new HttpParams();
    return this.http.get<ExpenseCategory[]>(`${this.expensesUrl}/categories`, { params });
  }

  saveCategory(id: number | null, request: Omit<ExpenseCategory, 'id'>): Observable<ExpenseCategory> {
    return id
      ? this.http.put<ExpenseCategory>(`${this.expensesUrl}/categories/${id}`, request)
      : this.http.post<ExpenseCategory>(`${this.expensesUrl}/categories`, request);
  }

  createExpense(request: UpsertExpenseRequest): Observable<Expense> {
    return this.http.post<Expense>(this.expensesUrl, request);
  }

  updateExpense(id: number, request: UpsertExpenseRequest): Observable<Expense> {
    return this.http.put<Expense>(`${this.expensesUrl}/${id}`, request);
  }

  attach(id: number, file: File): Observable<Expense> {
    const form = new FormData();
    form.append('file', file, file.name);
    return this.http.post<Expense>(`${this.expensesUrl}/${id}/attachment`, form);
  }

  submit(id: number): Observable<Expense> { return this.http.post<Expense>(`${this.expensesUrl}/${id}/submit`, {}); }

  approve(id: number, notes: string | null): Observable<Expense> {
    return this.http.post<Expense>(`${this.expensesUrl}/${id}/approve`, { notes });
  }

  reject(id: number, notes: string): Observable<Expense> {
    return this.http.post<Expense>(`${this.expensesUrl}/${id}/reject`, { notes });
  }

  pay(id: number, treasuryAccountId: number, paymentReference: string | null, paymentDate: string | null): Observable<Expense> {
    return this.http.post<Expense>(`${this.expensesUrl}/${id}/pay`, { treasuryAccountId, paymentReference, paymentDate });
  }

  cancel(id: number, reason: string): Observable<Expense> {
    return this.http.post<Expense>(`${this.expensesUrl}/${id}/cancel`, { reason });
  }

  attachment(id: number): Observable<DownloadedFile> {
    return this.download(`${this.expensesUrl}/${id}/attachment`, `comprobante-${id}`);
  }

  xml(id: number): Observable<DownloadedFile> {
    return this.download(`${this.expensesUrl}/${id}/xml`, `gasto-${id}.xml`);
  }

  private download(url: string, fallback: string): Observable<DownloadedFile> {
    return this.http.get(url, { observe: 'response', responseType: 'blob' }).pipe(
      map((response: HttpResponse<Blob>) => ({
        blob: response.body ?? new Blob(),
        fileName: fileNameFrom(response.headers.get('content-disposition'), fallback),
      })),
    );
  }
}

// ---------------------------------------------------------------- Ayudas puras

const cents = (value: number) => Math.round((value + Number.EPSILON) * 100) / 100;

/** Total a pagar del gasto: subtotal + IVA − retenciones (igual que la API). */
export function expenseTotal(subtotal: number | null, tax: number | null, withheldVat: number | null, withheldIsr: number | null): number {
  return cents((subtotal ?? 0) + (tax ?? 0) - (withheldVat ?? 0) - (withheldIsr ?? 0));
}

/** Nivel de aprobación esperado: por encima del umbral (MXN) aprueba Dirección. La API lo vuelve a calcular al enviar. */
export function expectedApproval(totalMxn: number, threshold = EXPENSE_DIRECTION_THRESHOLD_MXN): ExpenseApprovalLevel {
  return totalMxn > threshold ? 'Direction' : 'Manager';
}
