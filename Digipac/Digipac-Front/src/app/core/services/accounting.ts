import { HttpClient, HttpParams, HttpResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  AccountingCatalogs,
  AccountingEntry,
  CashCut,
  CfdiInvoice,
  CfdiInvoicePage,
  CreditEvaluation,
  CreditEvaluationRequest,
  DailyCashSummary,
  FiscalCustomer,
  FiscalReport,
  InvoiceQuery,
  Receivable,
  ReceivablePage,
  ReportFormat,
  ReportRange,
  StampInvoiceRequest,
  UpsertFiscalCustomerRequest,
} from '../models/accounting.model';
import { RegisterSalesPaymentRequest } from '../models/sales.model';

export interface DownloadedFile {
  blob: Blob;
  fileName: string;
}

/** Nombre del archivo desde Content-Disposition (filename* RFC 5987 o filename). */
export function fileNameFrom(header: string | null, fallback: string): string {
  if (!header) return fallback;
  const encoded = /filename\*=UTF-8''([^;]+)/i.exec(header);
  if (encoded) return decodeURIComponent(encoded[1].trim());
  const plain = /filename="?([^";]+)"?/i.exec(header);
  return plain ? plain[1].trim() : fallback;
}

export function saveFile({ blob, fileName }: DownloadedFile): void {
  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = fileName;
  link.rel = 'noopener';
  document.body.appendChild(link);
  link.click();
  link.remove();
  setTimeout(() => URL.revokeObjectURL(url), 30_000);
}

@Injectable({ providedIn: 'root' })
export class AccountingService {
  private readonly http = inject(HttpClient);
  private readonly endpoint = `${environment.apiBaseUrl}/accounting`;

  catalogs(): Observable<AccountingCatalogs> {
    return this.http.get<AccountingCatalogs>(`${this.endpoint}/catalogs`);
  }

  // ---- Monitor fiscal
  invoices(query: InvoiceQuery): Observable<CfdiInvoicePage> {
    return this.http.get<CfdiInvoicePage>(`${this.endpoint}/invoices`, { params: this.params(query) });
  }

  stamp(id: number, fix: StampInvoiceRequest | null = null): Observable<CfdiInvoice> {
    return this.http.post<CfdiInvoice>(`${this.endpoint}/invoices/${id}/stamp`, fix ?? {});
  }

  cancel(id: number, reason: string, replacementUuid: string | null = null): Observable<CfdiInvoice> {
    return this.http.post<CfdiInvoice>(`${this.endpoint}/invoices/${id}/cancel`, { reason, replacementUuid });
  }

  invoiceXml(id: number): Observable<DownloadedFile> {
    return this.download(`${this.endpoint}/invoices/${id}/xml`, `CFDI-${id}.xml`);
  }

  invoicePdf(id: number): Observable<DownloadedFile> {
    return this.download(`${this.endpoint}/invoices/${id}/pdf`, `CFDI-${id}.pdf`);
  }

  // ---- Cuentas por cobrar
  receivables(filter: { status?: string; semaphore?: string; search?: string; warehouseId?: number | null } = {}): Observable<ReceivablePage> {
    return this.http.get<ReceivablePage>(`${this.endpoint}/receivables`, { params: this.params(filter) });
  }

  receivable(id: number): Observable<Receivable> {
    return this.http.get<Receivable>(`${this.endpoint}/receivables/${id}`);
  }

  registerPayment(id: number, request: RegisterSalesPaymentRequest): Observable<Receivable> {
    return this.http.post<Receivable>(`${this.endpoint}/receivables/${id}/payments`, request);
  }

  generateComplement(creditPaymentId: number): Observable<CfdiInvoice> {
    return this.http.post<CfdiInvoice>(`${this.endpoint}/receivables/payments/${creditPaymentId}/complement`, {});
  }

  // ---- Crédito y clientes
  evaluateCredit(request: CreditEvaluationRequest): Observable<CreditEvaluation> {
    return this.http.post<CreditEvaluation>(`${this.endpoint}/credit/evaluations`, request);
  }

  customers(search = '', creditOnly = false): Observable<FiscalCustomer[]> {
    return this.http.get<FiscalCustomer[]>(`${this.endpoint}/customers`, { params: this.params({ search, creditOnly: creditOnly || undefined }) });
  }

  saveCustomer(request: UpsertFiscalCustomerRequest, id: number | null): Observable<FiscalCustomer> {
    return id === null
      ? this.http.post<FiscalCustomer>(`${this.endpoint}/customers`, request)
      : this.http.put<FiscalCustomer>(`${this.endpoint}/customers/${id}`, request);
  }

  // ---- Corte de caja y pólizas
  cashCuts(range: ReportRange): Observable<DailyCashSummary> {
    return this.http.get<DailyCashSummary>(`${this.endpoint}/cash-cuts`, { params: this.params(range) });
  }

  closeCashCut(id: number, countedCash: number, notes: string | null): Observable<CashCut> {
    return this.http.post<CashCut>(`${this.endpoint}/cash-cuts/${id}/close`, { countedCash, notes });
  }

  entries(range: ReportRange & { sourceType?: string }): Observable<AccountingEntry[]> {
    return this.http.get<AccountingEntry[]>(`${this.endpoint}/entries`, { params: this.params(range) });
  }

  // ---- Reporte contable y fiscal
  fiscalReport(range: ReportRange): Observable<FiscalReport> {
    return this.http.get<FiscalReport>(`${this.endpoint}/reports/fiscal`, { params: this.params(range) });
  }

  exportFiscalReport(range: ReportRange, format: ReportFormat): Observable<DownloadedFile> {
    return this.download(`${this.endpoint}/reports/fiscal/export`, `reporte-fiscal.${format}`, this.params({ ...range, format }));
  }

  saleTicket(orderId: number): Observable<DownloadedFile> {
    return this.download(`${this.endpoint}/sales/${orderId}/ticket`, `ticket-${orderId}.pdf`);
  }

  private download(url: string, fallback: string, params?: HttpParams): Observable<DownloadedFile> {
    return this.http.get(url, { params, observe: 'response', responseType: 'blob' }).pipe(
      map((response: HttpResponse<Blob>) => ({
        blob: response.body ?? new Blob(),
        fileName: fileNameFrom(response.headers.get('content-disposition'), fallback),
      })),
    );
  }

  private params(values: object): HttpParams {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(values)) {
      if (value !== null && value !== undefined && value !== '') params = params.set(key, String(value));
    }
    return params;
  }
}
