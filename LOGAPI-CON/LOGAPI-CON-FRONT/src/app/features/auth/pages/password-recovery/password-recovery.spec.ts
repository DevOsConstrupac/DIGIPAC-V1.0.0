import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../../../../environments/environment';
import { ForgotPasswordPage } from './forgot-password-page';
import { ResetPasswordPage, passwordRules, readResetToken } from './reset-password-page';

const api = `${environment.apiBaseUrl}/Auth/password-reset`;
const TOKEN = 'k2V7qkqk3ZbO0d9p6mFh1X4c8LrT5sWnYa2QeJuGvBo';

describe('Recuperación de contraseña', () => {
  let http: HttpTestingController;

  function setup(fragment: string | null = null) {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]), provideHttpClient(), provideHttpClientTesting(), provideToastr(),
        { provide: ActivatedRoute, useValue: { snapshot: { fragment } } },
      ],
    });
    http = TestBed.inject(HttpTestingController);
  }

  afterEach(() => http?.verify());

  it('reads the token only from the URL fragment', () => {
    expect(readResetToken(`token=${TOKEN}`)).toBe(TOKEN);
    expect(readResetToken('token=corto')).toBeNull();
    expect(readResetToken(null)).toBeNull();
  });

  it('mirrors the backend password rules', () => {
    expect(passwordRules('NuevaClave-2026x', 'NuevaClave-2026x', 'ventas01').every((rule) => rule.ok)).toBe(true);
    expect(passwordRules('corta1', 'corta1', null)[0].ok).toBe(false);
    expect(passwordRules('SoloLetrasLargas', 'SoloLetrasLargas', null)[1].ok).toBe(false);
    expect(passwordRules('ventas01-clave-2026', 'ventas01-clave-2026', 'ventas01')[2].ok).toBe(false);
    expect(passwordRules('NuevaClave-2026x', 'Distinta-2026x', null)[3].ok).toBe(false);
  });

  it('requests instructions and shows the same neutral message for any account', async () => {
    setup();
    const fixture = TestBed.createComponent(ForgotPasswordPage);
    await fixture.whenStable();
    const host = fixture.nativeElement as HTMLElement;

    fixture.componentInstance.identifier = '  ventas01 ';
    fixture.componentInstance.submit();
    const request = http.expectOne(`${api}/request`);
    expect(request.request.body).toEqual({ identifier: 'ventas01' });
    request.flush({ message: 'Si la cuenta existe y está activa, te enviamos un correo.' }, { status: 202, statusText: 'Accepted' });
    await fixture.whenStable();

    expect(host.querySelector('[role="status"]')?.textContent).toContain('Si la cuenta existe');
    expect(host.querySelector('form')).toBeNull();
  });

  it('validates the link, enforces the rules and resets the password', async () => {
    setup(`token=${TOKEN}`);
    const fixture = TestBed.createComponent(ResetPasswordPage);
    fixture.detectChanges();
    http.expectOne(`${api}/validate`).flush({ username: 'ventas01', expiresAtUtc: '2026-11-09T19:00:00Z' });
    await fixture.whenStable();
    const page = fixture.componentInstance;
    const host = fixture.nativeElement as HTMLElement;

    expect(host.textContent).toContain('ventas01');
    const submit = () => host.querySelector('button[type="submit"]') as HTMLButtonElement;
    expect(submit().disabled).toBe(true);

    page.password.set('NuevaClave-2026x');
    page.confirm.set('NuevaClave-2026x');
    await fixture.whenStable();
    expect(submit().disabled).toBe(false);

    page.submit();
    const confirm = http.expectOne(`${api}/confirm`);
    expect(confirm.request.body).toEqual({ token: TOKEN, newPassword: 'NuevaClave-2026x' });
    confirm.flush(null, { status: 204, statusText: 'No Content' });
    await fixture.whenStable();

    expect(page.state()).toBe('done');
    expect(host.querySelector('a[href="/login"]')).not.toBeNull();
  });

  it('shows a clear message when the link expired or was used', async () => {
    setup(`token=${TOKEN}`);
    const fixture = TestBed.createComponent(ResetPasswordPage);
    fixture.detectChanges();
    http.expectOne(`${api}/validate`).flush(
      { status: 400, errorCode: 'auth.reset_invalid_token', detail: 'El enlace no es válido, ya se usó o venció.' },
      { status: 400, statusText: 'Bad Request' },
    );
    await fixture.whenStable();

    expect(fixture.componentInstance.state()).toBe('invalid');
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('ya se usó o venció');
    expect((fixture.nativeElement as HTMLElement).querySelector('a[href="/forgot-password"]')).not.toBeNull();
  });
});
