import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../../../environments/environment';
import { ExtraordinaryRoute, ExtraordinaryRouteReport } from '../../../core/services/extraordinary-routes';
import { ExtraordinaryRoutesPanel } from './extraordinary-routes-panel';

const api = environment.apiBaseUrl;
const endpoint = `${api}/logistics/extraordinary-routes`;

const route = (overrides: Partial<ExtraordinaryRoute> = {}): ExtraordinaryRoute => ({
  id: 3, folio: 'MTZ-REX-000003', loadId: 40, loadFolio: 'MTZ-CARGA-000040', kind: 'Extraordinary', kindLabel: 'Extraordinaria',
  reason: 'CustomerUrgency', reasonLabel: 'Urgencia del cliente', justification: 'Obra detenida por falta de cemento', priority: 1,
  warehouseId: 1, routeDate: '2026-11-25T00:00:00', vehicleId: 2, vehicleName: 'Camión 02', driverUserId: 'drv-1', driverName: 'chofer.uno',
  requestedByUserId: 'log-1', requestedByName: 'logistica.uno', requestedAtUtc: '2026-11-25T15:00:00Z',
  approvalStatus: 'Pending', approvalLabel: 'Pendiente de aprobación', approvalDueDate: '2026-11-25T00:00:00',
  requiresPostApproval: false, approvalOverdue: false, decidedByName: null, decidedAtUtc: null, decisionNotes: null, decidedAfterDispatch: false,
  stage: 'Requested', stageLabel: 'Solicitada', loadStatus: 'Planned', totalWeight: 1000, estimatedKm: 11.2, trackedKm: null,
  orders: [{ orderId: 10, folio: 'MTZ-VENTA-000010', customer: 'Constructora', deliveryAddress: 'Calle 37 #301', weight: 1000, statusLabel: 'Ruteado' }],
  timeline: [{ stage: 'Requested', label: 'Solicitada', atUtc: '2026-11-25T15:00:00Z', userName: 'logistica.uno', notes: 'Obra detenida por falta de cemento' }],
  availableActions: ['approve', 'reject'], ...overrides,
});

describe('ExtraordinaryRoutesPanel · rutas extraordinarias en Rutas', () => {
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ExtraordinaryRoutesPanel],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideToastr()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  function render(items: ExtraordinaryRoute[], options: { canWrite?: boolean; selected?: number[] } = {}) {
    const fixture = TestBed.createComponent(ExtraordinaryRoutesPanel);
    fixture.componentRef.setInput('date', '2026-11-25');
    fixture.componentRef.setInput('canWrite', options.canWrite ?? true);
    fixture.componentRef.setInput('selectedOrderIds', options.selected ?? []);
    fixture.detectChanges();
    const list = http.expectOne((req) => req.url === endpoint && req.method === 'GET');
    expect(list.request.params.get('from')).toBe('2026-11-25T00:00:00');
    expect(list.request.params.get('to')).toBe('2026-11-25T00:00:00');
    list.flush(items);
    fixture.detectChanges();
    return fixture;
  }

  const text = (fixture: { nativeElement: unknown }) => ((fixture.nativeElement as HTMLElement).textContent ?? '');

  it('lists the day routes with folio, kind, stage and approval flags', () => {
    const fixture = render([route(), route({ id: 4, folio: 'MTZ-REX-000004', kind: 'Urgent', kindLabel: 'Urgente', stage: 'InRoute',
      stageLabel: 'En ruta', requiresPostApproval: true, approvalOverdue: true, availableActions: [] })]);
    expect(text(fixture)).toContain('MTZ-REX-000003');
    expect(text(fixture)).toContain('Extraordinaria');
    expect(text(fixture)).toContain('Solicitada');
    expect(text(fixture)).toContain('falta la aprobación posterior');
    expect(text(fixture)).toContain('Aprobación vencida');
  });

  it('opens the request form with units, drivers and warehouses and sends the picked orders in order', () => {
    const fixture = render([], { selected: [12, 10] });
    const panel = fixture.componentInstance;
    panel.toggleForm();
    http.expectOne(`${api}/Vehicles/Available`).flush([{ id: 2, name: 'Camión 02', capacity: 3500, licensePlate: 'YUC-2' }]);
    http.expectOne(`${api}/Loads/drivers`).flush([{ id: 'drv-1', username: 'chofer.uno' }]);
    http.expectOne((req) => req.url === `${api}/warehouses`).flush([{ id: 1, code: 'MTZ', name: 'Matriz', address: '', type: 'Warehouse', latitude: null, longitude: null }]);
    fixture.detectChanges();

    expect(panel.formValid()).toBe(false);
    panel.form = { kind: 'Urgent', reason: 'Rescue', priority: 1, justification: '  Unidad averiada en carretera a Progreso  ',
      vehicleId: 2, driverUserId: 'drv-1', originWarehouseId: 1, returnWarehouseId: 1 };
    expect(panel.formValid()).toBe(true);
    let changed = 0;
    panel.changed.subscribe(() => changed++);
    panel.submit();

    const request = http.expectOne((req) => req.url === endpoint && req.method === 'POST');
    expect(request.request.body).toEqual({
      kind: 'Urgent', reason: 'Rescue', priority: 1, justification: 'Unidad averiada en carretera a Progreso', routeDate: '2026-11-25T00:00:00',
      vehicleId: 2, driverUserId: 'drv-1', originWarehouseId: 1, returnWarehouseId: 1, orderIds: [12, 10],
    });
    request.flush(route({ kind: 'Urgent', kindLabel: 'Urgente' }));
    http.expectOne((req) => req.url === endpoint && req.method === 'GET').flush([route()]);
    expect(changed).toBe(1);
    expect(panel.formOpen()).toBe(false);
  });

  it('approves with optional notes and rejects only with a reason', () => {
    const fixture = render([route()]);
    const panel = fixture.componentInstance;

    panel.approve(route());
    const approve = http.expectOne(`${endpoint}/3/approve`);
    expect(approve.request.body).toEqual({ notes: null });
    approve.flush(route({ approvalStatus: 'Approved', stage: 'Approved', availableActions: [] }));
    http.expectOne((req) => req.url === endpoint && req.method === 'GET').flush([route()]);
    fixture.detectChanges();

    const reject = [...(fixture.nativeElement as HTMLElement).querySelectorAll('button')].find((b) => b.textContent?.trim() === 'Rechazar')!;
    expect(reject.disabled).toBe(true);
    panel.notes[3] = '  Va en la ruta regular  ';
    panel.reject(route());
    const request = http.expectOne(`${endpoint}/3/reject`);
    expect(request.request.body).toEqual({ reason: 'Va en la ruta regular' });
    request.flush(route({ approvalStatus: 'Rejected', stage: 'Rejected', availableActions: [] }));
    http.expectOne((req) => req.url === endpoint && req.method === 'GET').flush([]);
  });

  it('shows the timeline and the 30-day report by reason', () => {
    const fixture = render([route()]);
    const panel = fixture.componentInstance;
    panel.toggleTimeline(3);
    fixture.detectChanges();
    expect(text(fixture)).toContain('Obra detenida por falta de cemento');

    panel.toggleReport();
    const request = http.expectOne((req) => req.url === `${endpoint}/report`);
    expect(request.request.params.get('to')).toBe('2026-11-25T00:00:00');
    const report: ExtraordinaryRouteReport = {
      from: '2026-10-26', to: '2026-11-25', routes: 2, extraordinary: 1, urgent: 1, pendingApproval: 1, overdue: 0, rejected: 1,
      estimatedKm: 20.5, trackedKm: 5.7,
      byReason: [{ reason: 'Rescue', label: 'Rescate o unidad averiada', routes: 1, urgent: 1, rejected: 1, estimatedKm: 9.3, trackedKm: 5.7 }],
    };
    request.flush(report);
    fixture.detectChanges();
    expect(text(fixture)).toContain('Rescate o unidad averiada');
    expect(text(fixture)).toContain('5.7 km recorridos');
  });

  it('hides the request form and decision buttons when not allowed', () => {
    const fixture = render([route({ availableActions: [] })], { canWrite: false });
    expect(text(fixture)).not.toContain('Solicitar ruta');
    expect(text(fixture)).not.toContain('Aprobar');
    expect(text(fixture)).toContain('MTZ-REX-000003');
  });
});
