import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { environment } from '../../../environments/environment';
import { ItSupportService } from './it-support';

describe('ItSupportService', () => {
  let service: ItSupportService;
  let http: HttpTestingController;
  const api = environment.apiBaseUrl;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(ItSupportService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lists tickets sending only non-empty filters', () => {
    service.listTickets({ priority: 'Critical', search: '  ', category: null, assignedTo: 'me' }).subscribe();

    const request = http.expectOne((req) => req.url === `${api}/tickets`);
    expect(request.request.method).toBe('GET');
    expect(request.request.params.get('priority')).toBe('Critical');
    expect(request.request.params.get('assignedTo')).toBe('me');
    expect(request.request.params.has('search')).toBe(false);
    expect(request.request.params.has('category')).toBe(false);
    request.flush({ items: [], summary: { new: 0, inProgress: 0, resolved: 0, closed: 0, openCritical: 0, unassigned: 0 } });
  });

  it('creates, assigns and moves tickets on the expected endpoints', () => {
    service.createTicket({ title: 'Sin red', description: 'No hay internet en la sucursal', priority: 'High', category: 'Network', warehouseId: 2 }).subscribe();
    const create = http.expectOne(`${api}/tickets`);
    expect(create.request.method).toBe('POST');
    expect(create.request.body.priority).toBe('High');
    create.flush({});

    service.assignTicket(7, null).subscribe();
    const assign = http.expectOne(`${api}/tickets/7/assignment`);
    expect(assign.request.method).toBe('PUT');
    expect(assign.request.body).toEqual({ assignedToUserId: null });
    assign.flush({});

    service.updateStatus(7, { status: 'Resolved', notes: 'Se cambió el cable' }).subscribe();
    const status = http.expectOne(`${api}/tickets/7/status`);
    expect(status.request.method).toBe('PUT');
    expect(status.request.body).toEqual({ status: 'Resolved', notes: 'Se cambió el cable' });
    status.flush({});
  });

  it('reads the system health endpoint', () => {
    service.getHealth().subscribe();
    const request = http.expectOne(`${api}/system/health`);
    expect(request.request.method).toBe('GET');
    request.flush({});
  });
});
