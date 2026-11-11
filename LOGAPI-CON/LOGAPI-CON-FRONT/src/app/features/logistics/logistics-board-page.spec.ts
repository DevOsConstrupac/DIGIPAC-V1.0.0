import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../../environments/environment';
import { LogisticsBoardItem, filterBoard } from '../../core/models/logistics.model';
import { LogisticsBoardPage } from './logistics-board-page';

const boardUrl = `${environment.apiBaseUrl}/Orders/logistics-board`;

const item = (orderId: number, overrides: Partial<LogisticsBoardItem> = {}): LogisticsBoardItem => ({
  orderId, folio: `VENTA-${String(orderId).padStart(6, '0')}`, customer: `Cliente ${orderId}`, deliveryAddress: 'Calle 60',
  sector: 'Centro', weight: 100, status: 19, group: 'PendingRouting', isDelayed: false, isPriority: false,
  scheduledDate: null, stageEnteredAtUtc: '2026-11-08T15:00:00Z', loadId: null, vehicleName: null, ...overrides,
});

const ITEMS: LogisticsBoardItem[] = [
  item(1),
  item(2, { group: 'InTransit', status: 8, loadId: 5, vehicleName: 'Camión 07' }),
  item(3, { group: 'Delivered', status: 9 }),
  item(4, { group: 'Incident', status: 12 }),
  item(5, { isDelayed: true, sector: 'Norte' }), // pendiente y retrasado
];

describe('filterBoard', () => {
  it('combines chips with OR and counts delayed orders as incidents too', () => {
    expect(filterBoard(ITEMS, new Set(), '').length).toBe(5);
    expect(filterBoard(ITEMS, new Set(['Incident']), '').map((x) => x.orderId)).toEqual([4, 5]);
    expect(filterBoard(ITEMS, new Set(['InTransit', 'Delivered']), '').map((x) => x.orderId)).toEqual([2, 3]);
  });

  it('narrows instantly by text across folio, customer, sector and vehicle', () => {
    expect(filterBoard(ITEMS, new Set(), 'camión 07').map((x) => x.orderId)).toEqual([2]);
    expect(filterBoard(ITEMS, new Set(['PendingRouting']), 'norte').map((x) => x.orderId)).toEqual([5]);
    expect(filterBoard(ITEMS, new Set(), 'VENTA-000003').map((x) => x.orderId)).toEqual([3]);
  });
});

describe('LogisticsBoardPage', () => {
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [LogisticsBoardPage],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), provideToastr()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function create() {
    const fixture = TestBed.createComponent(LogisticsBoardPage);
    await fixture.whenStable();
    const request = http.expectOne((req) => req.url === boardUrl);
    expect(request.request.params.get('deliveredDays')).toBe('7');
    request.flush({
      items: ITEMS,
      counts: { pendingRouting: 2, inTransit: 1, delivered: 1, incident: 2, delayed: 1 },
      deliveredDays: 7,
      truncated: false,
    });
    await fixture.whenStable();
    return fixture;
  }

  it('shows the four colored chips with their counts', async () => {
    const fixture = await create();
    const chips = Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('.chip'));
    expect(chips.map((chip) => chip.className.match(/chip--(amber|blue|emerald|coral)/)?.[1])).toEqual(['amber', 'blue', 'emerald', 'coral']);
    expect(chips.map((chip) => chip.querySelector('.chip__count')?.textContent?.trim())).toEqual(['2', '1', '1', '2']);
    expect((fixture.nativeElement as HTMLElement).querySelectorAll('tbody tr').length).toBe(5);
  });

  it('filters instantly with multi-select chips without calling the API again', async () => {
    const fixture = await create();
    const host = fixture.nativeElement as HTMLElement;
    const [, transit, , incident] = Array.from(host.querySelectorAll('.chip')) as HTMLButtonElement[];

    transit.click();
    incident.click();
    await fixture.whenStable();

    expect(transit.getAttribute('aria-pressed')).toBe('true');
    expect(fixture.componentInstance.visible().map((x) => x.orderId)).toEqual([2, 4, 5]);
    expect(host.querySelectorAll('tbody tr').length).toBe(3);
    expect(host.textContent).toContain('Retrasado');

    transit.click();
    await fixture.whenStable();
    expect(fixture.componentInstance.visible().map((x) => x.orderId)).toEqual([4, 5]);
    http.expectNone(boardUrl);
  });

  it('reloads with the chosen delivered period', async () => {
    const fixture = await create();
    fixture.componentInstance.setPeriod(30);
    const request = http.expectOne((req) => req.url === boardUrl);
    expect(request.request.params.get('deliveredDays')).toBe('30');
    request.flush({ items: [], counts: { pendingRouting: 0, inTransit: 0, delivered: 0, incident: 0, delayed: 0 }, deliveredDays: 30, truncated: false });
  });
});
