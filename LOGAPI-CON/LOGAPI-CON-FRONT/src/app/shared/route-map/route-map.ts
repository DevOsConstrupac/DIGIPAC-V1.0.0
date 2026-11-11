/// <reference types="google.maps" />
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  computed,
  effect,
  inject,
  input,
  signal,
  viewChild,
} from '@angular/core';
import { LoadRoute, LoadRouteStop } from '../../core/models/loads.model';
import { VehiclePosition } from '../../core/models/telemetry.model';
import { GoogleMapsLoader } from '../../core/services/google-maps-loader';
import { CLOSED_STOP_STATUSES } from '../../core/models/order-status';
import {
  CLOSED_STOP_COLOR,
  pinLabel,
  routeColor,
  routeHalo,
  routeStroke,
  stopPinIcon,
  vehicleIcon,
  warehousePinIcon,
  WAREHOUSE_PIN_COLOR,
} from '../route-palette';
import { resolvePoint, straightSegmentOptions, traceMessage, traceRoadRoute, withCountry } from '../road-route';

type Point = google.maps.LatLngLiteral | string;

/**
 * Mapa embebido de una carga: salida → paradas (en el orden optimizado por el backend) → retorno.
 * Usa la polilínea calculada por Google Routes en el servidor; si no existe, traza la ruta en el
 * navegador con DirectionsService sin reordenar paradas. Muestra la unidad si hay posición GPS.
 */
@Component({
  selector: 'app-route-map',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="route-map" #mapHost role="region" aria-label="Mapa de la ruta de la carga"></div>
    @if (message(); as text) {
      <p class="route-map__note">{{ text }}</p>
    }
    <ul class="route-map__legend" [style.--route]="color()">
      <li><span class="dot dot--route"></span> Ruta {{ route().vehicleName }} · {{ route().licensePlate }}</li>
      <li><span class="dot dot--current"></span> Este pedido</li>
      <li><span class="dot dot--done"></span> Parada cerrada</li>
      <li><span class="dot dot--wh"></span> S salida · R retorno</li>
      <li><span class="dot dot--truck"></span> Unidad (GPS en vivo)</li>
    </ul>
  `,
  styles: `
    :host { display: block; }
    .route-map { width: 100%; height: 340px; border-radius: var(--radius-md, 10px); background: var(--surface-2, #e5e7eb); border: 1px solid var(--border, transparent); overflow: hidden; }
    .route-map__note { margin: 8px 0 0; font-size: calc(12px * var(--font-scale, 1)); color: var(--warning-text, #b45309); }
    .route-map__legend { display: flex; flex-wrap: wrap; gap: 6px 16px; margin: 10px 0 0; padding: 0; list-style: none; font-size: calc(12px * var(--font-scale, 1)); color: var(--text-muted, #475569); }
    .route-map__legend li { display: inline-flex; align-items: center; gap: 6px; }
    .dot { width: 10px; height: 10px; border-radius: 50%; display: inline-block; }
    .dot--route { background: var(--route); }
    .dot--current { background: var(--route); box-shadow: 0 0 0 2px var(--text, #111827); }
    .dot--done { background: #94a3b8; }
    .dot--wh { background: #01397c; border-radius: 3px; }
    .dot--truck { width: 14px; border-radius: 3px; background: var(--route); box-shadow: 0 0 0 2px #e8eef5, 0 0 8px var(--route); }
  `,
})
export class RouteMap {
  private readonly loader = inject(GoogleMapsLoader);

  readonly route = input.required<LoadRoute>();
  /** Pedido que se resalta (la parada del pedido abierto). */
  readonly currentOrderId = input<number | null>(null);
  /** Última posición GPS de la unidad (opcional). */
  readonly vehiclePosition = input<VehiclePosition | null>(null);

  readonly message = signal<string | null>(null);
  /** Color único de la carga: trazo, pines y unidad comparten el mismo tono en todos los mapas. */
  readonly color = computed(() => routeColor(this.route().loadId));

  private readonly mapHost = viewChild.required<ElementRef<HTMLDivElement>>('mapHost');
  private map: google.maps.Map | null = null;
  private overlays: Array<google.maps.Marker | google.maps.Polyline | google.maps.DirectionsRenderer> = [];
  private vehicleMarker: google.maps.Marker | null = null;
  private renderToken = 0;

  constructor() {
    effect(() => {
      const route = this.route();
      const currentOrderId = this.currentOrderId();
      void this.render(route, currentOrderId);
    });

    effect(() => {
      const position = this.vehiclePosition();
      void this.renderVehicle(position);
    });

    inject(DestroyRef).onDestroy(() => {
      this.clear();
      this.vehicleMarker?.setMap(null);
    });
  }

  private async ensureMap(): Promise<google.maps.Map | null> {
    if (this.map) return this.map;

    try {
      await this.loader.load();
    } catch {
      this.message.set('No se pudo cargar Google Maps. Verifica la clave y sus restricciones.');
      return null;
    }

    this.map = new google.maps.Map(this.mapHost().nativeElement, {
      center: { lat: 20.9674, lng: -89.5926 },
      zoom: 12,
      mapTypeControl: false,
      streetViewControl: false,
      fullscreenControl: true,
    });
    return this.map;
  }

  private async render(route: LoadRoute, currentOrderId: number | null): Promise<void> {
    const token = ++this.renderToken;
    const map = await this.ensureMap();
    if (!map || token !== this.renderToken) return;

    this.clear();
    this.message.set(null);

    const bounds = new google.maps.LatLngBounds();
    const color = routeColor(route.loadId);
    const stops = [...route.stops].sort((a, b) => a.sequence - b.sequence);

    const origin = route.origin ?? route.returnDestination;
    // Las ubicaciones que solo traen dirección se geocodifican (con caché) para que TODAS las paradas
    // tengan pin, no solo las que ya guardan coordenadas.
    const [originPoint, returnPoint, ...stopPoints] = await Promise.all([
      this.resolve(this.warehousePoint(origin)),
      this.resolve(this.warehousePoint(route.returnDestination)),
      ...stops.map((stop) => this.resolve(this.stopPoint(stop))),
    ]);
    if (token !== this.renderToken) return;

    if (originPoint) {
      this.addWarehouseMarker(map, bounds, originPoint, 'S', `Salida · ${origin?.name ?? ''}`);
    }

    for (const [index, stop] of stops.entries()) {
      const position = stopPoints[index];
      if (!position) continue;
      const closed = CLOSED_STOP_STATUSES.includes(stop.status);
      const highlighted = stop.orderId === currentOrderId;
      bounds.extend(position);
      this.overlays.push(new google.maps.Marker({
        map,
        position,
        title: `${stop.sequence}. ${stop.customer} · ${stop.statusLabel}`,
        label: pinLabel(String(stop.sequence)),
        icon: stopPinIcon(closed && !highlighted ? CLOSED_STOP_COLOR : color, { highlighted }),
        zIndex: highlighted ? 500 : 100 + stop.sequence,
      }));
    }

    if (returnPoint && route.returnDestination?.id !== route.origin?.id) {
      this.addWarehouseMarker(map, bounds, returnPoint, 'R', `Retorno · ${route.returnDestination?.name ?? ''}`);
    }

    if (!bounds.isEmpty()) map.fitBounds(bounds, 48);

    if (route.polyline) {
      const path = google.maps.geometry.encoding.decodePath(route.polyline);
      this.overlays.push(new google.maps.Polyline({ map, path, ...routeHalo() }));
      this.overlays.push(new google.maps.Polyline({ map, path, ...routeStroke(color) }));
      path.forEach((point) => bounds.extend(point));
      map.fitBounds(bounds, 48);
    } else {
      const ordered = [originPoint, ...stopPoints, returnPoint].filter((p): p is google.maps.LatLngLiteral => !!p);
      await this.traceInBrowser(map, bounds, ordered, token, color, stopPoints.filter((p) => !p).length);
    }
  }

  private resolve(point: Point | null): Promise<google.maps.LatLngLiteral | null> {
    return point === null ? Promise.resolve(null) : resolvePoint(point);
  }

  /**
   * Respaldo sin polilínea del servidor: traza por calles respetando el orden planeado. Divide rutas largas en
   * tramos, reintenta ante límites de cuota y, si un tramo no tiene camino, solo ese segmento queda punteado.
   */
  private async traceInBrowser(
    map: google.maps.Map,
    bounds: google.maps.LatLngBounds,
    points: google.maps.LatLngLiteral[],
    token: number,
    color: string,
    unresolvedStops: number,
  ): Promise<void> {
    if (points.length < 2) {
      this.message.set('La carga no tiene suficientes ubicaciones para trazar la ruta.');
      return;
    }

    const trace = await traceRoadRoute(points, () => token !== this.renderToken);
    if (token !== this.renderToken) return;
    trace.unresolved += unresolvedStops;

    if (trace.path.length < 2) {
      this.message.set(traceMessage(trace) ?? 'La carga no tiene suficientes ubicaciones para trazar la ruta.');
      return;
    }

    for (const segment of trace.segments) {
      if (segment.byRoad) {
        this.overlays.push(new google.maps.Polyline({ map, path: segment.path, ...routeHalo() }));
        this.overlays.push(new google.maps.Polyline({ map, path: segment.path, ...routeStroke(color) }));
      } else {
        this.overlays.push(new google.maps.Polyline({ map, path: segment.path, ...straightSegmentOptions(color) }));
      }
    }

    // Paradas que solo traían dirección: ahora que están ubicadas se ajusta la vista a todo el trazo.
    const hadBounds = !bounds.isEmpty();
    trace.path.forEach((point) => bounds.extend(point));
    if (!hadBounds) map.fitBounds(bounds, 48);
    this.message.set(traceMessage(trace));
  }

  private async renderVehicle(position: VehiclePosition | null): Promise<void> {
    const map = await this.ensureMap();
    if (!map) return;

    if (!position) {
      this.vehicleMarker?.setMap(null);
      this.vehicleMarker = null;
      return;
    }

    const latLng = { lat: Number(position.latitude), lng: Number(position.longitude) };
    const icon = vehicleIcon(routeColor(this.route().loadId), position.headingDegrees, position.isStale);

    if (this.vehicleMarker) {
      this.vehicleMarker.setPosition(latLng);
      this.vehicleMarker.setIcon(icon);
    } else {
      this.vehicleMarker = new google.maps.Marker({
        map, position: latLng, icon, zIndex: 1000, title: `${position.vehicleName} · ${position.licensePlate}`,
      });
    }
  }

  private addWarehouseMarker(
    map: google.maps.Map,
    bounds: google.maps.LatLngBounds,
    position: google.maps.LatLngLiteral,
    label: string,
    title: string,
  ): void {
    bounds.extend(position);
    this.overlays.push(new google.maps.Marker({
      map,
      position,
      title,
      label: pinLabel(label),
      icon: warehousePinIcon(WAREHOUSE_PIN_COLOR),
      zIndex: 50,
    }));
  }

  private stopPoint(stop: LoadRouteStop): Point {
    return stop.latitude !== null && stop.longitude !== null
      ? { lat: Number(stop.latitude), lng: Number(stop.longitude) }
      : this.withCountry(stop.deliveryAddress);
  }

  private warehousePoint(warehouse: LoadRoute['origin']): Point | null {
    if (!warehouse) return null;
    return warehouse.latitude !== null && warehouse.longitude !== null
      ? { lat: Number(warehouse.latitude), lng: Number(warehouse.longitude) }
      : this.withCountry(warehouse.address);
  }

  private withCountry(address: string): string {
    return withCountry(address);
  }

  private clear(): void {
    for (const overlay of this.overlays) overlay.setMap(null);
    this.overlays = [];
  }
}
