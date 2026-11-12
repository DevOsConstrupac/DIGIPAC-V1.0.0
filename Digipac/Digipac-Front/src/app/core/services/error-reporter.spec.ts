import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideToastr } from 'ngx-toastr';
import { environment } from '../../../environments/environment';
import { GlobalErrorHandler } from '../errors/global-error-handler';
import { ErrorReporter, errorLocation } from './error-reporter';
import { ToastService } from './toast';

const url = `${environment.apiBaseUrl}/diagnostics/errors`;

describe('ErrorReporter y GlobalErrorHandler', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideToastr(), GlobalErrorHandler],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('derives the location from the first own stack frame and the route', () => {
    const stack = 'TypeError: x\n    at totals (sales-dashboard-page.ts:80:26)\n    at main.js:1:1';
    expect(errorLocation(stack, '/sales-dashboard')).toBe('sales-dashboard-page.ts:80 (/sales-dashboard)');
    expect(errorLocation(null, '/it')).toBe('aplicación (/it)');
  });

  it('sends version, location and stack, and groups repetitions for a minute', () => {
    const reporter = TestBed.inject(ErrorReporter);
    const report = { source: 'Ui' as const, location: 'x.ts:1 (/)', message: 'boom', stackTrace: 'at x.ts:1' };

    expect(reporter.report(report, 1_000)).toBe(true);
    const request = http.expectOne(url);
    expect(request.request.body.appVersion).toBe(environment.appVersion);
    expect(request.request.body.stackTrace).toBe('at x.ts:1');
    request.flush(null, { status: 202, statusText: 'Accepted' });

    expect(reporter.report(report, 30_000)).toBe(false); // misma huella dentro del minuto
    http.expectNone(url);

    expect(reporter.report(report, 62_000)).toBe(true); // pasó el minuto: se vuelve a registrar
    http.expectOne(url).flush(null, { status: 202, statusText: 'Accepted' });
  });

  it('caps the reports at 20 per minute so a render loop cannot flood the log', () => {
    const reporter = TestBed.inject(ErrorReporter);
    for (let i = 0; i < 30; i++) {
      reporter.report({ source: 'Ui', location: `archivo-${String.fromCharCode(97 + i)}.ts`, message: `error ${String.fromCharCode(97 + i)}` }, 5_000);
    }
    expect(http.match(url).length).toBe(20);
  });

  it('shows a single toast when the same template error repeats on every render', () => {
    const handler = TestBed.inject(GlobalErrorHandler);
    const toasts = TestBed.inject(ToastService);
    const toast = vi.spyOn(toasts, 'error');
    const consoleError = vi.spyOn(console, 'error').mockImplementation(() => undefined);

    const error = new TypeError("Cannot read properties of undefined (reading 'reduce')");
    for (let i = 0; i < 87; i++) {
      handler.handleError(error);
    }

    expect(toast).toHaveBeenCalledTimes(1);
    expect(String(toast.mock.calls[0][0])).toContain('folio');
    http.match(url).forEach((request) => request.flush(null, { status: 202, statusText: 'Accepted' }));
    consoleError.mockRestore();
  });

  it('ignores known browser noise', () => {
    const handler = TestBed.inject(GlobalErrorHandler);
    const toast = vi.spyOn(TestBed.inject(ToastService), 'error');
    const consoleError = vi.spyOn(console, 'error').mockImplementation(() => undefined);

    handler.handleError(new Error('ResizeObserver loop completed with undelivered notifications.'));

    expect(toast).not.toHaveBeenCalled();
    http.expectNone(url);
    consoleError.mockRestore();
  });
});
