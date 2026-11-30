import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { isReadOnlyRole } from '../security/access';
import { Auth } from '../services/auth';

/** Mismo código y mensaje que ReadOnlyRoleFilter en el backend. */
export const READ_ONLY_ERROR_CODE = 'auth.read_only_role';
export const READ_ONLY_MESSAGE =
  'Tu rol tiene visibilidad ejecutiva (solo lectura): puedes consultar y descargar reportes, pero no crear, editar ni eliminar registros.';

const MUTATIONS = new Set(['POST', 'PUT', 'PATCH', 'DELETE']);

/** Espejo de [AllowReadOnlyRoles] en la API. */
const ALLOWED_PATHS: readonly RegExp[] = [
  /^\/auth\//i,
  /^\/notifications(\/|$)/i,
  /^\/diagnostics\/errors$/i,
  /^\/tickets$/i,
  // Latido del reloj checador (actividad propia). /auth/refresh y /auth/logout ya entran por /auth/.
  /^\/time-clock\/heartbeat$/i,
  /^\/sales\/availability$/i,
  /^\/zones\/quote$/i,
  // Autorizar o rechazar líneas de crédito es función propia de Administración y Dirección.
  /^\/credit-lines\/\d+\/(approve|reject)$/i,
  // Crear y configurar sucursales: función de IT, Administración y Dirección (dueño).
  /^\/branches(\/\d+)?$/i,
  // Datos muestra de desarrollo: IT y Dirección (la API responde 404 fuera de Development).
  /^\/dev\/demo-data$/i,
];

export function isAllowedForReadOnly(method: string, url: string): boolean {
  if (!MUTATIONS.has(method.toUpperCase())) {
    return true;
  }

  const path = url.startsWith(environment.apiBaseUrl) ? url.slice(environment.apiBaseUrl.length).split('?')[0] : url;
  return ALLOWED_PATHS.some((pattern) => pattern.test(path));
}

/** Segunda línea de defensa (la primera es la API): la petición no sale del navegador. */
export const readOnlyInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith(environment.apiBaseUrl) || !isReadOnlyRole(inject(Auth).getRole())) {
    return next(request);
  }

  if (isAllowedForReadOnly(request.method, request.url)) {
    return next(request);
  }

  return throwError(() => new HttpErrorResponse({
    status: 403,
    statusText: 'Forbidden',
    url: request.url,
    error: { status: 403, title: 'Acceso de solo lectura', errorCode: READ_ONLY_ERROR_CODE, message: READ_ONLY_MESSAGE },
  }));
};
