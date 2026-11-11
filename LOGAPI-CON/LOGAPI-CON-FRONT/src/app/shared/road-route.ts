/// <reference types="google.maps" />

/**
 * Trazado robusto de rutas por calles con el DirectionsService del navegador.
 *
 * Por qué existe: una sola petición con todas las paradas fallaba completa (y el mapa caía a línea recta) si
 * - la ruta tenía más de 25 puntos intermedios (límite de la API; antes se descartaban en silencio),
 * - una sola dirección no se podía geocodificar o no tenía acceso por calle (NOT_FOUND / ZERO_RESULTS),
 * - Google respondía OVER_QUERY_LIMIT por ráfagas de peticiones simultáneas.
 *
 * Estrategia:
 * 1. Geocodifica (con caché) las paradas que solo traen dirección; las que no se resuelven se omiten y se reportan.
 * 2. Divide el recorrido en tramos de hasta 25 puntos (origen + 23 intermedios + destino) que comparten extremos.
 * 3. Cada tramo se pide con reintentos y espera progresiva ante límites de cuota.
 * 4. Si un tramo falla, se repite parada por parada: solo el segmento sin camino queda punteado, nunca toda la ruta.
 */
export type RoutePoint = google.maps.LatLngLiteral | string;

export interface RoadSegment {
  path: google.maps.LatLngLiteral[];
  /** true = trayectoria real por calles; false = unión directa entre dos paradas sin camino conocido. */
  byRoad: boolean;
}

export interface RoadTrace {
  segments: RoadSegment[];
  /** Trayectoria completa (por calles y directa) en orden de recorrido. */
  path: google.maps.LatLngLiteral[];
  totalLegs: number;
  straightLegs: number;
  /** Puntos que no pudieron ubicarse en el mapa (se omitieron del trazo). */
  unresolved: number;
  /** La clave no tiene habilitada la Directions API (REQUEST_DENIED): ningún tramo puede ir por calles. */
  denied: boolean;
  /** Distancia y tiempo según Google, solo de los tramos por calles (los directos no tienen dato real). */
  distanceMeters: number;
  durationSeconds: number;
}

/** Puntos por petición: origen + 23 intermedios + destino (margen bajo el máximo de 25 intermedios). */
export const MAX_POINTS_PER_REQUEST = 25;
const RETRYABLE = new Set(['OVER_QUERY_LIMIT', 'UNKNOWN_ERROR']);
const MAX_RETRIES = 3;

const geocodeCache = new Map<string, google.maps.LatLngLiteral | null>();
const traceCache = new Map<string, RoadTrace>();
const TRACE_CACHE_LIMIT = 60;

const sleep = (ms: number) => new Promise<void>((resolve) => setTimeout(resolve, ms));

function statusOf(error: unknown): string {
  const code = (error as { code?: unknown } | null)?.code;
  return typeof code === 'string' ? code : 'UNKNOWN_ERROR';
}

/** Agrega «México» a direcciones que no lo traen para que el geocodificador no elija otro país. */
export function withCountry(address: string): string {
  const value = address.trim();
  return /méxico|mexico/i.test(value) ? value : `${value}, México`;
}

/** Ubica una dirección (con caché en memoria). null si Google no la encuentra. */
export async function geocodeAddress(address: string): Promise<google.maps.LatLngLiteral | null> {
  const key = withCountry(address).toLowerCase();
  if (geocodeCache.has(key)) return geocodeCache.get(key) ?? null;

  const geocoder = new google.maps.Geocoder();
  for (let attempt = 0; attempt <= MAX_RETRIES; attempt++) {
    try {
      const { results } = await geocoder.geocode({ address: withCountry(address), region: 'MX' });
      const location = results[0]?.geometry.location.toJSON() ?? null;
      geocodeCache.set(key, location);
      return location;
    } catch (error) {
      if (!RETRYABLE.has(statusOf(error)) || attempt === MAX_RETRIES) break;
      await sleep(400 * (attempt + 1));
    }
  }
  geocodeCache.set(key, null);
  return null;
}

export async function resolvePoint(point: RoutePoint): Promise<google.maps.LatLngLiteral | null> {
  if (typeof point !== 'string') {
    return Number.isFinite(point.lat) && Number.isFinite(point.lng) ? point : null;
  }
  return point.trim() ? geocodeAddress(point) : null;
}

/** Dos puntos a menos de ~15 m se consideran el mismo (p. ej. dos pedidos en la misma obra). */
function samePlace(a: google.maps.LatLngLiteral, b: google.maps.LatLngLiteral): boolean {
  return Math.abs(a.lat - b.lat) < 0.00014 && Math.abs(a.lng - b.lng) < 0.00014;
}

/** Divide la ruta en tramos que comparten extremos: [0..24], [24..48], … */
export function chunkPoints<T>(points: T[], size = MAX_POINTS_PER_REQUEST): T[][] {
  if (points.length <= size) return [points];
  const chunks: T[][] = [];
  for (let start = 0; start < points.length - 1; start += size - 1) {
    chunks.push(points.slice(start, start + size));
  }
  return chunks;
}

async function requestDirections(
  service: google.maps.DirectionsService,
  points: google.maps.LatLngLiteral[],
): Promise<google.maps.DirectionsResult> {
  let lastError: unknown = null;
  for (let attempt = 0; attempt <= MAX_RETRIES; attempt++) {
    try {
      return await service.route({
        origin: points[0],
        destination: points[points.length - 1],
        waypoints: points.slice(1, -1).map((location) => ({ location, stopover: true })),
        travelMode: google.maps.TravelMode.DRIVING,
        optimizeWaypoints: false,
        region: 'MX',
      });
    } catch (error) {
      lastError = error;
      if (!RETRYABLE.has(statusOf(error)) || attempt === MAX_RETRIES) break;
      await sleep(500 * (attempt + 1));
    }
  }
  throw lastError;
}

/**
 * Geometría tal como la devuelve Google: los vértices de cada paso (step.path), sin simplificar ni suavizar.
 * `overview_path` es una versión reducida que une puntos lejanos con rectas (corta manzanas), así que solo se
 * usa si la respuesta no trae pasos.
 */
function resultPath(result: google.maps.DirectionsResult): google.maps.LatLngLiteral[] {
  const route = result.routes[0];
  const detailed = route?.legs?.flatMap((leg) => leg.steps.flatMap((step) => step.path ?? [])) ?? [];
  return (detailed.length > 1 ? detailed : route?.overview_path ?? []).map((point) => point.toJSON());
}

function resultTotals(result: google.maps.DirectionsResult): { meters: number; seconds: number } {
  const legs = result.routes[0]?.legs ?? [];
  return {
    meters: legs.reduce((total, leg) => total + (leg.distance?.value ?? 0), 0),
    seconds: legs.reduce((total, leg) => total + (leg.duration?.value ?? 0), 0),
  };
}

function keyOf(points: google.maps.LatLngLiteral[]): string {
  return points.map((p) => `${p.lat.toFixed(5)},${p.lng.toFixed(5)}`).join('|');
}

/**
 * Traza la ruta respetando el orden recibido. `isCancelled` permite abandonar el trabajo si la pantalla
 * ya pidió otro dibujo (evita peticiones de más al cambiar filtros rápido).
 */
export async function traceRoadRoute(
  input: RoutePoint[],
  isCancelled: () => boolean = () => false,
): Promise<RoadTrace> {
  const resolved = await Promise.all(input.map((point) => resolvePoint(point)));
  const unresolved = resolved.filter((point) => point === null).length;

  const points: google.maps.LatLngLiteral[] = [];
  for (const point of resolved) {
    if (point && !(points.length && samePlace(points[points.length - 1], point))) points.push(point);
  }

  const empty: RoadTrace = {
    segments: [], path: [], totalLegs: 0, straightLegs: 0, unresolved, denied: false, distanceMeters: 0, durationSeconds: 0,
  };
  if (points.length < 2) return empty;

  const cacheKey = keyOf(points);
  const cached = traceCache.get(cacheKey);
  if (cached) return { ...cached, unresolved };

  const service = new google.maps.DirectionsService();
  const segments: RoadSegment[] = [];
  let straightLegs = 0;
  let denied = false;
  let distanceMeters = 0;
  let durationSeconds = 0;
  const byRoad = (result: google.maps.DirectionsResult) => {
    const totals = resultTotals(result);
    distanceMeters += totals.meters;
    durationSeconds += totals.seconds;
    segments.push({ path: resultPath(result), byRoad: true });
  };

  for (const chunk of chunkPoints(points)) {
    if (isCancelled()) return empty;

    if (denied) {
      segments.push({ path: chunk, byRoad: false });
      straightLegs += chunk.length - 1;
      continue;
    }

    try {
      byRoad(await requestDirections(service, chunk));
      continue;
    } catch (error) {
      if (statusOf(error) === 'REQUEST_DENIED') {
        denied = true;
        segments.push({ path: chunk, byRoad: false });
        straightLegs += chunk.length - 1;
        continue;
      }
    }

    // El tramo completo no tiene ruta: se resuelve parada por parada y solo lo imposible queda directo.
    for (let i = 0; i < chunk.length - 1; i++) {
      if (isCancelled()) return empty;
      const leg = [chunk[i], chunk[i + 1]];
      try {
        byRoad(await requestDirections(service, leg));
      } catch {
        segments.push({ path: leg, byRoad: false });
        straightLegs++;
      }
    }
  }

  const trace: RoadTrace = {
    segments,
    path: segments.flatMap((segment) => segment.path),
    totalLegs: points.length - 1,
    straightLegs,
    unresolved,
    denied,
    distanceMeters,
    durationSeconds,
  };

  // Solo se guardan trazos útiles; un REQUEST_DENIED puede corregirse sin recargar la página.
  if (!denied) {
    if (traceCache.size >= TRACE_CACHE_LIMIT) traceCache.delete(traceCache.keys().next().value as string);
    traceCache.set(cacheKey, trace);
  }
  return trace;
}

/** Mensaje para el usuario, o null si toda la ruta se trazó por calles. */
export function traceMessage(trace: RoadTrace): string | null {
  const notes: string[] = [];
  if (trace.denied) {
    notes.push('La clave de Google Maps no tiene habilitada la Directions API; las paradas se unen con línea punteada.');
  } else if (trace.straightLegs > 0) {
    notes.push(
      trace.straightLegs === trace.totalLegs
        ? 'Google no encontró camino por calles entre las paradas; se unen con línea punteada.'
        : `${trace.straightLegs} de ${trace.totalLegs} tramos no tienen camino por calles (se muestran punteados); el resto sigue la ruta real.`,
    );
  }
  if (trace.unresolved > 0) {
    notes.push(`${trace.unresolved} ${trace.unresolved === 1 ? 'ubicación no se pudo' : 'ubicaciones no se pudieron'} localizar y se omitieron del trazo.`);
  }
  return notes.length ? notes.join(' ') : null;
}

/** Opciones de un tramo directo: punteado, para que nunca se confunda con la ruta real. */
export function straightSegmentOptions(color: string, opacity = 0.8): google.maps.PolylineOptions {
  return {
    strokeColor: color,
    strokeOpacity: 0,
    zIndex: 10,
    icons: [{
      icon: { path: 'M 0,-1 0,1', strokeColor: color, strokeOpacity: opacity, strokeWeight: 3, scale: 3 },
      offset: '0',
      repeat: '14px',
    }],
  };
}
