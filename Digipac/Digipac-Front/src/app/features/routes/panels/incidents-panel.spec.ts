import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../../../environments/environment';
import { LogisticsIncident } from '../../../core/services/logistics-incidents';
import { IncidentsPanel } from './incidents-panel';

const endpoint = `${environment.apiBaseUrl}/logistics/incidents`;

const incident = (overrides: Partial<LogisticsIncident> = {}): LogisticsIncident => ({
  id: 5, folio: 'MTZ-INC-000005', type: 'EvidenceWaived', typeLabel: 'Entrega sin evidencia autorizada', status: 'Open', statusLabel: 'Abierta',
  orderId: 12, orderFolio: 'MTZ-VENTA-000012', loadId: 3, loadFolio: 'MTZ-CARGA-000003', warehouseId: 1,
  title: 'Entrega sin foto autorizada · MTZ-VENTA-000012', description: 'Cliente no permitió fotos en la obra',
  raisedByUserId: 'sup-1', raisedByName: 'supervisor.uno', raisedAtUtc: '2026-11-25T16:00:00Z',
  resolvedByName: null, resolvedAtUtc: null, resolutionNotes: null, canResolve: true, ...overrides,
});

describe('IncidentsPanel · incidencias de logística', () => {
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [IncidentsPanel],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideToastr(), provideRouter([])],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  function render(items: LogisticsIncident[]) {
    const fixture = TestBed.createComponent(IncidentsPanel);
    fixture.detectChanges();
    const list = http.expectOne((req) => req.url === endpoint);
    expect(list.request.params.get('status')).toBe('Open');
    list.flush(items);
    fixture.detectChanges();
    return fixture;
  }

  const text = (fixture: { nativeElement: unknown }) => ((fixture.nativeElement as HTMLElement).textContent ?? '');

  it('lists open incidents with order, load and who raised them', () => {
    const fixture = render([incident()]);
    expect(text(fixture)).toContain('MTZ-INC-000005');
    expect(text(fixture)).toContain('MTZ-VENTA-000012');
    expect(text(fixture)).toContain('Levantó supervisor.uno');
  });

  it('resolves with trimmed notes and reloads', () => {
    const fixture = render([incident()]);
    const panel = fixture.componentInstance;
    const button = [...(fixture.nativeElement as HTMLElement).querySelectorAll('button')].find((b) => b.textContent?.trim() === 'Resolver')!;
    expect(button.disabled).toBe(true);

    panel.notes[5] = '  Se confirmó con el residente  ';
    panel.resolve(incident());
    const request = http.expectOne(`${endpoint}/5/resolve`);
    expect(request.request.body).toEqual({ notes: 'Se confirmó con el residente' });
    request.flush(incident({ status: 'Resolved', statusLabel: 'Resuelta', canResolve: false }));
    http.expectOne((req) => req.url === endpoint).flush([]);
    expect(panel.notes[5]).toBeUndefined();
  });

  it('hides the resolve action when the viewer raised the incident or lacks the role', () => {
    const fixture = render([incident({ canResolve: false })]);
    expect(text(fixture)).not.toContain('Resolver');
  });

  it('includes resolved incidents on request', () => {
    const fixture = render([]);
    fixture.componentInstance.showResolved = true;
    fixture.componentInstance.load();
    const request = http.expectOne((req) => req.url === endpoint);
    expect(request.request.params.has('status')).toBe(false);
    request.flush([incident({ status: 'Resolved', statusLabel: 'Resuelta', resolutionNotes: 'Revisado', resolvedByName: 'logistica.uno', canResolve: false })]);
    fixture.detectChanges();
    expect(text(fixture)).toContain('logistica.uno · Revisado');
  });
});
