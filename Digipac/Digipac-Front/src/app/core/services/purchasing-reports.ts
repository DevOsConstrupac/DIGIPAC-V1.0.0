import { HttpClient, HttpParams, HttpResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  CashCutsReport,
  CostVarianceFilter,
  CostVarianceRow,
  ExpensesReport,
  PurchasesBySupplierRow,
  PurchasingDashboard,
  PurchasingReportFilter,
} from '../models/purchasing-reports.model';
import { DownloadedFile, fileNameFrom } from './accounting';

/** Tablero y reportes de Compras y Tesorería (PurchasingReportsController). Gastos y cortes exigen ExpensesRead. */
@Injectable({ providedIn: 'root' })
export class PurchasingReportsService {
  private readonly http = inject(HttpClient);
  private readonly endpoint = `${environment.apiBaseUrl}/reports/purchasing`;

  dashboard(filter: PurchasingReportFilter = {}): Observable<PurchasingDashboard> {
    return this.http.get<PurchasingDashboard>(`${this.endpoint}/dashboard`, { params: periodParams(filter) });
  }

  bySupplier(filter: PurchasingReportFilter = {}): Observable<PurchasesBySupplierRow[]> {
    return this.http.get<PurchasesBySupplierRow[]>(`${this.endpoint}/by-supplier`, { params: periodParams(filter) });
  }

  exportBySupplier(filter: PurchasingReportFilter = {}): Observable<DownloadedFile> {
    return this.download('by-supplier/export', periodParams(filter), 'compras-por-proveedor.xlsx');
  }

  costVariance(filter: CostVarianceFilter = {}): Observable<CostVarianceRow[]> {
    return this.http.get<CostVarianceRow[]>(`${this.endpoint}/cost-variance`, { params: varianceParams(filter) });
  }

  exportCostVariance(filter: CostVarianceFilter = {}): Observable<DownloadedFile> {
    return this.download('cost-variance/export', varianceParams(filter), 'variacion-costos.xlsx');
  }

  expenses(filter: PurchasingReportFilter = {}): Observable<ExpensesReport> {
    return this.http.get<ExpensesReport>(`${this.endpoint}/expenses`, { params: periodParams(filter) });
  }

  exportExpenses(filter: PurchasingReportFilter = {}): Observable<DownloadedFile> {
    return this.download('expenses/export', periodParams(filter), 'gastos-por-departamento.xlsx');
  }

  cashCuts(filter: PurchasingReportFilter = {}, onlyDifferences = false): Observable<CashCutsReport> {
    return this.http.get<CashCutsReport>(`${this.endpoint}/cash-cuts`, { params: cashParams(filter, onlyDifferences) });
  }

  exportCashCuts(filter: PurchasingReportFilter = {}, onlyDifferences = false): Observable<DownloadedFile> {
    return this.download('cash-cuts/export', cashParams(filter, onlyDifferences), 'cortes-de-caja.xlsx');
  }

  private download(path: string, params: HttpParams, fallback: string): Observable<DownloadedFile> {
    return this.http.get(`${this.endpoint}/${path}`, { params, observe: 'response', responseType: 'blob' }).pipe(
      map((response: HttpResponse<Blob>) => ({
        blob: response.body ?? new Blob(),
        fileName: fileNameFrom(response.headers.get('content-disposition'), fallback),
      })),
    );
  }
}

/** Solo manda lo capturado: sin fechas la API toma del día 1 del mes a hoy; sin sucursal, el alcance del usuario. */
export function periodParams(filter: PurchasingReportFilter): HttpParams {
  let params = new HttpParams();
  if (filter.from) params = params.set('from', filter.from);
  if (filter.to) params = params.set('to', filter.to);
  if (filter.warehouseId) params = params.set('warehouseId', filter.warehouseId);
  return params;
}

function varianceParams(filter: CostVarianceFilter): HttpParams {
  let params = periodParams(filter);
  if (filter.supplierId) params = params.set('supplierId', filter.supplierId);
  if (filter.minPercent !== null && filter.minPercent !== undefined && Number.isFinite(filter.minPercent) && filter.minPercent > 0)
    params = params.set('minPercent', filter.minPercent);
  if (filter.onlyOverTolerance) params = params.set('onlyOverTolerance', 'true');
  return params;
}

function cashParams(filter: PurchasingReportFilter, onlyDifferences: boolean): HttpParams {
  const params = periodParams(filter);
  return onlyDifferences ? params.set('onlyDifferences', 'true') : params;
}

const cashStatusLabels: Readonly<Record<string, string>> = {
  Open: 'Abierto',
  Closed: 'Cerrado',
  PendingApproval: 'Diferencia por aprobar',
};

export function cashCutStatusLabel(status: string): string {
  return cashStatusLabels[status] ?? status;
}
