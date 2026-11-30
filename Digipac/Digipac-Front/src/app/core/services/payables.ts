import { HttpClient, HttpParams, HttpResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  CfdiPreview,
  CreateSupplierInvoiceRequest,
  CreateSupplierPaymentRequest,
  InvoiceFilter,
  PayablesAging,
  SupplierInvoice,
  SupplierPayment,
  UninvoicedReceipts,
} from '../models/payables.model';
import { DownloadedFile, fileNameFrom } from './accounting';

/** Cuentas por pagar (PayablesController). */
@Injectable({ providedIn: 'root' })
export class PayablesService {
  private readonly http = inject(HttpClient);
  private readonly endpoint = `${environment.apiBaseUrl}/payables`;

  invoices(filter: InvoiceFilter = {}): Observable<SupplierInvoice[]> {
    let params = new HttpParams();
    if (filter.status) params = params.set('status', filter.status);
    if (filter.supplierId) params = params.set('supplierId', filter.supplierId);
    if (filter.warehouseId) params = params.set('warehouseId', filter.warehouseId);
    if (filter.overdue) params = params.set('overdue', 'true');
    if (filter.search?.trim()) params = params.set('search', filter.search.trim());
    return this.http.get<SupplierInvoice[]>(`${this.endpoint}/invoices`, { params });
  }

  invoice(id: number): Observable<SupplierInvoice> {
    return this.http.get<SupplierInvoice>(`${this.endpoint}/invoices/${id}`);
  }

  invoiceXml(id: number): Observable<DownloadedFile> {
    return this.download(`${this.endpoint}/invoices/${id}/xml`, new HttpParams(), `factura-proveedor-${id}.xml`);
  }

  createInvoice(request: CreateSupplierInvoiceRequest): Observable<SupplierInvoice> {
    return this.http.post<SupplierInvoice>(`${this.endpoint}/invoices`, request);
  }

  authorize(id: number, notes: string): Observable<SupplierInvoice> {
    return this.http.post<SupplierInvoice>(`${this.endpoint}/invoices/${id}/authorize`, { notes });
  }

  reject(id: number, notes: string): Observable<SupplierInvoice> {
    return this.http.post<SupplierInvoice>(`${this.endpoint}/invoices/${id}/reject`, { notes });
  }

  cancelInvoice(id: number, reason: string): Observable<SupplierInvoice> {
    return this.http.post<SupplierInvoice>(`${this.endpoint}/invoices/${id}/cancel`, { reason });
  }

  payments(supplierId?: number | null, from?: string | null, to?: string | null): Observable<SupplierPayment[]> {
    let params = new HttpParams();
    if (supplierId) params = params.set('supplierId', supplierId);
    if (from) params = params.set('from', from);
    if (to) params = params.set('to', to);
    return this.http.get<SupplierPayment[]>(`${this.endpoint}/payments`, { params });
  }

  createPayment(request: CreateSupplierPaymentRequest): Observable<SupplierPayment> {
    return this.http.post<SupplierPayment>(`${this.endpoint}/payments`, request);
  }

  cancelPayment(id: number, reason: string): Observable<SupplierPayment> {
    return this.http.post<SupplierPayment>(`${this.endpoint}/payments/${id}/cancel`, { reason });
  }

  aging(warehouseId?: number | null): Observable<PayablesAging> {
    const params = warehouseId ? new HttpParams().set('warehouseId', warehouseId) : new HttpParams();
    return this.http.get<PayablesAging>(`${this.endpoint}/aging`, { params });
  }

  exportAging(warehouseId?: number | null): Observable<DownloadedFile> {
    const params = warehouseId ? new HttpParams().set('warehouseId', warehouseId) : new HttpParams();
    return this.download(`${this.endpoint}/aging/export`, params, 'antiguedad-cxp.xlsx');
  }

  uninvoicedReceipts(supplierId?: number | null): Observable<UninvoicedReceipts> {
    const params = supplierId ? new HttpParams().set('supplierId', supplierId) : new HttpParams();
    return this.http.get<UninvoicedReceipts>(`${this.endpoint}/uninvoiced-receipts`, { params });
  }

  private download(url: string, params: HttpParams, fallback: string): Observable<DownloadedFile> {
    return this.http.get(url, { params, observe: 'response', responseType: 'blob' }).pipe(
      map((response: HttpResponse<Blob>) => ({
        blob: response.body ?? new Blob(),
        fileName: fileNameFrom(response.headers.get('content-disposition'), fallback),
      })),
    );
  }
}

// ---------------------------------------------------------------- Ayudas puras (probadas en el spec)

const number = (value: string | null): number | null => {
  if (value === null || value.trim() === '') return null;
  const parsed = Number(value);
  return Number.isFinite(parsed) ? parsed : null;
};

/**
 * Lee del CFDI 3.3/4.0 lo necesario para la vista previa (emisor, receptor, UUID, importes). No valida sello ni
 * estructura: eso lo hace la API (SupplierCfdiReader). Rechaza DTD/entidades. Devuelve null si no es un comprobante.
 */
export function parseCfdiPreview(xml: string): CfdiPreview | null {
  if (!xml.trim() || /<!DOCTYPE|<!ENTITY/i.test(xml)) return null;
  const document = new DOMParser().parseFromString(xml, 'application/xml');
  if (document.getElementsByTagName('parsererror').length > 0) return null;
  const first = (name: string) => document.getElementsByTagNameNS('*', name)[0] ?? null;
  const voucher = first('Comprobante');
  if (!voucher) return null;
  const issuer = first('Emisor');
  const receiver = first('Receptor');
  const stamp = first('TimbreFiscalDigital');
  return {
    uuid: stamp?.getAttribute('UUID')?.toUpperCase() ?? null,
    issuerRfc: issuer?.getAttribute('Rfc') ?? null,
    issuerName: issuer?.getAttribute('Nombre') ?? null,
    receiverRfc: receiver?.getAttribute('Rfc') ?? null,
    series: voucher.getAttribute('Serie'),
    folio: voucher.getAttribute('Folio'),
    issueDate: voucher.getAttribute('Fecha')?.slice(0, 10) ?? null,
    currency: voucher.getAttribute('Moneda'),
    exchangeRate: number(voucher.getAttribute('TipoCambio')),
    subtotal: number(voucher.getAttribute('SubTotal')),
    discount: number(voucher.getAttribute('Descuento')),
    total: number(voucher.getAttribute('Total')),
    voucherType: voucher.getAttribute('TipoDeComprobante'),
    paymentMethod: voucher.getAttribute('MetodoPago'),
  };
}

/** Días de calendario entre dos fechas yyyy-MM-dd (b − a), sin zona horaria. */
export function daysBetween(a: string, b: string): number {
  const toUtc = (value: string) => {
    const [year, month, day] = value.slice(0, 10).split('-').map(Number);
    return Date.UTC(year, month - 1, day);
  };
  return Math.round((toUtc(b) - toUtc(a)) / 86_400_000);
}

export type ScheduleGroupId = 'overdue' | 'week' | 'month' | 'later';

export interface ScheduleGroup<T> {
  id: ScheduleGroupId;
  title: string;
  items: T[];
  totalMxn: number;
}

const SCHEDULE_TITLES: Record<ScheduleGroupId, string> = {
  overdue: 'Vencidas',
  week: 'Vencen en los próximos 7 días',
  month: 'Vencen en 8 a 30 días',
  later: 'Vencen en más de 30 días',
};

/** Programación de pagos: facturas por pagar agrupadas por vencimiento, de la más urgente a la menos. */
export function buildPaymentSchedule<T extends { dueDate: string; balanceMxn: number; id: number }>(invoices: readonly T[], today: string): ScheduleGroup<T>[] {
  const groupOf = (invoice: T): ScheduleGroupId => {
    const days = daysBetween(today, invoice.dueDate);
    if (days < 0) return 'overdue';
    if (days <= 7) return 'week';
    if (days <= 30) return 'month';
    return 'later';
  };
  const ids: ScheduleGroupId[] = ['overdue', 'week', 'month', 'later'];
  return ids.map((id) => {
    const items = invoices.filter((invoice) => groupOf(invoice) === id)
      .sort((a, b) => a.dueDate.localeCompare(b.dueDate) || a.id - b.id);
    return { id, title: SCHEDULE_TITLES[id], items, totalMxn: round2(items.reduce((sum, item) => sum + item.balanceMxn, 0)) };
  });
}

export function round2(value: number): number {
  return Math.round((value + Number.EPSILON) * 100) / 100;
}

/**
 * Reparte un importe entre facturas en orden de vencimiento (la más antigua primero) sin exceder el saldo de cada
 * una. Devuelve solo las aplicaciones mayores que cero.
 */
export function allocatePayment<T extends { id: number; balance: number; dueDate: string }>(invoices: readonly T[], amount: number): { invoiceId: number; amount: number }[] {
  let remaining = round2(Math.max(amount, 0));
  const result: { invoiceId: number; amount: number }[] = [];
  for (const invoice of [...invoices].sort((a, b) => a.dueDate.localeCompare(b.dueDate) || a.id - b.id)) {
    if (remaining <= 0) break;
    const applied = round2(Math.min(invoice.balance, remaining));
    if (applied > 0) {
      result.push({ invoiceId: invoice.id, amount: applied });
      remaining = round2(remaining - applied);
    }
  }
  return result;
}
