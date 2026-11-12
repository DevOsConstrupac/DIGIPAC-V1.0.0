import { TestBed } from '@angular/core/testing';
import { HttpClient, HttpErrorResponse, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { READ_ONLY_ERROR_CODE, isAllowedForReadOnly, readOnlyInterceptor } from './read-only.interceptor';

const api = environment.apiBaseUrl;

function signInAs(role: string): void {
  sessionStorage.setItem('digipac_session', JSON.stringify({ username: 'usuario', role, expiresAtUtc: '2099-01-01T00:00:00Z' }));
}

describe('readOnlyInterceptor (Administración y Dirección: solo lectura)', () => {
  let http: HttpClient;
  let backend: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withInterceptors([readOnlyInterceptor])), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    backend.verify();
    sessionStorage.clear();
  });

  for (const role of ['Administrator', 'Direction']) {
    it(`${role}: bloquea POST/PUT/PATCH/DELETE operativos sin llegar a la API`, async () => {
      signInAs(role);

      for (const call of [
        http.post(`${api}/price-lists`, {}),
        http.put(`${api}/warehouses/1`, {}),
        http.patch(`${api}/Users/abc/status`, {}),
        http.delete(`${api}/materials/1`),
        http.post(`${api}/workflow/orders/1/actions/approve`, {}),
      ]) {
        const error = await firstValueFrom(call).catch((reason: HttpErrorResponse) => reason);
        expect(error).toBeInstanceOf(HttpErrorResponse);
        expect((error as HttpErrorResponse).status).toBe(403);
        expect((error as HttpErrorResponse).error.errorCode).toBe(READ_ONLY_ERROR_CODE);
      }

      backend.expectNone(() => true);
    });

    it(`${role}: consulta (GET) y usa sus avisos con normalidad`, async () => {
      signInAs(role);

      const reading = firstValueFrom(http.get(`${api}/inventory/stocks`));
      backend.expectOne(`${api}/inventory/stocks`).flush([]);
      await expect(reading).resolves.toEqual([]);

      const marking = firstValueFrom(http.post(`${api}/notifications/read-all`, {}));
      backend.expectOne(`${api}/notifications/read-all`).flush({ updated: 0 });
      await expect(marking).resolves.toEqual({ updated: 0 });
    });
  }

  it('IT y los roles operativos no se ven afectados', async () => {
    for (const role of ['IT', 'Sales', 'Warehouse']) {
      signInAs(role);
      const saving = firstValueFrom(http.post(`${api}/price-lists`, {}));
      backend.expectOne(`${api}/price-lists`).flush({ ok: true });
      await expect(saving).resolves.toEqual({ ok: true });
    }
  });
});

describe('isAllowedForReadOnly', () => {
  it('solo deja pasar la lista cerrada de mutaciones sin efecto operativo', () => {
    expect(isAllowedForReadOnly('GET', `${api}/purchases`)).toBe(true);
    expect(isAllowedForReadOnly('POST', `${api}/tickets`)).toBe(true);           // reportar un problema a IT
    expect(isAllowedForReadOnly('POST', `${api}/sales/availability`)).toBe(true);
    expect(isAllowedForReadOnly('POST', `${api}/Auth/login`)).toBe(true);
    expect(isAllowedForReadOnly('POST', `${api}/tickets/5/advance`)).toBe(false); // atender: solo IT
    expect(isAllowedForReadOnly('POST', `${api}/sales/orders`)).toBe(false);
    expect(isAllowedForReadOnly('POST', `${api}/purchases/3/receive`)).toBe(false);
  });
});
