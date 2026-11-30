import { HttpErrorResponse } from '@angular/common/http';

export interface AppError {
  status: number;
  code: string;
  message: string;
  traceId: string | null;
  correlationId: string | null;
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
  const rawFieldErrors = isFieldErrors(body['errors']) ? body['errors'] : {};
  const fieldErrors = Object.fromEntries(
    Object.entries(rawFieldErrors).map(([field, messages]) => [field, messages.map(cleanValidationMessage)]),
  );
  const firstFieldError = Object.values(fieldErrors).flat()[0];
  const serverMessage = asText(body['message']);

  const message =
    (serverMessage ? cleanValidationMessage(serverMessage) : null) ??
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

const FIELD_LABELS: Readonly<Record<string, string>> = {
  quantity: 'Cantidad', unitprice: 'Precio unitario', discountamount: 'Descuento', amounttendered: 'Efectivo recibido',
  downpayment: 'Anticipo', amount: 'Importe', weight: 'Peso', materialid: 'Material', warehouseid: 'Almacén',
  customerid: 'Cliente', supplierid: 'Proveedor', requestedamount: 'Monto a financiar', declaredmonthlyincome: 'Ingreso mensual',
  countedcash: 'Efectivo contado', creditlimit: 'Límite de crédito', creditdays: 'Días de crédito', validdays: 'Vigencia',
};

const HUGE_LIMIT = /^9{9,}(\.0+)?$/;

function fieldLabel(raw: string): string {
  const name = raw.replace(/^\$\.?/, '').split(/[.[\]]/).filter(Boolean).pop() ?? raw;
  return FIELD_LABELS[name.toLowerCase()] ?? name;
}

/**
 * Los mensajes por omisión de ASP.NET llegan en inglés y con nombres técnicos
 * («The field Quantity must be between 0.001 and 999999999999.»). Se traducen a un texto limpio para el vendedor.
 */
export function cleanValidationMessage(text: string): string {
  const between = /^The field (.+?) must be between (\S+) and (\S+?)\.?$/.exec(text);
  if (between) {
    const [, field, min, max] = between;
    const label = fieldLabel(field);
    if (HUGE_LIMIT.test(max)) return Number(min) <= 0 ? `${label} no puede ser negativo.` : `${label} debe ser mayor o igual a ${min}.`;
    return `${label} debe estar entre ${min} y ${max}.`;
  }
  const required = /^The (.+?) field is required\.?$/.exec(text);
  if (required) {
    return required[1] === 'request' ? 'La solicitud está vacía o tiene un formato inválido.' : `${fieldLabel(required[1])} es obligatorio.`;
  }
  const conversion = /could not be converted to .+?\. Path: (\$[^ |]*)/.exec(text);
  if (conversion) return `El valor de «${fieldLabel(conversion[1])}» no es válido.`;
  return text;
}

export function supportFolio(appError: AppError): string | null {
  return appError.correlationId ?? appError.traceId;
}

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
