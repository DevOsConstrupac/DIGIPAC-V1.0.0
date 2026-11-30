import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../../environments/environment';
import { WarehouseDetail } from '../../core/models/warehouses.model';
import { PlacesAutocompleteService } from '../../core/services/places-autocomplete';
import { WarehousesPage } from './warehouses-page';

const api = `${environment.apiBaseUrl}/warehouses`;

function warehouse(id: number, overrides: Partial<WarehouseDetail> = {}): WarehouseDetail {
  return {
    id, code: `ALM-0${id}`, name: `Almacén ${id}`, address: 'Calle 60 #500, Mérida, Yucatán', description: null,
    city: null, state: null, postalCode: null,
    type: 'Warehouse', latitude: null, longitude: null, isActive: true, materialsWithStock: 3, pendingReturns: 0,
    ...overrides,
  };
}

describe('WarehousesPage', () => {
  let http: HttpTestingController;

  function signInAs(role: string): void {
    sessionStorage.setItem('digipac_session', JSON.stringify({ username: 'usuario', role, expiresAtUtc: '2099-01-01T00:00:00Z' }));
  }

  beforeEach(async () => {
    // Inventario edita el catálogo de almacenes (WarehousesController.Editors).
    signInAs('Inventory');
    await TestBed.configureTestingModule({
      imports: [WarehousesPage],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), provideToastr()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    sessionStorage.clear();
  });

  for (const role of ['Direction', 'Administrator']) {
    it(`${role} consulta el catálogo sin botones de alta ni edición (solo lectura)`, () => {
      signInAs(role);
      const fixture = render([warehouse(1)]);
      const element = fixture.nativeElement as HTMLElement;

      expect(element.querySelectorAll('tbody tr').length).toBe(1);
      expect(element.querySelector('.page-header .btn--primary')).toBeNull();
      expect(element.querySelector('tbody .btn--icon')).toBeNull();
    });
  }

  function render(list: WarehouseDetail[]) {
    const fixture = TestBed.createComponent(WarehousesPage);
    fixture.detectChanges();
    http.expectOne(`${api}/admin`).flush(list);
    fixture.detectChanges();
    return fixture;
  }

  it('lists warehouses and opens the create modal from the header button', () => {
    const fixture = render([warehouse(1), warehouse(2, { type: 'Branch', isActive: false })]);
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelectorAll('tbody tr').length).toBe(2);
    expect(element.querySelector('[role="dialog"]')).toBeNull();

    (element.querySelector('.page-header .btn--primary') as HTMLButtonElement).click();
    fixture.detectChanges();

    expect(element.querySelector('[role="dialog"]')?.textContent).toContain('Nuevo almacén o sucursal');
  });

  it('does not call the API while required fields are missing', () => {
    const fixture = render([]);
    const page = fixture.componentInstance;

    page.openCreate();
    page.save();
    fixture.detectChanges();

    http.expectNone(api);
    expect((fixture.nativeElement as HTMLElement).querySelectorAll('.field-error').length).toBeGreaterThan(0);
  });

  it('creates a warehouse and shows it at the top of the table without reloading', () => {
    const fixture = render([warehouse(1)]);
    const page = fixture.componentInstance;

    page.openCreate();
    page['form'].setValue({
      code: ' alm-mid-02 ', folioPrefix: 'mdn', name: 'Almacén Mérida Norte', type: 'Warehouse', address: 'Periférico Norte km 4, Mérida',
      city: ' Mérida ', state: 'Yucatán', postalCode: '97302',
      description: '  Recepción de 8 a 17 h  ', latitude: 21.03, longitude: -89.62, isActive: false,
    });
    page.save();

    const request = http.expectOne((req) => req.method === 'POST' && req.url === api);
    expect(request.request.body).toEqual({
      code: 'ALM-MID-02', folioPrefix: 'MDN', name: 'Almacén Mérida Norte', type: 'Warehouse', address: 'Periférico Norte km 4, Mérida',
      city: 'Mérida', state: 'Yucatán', postalCode: '97302',
      description: 'Recepción de 8 a 17 h', latitude: 21.03, longitude: -89.62, isActive: true,
    });
    request.flush(warehouse(9, { code: 'ALM-MID-02', name: 'Almacén Mérida Norte', description: 'Recepción de 8 a 17 h' }));
    fixture.detectChanges();

    const firstRow = (fixture.nativeElement as HTMLElement).querySelector('tbody tr');
    expect(firstRow?.textContent).toContain('ALM-MID-02');
    expect(firstRow?.classList).toContain('row--flash');
    expect(page['formOpen']()).toBe(false);
  });

  it('fills address, city, state, postal code and 8-decimal coordinates from the chosen Google suggestion', async () => {
    const places = TestBed.inject(PlacesAutocompleteService);
    vi.spyOn(places, 'resolve').mockResolvedValue({
      address: 'C. 60 502, Centro, 97000 Mérida, Yuc., México', city: 'Mérida', state: 'Yucatán', postalCode: '97000',
      latitude: 20.96737012, longitude: -89.59258635,
    });
    const fixture = render([]);
    const page = fixture.componentInstance;

    page.openCreate();
    await page['chooseSuggestion']({ id: 'p1', main: 'C. 60 502', secondary: 'Centro, Mérida' });

    expect(page['form'].getRawValue()).toMatchObject({
      address: 'C. 60 502, Centro, 97000 Mérida, Yuc., México', city: 'Mérida', state: 'Yucatán', postalCode: '97000',
      latitude: 20.96737012, longitude: -89.59258635,
    });
    expect(page['geoVerified']()).toBe(true);
    expect(page['suggestions']()).toEqual([]);
  });

  it('shows the duplicate-code error next to the code field', () => {
    const fixture = render([]);
    const page = fixture.componentInstance;

    page.openCreate();
    fixture.detectChanges(); // el modal ya está en pantalla cuando el usuario guarda
    page['form'].patchValue({ code: 'ALM-01', name: 'Almacén Centro', address: 'Calle 60 #500, Mérida' });
    page.save();

    http.expectOne(api).flush(
      { message: 'Ya existe un almacén o sucursal con esa clave.', errorCode: 'warehouse.duplicate_code' },
      { status: 409, statusText: 'Conflict' },
    );
    fixture.detectChanges();

    expect(page['formOpen']()).toBe(true);
    expect((fixture.nativeElement as HTMLElement).querySelector('.field-error')?.textContent).toContain('Ya existe');
  });

  it('shows the duplicate-prefix error next to the prefix field', () => {
    const fixture = render([]);
    const page = fixture.componentInstance;

    page.openCreate();
    fixture.detectChanges();
    page['form'].patchValue({ code: 'ALM-02', folioPrefix: 'MER', name: 'Almacén Norte', address: 'Calle 60 #500, Mérida' });
    page.save();

    http.expectOne(api).flush(
      { message: 'El prefijo MER ya lo usa otro almacén o sucursal.', errorCode: 'warehouse.duplicate_prefix' },
      { status: 409, statusText: 'Conflict' },
    );
    fixture.detectChanges();

    expect(page['form'].controls.folioPrefix.errors?.['server']).toContain('MER');
    expect(page['formOpen']()).toBe(true);
  });

  it('rejects prefixes that do not match the folio pattern before calling the API', () => {
    const fixture = render([]);
    const page = fixture.componentInstance;

    page.openCreate();
    page['form'].patchValue({ code: 'ALM-02', folioPrefix: '1ME', name: 'Almacén Norte', address: 'Calle 60 #500, Mérida' });
    page.save();

    http.expectNone(api);
    expect(page['fieldMessage']('folioPrefix')).toContain('2 a 5');
  });

  it('asks for both coordinates or none', () => {
    const fixture = render([]);
    const page = fixture.componentInstance;

    page.openCreate();
    page['form'].patchValue({ code: 'ALM-01', name: 'Almacén Centro', address: 'Calle 60 #500, Mérida', latitude: 20.9 });
    page.save();

    http.expectNone(api);
    expect(page['formError']()).toContain('latitud y longitud');
  });

  it('edits an existing warehouse in place', () => {
    const fixture = render([warehouse(1), warehouse(2)]);
    const page = fixture.componentInstance;

    page.openEdit(page['warehouses']()[1]);
    page['form'].patchValue({ name: 'Almacén Poniente' });
    page.save();

    const request = http.expectOne(`${api}/2`);
    expect(request.request.method).toBe('PUT');
    request.flush(warehouse(2, { name: 'Almacén Poniente' }));

    expect(page['warehouses']().map((item) => item.name)).toEqual(['Almacén 1', 'Almacén Poniente']);
  });
});
