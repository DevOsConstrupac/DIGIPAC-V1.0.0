import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../../environments/environment';
import { SalesHeatmap, TopMaterials, WarehouseComparison } from '../../core/models/sales.model';
import { SERIES_COLOR, defaultRange, heatCells, peakSlot } from './sales-charts';
import { SalesDashboardPage } from './sales-dashboard-page';

const api = environment.apiBaseUrl;
const grid = (fill: (day: number, hour: number) => number) =>
  Array.from({ length: 7 }, (_, day) => Array.from({ length: 24 }, (_, hour) => fill(day, hour)));

describe('sales-charts', () => {
  it('builds 7×24 cells with a sequential ramp and neutral empty cells', () => {
    const amount = grid((day, hour) => (day === 6 && hour === 12 ? 1000 : day === 0 && hour === 9 ? 10 : 0));
    const orders = grid((day, hour) => (amount[day][hour] > 0 ? 1 : 0));

    const light = heatCells(amount, orders, 'light');
    expect(light.length).toBe(168);
    expect(light[6 * 24 + 12].color).toBe('#104281'); // máximo = paso más oscuro en claro
    expect(light[0].color).toBeNull();                  // sin ventas
    expect(light[9].color).not.toBeNull();

    const dark = heatCells(amount, orders, 'dark');
    expect(dark[6 * 24 + 12].color).toBe('#cde2fb');    // en oscuro, más venta = más claro
  });

  it('finds the peak slot and the default 30-day range', () => {
    expect(peakSlot(grid((day, hour) => (day === 2 && hour === 17 ? 5 : 1)))).toEqual({ day: 2, hour: 17, amount: 5 });
    expect(peakSlot(grid(() => 0))).toBeNull();
    expect(defaultRange(new Date(2026, 10, 8))).toEqual({ from: '2026-10-10', to: '2026-11-08' });
    expect(SERIES_COLOR).toEqual({ light: '#2a78d6', dark: '#3987e5' });
  });
});

describe('SalesDashboardPage', () => {
  let http: HttpTestingController;

  const TOP: TopMaterials = {
    from: '2026-10-10', to: '2026-11-08',
    byAmount: [{ materialId: 2, sourceKey: 'VAR-38', description: 'Varilla', unitOfMeasure: 'PZA', quantity: 2, amount: 1160, orders: 1 }],
    byQuantity: [{ materialId: 1, sourceKey: 'CEM-50', description: 'Cemento', unitOfMeasure: 'BULTO', quantity: 15, amount: 174, orders: 2 }],
  };
  const HEAT: SalesHeatmap = {
    from: '2026-10-10', to: '2026-11-08', timeZone: 'America/Merida',
    amount: grid((day, hour) => (day === 6 && hour === 12 ? 1334 : 0)), orders: grid((day, hour) => (day === 6 && hour === 12 ? 2 : 0)),
    amountByWeekday: [0, 0, 0, 0, 0, 0, 1334], amountByHour: Array.from({ length: 24 }, (_, h) => (h === 12 ? 1334 : 0)),
  };
  const WAREHOUSES: WarehouseComparison = {
    from: '2026-10-10', to: '2026-11-08', totalAmount: 1334,
    warehouses: [{
      warehouseId: 1, warehouseName: 'Matriz', orders: 2, quantity: 17, amount: 1334, sharePercent: 100, transferLines: 0, transferQuantity: 0,
      lowCoverage: [{ materialId: 2, sourceKey: 'VAR-38', description: 'Varilla', available: 1, dailySales: 0.5, coverageDays: 2 }],
    }],
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SalesDashboardPage],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), provideToastr()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function create() {
    const fixture = TestBed.createComponent(SalesDashboardPage);
    await fixture.whenStable();
    http.expectOne((req) => req.url === `${api}/warehouses`).flush([]);
    const top = http.expectOne((req) => req.url === `${api}/sales/analytics/top-materials`);
    expect(top.request.params.get('take')).toBe('10');
    top.flush(TOP);
    http.expectOne((req) => req.url === `${api}/sales/analytics/heatmap`).flush(HEAT);
    http.expectOne((req) => req.url === `${api}/sales/analytics/warehouses`).flush(WAREHOUSES);
    await fixture.whenStable();
    return fixture;
  }

  it('shows KPIs, the peak hour, the heatmap and transfer candidates', async () => {
    const fixture = await create();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(text).toContain('Dom 12:00');
    expect(text).toContain('Matriz');
    expect(text).toContain('VAR-38');
    expect((fixture.nativeElement as HTMLElement).querySelectorAll('.heatmap__cell').length).toBe(168);
    expect(fixture.componentInstance.totals()).toEqual({ amount: 1334, orders: 2, ticket: 667 });
  });

  it('switches the top list between amount and volume and offers a table view', async () => {
    const fixture = await create();
    const page = fixture.componentInstance;

    expect(page.topItems()[0].sourceKey).toBe('VAR-38');
    page.topMetric.set('quantity');
    expect(page.topItems()[0].sourceKey).toBe('CEM-50');

    page.showTable.set(true);
    await fixture.whenStable();
    expect((fixture.nativeElement as HTMLElement).querySelector('table')?.textContent).toContain('CEM-50');
  });

  it('rejects an inverted range without calling the API', async () => {
    const fixture = await create();
    fixture.componentInstance.from = '2026-11-09';
    fixture.componentInstance.to = '2026-11-01';
    fixture.componentInstance.load();
    expect(fixture.componentInstance.error()).toContain('fecha inicial');
  });
});
