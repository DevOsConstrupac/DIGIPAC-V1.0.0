export interface LatLngPoint {
  lat: number;
  lng: number;
}

/** Península de Yucatán con margen (igual que GeoSanity en la API). */
const BOUNDS = { minLat: 17.5, maxLat: 21.9, minLng: -92.6, maxLng: -86.5 };

/** Centros por defecto (Plaza Grande, centro de los mapas y centroide de Mérida): nunca son una dirección real. */
const PLACEHOLDERS: readonly LatLngPoint[] = [
  { lat: 20.96705, lng: -89.62375 },
  { lat: 20.9674, lng: -89.5926 },
  { lat: 20.97, lng: -89.62 },
];

/** ~25 m. */
const PLACEHOLDER_KM = 0.025;

export function distanceKm(a: LatLngPoint, b: LatLngPoint): number {
  const rad = (value: number) => (value * Math.PI) / 180;
  const dLat = rad(b.lat - a.lat);
  const dLng = rad(b.lng - a.lng);
  const h = Math.sin(dLat / 2) ** 2 + Math.cos(rad(a.lat)) * Math.cos(rad(b.lat)) * Math.sin(dLng / 2) ** 2;
  return 2 * 6371.0088 * Math.asin(Math.min(1, Math.sqrt(h)));
}

/** Motivo por el que una coordenada no sirve para el mapa (null = es válida). */
export function coordinateProblem(lat: number | string | null | undefined, lng: number | string | null | undefined): string | null {
  if (lat === null || lat === undefined || lng === null || lng === undefined || lat === '' || lng === '') return 'sin coordenadas';
  const point = { lat: Number(lat), lng: Number(lng) };
  if (!Number.isFinite(point.lat) || !Number.isFinite(point.lng)) return 'sin coordenadas';
  if (Math.abs(point.lat) < 0.0001 && Math.abs(point.lng) < 0.0001) return 'coordenadas (0,0)';
  if (point.lat < BOUNDS.minLat || point.lat > BOUNDS.maxLat || point.lng < BOUNDS.minLng || point.lng > BOUNDS.maxLng) {
    return 'coordenadas fuera de la península de Yucatán';
  }
  return PLACEHOLDERS.some((placeholder) => distanceKm(placeholder, point) <= PLACEHOLDER_KM)
    ? 'punto por defecto del mapa (no es la dirección real)'
    : null;
}

/**
 * Coordenada utilizable o null. Un (0,0) o el centro por defecto se trataban como ubicaciones reales: el pin caía en el
 * mar o encima de otro y la ruta daba un rodeo hacia ese punto. Con null, el mapa geocodifica la dirección.
 */
export function usablePoint(lat: number | string | null | undefined, lng: number | string | null | undefined): LatLngPoint | null {
  return coordinateProblem(lat, lng) === null ? { lat: Number(lat), lng: Number(lng) } : null;
}
