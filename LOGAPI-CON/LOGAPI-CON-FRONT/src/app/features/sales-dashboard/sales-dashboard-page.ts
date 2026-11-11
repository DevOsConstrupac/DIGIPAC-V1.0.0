import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { Component, DestroyRef, ElementRef, computed, effect, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BarController, BarElement, CategoryScale, Chart, LinearScale, Tooltip } from 'chart.js';
import { forkJoin } from 'rxjs';
import { toAppError } from '../../core/errors/app-error';
import { SalesHeatmap, TopMaterialItem, TopMaterials, WarehouseComparison } from '../../core/models/sales.model';
import { WarehouseSummary } from '../../core/models/warehouses.model';
import { SalesService } from '../../core/services/sales';
import { ThemeService } from '../../core/services/theme';
import { WarehousesService } from '../../core/services/warehouses';
import { SERIES_COLOR, ThemeMode, WEEKDAYS, defaultRange, heatCells, peakSlot } from './sales-charts';

Chart.register(BarController, BarElement, CategoryScale, LinearScale, Tooltip);

type TopMetric = 'amount' | 'quantity';

const money = new Intl.NumberFormat('es-MX', { style: 'currency', currency: 'MXN', maximumFractionDigits: 0 });
const number = new Intl.NumberFormat('es-MX', { maximumFractionDigits: 2 });

/**
 * Dashboard de ventas (BI): top de materiales, mapa de calor día × hora y comparativo por sucursal
 * con candidatos a traspaso. Las gráficas se redibujan al cambiar datos o el tema claro/oscuro.
 */
@Component({
  selector: 'app-sales-dashboard-page',
  imports: [FormsModule, RouterLink, CurrencyPipe, DecimalPipe],
  templateUrl: './sales-dashboard-page.html',
  styleUrl: './sales-dashboard-page.scss',
})
export class SalesDashboardPage {
  private readonly sales = inject(SalesService);
  private readonly warehousesService = inject(WarehousesService);
  private readonly theme = inject(ThemeService);
  private readonly destroyRef = inject(DestroyRef);

  readonly weekdays = WEEKDAYS;
  readonly hours = Array.from({ length: 24 }, (_, hour) => hour);

  from = defaultRange().from;
  to = defaultRange().to;
  readonly warehouseFilter = signal<number | null>(null);
  readonly topMetric = signal<TopMetric>('amount');
  readonly showTable = signal(false);

  readonly warehouses = signal<WarehouseSummary[]>([]);
  readonly top = signal<TopMaterials | null>(null);
  readonly heatmap = signal<SalesHeatmap | null>(null);
  readonly comparison = signal<WarehouseComparison | null>(null);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);

  private readonly topCanvas = viewChild<ElementRef<HTMLCanvasElement>>('topCanvas');
  private readonly warehouseCanvas = viewChild<ElementRef<HTMLCanvasElement>>('warehouseCanvas');
  private topChart: Chart | null = null;
  private warehouseChart: Chart | null = null;

  readonly mode = computed<ThemeMode>(() => (this.theme.mode() === 'light' ? 'light' : 'dark'));

  readonly topItems = computed<TopMaterialItem[]>(() => {
    const data = this.top();
    if (!data) return [];
    return this.topMetric() === 'amount' ? data.byAmount : data.byQuantity;
  });

  readonly cells = computed(() => {
    const data = this.heatmap();
    return data ? heatCells(data.amount, data.orders, this.mode()) : [];
  });

  readonly peak = computed(() => {
    const data = this.heatmap();
    return data ? peakSlot(data.amount) : null;
  });

  readonly totals = computed(() => {
    const data = this.comparison();
    const orders = data?.warehouses.reduce((sum, item) => sum + item.orders, 0) ?? 0;
    const amount = data?.totalAmount ?? 0;
    return { amount, orders, ticket: orders > 0 ? amount / orders : 0 };
  });

  readonly suggestions = computed(() =>
    (this.comparison()?.warehouses ?? []).flatMap((warehouse) =>
      warehouse.lowCoverage.map((item) => ({ ...item, warehouseName: warehouse.warehouseName })),
    ),
  );

  constructor() {
    this.warehousesService.getAll().pipe(takeUntilDestroyed()).subscribe({
      next: (list) => this.warehouses.set(list),
      error: () => this.warehouses.set([]),
    });
    this.load();

    // Redibujo con datos, tema (claro/oscuro) y lienzos disponibles.
    effect(() => this.renderTop(this.topCanvas()?.nativeElement, this.topItems(), this.topMetric(), this.mode()));
    effect(() => this.renderWarehouses(this.warehouseCanvas()?.nativeElement, this.comparison(), this.mode()));

    this.destroyRef.onDestroy(() => {
      this.topChart?.destroy();
      this.warehouseChart?.destroy();
    });
  }

  load(): void {
    if (this.from && this.to && this.from > this.to) {
      this.error.set('La fecha inicial no puede ser posterior a la final.');
      return;
    }

    const range = { from: this.from || null, to: this.to || null, warehouseId: this.warehouseFilter() };
    this.loading.set(true);
    this.error.set(null);

    forkJoin({
      top: this.sales.topMaterials(range, 10),
      heatmap: this.sales.heatmap(range),
      comparison: this.sales.warehouses(range),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ top, heatmap, comparison }) => {
          this.top.set(top);
          this.heatmap.set(heatmap);
          this.comparison.set(comparison);
          this.loading.set(false);
        },
        error: (error: unknown) => {
          this.error.set(toAppError(error).message);
          this.loading.set(false);
        },
      });
  }

  setWarehouse(id: number | null): void {
    this.warehouseFilter.set(id);
    this.load();
  }

  cellLabel(day: number, hour: number, amount: number, orders: number): string {
    return `${WEEKDAYS[day]} ${hour}:00–${hour + 1}:00 · ${money.format(amount)} · ${orders} pedido(s)`;
  }

  private palette(mode: ThemeMode) {
    const css = getComputedStyle(document.documentElement);
    const read = (name: string, fallback: string) => css.getPropertyValue(name).trim() || fallback;
    return {
      series: SERIES_COLOR[mode],
      text: read('--text-muted', mode === 'dark' ? '#c3cbd8' : '#334155'),
      grid: read('--border', mode === 'dark' ? 'rgba(255,240,220,0.08)' : '#dcd6cb'),
      surface: read('--surface', mode === 'dark' ? '#1e1b18' : '#f6f4ef'),
    };
  }

  /** Lienzo utilizable (jsdom en pruebas no tiene contexto 2D). */
  private context(canvas: HTMLCanvasElement | undefined): CanvasRenderingContext2D | null {
    try {
      return canvas?.getContext('2d') ?? null;
    } catch {
      return null;
    }
  }

  private renderTop(canvas: HTMLCanvasElement | undefined, items: TopMaterialItem[], metric: TopMetric, mode: ThemeMode): void {
    this.topChart?.destroy();
    this.topChart = null;
    const context = this.context(canvas);
    if (!context || items.length === 0) return;

    const colors = this.palette(mode);
    const values = items.map((item) => (metric === 'amount' ? item.amount : item.quantity));
    this.topChart = new Chart(context, {
      type: 'bar',
      data: {
        labels: items.map((item) => item.sourceKey),
        datasets: [{
          label: metric === 'amount' ? 'Monto vendido' : 'Volumen vendido',
          data: values,
          backgroundColor: colors.series,
          borderRadius: 4,
          borderSkipped: 'start',
          maxBarThickness: 22,
        }],
      },
      options: {
        indexAxis: 'y',
        responsive: true,
        maintainAspectRatio: false,
        animation: false,
        plugins: {
          legend: { display: false },
          tooltip: {
            callbacks: {
              title: (ctx) => `${items[ctx[0].dataIndex].sourceKey} · ${items[ctx[0].dataIndex].description}`,
              label: (ctx) => {
                const item = items[ctx.dataIndex];
                return metric === 'amount'
                  ? ` ${money.format(item.amount)} · ${number.format(item.quantity)} ${item.unitOfMeasure}`
                  : ` ${number.format(item.quantity)} ${item.unitOfMeasure} · ${money.format(item.amount)}`;
              },
            },
          },
        },
        scales: {
          x: {
            beginAtZero: true,
            grid: { color: colors.grid },
            border: { display: false },
            ticks: { color: colors.text, callback: (value) => (metric === 'amount' ? money.format(Number(value)) : number.format(Number(value))) },
          },
          y: { grid: { display: false }, border: { color: colors.grid }, ticks: { color: colors.text } },
        },
      },
    });
  }

  private renderWarehouses(canvas: HTMLCanvasElement | undefined, data: WarehouseComparison | null, mode: ThemeMode): void {
    this.warehouseChart?.destroy();
    this.warehouseChart = null;
    const context = this.context(canvas);
    if (!context || !data || data.warehouses.length === 0) return;

    const colors = this.palette(mode);
    const items = data.warehouses;
    this.warehouseChart = new Chart(context, {
      type: 'bar',
      data: {
        labels: items.map((item) => item.warehouseName),
        datasets: [{
          label: 'Ventas',
          data: items.map((item) => item.amount),
          backgroundColor: colors.series,
          borderRadius: 4,
          borderSkipped: 'start',
          maxBarThickness: 48,
        }],
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        animation: false,
        plugins: {
          legend: { display: false },
          tooltip: {
            callbacks: {
              label: (ctx) => {
                const item = items[ctx.dataIndex];
                return ` ${money.format(item.amount)} · ${item.sharePercent}% · ${item.orders} pedido(s) · ${item.transferLines} partida(s) por traspaso`;
              },
            },
          },
        },
        scales: {
          y: {
            beginAtZero: true,
            grid: { color: colors.grid },
            border: { display: false },
            ticks: { color: colors.text, callback: (value) => money.format(Number(value)) },
          },
          x: { grid: { display: false }, border: { color: colors.grid }, ticks: { color: colors.text } },
        },
      },
    });
  }
}
