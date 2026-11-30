import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { toAppError } from '../../core/errors/app-error';
import {
  CashCutsReport,
  CostVarianceRow,
  ExpensesReport,
  PurchasesBySupplierRow,
  PurchasingDashboard,
  PurchasingReportFilter,
} from '../../core/models/purchasing-reports.model';
import { WarehouseSummary } from '../../core/models/warehouses.model';
import { EXPENSES_READ_ROLES, GLOBAL_SCOPE_ROLES, hasAnyRole } from '../../core/security/access';
import { DownloadedFile, saveFile } from '../../core/services/accounting';
import { Auth } from '../../core/services/auth';
import { PurchasingReportsService, cashCutStatusLabel } from '../../core/services/purchasing-reports';
import { ToastService } from '../../core/services/toast';
import { WarehousesService } from '../../core/services/warehouses';
import { UtcDatePipe } from '../../shared/utc-date.pipe';

export type PurchasingReportTab = 'summary' | 'suppliers' | 'variance' | 'expenses' | 'cash';

const iso = (date: Date) =>
  `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;

/** Periodo por omisión: del día 1 del mes en curso a hoy (igual que la API). */
export function monthToDate(today = new Date()): { from: string; to: string } {
  return { from: iso(new Date(today.getFullYear(), today.getMonth(), 1)), to: iso(today) };
}

/** Tablero y reportes de Compras y Tesorería (solo lectura). Gastos y cortes solo para quien tiene ExpensesRead. */
@Component({
  selector: 'app-purchasing-reports-page',
  imports: [FormsModule, RouterLink, CurrencyPipe, DecimalPipe, UtcDatePipe],
  template: `
<div class="page">
  <header class="page-header">
    <div>
      <a class="back-link" routerLink="/dashboard">Panel principal</a>
      <p class="eyebrow">Compras y tesorería</p>
      <h1>Tablero de Compras y Tesorería</h1>
      <p class="page-description">Lo recibido, lo que se debe a proveedores, las variaciones de costo y, para Contabilidad y Supervisión, bancos, gastos y cortes de caja. Importes en MXN.</p>
    </div>
  </header>

  <form class="card filters" (ngSubmit)="refresh()" aria-label="Periodo del reporte">
    <label class="field"><span>Desde</span><input name="from" type="date" [(ngModel)]="from" required /></label>
    <label class="field"><span>Hasta</span><input name="to" type="date" [(ngModel)]="to" required /></label>
    @if (canPickWarehouse) {
      <label class="field"><span>Sucursal</span>
        <select name="warehouseId" [(ngModel)]="warehouseId">
          <option [ngValue]="null">Todas</option>
          @for (warehouse of warehouses(); track warehouse.id) { <option [ngValue]="warehouse.id">{{ warehouse.name }}</option> }
        </select></label>
    }
    <button type="submit" class="btn btn--primary" [disabled]="busy()">Actualizar</button>
  </form>

  <nav class="tabs" role="tablist" aria-label="Reportes">
    @for (item of tabs; track item.id) {
      <button type="button" role="tab" class="tabs__tab" [class.tabs__tab--active]="tab() === item.id" [attr.aria-selected]="tab() === item.id"
              (click)="select(item.id)">{{ item.label }}</button>
    }
  </nav>

  @switch (tab()) {
    @case ('summary') {
      @if (dashboard(); as data) {
        <section class="kpis" aria-label="Compras y cuentas por pagar">
          <div class="kpi card"><span>Recibido en el periodo</span><strong>{{ data.receivedMxn | currency: 'MXN' : 'symbol-narrow' }}</strong><small>{{ data.receiptsCount }} recepciones</small></div>
          <div class="kpi card"><span>Órdenes abiertas</span><strong>{{ data.openOrdersMxn | currency: 'MXN' : 'symbol-narrow' }}</strong><small>{{ data.openOrdersCount }} OC · {{ data.pendingOrderApprovals }} por aprobar</small></div>
          <div class="kpi card"><span>Recibido sin facturar</span><strong>{{ data.uninvoicedReceiptsMxn | currency: 'MXN' : 'symbol-narrow' }}</strong><small>Provisión en 201.02</small></div>
          <div class="kpi card"><span>Cuentas por pagar</span><strong>{{ data.payablesMxn | currency: 'MXN' : 'symbol-narrow' }}</strong>
            <small [class.alert]="data.overdueMxn > 0">Vencido {{ data.overdueMxn | currency: 'MXN' : 'symbol-narrow' }} · 7 días {{ data.dueNext7DaysMxn | currency: 'MXN' : 'symbol-narrow' }}</small></div>
          <div class="kpi card"><span>Pagado a proveedores</span><strong>{{ data.paidToSuppliersMxn | currency: 'MXN' : 'symbol-narrow' }}</strong><small>{{ data.pendingInvoiceAuthorizations }} facturas por autorizar</small></div>
          <div class="kpi card"><span>Variaciones de costo</span><strong [class.alert]="data.costVarianceAlerts > 0">{{ data.costVarianceAlerts }}</strong><small>Partidas sobre ±{{ data.costVarianceTolerancePercent | number: '1.0-2' }} %</small></div>
          <div class="kpi card"><span>Saldo a favor con proveedores</span><strong>{{ data.openSupplierCreditMxn | currency: 'MXN' : 'symbol-narrow' }}</strong><small>{{ data.supplierReturnsPendingApproval }} devoluciones por autorizar</small></div>
          <div class="kpi card"><span>Cuarentena</span><strong [class.alert]="data.quarantinePending > 0">{{ data.quarantinePending }}</strong><small>Partidas por revisar</small></div>
        </section>

        @if (data.treasury; as treasury) {
          <h2 class="section-title">Tesorería, gastos y caja</h2>
          <section class="kpis" aria-label="Tesorería, gastos y caja">
            <div class="kpi card"><span>Bancos</span><strong>{{ treasury.banksMxn | currency: 'MXN' : 'symbol-narrow' }}</strong>
              @if (treasury.usdBalance) { <small>Más {{ treasury.usdBalance | currency: 'USD' : 'symbol' }} en cuentas USD</small> }</div>
            <div class="kpi card"><span>Cajas y fondos</span><strong>{{ treasury.cashMxn | currency: 'MXN' : 'symbol-narrow' }}</strong></div>
            <div class="kpi card"><span>Gastos pagados</span><strong>{{ treasury.expensesPaidMxn | currency: 'MXN' : 'symbol-narrow' }}</strong><small>Aprobados sin pagar {{ treasury.expensesApprovedUnpaidMxn | currency: 'MXN' : 'symbol-narrow' }}</small></div>
            <div class="kpi card"><span>Gastos por aprobar</span><strong>{{ treasury.expensesPendingApproval }}</strong><small>{{ treasury.expensesPendingApprovalMxn | currency: 'MXN' : 'symbol-narrow' }} · {{ treasury.expensesAwaitingDirection }} de Dirección</small></div>
            <div class="kpi card"><span>Turnos de caja</span><strong>{{ treasury.openShifts }}</strong><small>abiertos · {{ treasury.shiftsPendingApproval }} por aprobar</small></div>
            <div class="kpi card"><span>Cortes con diferencia</span><strong [class.alert]="treasury.cutsWithDifference > 0">{{ treasury.cutsWithDifference }}</strong>
              <small>Faltante {{ treasury.cashShortageMxn | currency: 'MXN' : 'symbol-narrow' }} · sobrante {{ treasury.cashOverageMxn | currency: 'MXN' : 'symbol-narrow' }}</small></div>
          </section>
          @if (treasury.accounts.length) {
            <div class="card table-card">
              <table class="data-table" aria-label="Saldos por cuenta de tesorería">
                <thead><tr><th scope="col">Cuenta</th><th scope="col">Tipo</th><th scope="col">Moneda</th><th scope="col" class="num">Saldo</th></tr></thead>
                <tbody>
                  @for (account of treasury.accounts; track account.id) {
                    <tr><td>{{ account.code }} · {{ account.name }}</td><td>{{ kindLabel(account.kind) }}</td><td>{{ account.currency }}</td>
                      <td class="num">{{ account.balance | currency: account.currency : 'symbol-narrow' }}</td></tr>
                  }
                </tbody>
              </table>
            </div>
          }
        }

        <h2 class="section-title">Principales proveedores</h2>
        <div class="card table-card">
          <table class="data-table" aria-label="Principales proveedores del periodo">
            <thead><tr><th scope="col">Proveedor</th><th scope="col" class="num">Recibido</th><th scope="col" class="num">Participación</th><th scope="col" class="num">Saldo</th></tr></thead>
            <tbody>
              @for (row of data.topSuppliers; track row.supplierId) {
                <tr><td>{{ row.supplierName }}</td><td class="num">{{ row.receivedMxn | currency: 'MXN' : 'symbol-narrow' }}</td>
                  <td class="num">{{ row.sharePercent | number: '1.0-1' }} %</td><td class="num">{{ row.openBalanceMxn | currency: 'MXN' : 'symbol-narrow' }}</td></tr>
              } @empty { <tr><td colspan="4" class="empty-row">Sin recepciones en el periodo.</td></tr> }
            </tbody>
          </table>
        </div>
      } @else if (!busy()) { <p class="empty-row">Sin datos para el periodo.</p> }
    }

    @case ('suppliers') {
      <div class="toolbar"><button type="button" class="btn" (click)="export('suppliers')" [disabled]="busy()">Exportar a Excel</button></div>
      <div class="card table-card">
        <table class="data-table" aria-label="Compras por proveedor">
          <thead><tr><th scope="col">Proveedor</th><th scope="col">RFC</th><th scope="col" class="num">Recepciones</th><th scope="col" class="num">Recibido</th>
            <th scope="col" class="num">Facturado</th><th scope="col" class="num">Pagado</th><th scope="col" class="num">Devuelto</th><th scope="col" class="num">Saldo</th>
            <th scope="col" class="num">Vencido</th><th scope="col" class="num">Fuera de tolerancia</th><th scope="col" class="num">%</th></tr></thead>
          <tbody>
            @for (row of suppliers(); track row.supplierId) {
              <tr><td>{{ row.supplierName }}</td><td>{{ row.taxId ?? '—' }}</td><td class="num">{{ row.receipts }}</td>
                <td class="num">{{ row.receivedMxn | currency: 'MXN' : 'symbol-narrow' }}</td><td class="num">{{ row.invoicedMxn | currency: 'MXN' : 'symbol-narrow' }}</td>
                <td class="num">{{ row.paidMxn | currency: 'MXN' : 'symbol-narrow' }}</td><td class="num">{{ row.returnedMxn | currency: 'MXN' : 'symbol-narrow' }}</td>
                <td class="num">{{ row.openBalanceMxn | currency: 'MXN' : 'symbol-narrow' }}</td>
                <td class="num" [class.alert]="row.overdueMxn > 0">{{ row.overdueMxn | currency: 'MXN' : 'symbol-narrow' }}</td>
                <td class="num">{{ row.linesOverTolerance }}</td><td class="num">{{ row.sharePercent | number: '1.0-1' }}</td></tr>
            } @empty { <tr><td colspan="11" class="empty-row">Sin compras en el periodo.</td></tr> }
          </tbody>
        </table>
      </div>
    }

    @case ('variance') {
      <form class="toolbar" (ngSubmit)="loadVariance()" aria-label="Filtros de variación">
        <label class="field"><span>Variación mínima (%)</span><input name="minPercent" type="number" min="0" step="0.5" [(ngModel)]="minPercent" /></label>
        <label class="checkbox"><input name="onlyOver" type="checkbox" [(ngModel)]="onlyOverTolerance" /> Solo fuera de tolerancia</label>
        <button type="submit" class="btn" [disabled]="busy()">Filtrar</button>
        <button type="button" class="btn" (click)="export('variance')" [disabled]="busy()">Exportar a Excel</button>
      </form>
      <div class="card table-card">
        <table class="data-table" aria-label="Variación de costos contra la orden de compra">
          <thead><tr><th scope="col">Recepción</th><th scope="col">Fecha</th><th scope="col">Proveedor</th><th scope="col">Material</th><th scope="col" class="num">Cantidad</th>
            <th scope="col" class="num">Costo OC</th><th scope="col" class="num">Costo real</th><th scope="col" class="num">Promedio previo</th>
            <th scope="col" class="num">Variación</th><th scope="col" class="num">Impacto MXN</th></tr></thead>
          <tbody>
            @for (row of variance(); track row.purchaseReceiptId + '-' + row.partNumber) {
              <tr [class.over]="row.overTolerance"><td>{{ row.receiptFolio }}</td><td>{{ row.receivedAtUtc | utcDate: 'dd/MM/yyyy' }}</td><td>{{ row.supplierName }}</td>
                <td>{{ row.partNumber }} · {{ row.description }}</td><td class="num">{{ row.acceptedQuantity | number: '1.0-3' }}</td>
                <td class="num">{{ row.orderedUnitCost | currency: row.currency : 'symbol-narrow' }}</td><td class="num">{{ row.unitCost | currency: row.currency : 'symbol-narrow' }}</td>
                <td class="num">{{ row.previousAverageCost === null ? '—' : (row.previousAverageCost | currency: 'MXN' : 'symbol-narrow') }}</td>
                <td class="num" [class.alert]="row.overTolerance">{{ row.variancePercent | number: '1.0-2' }} %</td>
                <td class="num">{{ row.varianceMxn | currency: 'MXN' : 'symbol-narrow' }}</td></tr>
            } @empty { <tr><td colspan="10" class="empty-row">Ninguna partida con costo distinto al de la orden.</td></tr> }
          </tbody>
        </table>
      </div>
    }

    @case ('expenses') {
      <div class="toolbar"><button type="button" class="btn" (click)="export('expenses')" [disabled]="busy()">Exportar a Excel</button></div>
      @if (expenses(); as report) {
        <p class="hint">Los gastos por encima de {{ report.directionThresholdMxn | currency: 'MXN' : 'symbol-narrow' }} los aprueba Dirección.</p>
        <div class="card table-card">
          <table class="data-table" aria-label="Gastos por sucursal y departamento">
            <thead><tr><th scope="col">Sucursal</th><th scope="col">Departamento</th><th scope="col" class="num">Gastos</th><th scope="col" class="num">Pagado</th>
              <th scope="col" class="num">Aprobado sin pagar</th><th scope="col" class="num">Por aprobar</th><th scope="col" class="num">Rechazados</th>
              <th scope="col" class="num">Deducible</th><th scope="col" class="num">No deducible</th><th scope="col" class="num">Total</th></tr></thead>
            <tbody>
              @for (row of report.departments; track row.warehouseId + '-' + row.departmentId) {
                <tr><td>{{ row.warehouseName }}</td><td>{{ row.departmentName }}</td><td class="num">{{ row.count }}</td>
                  <td class="num">{{ row.paidMxn | currency: 'MXN' : 'symbol-narrow' }}</td><td class="num">{{ row.approvedUnpaidMxn | currency: 'MXN' : 'symbol-narrow' }}</td>
                  <td class="num">{{ row.pendingApprovalMxn | currency: 'MXN' : 'symbol-narrow' }}</td><td class="num">{{ row.rejected }}</td>
                  <td class="num">{{ row.deductibleMxn | currency: 'MXN' : 'symbol-narrow' }}</td><td class="num">{{ row.nonDeductibleMxn | currency: 'MXN' : 'symbol-narrow' }}</td>
                  <td class="num"><strong>{{ row.totalMxn | currency: 'MXN' : 'symbol-narrow' }}</strong></td></tr>
              } @empty { <tr><td colspan="10" class="empty-row">Sin gastos en el periodo.</td></tr> }
            </tbody>
          </table>
        </div>
        <h2 class="section-title">Por categoría</h2>
        <div class="card table-card">
          <table class="data-table" aria-label="Gastos por categoría">
            <thead><tr><th scope="col">Categoría</th><th scope="col">Cuenta</th><th scope="col" class="num">Gastos</th><th scope="col" class="num">Total</th></tr></thead>
            <tbody>
              @for (row of report.categories; track row.categoryName) {
                <tr><td>{{ row.categoryName }}</td><td>{{ row.ledgerAccountCode }}</td><td class="num">{{ row.count }}</td><td class="num">{{ row.totalMxn | currency: 'MXN' : 'symbol-narrow' }}</td></tr>
              } @empty { <tr><td colspan="4" class="empty-row">Sin gastos en el periodo.</td></tr> }
            </tbody>
          </table>
        </div>
      }
    }

    @case ('cash') {
      <div class="toolbar">
        <label class="checkbox"><input type="checkbox" [checked]="onlyDifferences()" (change)="onlyDifferences.set($any($event.target).checked); loadCash()" /> Solo cortes con diferencia</label>
        <button type="button" class="btn" (click)="export('cash')" [disabled]="busy()">Exportar a Excel</button>
      </div>
      @if (cash(); as report) {
        <section class="kpis" aria-label="Resumen de cortes">
          <div class="kpi card"><span>Cortes</span><strong>{{ report.cuts }}</strong></div>
          <div class="kpi card"><span>Con diferencia</span><strong [class.alert]="report.withDifference > 0">{{ report.withDifference }}</strong><small>Umbral {{ report.differenceThresholdMxn | currency: 'MXN' : 'symbol-narrow' }}</small></div>
          <div class="kpi card"><span>Faltantes</span><strong>{{ report.shortageMxn | currency: 'MXN' : 'symbol-narrow' }}</strong></div>
          <div class="kpi card"><span>Sobrantes</span><strong>{{ report.overageMxn | currency: 'MXN' : 'symbol-narrow' }}</strong></div>
        </section>
        <div class="card table-card">
          <table class="data-table" aria-label="Cortes de caja">
            <thead><tr><th scope="col">Sucursal</th><th scope="col">Fecha</th><th scope="col">Corte</th><th scope="col">Cajero</th><th scope="col">Estatus</th>
              <th scope="col" class="num">Fondo</th><th scope="col" class="num">Efectivo esperado</th><th scope="col" class="num">Contado</th>
              <th scope="col" class="num">Diferencia</th><th scope="col">Motivo / aprobó</th></tr></thead>
            <tbody>
              @for (row of report.rows; track row.id) {
                <tr [class.over]="row.overThreshold"><td>{{ row.warehouseName }}</td><td>{{ row.businessDate | utcDate: 'dd/MM/yyyy' }}</td>
                  <td>{{ row.isShift ? 'Turno ' + row.sequence : 'Corte diario' }}</td><td>{{ row.cashier ?? '—' }}</td><td>{{ statusLabel(row.status) }}</td>
                  <td class="num">{{ row.openingFloat | currency: 'MXN' : 'symbol-narrow' }}</td>
                  <td class="num">{{ row.expectedCash === null ? '—' : (row.expectedCash | currency: 'MXN' : 'symbol-narrow') }}</td>
                  <td class="num">{{ row.countedCash === null ? '—' : (row.countedCash | currency: 'MXN' : 'symbol-narrow') }}</td>
                  <td class="num" [class.alert]="row.overThreshold">{{ row.cashDifference === null ? '—' : (row.cashDifference | currency: 'MXN' : 'symbol-narrow') }}</td>
                  <td>{{ row.differenceReason ?? '' }} @if (row.approvedBy) { <span class="muted">Aprobó {{ row.approvedBy }}</span> }</td></tr>
              } @empty { <tr><td colspan="10" class="empty-row">Sin cortes en el periodo.</td></tr> }
            </tbody>
          </table>
        </div>
      }
    }
  }
</div>`,
  styles: `
    .filters, .toolbar { display: flex; flex-wrap: wrap; gap: .75rem; align-items: end; }
    .filters { padding: 12px 16px; margin-bottom: 8px; } .toolbar { margin-bottom: 12px; }
    .checkbox { display: flex; gap: .4rem; align-items: center; }
    .kpis { display: grid; grid-template-columns: repeat(auto-fill, minmax(200px, 1fr)); gap: 12px; margin-bottom: 16px; }
    .kpi { display: grid; gap: 4px; padding: 14px 16px; } .kpi span { color: var(--text-subtle); font-size: 13px; }
    .kpi strong { font-size: 22px; font-variant-numeric: tabular-nums; } .kpi small { color: var(--text-subtle); font-size: 12px; }
    .alert { color: var(--danger, #b42318); } tr.over td { background: var(--danger-soft, rgba(180, 35, 24, .06)); }
    .section-title { margin: 20px 0 8px; font-size: 16px; } .table-card { overflow-x: auto; margin-bottom: 16px; }
    .num { text-align: right; font-variant-numeric: tabular-nums; } .muted { display: block; color: var(--text-subtle); font-size: 12px; }
    .hint { color: var(--text-subtle); font-size: 13px; margin: 0 0 8px; }
    .tabs { display: flex; flex-wrap: wrap; gap: 4px; margin: 16px 0; border-bottom: 1px solid var(--border); }
    .tabs__tab { padding: 10px 16px; border: 0; border-bottom: 2px solid transparent; background: transparent; font: inherit; font-weight: 600; cursor: pointer; color: var(--text-subtle); }
    .tabs__tab--active { border-bottom-color: var(--primary); color: var(--text); }
  `,
})
export class PurchasingReportsPage implements OnInit {
  private readonly role = inject(Auth).getRole();
  /** Gastos y cortes de caja (AppPolicies.ExpensesRead); Compras solo ve compras. */
  readonly canSeeTreasury = hasAnyRole(this.role, EXPENSES_READ_ROLES);
  /** Los roles con sucursal fija no eligen: la API les fija la suya. */
  readonly canPickWarehouse = hasAnyRole(this.role, GLOBAL_SCOPE_ROLES);
  readonly tabs: { id: PurchasingReportTab; label: string }[] = [
    { id: 'summary', label: 'Resumen' },
    { id: 'suppliers', label: 'Compras por proveedor' },
    { id: 'variance', label: 'Variación de costos' },
    ...(this.canSeeTreasury
      ? [{ id: 'expenses' as const, label: 'Gastos por departamento' }, { id: 'cash' as const, label: 'Cortes de caja' }]
      : []),
  ];

  private readonly api = inject(PurchasingReportsService);
  private readonly warehousesApi = inject(WarehousesService);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  readonly tab = signal<PurchasingReportTab>('summary');
  readonly busy = signal(false);
  readonly warehouses = signal<WarehouseSummary[]>([]);
  readonly dashboard = signal<PurchasingDashboard | null>(null);
  readonly suppliers = signal<PurchasesBySupplierRow[]>([]);
  readonly variance = signal<CostVarianceRow[]>([]);
  readonly expenses = signal<ExpensesReport | null>(null);
  readonly cash = signal<CashCutsReport | null>(null);
  readonly onlyDifferences = signal(false);
  readonly statusLabel = cashCutStatusLabel;

  from = monthToDate().from;
  to = monthToDate().to;
  warehouseId: number | null = null;
  minPercent: number | null = null;
  onlyOverTolerance = false;

  ngOnInit(): void {
    if (this.canPickWarehouse) {
      this.warehousesApi.getAll().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: (list) => this.warehouses.set(list), error: () => this.warehouses.set([]),
      });
    }
    this.refresh();
  }

  filter(): PurchasingReportFilter {
    return { from: this.from || null, to: this.to || null, warehouseId: this.canPickWarehouse ? this.warehouseId : null };
  }

  select(tab: PurchasingReportTab): void {
    this.tab.set(tab);
    this.refresh();
  }

  /** Recarga la pestaña visible con el periodo y la sucursal capturados. */
  refresh(): void {
    if (this.from && this.to && this.from > this.to) {
      this.toasts.warning('La fecha inicial no puede ser posterior a la final.');
      return;
    }
    switch (this.tab()) {
      case 'summary': this.run(this.api.dashboard(this.filter()), (data) => this.dashboard.set(data)); break;
      case 'suppliers': this.run(this.api.bySupplier(this.filter()), (rows) => this.suppliers.set(rows)); break;
      case 'variance': this.loadVariance(); break;
      case 'expenses': this.run(this.api.expenses(this.filter()), (report) => this.expenses.set(report)); break;
      case 'cash': this.loadCash(); break;
    }
  }

  loadVariance(): void {
    this.run(this.api.costVariance(this.varianceFilter()), (rows) => this.variance.set(rows));
  }

  loadCash(): void {
    this.run(this.api.cashCuts(this.filter(), this.onlyDifferences()), (report) => this.cash.set(report));
  }

  export(report: Exclude<PurchasingReportTab, 'summary'>): void {
    const request: Observable<DownloadedFile> =
      report === 'suppliers' ? this.api.exportBySupplier(this.filter())
        : report === 'variance' ? this.api.exportCostVariance(this.varianceFilter())
          : report === 'expenses' ? this.api.exportExpenses(this.filter())
            : this.api.exportCashCuts(this.filter(), this.onlyDifferences());
    this.run(request, (file) => saveFile(file));
  }

  kindLabel(kind: string): string {
    return kind === 'Bank' ? 'Banco' : kind === 'PettyCash' ? 'Caja chica' : kind === 'CashFund' ? 'Fondo de caja' : kind;
  }

  private varianceFilter() {
    return { ...this.filter(), minPercent: this.minPercent === null ? null : Number(this.minPercent), onlyOverTolerance: this.onlyOverTolerance };
  }

  private run<T>(request: Observable<T>, next: (value: T) => void): void {
    this.busy.set(true);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (value) => { this.busy.set(false); next(value); },
      error: (error: unknown) => {
        this.busy.set(false);
        const appError = toAppError(error);
        if (appError.status >= 500 || appError.status === 0 || appError.status === 401 || appError.status === 429) return;
        this.toasts.error(appError.message);
      },
    });
  }
}
