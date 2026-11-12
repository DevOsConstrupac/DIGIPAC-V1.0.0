import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../../environments/environment';
import { ITicket } from '../../core/models/it.model';
import { SupportPage, ticketDraftProblem } from './support-page';

const ticketsUrl = `${environment.apiBaseUrl}/tickets`;
const warehousesUrl = `${environment.apiBaseUrl}/warehouses`;

const ticket = (overrides: Partial<ITicket> = {}): ITicket => ({
  id: 1, ticketCode: 'TK-000001', title: 'La impresora no imprime', description: 'Desde la mañana no imprime facturas.',
  priority: 'Medium', status: 'New', category: 'Printing', warehouseId: null, warehouseName: null,
  reportedByUserId: 'u-1', reportedByUsername: 'vendedor', assignedToUserId: null, assignedToUsername: null,
  createdAtUtc: '2026-11-08T15:00:00Z', updatedAtUtc: '2026-11-08T15:00:00Z', resolvedAtUtc: null, resolutionNotes: null,
  ...overrides,
});

function login(role: string, username = 'vendedor'): void {
  sessionStorage.setItem('digipac_session', JSON.stringify({ accessToken: 't', tokenType: 'Bearer', expiresAtUtc: '2099-01-01T00:00:00Z', username, role }));
}

describe('ticketDraftProblem', () => {
  it('applies the same limits as the API', () => {
    expect(ticketDraftProblem('Hola', 'Descripción suficiente')).toContain('título');
    expect(ticketDraftProblem('Sin internet', 'corto')).toContain('al menos 10');
    expect(ticketDraftProblem('  Sin internet  ', '  No carga ninguna página.  ')).toBeNull();
  });
});

describe('SupportPage', () => {
  let http: HttpTestingController;

  async function setup(role: string, folio: string | null = null) {
    login(role);
    await TestBed.configureTestingModule({
      imports: [SupportPage],
      providers: [
        provideRouter([]), provideHttpClient(), provideHttpClientTesting(), provideToastr(),
        { provide: ActivatedRoute, useValue: { snapshot: { queryParamMap: convertToParamMap(folio ? { folio } : {}) } } },
      ],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(SupportPage);
    await fixture.whenStable();
    http.expectOne((req) => req.url === warehousesUrl).flush([{ id: 1, code: 'MTZ', name: 'Matriz', address: '', type: 'Warehouse', latitude: null, longitude: null }]);
    return fixture;
  }

  afterEach(() => {
    http.verify();
    sessionStorage.clear();
  });

  it('lets a standard user file a ticket with title, description, priority and category', async () => {
    const fixture = await setup('Sales');
    http.expectOne((req) => req.url === ticketsUrl && req.method === 'GET').flush({ items: [], summary: {} });
    await fixture.whenStable();

    const page = fixture.componentInstance;
    page.title = '  La impresora no imprime ';
    page.description = 'Desde la mañana no imprime facturas en caja 2.';
    page.priority = 'High';
    page.category = 'Printing';
    page.warehouseId = 1;
    page.submit();

    const request = http.expectOne((req) => req.url === ticketsUrl && req.method === 'POST');
    expect(request.request.body).toEqual({
      title: 'La impresora no imprime', description: 'Desde la mañana no imprime facturas en caja 2.',
      priority: 'High', category: 'Printing', warehouseId: 1,
    });
    request.flush(ticket({ id: 9, ticketCode: 'TK-000009', priority: 'High' }));
    await fixture.whenStable();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('TK-000009');
    expect(page.tickets()[0].ticketCode).toBe('TK-000009');
    expect(page.title).toBe(''); // el formulario queda listo para otro reporte
  });

  it('validates the draft before calling the API', async () => {
    const fixture = await setup('Driver');
    http.expectOne((req) => req.url === ticketsUrl).flush({ items: [], summary: {} });

    fixture.componentInstance.title = 'GPS';
    fixture.componentInstance.submit();

    expect(fixture.componentInstance.error()).toContain('título');
    http.expectNone((req) => req.method === 'POST');
  });

  it('shows only my tickets to IT staff and labels automatic incidents', async () => {
    const fixture = await setup('IT', null);
    http.expectOne((req) => req.url === ticketsUrl).flush({
      items: [
        ticket({ id: 1, reportedByUsername: 'otro' }),
        ticket({ id: 2, ticketCode: 'TK-000002', reportedByUsername: 'vendedor', source: 'System', correlationId: '162ca6dd9c4d621a7ba5dc7e88464f4c' }),
      ],
      summary: {},
    });
    await fixture.whenStable();

    expect(fixture.componentInstance.tickets().map((item) => item.id)).toEqual([2]);
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Automático');
  });

  it('pre-fills the description with the error folio from the URL', async () => {
    const fixture = await setup('Sales', '162ca6dd9c4d621a7ba5dc7e88464f4c');
    http.expectOne((req) => req.url === ticketsUrl).flush({ items: [], summary: {} });

    expect(fixture.componentInstance.description).toContain('Folio de error: 162ca6dd9c4d621a7ba5dc7e88464f4c');
  });
});
