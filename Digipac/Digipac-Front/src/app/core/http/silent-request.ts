import { HttpContext, HttpContextToken } from '@angular/common/http';

/**
 * Peticiones de fondo (latido del reloj checador, renovación y cierre de sesión): no cuentan como actividad del
 * usuario ni muestran avisos de «Sin conexión» o «Error del servidor». Un 401 sí cierra la sesión.
 */
export const SILENT_REQUEST = new HttpContextToken<boolean>(() => false);

export const silentContext = (): HttpContext => new HttpContext().set(SILENT_REQUEST, true);
