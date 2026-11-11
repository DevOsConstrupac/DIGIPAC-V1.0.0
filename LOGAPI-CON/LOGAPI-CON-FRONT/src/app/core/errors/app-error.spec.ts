import { HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { errorMessage, supportFolio, toAppError } from './app-error';

describe('app-error', () => {
  const traceId = '00-568c85a0a1b2c3d4e5f60718293a4b5c-0123456789abcdef-00';

  it('reads traceId and the short correlationId from ProblemDetails', () => {
    const error = new HttpErrorResponse({
      status: 500,
      error: { message: 'Ocurrió un error inesperado.', errorCode: 'server.unexpected', traceId, correlationId: '568c85a0a1b2c3d4e5f60718293a4b5c' },
    });

    const appError = toAppError(error);
    expect(appError.code).toBe('server.unexpected');
    expect(appError.traceId).toBe(traceId);
    expect(appError.correlationId).toBe('568c85a0a1b2c3d4e5f60718293a4b5c');
    expect(errorMessage(error)).toBe('Ocurrió un error inesperado. (folio: 568c85a0a1b2c3d4e5f60718293a4b5c)');
  });

  it('falls back to the X-Correlation-Id header and then to the traceId', () => {
    const withHeader = toAppError(new HttpErrorResponse({
      status: 503,
      error: { traceId },
      headers: new HttpHeaders({ 'X-Correlation-Id': 'abc123' }),
    }));
    expect(supportFolio(withHeader)).toBe('abc123');

    const onlyTrace = toAppError(new HttpErrorResponse({ status: 500, error: { traceId } }));
    expect(supportFolio(onlyTrace)).toBe(traceId);
  });

  it('does not append the folio to business (4xx) errors', () => {
    const error = new HttpErrorResponse({ status: 422, error: { message: 'Regla no cumplida', correlationId: 'abc' } });
    expect(errorMessage(error)).toBe('Regla no cumplida');
  });

  it('reports the IT ticket the server opened automatically for an unexpected error', () => {
    const error = new HttpErrorResponse({
      status: 500,
      error: { message: 'Ocurrió un error inesperado.', correlationId: '162ca6dd9c4d621a7ba5dc7e88464f4c', incidentTicket: 'TK-000123' },
    });

    expect(toAppError(error).incidentTicket).toBe('TK-000123');
    expect(errorMessage(error)).toBe(
      'Ocurrió un error inesperado. (folio: 162ca6dd9c4d621a7ba5dc7e88464f4c · IT ya recibió el ticket TK-000123)',
    );
  });
});
