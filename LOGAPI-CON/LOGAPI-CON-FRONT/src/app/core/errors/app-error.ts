import { HttpErrorResponse } from '@angular/common/http';

/**
 * Error normalizado de la API. El backend responde ProblemDetails (RFC 9457) con
 * `message`, `errorCode`, `traceId` (W3C, largo) y `correlationId` (folio corto que se dicta a soporte);
 * este tipo lo vuelve uniforme para la UI.
 */
export interface AppError {
  status: number;
  code: string;
  message: string;
  traceId: string | null;
  /** Folio legible para soporte; se busca tal cual en la bitácora del servidor. */
  correlationId: string | null;
  /** Ticket de IT que el servidor abrió solo para este error inesperado (p. ej. `TK-000123`). */
  incidentTicket: string | null;
  fieldErrors: Record<string, string[]>;
}

const FALLBACK_BY_STATUS: Record<number, string> = {
  0: 'No hay conexión con el servidor. Revisa tu red e inténtalo de nuevo.',
  400: 'Hay datos inválidos en la solicitud.',
  401: 'Tu sesión expiró. Inicia sesión de nuevo.',
  403: 'No tienes permiso para realizar esta acción.',
  404: 'No se encontró la información solicitada.',
  409: 'La información cambió mientras trabajabas. Recarga e inténtalo de nuevo.',
  413: 'El archivo es demasiado grande.',
  422: 'La operación no cumple una regla del proceso.',
  429: 'Demasiados intentos. Espera un momento e inténtalo de nuevo.',
  500: 'Ocurrió un error inesperado en el servidor.',
  502: 'Un servicio externo no respondió. Inténtalo más tarde.',
  503: 'El servicio no está disponible temporalmente.',
};

export function toAppError(error: unknown): AppError {
  if (!(error instanceof HttpErrorResponse)) {
    return {
      status: -1,
      code: 'client.unexpected',
      message: error instanceof Error ? error.message : 'Ocurrió un error inesperado.',
      traceId: null,
      correlationId: null,
      incidentTicket: null,
      fieldErrors: {},
    };
  }

  const body = (typeof error.error === 'object' && error.error !== null ? error.error : {}) as Record<string, unknown>;
  const fieldErrors = isFieldErrors(body['errors']) ? body['errors'] : {};
  const firstFieldError = Object.values(fieldErrors).flat()[0];

  const message =
    asText(body['message']) ??
    asText(body['detail']) ??
    firstFieldError ??
    asText(body['title']) ??
    (typeof error.error === 'string' && error.error.length < 300 ? error.error : null) ??
    FALLBACK_BY_STATUS[error.status] ??
    (error.status >= 500 ? FALLBACK_BY_STATUS[500] : 'No fue posible completar la operación.');

  return {
    status: error.status,
    code: asText(body['errorCode']) ?? `http.${error.status}`,
    message,
    traceId: asText(body['traceId']),
    correlationId: asText(body['correlationId']) ?? asText(error.headers?.get('X-Correlation-Id')),
    incidentTicket: asText(body['incidentTicket']),
    fieldErrors,
  };
}

/** Folio para mostrar: el corto si el servidor lo envía, si no el traceId completo. */
export function supportFolio(appError: AppError): string | null {
  return appError.correlationId ?? appError.traceId;
}

/** Mensaje listo para mostrar; agrega el folio de rastreo en errores de servidor. */
export function errorMessage(error: unknown): string {
  const appError = toAppError(error);
  const folio = supportFolio(appError);
  if (appError.status < 500 || !folio) return appError.message;
  return appError.incidentTicket
    ? `${appError.message} (folio: ${folio} · IT ya recibió el ticket ${appError.incidentTicket})`
    : `${appError.message} (folio: ${folio})`;
}

function asText(value: unknown): string | null {
  return typeof value === 'string' && value.trim().length > 0 ? value.trim() : null;
}

function isFieldErrors(value: unknown): value is Record<string, string[]> {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}
