import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../../../environments/environment';
import { MaterialHold, MaterialHoldList } from '../../../core/services/holds';
import { MaterialHoldsPanel } from './material-holds-panel';

const endpoint = `${environment.apiBaseUrl}/inventory/holds`;

const hold = (overrides: Partial<MaterialHold> = {}): MaterialHold => ({
  id: 7, folio: 'MTZ-APT-000007', warehouseId: 1, warehouseName: 'Matriz Mérida', materialId: 3, materialKey: 'CEM-50',
  materialDescription: 'Cemento gris 50 kg', unitOfMeasure: 'SACO', deliveryOrderId: 12, documentFolio: 'MTZ-VENTA-000012',
  source: 'Sale', warehouseTransferId: null, transferFolio: null, quantity: 10, countedQuantity: null, status: 'Pending',
  statusLabel: 'Por apartar', isOpen: true, location: null, responsibleUserId: null, notes: null,
  createdAtUtc: '2026-11-24T18:00:00Z', heldAtUtc: null, readyAtUtc: null, verifiedAtUtc: null, closedAtUtc: null,
  availableActions: ['place'], events: null, ...overrides,
});

const list = (items: MaterialHold[]): MaterialHoldList => ({
  summary: [
    { status: 'Pending', label: 'Por apartar', count: items.filter((h) => h.status === 'Pending').length, quantity: 10 },
    { status: 'Held', label: 'Apartado', count: 0, quantity: 0 },
    { status: 'ReadyForReview', label: 'Listo para revisión o conteo de material', count: 0, quantity: 0 },
    { status: 'Verified', label: 'Verificado', count: 0, quantity: 0 },
  ],
  items,
});

describe('MaterialHoldsPanel · apartado físico', () => {
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [MaterialHoldsPanel],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideToastr()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  function render(items: MaterialHold[], canWrite = true) {
    const fixture = TestBed.createComponent(MaterialHoldsPanel);
    fixture.componentRef.setInput('canWrite', canWrite);
    fixture.detectChanges();
    http.expectOne((req) => req.url === endpoint).flush(list(items));
    fixture.detectChanges();
    return fixture;
  }

  it('shows the open holds with their status chips', () => {
    const fixture = render([hold()]);
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('MTZ-APT-000007');
    expect(text).toContain('MTZ-VENTA-000012');
    expect(text).toContain('Listo para revisión o conteo de material');
  });

  it('places the hold with the captured location and reloads', () => {
    const fixture = render([hold()]);
    const page = fixture.componentInstance;

    page.locations[7] = '  Andén 2 · tarima 4 ';
    page.place(hold());

    const request = http.expectOne(`${endpoint}/7/place`);
    expect(request.request.body).toEqual({ location: 'Andén 2 · tarima 4', notes: null, responsibleUserId: null });
    request.flush(hold({ status: 'Held', statusLabel: 'Apartado', location: 'Andén 2 · tarima 4', availableActions: ['ready', 'relocate'] }));

    http.expectOne((req) => req.url === endpoint).flush(list([]));
    expect(page.locations[7]).toBeUndefined();
  });

  it('sends the counted quantity when verifying', () => {
    const ready = hold({ status: 'ReadyForReview', statusLabel: 'Listo para revisión o conteo de material', availableActions: ['verify', 'relocate'] });
    const fixture = render([ready]);
    const page = fixture.componentInstance;

    page.counts[7] = 10;
    page.verify(ready);

    const request = http.expectOne(`${endpoint}/7/verify`);
    expect(request.request.body).toEqual({ countedQuantity: 10, notes: null });
    request.flush({ ...ready, status: 'Verified', statusLabel: 'Verificado', availableActions: ['relocate'] });
    http.expectOne((req) => req.url === endpoint).flush(list([]));
  });

  it('hides the operation controls for read-only roles', () => {
    const fixture = render([hold()], false);
    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('input.location')).toBeNull();
    expect(element.textContent).toContain('Historial');
  });
});
