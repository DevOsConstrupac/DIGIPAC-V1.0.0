/**
 * PLANTILLA sin secretos. Git ignora los archivos reales; para preparar un equipo nuevo:
 *
 *   cp src/environments/environment.example.ts src/environments/environment.ts       # desarrollo
 *   cp src/environments/environment.example.ts src/environments/environment.prod.ts  # producción
 *
 * y reemplaza los valores YOUR_*. angular.json sustituye environment.ts por environment.prod.ts
 * en `ng build --configuration production` (fileReplacements).
 *
 * - apiBaseUrl: desarrollo 'http://localhost:5174/api'; producción la URL HTTPS pública de la API.
 * - signalRHubUrl: Hub de notificaciones. Desarrollo 'http://localhost:5174/hubs/notifications';
 *   producción detrás de Nginx '/hubs/notifications' (relativo al origen del sitio) o la URL absoluta
 *   del Hub si la API vive en otro dominio.
 * - googleMapsApiKey: llave de NAVEGADOR restringida por referrer HTTP (localhost en desarrollo, el dominio
 *   del sitio en producción) con Maps JavaScript, Directions y Geocoding API. Nunca la llave del servidor.
 */
export const environment = {
  appVersion: '1.2.0-beta',
  production: false,
  apiBaseUrl: 'http://localhost:5174/api',
  signalRHubUrl: 'http://localhost:5174/hubs/notifications',
  googleMapsApiKey: 'YOUR_GOOGLE_KEY',
};
