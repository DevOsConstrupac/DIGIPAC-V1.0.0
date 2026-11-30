/// <reference types="google.maps" />
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  effect,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { GoogleMapsLoader } from '../../core/services/google-maps-loader';
import { AddressComponentLike, parseAddressComponents, roundCoordinate } from '../../core/services/places-autocomplete';
import { coordinateProblem, usablePoint } from '../geo-sanity';

export interface PickedLocation {
  latitude: number;
  longitude: number;
  /** Dirección de la geocodificación inversa (null si Google no la devolvió). */
  address: string | null;
  city: string | null;
  state: string | null;
  postalCode: string | null;
  /** Desglose informativo (calle y número, colonia, país): la sucursal los guarda dentro de «Dirección». */
  street: string | null;
  neighborhood: string | null;
  country: string | null;
}

type GeocoderLike = Pick<google.maps.GeocoderResult, 'formatted_address' | 'address_components'> & { types?: readonly string[] };

/** Tipos de resultado que describen un domicilio (no un plus code, una colonia o un municipio completo). */
const ADDRESS_TYPES = ['street_address', 'premise', 'subpremise', 'establishment', 'point_of_interest', 'route'];

/**
 * Google devuelve varios resultados por punto (domicilio, calle, colonia, CP, municipio…). Se toma el más preciso que sea un
 * domicilio y se completan los componentes que le falten (CP, ciudad, estado) con los resultados más generales.
 */
export function mergeGeocoderResults(results: readonly GeocoderLike[] | null | undefined): GeocoderLike | null {
  const list = (results ?? []).filter((item) => !!item);
  if (list.length === 0) return null;
  const best = list.find((item) => item.types?.some((type) => ADDRESS_TYPES.includes(type)))
    ?? list.find((item) => !item.types?.includes('plus_code'))
    ?? list[0];

  const components = [...(best.address_components ?? [])];
  const known = new Set(components.flatMap((component) => component.types));
  for (const other of list) {
    if (other === best) continue;
    for (const component of other.address_components ?? []) {
      const missing = component.types.filter((type) => type !== 'political' && !known.has(type));
      if (missing.length === 0) continue;
      components.push(component);
      component.types.forEach((type) => known.add(type));
    }
  }
  return { ...best, address_components: components };
}

/** Centro inicial (Mérida) cuando aún no hay ubicación: nunca se guarda como coordenada. */
export const DEFAULT_PICKER_CENTER = { lat: 20.9674, lng: -89.5926 };

/** true si Google rechazó la geocodificación por permisos de la llave (Geocoding API sin habilitar o restringida). */
export function isGeocoderDenied(error: unknown): boolean {
  const code = (error as { code?: string } | null)?.code;
  return code === 'REQUEST_DENIED' || /REQUEST_DENIED/.test(String(error));
}

/** Ubicación elegida con el pin, redondeada a 8 decimales, con la dirección inversa si la hay. */
export function toPickedLocation(lat: number, lng: number, result?: GeocoderLike | null): PickedLocation {
  const components = (result?.address_components ?? []) as AddressComponentLike[];
  const text = (...types: string[]): string | null => {
    for (const type of types) {
      const value = components.find((item) => item.types.includes(type))?.long_name?.trim();
      if (value) return value;
    }
    return null;
  };
  const route = text('route');
  const number = text('street_number');
  return {
    latitude: roundCoordinate(lat),
    longitude: roundCoordinate(lng),
    address: result?.formatted_address?.slice(0, 500) ?? null,
    ...parseAddressComponents(components),
    street: route ? (number ? `${route} ${number}` : route) : null,
    neighborhood: text('sublocality_level_1', 'neighborhood', 'sublocality'),
    country: text('country'),
  };
}

/**
 * Mapa para fijar la ubicación exacta de una sucursal: clic en el mapa o arrastrar el pin. Cada cambio actualiza latitud
 * y longitud y, con la geocodificación inversa, la dirección (aunque no se conozca la dirección completa).
 */
@Component({
  selector: 'app-location-picker',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="picker" #mapHost role="application" aria-label="Mapa para ubicar la sucursal: haz clic o arrastra el pin"></div>
    <p class="picker__hint" aria-live="polite">
      @if (status(); as text) { {{ text }} }
      @else { Haz clic en el mapa o arrastra el pin para fijar la ubicación exacta. }
    </p>
  `,
  styles: `
    :host { display: block; }
    .picker { width: 100%; height: 300px; border-radius: var(--radius-md, 10px); border: 1px solid var(--border, #cbd5e1); background: var(--surface-2, #e5e7eb); overflow: hidden; }
    .picker__hint { margin: 6px 0 0; font-size: calc(12px * var(--font-scale, 1)); color: var(--text-muted, #475569); }
    @media (max-width: 640px) { .picker { height: 240px; } }
  `,
})
export class LocationPicker {
  private readonly loader = inject(GoogleMapsLoader);

  readonly latitude = input<number | null>(null);
  readonly longitude = input<number | null>(null);
  readonly picked = output<PickedLocation>();
  readonly status = signal<string | null>(null);

  private readonly mapHost = viewChild.required<ElementRef<HTMLDivElement>>('mapHost');
  private map: google.maps.Map | null = null;
  private marker: google.maps.Marker | null = null;
  private geocoder: google.maps.Geocoder | null = null;
  private lastEmitted: string | null = null;
  private pickToken = 0;

  constructor() {
    effect(() => {
      const point = usablePoint(this.latitude(), this.longitude());
      void this.sync(point);
    });
    inject(DestroyRef).onDestroy(() => this.marker?.setMap(null));
  }

  private async ensureMap(): Promise<google.maps.Map | null> {
    if (this.map) return this.map;
    try {
      await this.loader.load();
    } catch {
      this.status.set('No se pudo cargar Google Maps: captura la latitud y longitud manualmente.');
      return null;
    }

    this.map = new google.maps.Map(this.mapHost().nativeElement, {
      center: DEFAULT_PICKER_CENTER,
      zoom: 12,
      mapTypeControl: false,
      streetViewControl: false,
      fullscreenControl: true,
      clickableIcons: false,
    });
    this.geocoder = new google.maps.Geocoder();
    this.map.addListener('click', (event: google.maps.MapMouseEvent) => {
      if (event.latLng) void this.pick(event.latLng.lat(), event.latLng.lng());
    });
    return this.map;
  }

  /** Coloca el pin donde indican las entradas (p. ej. al elegir una sugerencia de Places). */
  private async sync(point: { lat: number; lng: number } | null): Promise<void> {
    const map = await this.ensureMap();
    if (!map) return;
    if (!point) {
      const problem = coordinateProblem(this.latitude(), this.longitude());
      if (problem !== 'sin coordenadas') this.status.set(`Las coordenadas capturadas no sirven (${problem}): ubica la sucursal en el mapa.`);
      return;
    }

    const key = `${point.lat.toFixed(8)},${point.lng.toFixed(8)}`;
    this.placeMarker(map, point);
    if (key !== this.lastEmitted) {
      map.panTo(point);
      map.setZoom(Math.max(map.getZoom() ?? 12, 16));
    }
  }

  private placeMarker(map: google.maps.Map, point: google.maps.LatLngLiteral): void {
    if (this.marker) {
      this.marker.setPosition(point);
      return;
    }

    this.marker = new google.maps.Marker({ map, position: point, draggable: true, title: 'Ubicación de la sucursal (arrástrame)' });
    this.marker.addListener('dragend', () => {
      const position = this.marker?.getPosition();
      if (position) void this.pick(position.lat(), position.lng());
    });
  }

  private async pick(lat: number, lng: number): Promise<void> {
    const map = this.map;
    if (!map) return;
    const token = ++this.pickToken;
    this.placeMarker(map, { lat, lng });

    const problem = coordinateProblem(lat, lng);
    if (problem) {
      // El centro por defecto del mapa coincide con el punto que se usaba como «sin ubicar»: la API también lo rechaza.
      this.status.set(`Ese punto no sirve para rutear (${problem}). Mueve el pin a la ubicación real de la sucursal.`);
      return;
    }

    this.status.set('Buscando la dirección del punto…');
    let result: GeocoderLike | null = null;
    let denied = false;
    try {
      const response = await this.geocoder?.geocode({ location: { lat, lng }, language: 'es', region: 'mx' });
      result = mergeGeocoderResults(response?.results);
    } catch (error) {
      result = null;
      denied = isGeocoderDenied(error);
    }
    if (token !== this.pickToken) return;

    const location = toPickedLocation(lat, lng, result);
    this.lastEmitted = `${location.latitude.toFixed(8)},${location.longitude.toFixed(8)}`;
    this.status.set(location.address
      ? `Ubicación fijada: ${location.address}`
      : denied
        ? 'Ubicación fijada, pero Google rechazó la búsqueda de la dirección (REQUEST_DENIED): habilita «Geocoding API» en la llave del navegador o escribe la dirección manualmente.'
        : 'Ubicación fijada. Google no devolvió una dirección para este punto: escríbela manualmente.');
    this.picked.emit(location);
  }
}
