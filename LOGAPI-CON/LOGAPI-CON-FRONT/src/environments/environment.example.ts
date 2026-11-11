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
 * - googleMapsApiKey: llave de NAVEGADOR restringida por referrer HTTP (localhost en desarrollo, el dominio
 *   del sitio en producción) con Maps JavaScript, Directions y Geocoding API. Nunca la llave del servidor.
 */
export const environment = {
  /** Versión del frontend: se adjunta a cada error de la bitácora técnica. */
  appVersion: '1.0.0',
  production: false,
  apiBaseUrl: 'http://localhost:5174/api',
  googleMapsApiKey: 'YOUR_GOOGLE_KEY',
};
