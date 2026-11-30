import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../../../environments/environment';
import { Consolidation, ConsolidationSuggestion } from '../../../core/services/consolidations';
import { ConsolidationPanel } from './consolidation-panel';

const endpoint = `${environment.apiBaseUrl}/logistics/consolidations`;

const consolidation = (overrides: Partial<Consolidation> = {}): Consolidation => ({
  id: 4, folio: 'MTZ-CON-000004', warehouseId: 1, routeDate: '2026-11-25', zone: 'N', zoneName: 'Norte',
  reason: 'SameAddress', reasonLabel: 'Misma dirección', customer: 'Grupo Constructor Montebello',
  deliveryAddress: 'Calle 37 #301, Montebello', latitude: 21.0254, longitude: -89.6073, totalWeight: 500,
  status: 'Open', stage: 'Open', stageLabel: 'Abierto', loadId: null, loadFolio: null, notes: null,
  createdAtUtc: '2026-11-25T15:00:00Z', createdByUserId: 'user-1', cancelledAtUtc: null, cancellationReason: null,
  orders: [
    { orderId: 10, folio: 'MTZ-VENTA-000010', customer: 'Grupo Constructor Montebello', deliveryAddress: 'Calle 37 #301', weight: 300,
      status: 'PendingRouting', statusLabel: 'Pendiente de ruteo', addedAtUtc: '2026-11-25T15:00:00Z', addedByUserId: 'user-1', removedAtUtc: null, removalReason: null },
    { orderId: 11, folio: 'MTZ-VENTA-000011', customer: 'Grupo Constructor Montebello', deliveryAddress: 'C. 37 No. 301', weight: 200,
      status: 'PendingRouting', statusLabel: 'Pendiente de ruteo', addedAtUtc: '2026-11-25T15:00:00Z', addedByUserId: 'user-1', removedAtUtc: null, removalReason: null },
  ],
  availableActions: ['remove-order', 'cancel'], ...overrides,
});

const suggestion: ConsolidationSuggestion = {
  date: '2026-11-25T00:00:00', radiusMeters: 150, ordersConsidered: 4, stopsBefore: 4, stopsAfter: 2,
  groups: [{
    key: 'P1-2-3', consolidationId: null, consolidationFolio: null, reason: 'Nearby', reasonLabel: 'Direcciones cercanas',
    zone: 'N', zoneName: 'Norte', warehouseId: 1, customer: 'Arq. Daniela Peniche', deliveryAddress: 'Calle 7 #401, Altabrisa',
    weight: 800, maxDistanceMeters: 55, orders: [
      { orderId: 1, folio: 'MTZ-VENTA-000001', customer: 'A', deliveryAddress: 'Calle 7 #401', weight: 300, isPriority: false, priorityLevel: 3 },
      { orderId: 2, folio: 'MTZ-VENTA-000002', customer: 'B', deliveryAddress: 'Calle 7 #403', weight: 300, isPriority: false, priorityLevel: 3 },
      { orderId: 3, folio: null, customer: 'C', deliveryAddress: 'Calle 9 #12', weight: 200, isPriority: false, priorityLevel: 3 },
    ],
  }],
  loads: [{ vehicleId: 1, vehicleName: 'U-grande', capacity: 1000, zone: 'N', zoneName: 'Norte', weight: 800, utilizationPercent: 80,
    stops: 1, orders: 3, stopLabels: ['Consolidado sugerido · 3 pedidos · Arq. Daniela Peniche'], orderIds: [1, 2, 3] }],
  unassignedOrderIds: [], notes: [],
};

describe('ConsolidationPanel · consolidación en Rutas', () => {
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ConsolidationPanel],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideToastr()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  function render(items: Consolidation[], options: { canWrite?: boolean; selected?: number[] } = {}) {
    const fixture = TestBed.createComponent(ConsolidationPanel);
    fixture.componentRef.setInput('date', '2026-11-25');
    fixture.componentRef.setInput('canWrite', options.canWrite ?? true);
    fixture.componentRef.setInput('selectedOrderIds', options.selected ?? []);
    fixture.detectChanges();
    const list = http.expectOne((req) => req.url === endpoint && req.method === 'GET');
    expect(list.request.params.get('date')).toBe('2026-11-25T00:00:00');
    list.flush(items);
    fixture.detectChanges();
    return fixture;
  }

  const text = (fixture: { nativeElement: unknown }) => ((fixture.nativeElement as HTMLElement).textContent ?? '');

  it('lists the day consolidations with folio, members and stage', () => {
    const fixture = render([consolidation()]);
    expect(text(fixture)).toContain('MTZ-CON-000004');
    expect(text(fixture)).toContain('MTZ-VENTA-000010');
    expect(text(fixture)).toContain('Abierto');
  });

  it('analyzes pending orders and shows stops saved and proposed loads', () => {
    const fixture = render([]);
    fixture.componentInstance.analyze();
    const request = http.expectOne((req) => req.url === `${endpoint}/suggestions`);
    expect(request.request.params.get('date')).toBe('2026-11-25T00:00:00');
    request.flush(suggestion);
    fixture.detectChanges();

    expect(text(fixture)).toContain('Direcciones cercanas');
    expect(text(fixture)).toContain('MTZ-VENTA-000001 · MTZ-VENTA-000002 · #3');
    expect(text(fixture)).toContain('U-grande');
    expect(text(fixture)).toContain('Crear los 1 consolidados sugeridos');
  });

  it('applies only the picked groups and reloads list and suggestion', () => {
    const fixture = render([]);
    const panel = fixture.componentInstance;
    let changed = 0;
    panel.changed.subscribe(() => changed++);
    panel.analyze();
    http.expectOne((req) => req.url === `${endpoint}/suggestions`).flush(suggestion);

    panel.togglePick('P1-2-3');
    panel.apply();
    const request = http.expectOne(`${endpoint}/suggestions/apply`);
    expect(request.request.body).toEqual({ date: '2026-11-25T00:00:00', zone: null, groupKeys: ['P1-2-3'] });
    request.flush([consolidation()]);

    http.expectOne((req) => req.url === endpoint && req.method === 'GET').flush([consolidation()]);
    http.expectOne((req) => req.url === `${endpoint}/suggestions`).flush({ ...suggestion, groups: [] });
    expect(changed).toBe(1);
  });

  it('creates a consolidation from the orders picked in the pending list', () => {
    const fixture = render([], { selected: [10, 11] });
    expect(text(fixture)).toContain('Consolidar 2 elegidos');

    fixture.componentInstance.createFromSelection();
    const request = http.expectOne((req) => req.url === endpoint && req.method === 'POST');
    expect(request.request.body).toEqual({ orderIds: [10, 11], routeDate: '2026-11-25T00:00:00', notes: null });
    request.flush(consolidation());
    http.expectOne((req) => req.url === endpoint && req.method === 'GET').flush([consolidation()]);
  });

  it('requires a reason to remove an order or cancel', () => {
    const fixture = render([consolidation()]);
    const panel = fixture.componentInstance;
    const cancel = [...(fixture.nativeElement as HTMLElement).querySelectorAll('button')].find((b) => b.textContent?.trim() === 'Cancelar')!;
    expect(cancel.disabled).toBe(true);

    panel.reasons[4] = '  Cliente cambió la fecha ';
    panel.removeOrder(consolidation(), 11);
    const request = http.expectOne(`${endpoint}/4/orders/11/remove`);
    expect(request.request.body).toEqual({ reason: 'Cliente cambió la fecha' });
    request.flush(consolidation({ status: 'Cancelled', stage: 'Cancelled', stageLabel: 'Cancelado', availableActions: [] }));
    http.expectOne((req) => req.url === endpoint && req.method === 'GET').flush([]);
    expect(panel.reasons).toEqual({});
  });

  it('hides write actions for read-only roles', () => {
    const fixture = render([consolidation()], { canWrite: false, selected: [10, 11] });
    expect(text(fixture)).not.toContain('Consolidar 2 elegidos');
    expect(text(fixture)).not.toContain('Sacar');
    expect(text(fixture)).toContain('MTZ-CON-000004');
  });
});
