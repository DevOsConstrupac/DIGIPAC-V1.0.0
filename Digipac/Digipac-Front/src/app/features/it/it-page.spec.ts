import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { provideToastr } from 'ngx-toastr';
import { Subject } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ITicket, SystemHealthStatus } from '../../core/models/it.model';
import { VehiclePosition } from '../../core/models/telemetry.model';
import { GoogleMapsLoader } from '../../core/services/google-maps-loader';
import { NotificationsService } from '../../core/services/notifications';
import { ItPage } from './it-page';

const api = environment.apiBaseUrl;

function ticket(id: number, status: ITicket['status'], priority: ITicket['priority']): ITicket {
  return {
    id, ticketCode: `TK-00000${id}`, title: `Problema ${id}`, description: 'Detalle del problema', priority, status,
    category: 'Network', warehouseId: null, warehouseName: null, reportedByUserId: 'u1', reportedByUsername: 'ventas',
    assignedToUserId: null, assignedToUsername: null, createdAtUtc: '2026-11-08T10:00:00', updatedAtUtc: '2026-11-08T10:00:00',
    resolvedAtUtc: null, resolutionNotes: null,
  };
}

const HEALTH: SystemHealthStatus = {
  status: 'Degraded',
  checkedAtUtc: '2026-11-08T18:00:00',
  environment: 'Development',
  database: { status: 'Healthy', canConnect: true, latencyMs: 4, pendingMigrations: 0, message: 'Conexión correcta.' },
  signalR: {
    status: 'Healthy', hubPath: '/hubs/notifications', activeConnections: 3, connectedUsers: 2, byRole: { IT: 2, Logistics: 1 },
    totalConnected: 10, totalDisconnected: 7, abnormalDisconnects: 1, trackingSinceUtc: '2026-11-08T08:00:00',
  },
  googleMaps: { status: 'Healthy', serverKeyConfigured: true, reachable: true, latencyMs: 80, probedAtUtc: '2026-11-08T18:00:00', message: 'OK' },
  gps: {
    status: 'Degraded', staleAfterMinutes: 10, totalUnits: 1, online: 0, stale: 1, offline: 0, noData: 0, noDevice: 0, readingsLastHour: 0,
    units: [{
      vehicleId: 5, name: 'Torton 05', licensePlate: 'YUC-05', gpsDeviceId: 'IMEI-5', currentLoadId: null, status: 'Stale',
      lastRecordedAtUtc: '2026-11-08T16:00:00', lastReceivedAtUtc: '2026-11-08T16:00:04', minutesSinceLastReading: 120,
      ingestDelaySeconds: 4, lastSource: 'Device', lastSpeedKmh: 0, latitude: 20.9, longitude: -89.6, readingsLast24h: 12,
    }],
  },
};

describe('ItPage', () => {
  let http: HttpTestingController;
  const positions = new Subject<VehiclePosition>();

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ItPage],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideToastr(),
        { provide: NotificationsService, useValue: { realtimeState: signal('connected'), vehiclePositions$: positions.asObservable() } },
        { provide: GoogleMapsLoader, useValue: { load: () => Promise.resolve() } },
      ],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  function createAndFlushBoard(tickets: ITicket[]) {
    const fixture = TestBed.createComponent(ItPage);
    fixture.detectChanges();
    http.expectOne((req) => req.url === `${api}/tickets`).flush({
      items: tickets,
      summary: { new: 1, inProgress: 1, resolved: 0, closed: 0, openCritical: 1, unassigned: 2 },
    });
    http.expectOne(`${api}/tickets/assignees`).flush([{ id: 'it-1', username: 'soporte', role: 'IT' }]);
    http.expectOne((req) => req.url === `${api}/warehouses`).flush([]);
    fixture.detectChanges();
    return fixture;
  }

  it('renders the four Kanban columns with priority-colored cards', () => {
    const fixture = createAndFlushBoard([ticket(1, 'New', 'Critical'), ticket(2, 'InProgress', 'Low')]);
    const element = fixture.nativeElement as HTMLElement;

    const headers = Array.from(element.querySelectorAll('.kanban__header h2')).map((h) => h.textContent?.trim());
    expect(headers).toEqual(['Nuevo', 'Diagnóstico', 'En atención', 'Validación']);
    expect(element.querySelector('.kanban__column--New .ticket--danger')?.textContent).toContain('TK-000001');
    expect(element.querySelector('.kanban__column--InProgress .ticket--neutral')?.textContent).toContain('Baja');
    http.verify();
  });

  it('closes one stage at a time and asks for the solution before validation', () => {
    const fixture = createAndFlushBoard([ticket(1, 'InProgress', 'High')]);
    const page = fixture.componentInstance;
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelector('select[aria-label^="Cambiar estatus"]')).toBeNull(); // sin movimiento libre
    expect(element.querySelector('.ticket')?.getAttribute('draggable')).toBeNull();

    page.advance(page.tickets()[0]);
    expect(page.pendingMove()?.target).toBe('Resolved');
    http.expectNone(`${api}/tickets/1/advance`); // aún no se envía

    page.updatePendingNotes('Se reinició el router');
    page.confirmPendingMove();

    const request = http.expectOne(`${api}/tickets/1/advance`);
    expect(request.request.body).toEqual({ notes: 'Se reinició el router' });
    request.flush({ ...ticket(1, 'Resolved', 'High'), resolutionNotes: 'Se reinició el router' });
    http.expectOne((req) => req.url === `${api}/tickets`).flush({ items: [], summary: { new: 0, inProgress: 0, resolved: 1, closed: 0, openCritical: 0, unassigned: 0 } });
    http.verify();
  });

  it('blocks skipping or going back stages', () => {
    const fixture = createAndFlushBoard([ticket(1, 'Closed', 'Medium')]);
    const page = fixture.componentInstance;

    page.requestMove(page.tickets()[0], 'Resolved');
    page.advance(page.tickets()[0]); // ya archivado: no hay siguiente etapa
    expect(page.pendingMove()).toBeNull();
    http.expectNone(`${api}/tickets/1/advance`);
    http.verify();
  });

  it('shows the health dashboard and marks GPS units online when a live position arrives', async () => {
    const fixture = createAndFlushBoard([]);
    const page = fixture.componentInstance;

    page.selectTab('health');
    http.expectOne(`${api}/system/health`).flush(HEALTH);
    await fixture.whenStable();
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('#panel-health')?.textContent).toContain('SignalR');
    expect(element.textContent).toContain('Conectado');
    expect(page.browserMaps()).toBe('ok');
    expect(page.gpsUnits()[0].status).toBe('Stale');

    positions.next({
      vehicleId: 5, vehicleName: 'Torton 05', licensePlate: 'YUC-05', loadId: null, latitude: 20.9, longitude: -89.6,
      speedKmh: 40, headingDegrees: null, accuracyMeters: null, source: 'Device', recordedAtUtc: '2026-11-08T18:01:00', isStale: false,
    });
    expect(page.gpsUnits()[0].status).toBe('Online');

    page.selectTab('helpdesk'); // detiene la consulta periódica
    http.verify();
  });
});
