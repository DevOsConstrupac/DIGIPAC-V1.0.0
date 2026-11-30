import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../environments/environment';
import { isAllowedForReadOnly } from '../core/interceptors/read-only.interceptor';
import { PendingRouteOrder, RoutePlan, routeOptimizationLabels } from '../core/models/routes.model';
import { Auth } from '../core/services/auth';
import { GoogleMapsLoader } from '../core/services/google-maps-loader';
import { applyPickedLocation, branchProblem } from '../features/branches/branches-page';
import { EmailDiagnostics, emailVerdict } from '../features/it/it-tools-panel';
import { RoutesPage, routeWaypoints } from '../features/routes/pages/routes-page/routes-page';
import { coordinateProblem, usablePoint } from './geo-sanity';
import { isGeocoderDenied, mergeGeocoderResults, toPickedLocation } from './location-picker/location-picker';
import { spreadOverlappingPins } from './map-pins';

const api = environment.apiBaseUrl;

describe('Coordenadas para el mapa', () => {
  it('descarta (0,0), puntos fuera de la península y el centro por defecto del mapa', () => {
    expect(usablePoint(21.0254, -89.6073)).toEqual({ lat: 21.0254, lng: -89.6073 });
    expect(usablePoint('21.0254', '-89.6073')).toEqual({ lat: 21.0254, lng: -89.6073 });
    expect(usablePoint(0, 0)).toBeNull();
    expect(usablePoint(null, -89.6)).toBeNull();
    expect(coordinateProblem(0, 0)).toBe('coordenadas (0,0)');
    expect(coordinateProblem(19.4326, -99.1332)).toContain('fuera de la península');
    expect(coordinateProblem(20.9674, -89.5926)).toContain('punto por defecto');
    expect(coordinateProblem(20.96705, -89.62375)).toContain('punto por defecto');
  });

  it('separa los pines con la misma dirección para que ninguno quede oculto', () => {
    const same = { lat: 21.0254, lng: -89.6073 };
    const placed = spreadOverlappingPins([same, same, same, null]);
    expect(placed[3]).toBeNull();
    const keys = new Set(placed.filter(Boolean).map((p) => `${p!.lat.toFixed(6)},${p!.lng.toFixed(6)}`));
    expect(keys.size).toBe(3);
  });
});

function plan(overrides: Partial<RoutePlan> = {}): RoutePlan {
  return {
    loadId: 7, vehicleId: 1, vehicleName: 'Torton Demo Norte', vehicleCapacity: 8000, totalWeight: 2668, remainingCapacity: 5332,
    distance: 21.4, duration: 48, polyline: '', mapDiagnostic: null, optimizationMethod: 'Google optimizeWaypointOrder', optimizationNote: null,
    originAddress: 'Periférico Norte km 10, Mérida', originLatitude: 21.0431, originLongitude: -89.6324,
    returnWarehouseId: 3, returnName: 'Matriz', returnAddress: 'Periférico Norte km 10, Mérida', returnLatitude: 21.0431, returnLongitude: -89.6324,
    zone: 'N', zoneName: 'Norte',
    stops: [
      { sequence: 2, orderId: 12, customer: 'Altabrisa', deliveryAddress: 'Calle 7 #401, Altabrisa', weight: 667, latitude: 21.0217, longitude: -89.5843 },
      { sequence: 1, orderId: 11, customer: 'Montes de Amé', deliveryAddress: 'Calle 21 #105, Montes de Amé', weight: 667, latitude: 0, longitude: 0 },
      { sequence: 3, orderId: 13, customer: 'Temozón', deliveryAddress: 'Calle 11 #250, Temozón Norte', weight: 667, latitude: 21.064, longitude: -89.597 },
    ],
    ...overrides,
  };
}

describe('Ruteo', () => {
  it('traza almacén de salida → paradas en secuencia → almacén de retorno, ubicando por dirección las coordenadas inválidas', () => {
    const { origin, stops, destination } = routeWaypoints(plan());
    expect(origin).toEqual({ lat: 21.0431, lng: -89.6324 });
    expect(stops).toEqual([
      'Calle 21 #105, Montes de Amé, Mérida, Yucatán, México', // (0,0) → dirección
      { lat: 21.0217, lng: -89.5843 },
      { lat: 21.064, lng: -89.597 },
    ]);
    expect(destination).toEqual(origin);

    // Retorno a otro almacén: la ruta del navegador ya no regresa al de salida.
    const other = routeWaypoints(plan({ returnLatitude: 20.98, returnLongitude: -89.7, returnAddress: 'Caucel' }));
    expect(other.destination).toEqual({ lat: 20.98, lng: -89.7 });
    // Almacén con centro por defecto: se usa su dirección.
    expect(routeWaypoints(plan({ originLatitude: 20.9674, originLongitude: -89.5926 })).origin).toBe('Periférico Norte km 10, Mérida, Mérida, Yucatán, México');
  });

  it('muestra en español el método «Google optimizeWaypointOrder»', () => {
    expect(routeOptimizationLabels['Google optimizeWaypointOrder']).toContain('optimizeWaypointOrder');
  });

  describe('lista de pendientes por zona', () => {
    let http: HttpTestingController;
    const pending = (id: number, zone: string, problem: string | null = null): PendingRouteOrder => ({
      id, externalFolio: `VENTA-${id}`, customer: `Cliente ${id}`, deliveryAddress: `Calle ${id}`, sector: zone, weight: 667, isPriority: false,
      priorityLevel: 3, scheduledDate: null, latitude: 21, longitude: -89.6, zone, zoneName: zone === 'N' ? 'Norte' : 'Sur',
      coordinateProblem: problem, salesWarehouseId: 1,
    });

    beforeEach(async () => {
      await TestBed.configureTestingModule({
        imports: [RoutesPage],
        providers: [
          provideRouter([]), provideHttpClient(), provideHttpClientTesting(), provideToastr(),
          { provide: Auth, useValue: { getRole: () => 'Logistics' } },
          { provide: GoogleMapsLoader, useValue: { load: () => Promise.reject(new Error('sin mapas en pruebas')) } },
        ],
      }).compileComponents();
      http = TestBed.inject(HttpTestingController);
    });

    it('filtra por zona, no mezcla zonas al elegir y avisa de coordenadas inválidas', async () => {
      const fixture = TestBed.createComponent(RoutesPage);
      fixture.detectChanges();
      await fixture.whenStable();
      const consolidated = { ...pending(1, 'N'), consolidationId: 4, consolidationFolio: 'MTZ-CON-000004' };
      http.expectOne((req) => req.url === `${api}/Route/pending`).flush([consolidated, pending(2, 'N', 'coordenadas (0,0)'), pending(3, 'S')]);
      fixture.detectChanges();
      const page = fixture.componentInstance;
      const element = fixture.nativeElement as HTMLElement;

      expect(page.zoneCount('N')).toBe(2);
      expect(element.querySelector('.coord-warning')?.textContent).toContain('coordenadas (0,0)');
      expect(element.querySelector('.consolidated')?.textContent).toContain('MTZ-CON-000004');
      page.toggle(3);
      page.setZone('N');
      expect(page.selectedIds.has(3)).toBe(false); // el pedido del sur se desmarca
      page.toggleAllVisible();
      expect([...page.selectedIds].sort()).toEqual([1, 2]);
      expect([...page.selectedList].sort()).toEqual([1, 2]); // lo que recibe el panel de consolidación
      expect(page.visiblePending.map((order) => order.id)).toEqual([1, 2]);
      expect(page.selectedWeight).toBe(1334);
      fixture.detectChanges();
      // El panel de consolidación carga los consolidados del día (y recarga al cambiar de zona).
      for (const request of http.match((req) => req.url === `${api}/logistics/consolidations`)) request.flush([]);
      // El panel de rutas extraordinarias carga las del día.
      const extraordinary = http.match((req) => req.url === `${api}/logistics/extraordinary-routes`);
      expect(extraordinary.length).toBeGreaterThan(0);
      for (const request of extraordinary) request.flush([]);
      // Y el de incidencias, las abiertas.
      for (const request of http.match((req) => req.url === `${api}/logistics/incidents`)) request.flush([]);
      http.verify();
    });
  });
});

describe('Sucursales: ubicación en el mapa', () => {
  it('guarda la ubicación del pin a 8 decimales con la dirección de la geocodificación inversa', () => {
    const picked = toPickedLocation(21.0254321987, -89.6073123456, {
      formatted_address: 'C. 37 301, Montebello, 97113 Mérida, Yuc., México',
      address_components: [
        { long_name: '97113', short_name: '97113', types: ['postal_code'] },
        { long_name: 'Mérida', short_name: 'Mérida', types: ['locality', 'political'] },
        { long_name: 'Yucatán', short_name: 'Yuc.', types: ['administrative_area_level_1', 'political'] },
      ],
    });
    expect(picked).toEqual({
      latitude: 21.0254322, longitude: -89.60731235, address: 'C. 37 301, Montebello, 97113 Mérida, Yuc., México',
      city: 'Mérida', state: 'Yucatán', postalCode: '97113', street: null, neighborhood: null, country: null,
    });
    expect(toPickedLocation(21.03, -89.6, null).address).toBeNull(); // sin dirección: se escribe a mano
  });

  it('autocompleta calle, colonia, CP, ciudad, estado y país combinando los resultados de Google', () => {
    const merged = mergeGeocoderResults([
      { types: ['plus_code'], formatted_address: '2C9R+5Q Mérida, Yuc.', address_components: [{ long_name: '2C9R+5Q', short_name: '2C9R+5Q', types: ['plus_code'] }] },
      {
        types: ['street_address'], formatted_address: 'C. 37 301, Montebello, Mérida, Yuc., México',
        address_components: [
          { long_name: '301', short_name: '301', types: ['street_number'] },
          { long_name: 'Calle 37', short_name: 'C. 37', types: ['route'] },
          { long_name: 'Montebello', short_name: 'Montebello', types: ['sublocality_level_1', 'sublocality', 'political'] },
          { long_name: 'Mérida', short_name: 'Mérida', types: ['locality', 'political'] },
        ],
      },
      {
        types: ['postal_code'], formatted_address: '97113 Mérida, Yuc., México',
        address_components: [
          { long_name: '97113', short_name: '97113', types: ['postal_code'] },
          { long_name: 'Yucatán', short_name: 'Yuc.', types: ['administrative_area_level_1', 'political'] },
          { long_name: 'México', short_name: 'MX', types: ['country', 'political'] },
        ],
      },
    ]);

    const picked = toPickedLocation(21.0254, -89.6073, merged);
    expect(picked.address).toBe('C. 37 301, Montebello, Mérida, Yuc., México'); // no el plus code
    expect(picked).toMatchObject({
      street: 'Calle 37 301', neighborhood: 'Montebello', postalCode: '97113', city: 'Mérida', state: 'Yucatán', country: 'México',
    });
    expect(mergeGeocoderResults([])).toBeNull();
    expect(isGeocoderDenied(new Error('GEOCODER_GEOCODE: REQUEST_DENIED: The webpage is not allowed to use the geocoder.'))).toBe(true);
    expect(isGeocoderDenied({ code: 'ZERO_RESULTS' })).toBe(false);
  });

  it('al mover el pin reemplaza toda la dirección y no conserva datos del punto anterior', () => {
    const form = {
      code: 'MTB', name: 'Montebello', address: 'Calle vieja 1', city: 'Progreso', state: 'Yucatán', postalCode: '97320',
      latitude: 21.28, longitude: -89.66, invoiceSerie: 'MTB', mainWarehouseId: null, createMainWarehouse: true, isActive: true,
    };
    const moved = applyPickedLocation(form, {
      latitude: 20.97, longitude: -89.62, address: 'C. 60 500, Centro, Mérida, Yuc., México',
      city: 'Mérida', state: 'Yucatán', postalCode: null, street: 'Calle 60 500', neighborhood: 'Centro', country: 'México',
    });
    expect(moved).toMatchObject({ address: 'C. 60 500, Centro, Mérida, Yuc., México', city: 'Mérida', postalCode: null, latitude: 20.97 });

    const noAddress = applyPickedLocation(form, {
      latitude: 20.5, longitude: -89.1, address: null, city: null, state: null, postalCode: null, street: null, neighborhood: null, country: null,
    });
    expect(noAddress).toMatchObject({ address: 'Calle vieja 1', city: 'Progreso', postalCode: '97320', latitude: 20.5, longitude: -89.1 });
  });

  it('no deja guardar una sucursal con (0,0) o con el centro por defecto del mapa', () => {
    const base = { code: 'MTB', name: 'Montebello', address: 'Calle 37 #301', city: null, state: null, postalCode: null,
      latitude: 21.0254, longitude: -89.6073, invoiceSerie: 'MTB', mainWarehouseId: null, createMainWarehouse: true, isActive: true };
    expect(branchProblem(base)).toBeNull();
    expect(branchProblem({ ...base, latitude: 0, longitude: 0 })).toContain('(0,0)');
    expect(branchProblem({ ...base, latitude: 20.9674, longitude: -89.5926 })).toContain('punto por defecto');
  });
});

describe('IT: correo y datos muestra', () => {
  const diagnostics = (overrides: Partial<EmailDiagnostics>): EmailDiagnostics => ({
    mode: 'smtp', deliveryMode: '', host: 'smtp.gmail.com', port: 587, enableSsl: true, user: 'v***@gmail.com', hasPassword: true,
    from: 'v***@gmail.com', pickupDirectory: null, canSendReal: true, problems: [], hints: [], ...overrides,
  });

  it('resume si el correo sale de verdad, se queda en .eml o se canaliza a IT', () => {
    expect(emailVerdict(diagnostics({}))).toEqual({ tone: 'ok', text: 'Envío real por smtp.gmail.com:587.' });
    expect(emailVerdict(diagnostics({ canSendReal: false })).tone).toBe('error');
    expect(emailVerdict(diagnostics({ mode: 'pickup', host: null })).text).toContain('.eml');
    expect(emailVerdict(diagnostics({ mode: 'none', host: null })).text).toContain('ticket a IT');
  });

  it('Dirección (solo lectura) puede cargar los datos muestra y nada más de /dev', () => {
    expect(isAllowedForReadOnly('POST', `${api}/dev/demo-data`)).toBe(true);
    expect(isAllowedForReadOnly('POST', `${api}/dev/otra-cosa`)).toBe(false);
    expect(isAllowedForReadOnly('POST', `${api}/diagnostics/email/test`)).toBe(false);
  });
});
