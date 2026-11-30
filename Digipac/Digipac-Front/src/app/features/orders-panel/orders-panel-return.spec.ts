import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../../environments/environment';
import { ReturnChecklist } from '../../core/models/loads.model';
import { PendingReturnTask, WorkflowInboxResponse } from '../../core/models/workflow.model';
import { OrdersPanelPage } from './orders-panel-page';

const inboxUrl = `${environment.apiBaseUrl}/workflow/inbox`;
const loadsUrl = `${environment.apiBaseUrl}/Loads`;

const task: PendingReturnTask = {
  loadId: 9, vehicleId: 4, vehicleName: 'Camión 04', licensePlate: 'YUC-004', routeDate: '2026-11-25',
  returnWarehouseId: 1, returnWarehouseName: 'Matriz', returnWarehouseType: null, completedAtUtc: null, ordersCount: 2,
};

const inbox = (): WorkflowInboxResponse => ({
  items: [], page: 1, pageSize: 25, totalItems: 0, totalPages: 1, departments: [],
  pendingReturns: [task], isSupervisory: true, myDepartment: null,
});

const checklist = (overrides: Partial<ReturnChecklist> = {}): ReturnChecklist => ({
  loadId: 9, arrivalWarehouseId: 1, arrivalWarehouseName: 'Matriz',
  items: [
    { code: 'stops', label: 'Paradas resueltas', passed: false, detail: '1 de 2 atendidas; 1 regresan a bordo y deben confirmarse.' },
    { code: 'undelivered', label: 'Material no entregado declarado', passed: false, detail: 'Obligatorio' },
    { code: 'gps', label: 'Ubicación GPS reciente y precisa', passed: true, detail: 'Lectura con precisión ±12 m.' },
    { code: 'range', label: 'A no más de 300 m de la llegada', passed: true, detail: 'A 110 m de Matriz.' },
  ],
  onBoardOrders: [{ orderId: 12, folio: 'MTZ-VENTA-000012', customer: 'Constructora Sur', sequence: 2, status: 'En ruta' }],
  undeliveredNotesRequired: true, gpsStatus: 'Valid', gpsStatusLabel: 'Ubicación validada', distanceMeters: 110.4, accuracyMeters: 12,
  maxDistanceMeters: 300, maxAccuracyMeters: 100, requiresOverride: false, canOverride: false, ready: false, ...overrides,
});

describe('OrdersPanelPage · retorno con cierre previo y GPS (Etapa 4)', () => {
  let http: HttpTestingController;
  const original = Object.getOwnPropertyDescriptor(navigator, 'geolocation');

  function signInAs(role: string): void {
    sessionStorage.setItem('digipac_session', JSON.stringify({ username: 'usuario', role, expiresAtUtc: '2099-01-01T00:00:00Z' }));
  }

  function deviceAt(coords: { latitude: number; longitude: number; accuracy: number } | null): void {
    Object.defineProperty(navigator, 'geolocation', {
      configurable: true,
      value: coords
        ? { getCurrentPosition: (ok: PositionCallback) => ok({ coords } as GeolocationPosition) }
        : undefined,
    });
  }

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [OrdersPanelPage],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), provideToastr()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    sessionStorage.clear();
    if (original) Object.defineProperty(navigator, 'geolocation', original);
    else Object.defineProperty(navigator, 'geolocation', { configurable: true, value: undefined });
  });

  async function openReturn(response: ReturnChecklist) {
    const fixture = TestBed.createComponent(OrdersPanelPage);
    fixture.detectChanges();
    http.expectOne((req) => req.url === inboxUrl).flush(inbox());
    await fixture.whenStable();

    fixture.componentInstance.startReturn(task);
    http.expectOne(`${environment.apiBaseUrl}/warehouses`).flush([]);
    await fixture.whenStable();
    const request = http.expectOne(`${loadsUrl}/9/return/checklist`);
    request.flush(response);
    fixture.detectChanges();
    return { fixture, page: fixture.componentInstance, host: fixture.nativeElement as HTMLElement, sent: request.request.body };
  }

  const confirmButton = (host: HTMLElement) =>
    [...host.querySelectorAll('button')].find((b) => b.textContent?.trim() === 'Confirmar retorno') as HTMLButtonElement;

  it('sends the device reading and only confirms once the orders on board and the material are declared', async () => {
    signInAs('Logistics');
    deviceAt({ latitude: 21.0441234567, longitude: -89.6324, accuracy: 12.345 });
    const { fixture, page, host, sent } = await openReturn(checklist());

    expect(sent).toEqual(expect.objectContaining({
      returnWarehouseId: 1, returnLatitude: 21.044123, returnLongitude: -89.6324, accuracyMeters: 12.35, declaredReturnOrderIds: [],
    }));
    expect(typeof sent.capturedAt).toBe('string');
    expect(host.textContent).toContain('Parada 2 · MTZ-VENTA-000012 · Constructora Sur');
    expect(host.textContent).toContain('a 110 m (máx. 300 m)');
    expect(confirmButton(host).disabled).toBe(true);

    page.toggleDeclared(12, true);
    page.undeliveredNotes.set('Regresan 40 sacos de cemento');
    fixture.detectChanges();
    expect(confirmButton(host).disabled).toBe(false);

    page.confirmReturn();
    const save = http.expectOne(`${loadsUrl}/9/return`);
    expect(save.request.body).toEqual(expect.objectContaining({
      declaredReturnOrderIds: [12], undeliveredNotes: 'Regresan 40 sacos de cemento', overrideReason: null,
    }));
    save.flush({});
    http.expectOne((req) => req.url === inboxUrl).flush(inbox());
    await fixture.whenStable();
  });

  it('blocks a non-supervisor when the reading does not validate the arrival', async () => {
    signInAs('Logistics');
    deviceAt(null);
    const { page, host, sent } = await openReturn(checklist({
      onBoardOrders: [], undeliveredNotesRequired: false, gpsStatus: 'Missing', gpsStatusLabel: 'Sin ubicación del dispositivo',
      distanceMeters: null, accuracyMeters: null, requiresOverride: true, canOverride: false,
    }));

    expect(sent.returnLatitude).toBeNull();
    expect(host.textContent).toContain('pide al supervisor que autorice el retorno');
    expect(host.querySelector('#return-override')).toBeNull();
    expect(page.returnCanConfirm()).toBe(false);
  });

  it('lets the supervisor authorize with a reason, which is sent to raise the incident', async () => {
    signInAs('Supervisor');
    deviceAt({ latitude: 21.06, longitude: -89.6324, accuracy: 20 });
    const { fixture, page, host } = await openReturn(checklist({
      onBoardOrders: [], undeliveredNotesRequired: false, gpsStatus: 'OutOfRange', gpsStatusLabel: 'Fuera del rango de la sucursal',
      distanceMeters: 1880, requiresOverride: true, canOverride: true,
    }));

    expect(host.querySelector('#return-override')).not.toBeNull();
    page.overrideReason.set('corto');
    expect(page.returnCanConfirm()).toBe(false);
    page.overrideReason.set('  La unidad quedó en el patio vecino por obras  ');
    fixture.detectChanges();
    expect(confirmButton(host).disabled).toBe(false);

    page.confirmReturn();
    const save = http.expectOne(`${loadsUrl}/9/return`);
    expect(save.request.body.overrideReason).toBe('La unidad quedó en el patio vecino por obras');
    save.flush({});
    http.expectOne((req) => req.url === inboxUrl).flush(inbox());
    await fixture.whenStable();
  });
});
