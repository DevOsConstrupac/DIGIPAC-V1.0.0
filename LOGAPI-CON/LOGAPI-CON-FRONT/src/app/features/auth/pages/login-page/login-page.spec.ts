import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { environment } from '../../../../../environments/environment';
import { LoginPage } from './login-page';

const api = environment.apiBaseUrl;

describe('LoginPage · consulta pública de pedidos', () => {
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [LoginPage],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('requires the phone and the folio before calling the API', () => {
    const page = TestBed.createComponent(LoginPage).componentInstance;
    page.openClientLogin();

    page.clientOrderNumberInput = '15';
    page.clientOrder();
    expect(page.errorMessage).toContain('celular');

    page.clientPhoneInput = '999 123 4567';
    page.clientOrderNumberInput = '';
    page.clientOrder();
    expect(page.errorMessage).toContain('pedido');
    http.expectNone(`${api}/public/orders/lookup`);
  });

  it('looks up the order anonymously with phone + folio and opens the status card', async () => {
    const fixture = TestBed.createComponent(LoginPage);
    const page = fixture.componentInstance;
    page.openClientLogin();
    page.clientPhoneInput = '999 123 4567';
    page.clientOrderNumberInput = 'VENTA-000015';
    page.clientOrder();

    const request = http.expectOne(`${api}/public/orders/lookup`);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ phone: '999 123 4567', folio: 'VENTA-000015' });
    request.flush({
      id: 15, folio: 'VENTA-000015', customer: 'Constructora', deliveryAddress: 'Calle 60', weight: 100, status: 8,
      createdAt: '2026-11-08T10:00:00', scheduledDate: null, total: 580, balanceDue: 264, paymentStatus: 'Partial',
      items: [{ description: 'Cemento gris', quantity: 5, unitOfMeasure: 'BULTO' }],
    });
    await fixture.whenStable();

    expect(page.showClientCard).toBe(true);
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('VENTA-000015');
    expect(text).toContain('Cemento gris');
    expect(text).toContain('Pago parcial');
  });

  it('shows the generic not-found message from the API', () => {
    const page = TestBed.createComponent(LoginPage).componentInstance;
    page.openClientLogin();
    page.clientPhoneInput = '9991234567';
    page.clientOrderNumberInput = '99';
    page.clientOrder();

    http.expectOne(`${api}/public/orders/lookup`).flush(
      { message: 'No encontramos un pedido con ese celular y folio. Verifica los datos.' },
      { status: 404, statusText: 'Not Found' },
    );
    expect(page.errorMessage).toContain('No encontramos un pedido');
  });

  it('paints the wrong-credentials message as soon as the API answers (zoneless)', async () => {
    const fixture = TestBed.createComponent(LoginPage);
    const page = fixture.componentInstance;
    page.openLogin();
    await fixture.whenStable();

    page.username = 'vendedor';
    page.password = 'incorrecta';
    page.login();
    http.expectOne(`${api}/Auth/login`).flush({ message: 'Credenciales inválidas' }, { status: 401, statusText: 'Unauthorized' });
    await fixture.whenStable();

    const alert = (fixture.nativeElement as HTMLElement).querySelector('.form-error');
    expect(alert?.textContent).toContain('Usuario o contraseña incorrectos.');
    expect(page.isLoading).toBe(false);
  });
});

