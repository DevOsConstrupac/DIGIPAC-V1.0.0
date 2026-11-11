import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { environment } from '../../../environments/environment';
import { SalesHistoryPage } from './sales-history-page';

const historyUrl = `${environment.apiBaseUrl}/Orders/history`;

const order = (id: number) => ({
  id, externalFolio: `VENTA-${String(id).padStart(6, '0')}`, customer: `Cliente ${id}`, deliveryAddress: 'Calle 60',
  sector: 'Centro', weight: 100, status: 8, scheduledDate: '2026-11-08T00:00:00', isPriority: false,
});

describe('SalesHistoryPage (zoneless)', () => {
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SalesHistoryPage],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('paints the finished orders as soon as the response arrives, without any click', async () => {
    const fixture = TestBed.createComponent(SalesHistoryPage);
    await fixture.whenStable();

    http.expectOne((req) => req.url === historyUrl)
      .flush({ items: [order(15), order(14)], page: 1, totalPages: 3, totalItems: 41 });
    await fixture.whenStable();

    const host = fixture.nativeElement as HTMLElement;
    expect(host.querySelectorAll('tbody tr').length).toBe(2);
    expect(host.textContent).toContain('VENTA-000015');
    expect(host.textContent).toContain('41 ventas encontradas · Página 1 de 3');
  });

  it('only renders the latest page when the user paginates quickly', async () => {
    const fixture = TestBed.createComponent(SalesHistoryPage);
    await fixture.whenStable();
    http.expectOne((req) => req.url === historyUrl).flush({ items: [order(1)], page: 1, totalPages: 3, totalItems: 30 });
    await fixture.whenStable();

    const page = fixture.componentInstance;
    page.go(1);
    page.go(1);
    const requests = http.match((req) => req.url === historyUrl);
    expect(requests.length).toBe(2);
    expect(requests[0].cancelled).toBe(true); // switchMap descarta la respuesta vieja
    requests[1].flush({ items: [order(3)], page: 3, totalPages: 3, totalItems: 30 });
    await fixture.whenStable();

    expect(page.page()).toBe(3);
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('VENTA-000003');
  });

  it('shows the error and keeps "Actualizar" working after a failure', async () => {
    const fixture = TestBed.createComponent(SalesHistoryPage);
    await fixture.whenStable();
    http.expectOne((req) => req.url === historyUrl).flush({}, { status: 503, statusText: 'Unavailable' });
    await fixture.whenStable();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('No fue posible cargar el historial');

    fixture.componentInstance.load();
    http.expectOne((req) => req.url === historyUrl).flush({ items: [order(7)], page: 1, totalPages: 1, totalItems: 1 });
    await fixture.whenStable();
    expect(fixture.componentInstance.error()).toBe('');
    expect(fixture.componentInstance.orders().length).toBe(1);
  });
});
