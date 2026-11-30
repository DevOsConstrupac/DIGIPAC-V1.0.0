import { Auth } from '../../../../core/services/auth';
import { ROUTE_PLAN_ROLES, canWrite } from '../../../../core/security/access';
import { CommonModule } from '@angular/common';
import { ToastService } from '../../../../core/services/toast';
import { localDateIso } from '../../../../shared/dates';
import {
  AfterViewInit,
  ChangeDetectorRef,
  Component,
  DestroyRef,
  ElementRef,
  inject,
  NgZone,
  OnInit,
  ViewChild,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import {
  PendingRouteOrder,
  PlanRouteResponse,
  RoutePlan,
  RoutingZone,
  routeOptimizationLabels,
  routingZoneLabels,
} from '../../../../core/models/routes.model';
import { RoutesService } from '../../../../core/services/routes';
import { GoogleMapsLoader } from '../../../../core/services/google-maps-loader';
import {
  WAREHOUSE_PIN_COLOR,
  pinLabel,
  routeColor,
  routeFlow,
  routeHalo,
  routeStroke,
  stopPinIcon,
  warehousePinIcon,
} from '../../../../shared/route-palette';
import { MapMotion } from '../../../../shared/map-motion';
import { fitWithin } from '../../../../shared/fleet-cluster';
import { RoutePoint, straightSegmentOptions, traceMessage, traceRoadRoute } from '../../../../shared/road-route';
import { spreadOverlappingPins } from '../../../../shared/map-pins';
import { usablePoint } from '../../../../shared/geo-sanity';
import { toAppError } from '../../../../core/errors/app-error';
import { ConsolidationPanel } from '../../panels/consolidation-panel';
import { ExtraordinaryRoutesPanel } from '../../panels/extraordinary-routes-panel';
import { IncidentsPanel } from '../../panels/incidents-panel';

/** Dirección con ciudad para que el geocodificador no elija otra ciudad u otro país. */
export function normalizeMapAddress(address: string): string {
  const normalized = address.trim();
  if (/méxico|mexico/i.test(normalized)) return normalized;
  if (/yuc(at[aá]n)?/i.test(normalized)) return `${normalized}, México`;
  return `${normalized}, Mérida, Yucatán, México`;
}

/**
 * Puntos de la ruta en el orden que recorre la unidad: almacén de salida → paradas en secuencia → almacén de retorno.
 * Antes la ruta del navegador regresaba al almacén de salida aunque el retorno fuera otro, y un (0,0) se trazaba como
 * parada real. Las coordenadas inválidas se sustituyen por la dirección para que Google la ubique.
 */
export function routeWaypoints(route: RoutePlan): { origin: RoutePoint | null; stops: RoutePoint[]; destination: RoutePoint | null } {
  const warehouse = (lat: number | null, lng: number | null, address: string | null): RoutePoint | null =>
    usablePoint(lat, lng) ?? (address?.trim() ? normalizeMapAddress(address) : null);
  const origin = warehouse(route.originLatitude, route.originLongitude, route.originAddress);
  const destination = warehouse(route.returnLatitude, route.returnLongitude, route.returnAddress) ?? origin;
  const stops = [...route.stops]
    .sort((a, b) => a.sequence - b.sequence)
    .map((stop) => usablePoint(stop.latitude, stop.longitude) ?? normalizeMapAddress(stop.deliveryAddress));
  return { origin, stops, destination };
}

@Component({
  selector: 'app-routes-page',
  imports: [CommonModule, FormsModule, RouterLink, ConsolidationPanel, ExtraordinaryRoutesPanel, IncidentsPanel],
  templateUrl: './routes-page.html',
  styleUrl: './routes-page.scss',
})
export class RoutesPage implements OnInit, AfterViewInit {
  readonly canWrite = canWrite(inject(Auth).getRole(), ROUTE_PLAN_ROLES);

  private readonly routesService = inject(RoutesService);
  readonly optimizationLabels = routeOptimizationLabels;
  readonly routeColor = routeColor;
  focusedLoadId: number | null = null;
  private readonly mapsLoader = inject(GoogleMapsLoader);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly toasts = inject(ToastService);
  private readonly zone = inject(NgZone);

  // Fecha local: toISOString daría el día siguiente después de las 18:00 en UTC-6.
  routeDate = localDateIso();

  isLoading = false;
  errorMessage = '';

  routeResponse: PlanRouteResponse | null = null;

  /** Pedidos pendientes de ruteo para elegir cuáles planear (por zona). */
  pendingOrders: PendingRouteOrder[] = [];
  pendingError = '';
  loadingPending = false;
  zoneFilter: RoutingZone | '' = '';
  readonly selectedIds = new Set<number>();
  /** Copia estable de los elegidos para el panel de consolidación (un arreglo nuevo por ciclo rompería la detección). */
  selectedList: number[] = [];
  readonly zoneLabels = routingZoneLabels;
  readonly zones = Object.keys(routingZoneLabels) as RoutingZone[];

  private map: google.maps.Map | null = null;
  private readonly markers: google.maps.Marker[] = [];
  private readonly polylines: google.maps.Polyline[] = [];
  /** Se incrementa en cada dibujo: los trazos asíncronos de un dibujo anterior se descartan. */
  private renderToken = 0;
  routeNotice: string | null = null;
  private readonly motion = new MapMotion();
  private readonly disposeMotion = inject(DestroyRef).onDestroy(() => this.motion.dispose());

  @ViewChild('routeMap')
  private routeMap?: ElementRef<HTMLDivElement>;

  get visiblePending(): PendingRouteOrder[] {
    return this.zoneFilter ? this.pendingOrders.filter((order) => order.zone === this.zoneFilter) : this.pendingOrders;
  }

  zoneCount(zone: RoutingZone): number {
    return this.pendingOrders.filter((order) => order.zone === zone).length;
  }

  get selectedWeight(): number {
    return this.pendingOrders.filter((order) => this.selectedIds.has(order.id)).reduce((total, order) => total + order.weight, 0);
  }

  loadPending(): void {
    if (!this.routeDate) return;
    this.loadingPending = true;
    this.pendingError = '';
    this.routesService.pending(`${this.routeDate}T00:00:00`).subscribe({
      next: (orders) => {
        this.pendingOrders = orders;
        const ids = new Set(orders.map((order) => order.id));
        for (const id of [...this.selectedIds]) if (!ids.has(id)) this.selectedIds.delete(id);
        this.syncSelection();
        this.loadingPending = false;
        this.cdr.markForCheck();
      },
      error: (error: unknown) => {
        this.pendingOrders = [];
        this.pendingError = toAppError(error).message;
        this.loadingPending = false;
        this.cdr.markForCheck();
      },
    });
  }

  setZone(zone: RoutingZone | ''): void {
    this.zoneFilter = zone;
    // Al cambiar de zona se conservan solo los marcados de esa zona: una ruta nunca mezcla zonas.
    if (zone) {
      for (const order of this.pendingOrders) if (order.zone !== zone) this.selectedIds.delete(order.id);
    }
    this.syncSelection();
    this.cdr.markForCheck();
  }

  toggle(orderId: number): void {
    if (this.selectedIds.has(orderId)) this.selectedIds.delete(orderId);
    else this.selectedIds.add(orderId);
    this.syncSelection();
    this.cdr.markForCheck();
  }

  toggleAllVisible(): void {
    const visible = this.visiblePending;
    const allSelected = visible.length > 0 && visible.every((order) => this.selectedIds.has(order.id));
    for (const order of visible) {
      if (allSelected) this.selectedIds.delete(order.id);
      else this.selectedIds.add(order.id);
    }
    this.syncSelection();
    this.cdr.markForCheck();
  }

  private syncSelection(): void {
    this.selectedList = [...this.selectedIds];
  }

  /** Tras consolidar o crear/rechazar una ruta extraordinaria: los elegidos ya no aplican y la lista cambia. */
  onPlanningChanged(): void {
    this.selectedIds.clear();
    this.syncSelection();
    this.loadPending();
  }

  allVisibleSelected(): boolean {
    const visible = this.visiblePending;
    return visible.length > 0 && visible.every((order) => this.selectedIds.has(order.id));
  }

  ngOnInit(): void {
    if (this.canWrite) this.loadPending();
  }

  async ngAfterViewInit(): Promise<void> {
    try {
      await this.mapsLoader.load();

      if (!this.routeMap) {
        return;
      }

      this.map = new google.maps.Map(this.routeMap.nativeElement, {
        center: { lat: 20.9674, lng: -89.5926 },
        zoom: 11,
        mapTypeControl: false,
        streetViewControl: false,
        fullscreenControl: true,
      });

      void this.renderRouteMap().catch(() => {
        this.zone.run(() => {
          this.errorMessage = 'La planificación se creó, pero no se pudo dibujar el mapa.';
          this.cdr.detectChanges();
        });
      });
    } catch {
      this.errorMessage = 'No se pudo cargar el mapa de planificación.';
    }
  }

  planRoute(): void {
    this.errorMessage = '';
    this.routeResponse = null;

    if (!this.routeDate) {
      this.errorMessage = 'Indica una fecha válida para planificar.';
      return;
    }

    this.isLoading = true;

    const orderIds = [...this.selectedIds];
    this.routesService
      .plan({
        date: `${this.routeDate}T00:00:00`,
        orderIds: orderIds.length > 0 ? orderIds : undefined,
        zone: this.zoneFilter || null,
      })
      .subscribe({
        next: (response) => {
          // Zoneless: zone.run no repinta; markForCheck agenda el render (incluye las salidas tempranas).
          this.cdr.markForCheck();
          this.zone.run(() => {
            this.isLoading = false;
            this.routeResponse = response;
            this.focusedLoadId = null;
          });
          this.selectedIds.clear();
          this.syncSelection();
          this.loadPending();

          if (response.routePlans.length === 0) {
            this.errorMessage =
              response.message ||
              'No se generó ninguna ruta. Verifica pedidos pendientes de ruteo y vehículos disponibles.';
            return;
          }

          this.toasts.success(response.message || 'La ruta se planificó correctamente.');
          this.cdr.detectChanges();
          void this.renderRouteMap().catch(() => {
            this.zone.run(() => {
              this.errorMessage = 'La planificación se creó, pero no se pudo dibujar el mapa.';
              this.cdr.detectChanges();
            });
          });
        },
        error: (error: unknown) => {
          this.cdr.markForCheck();
          this.zone.run(() => {
            this.isLoading = false;
          });

          if (error instanceof HttpErrorResponse && error.status === 401) {
            this.errorMessage = 'Tu sesión expiró. Inicia sesión nuevamente.';
            return;
          }

          if (error instanceof HttpErrorResponse && error.status === 403) {
            this.errorMessage = 'No tienes permisos para planificar rutas.';
            return;
          }

          if (error instanceof HttpErrorResponse && error.status === 400) {
            this.errorMessage = 'Los datos de planificación no son válidos.';
            return;
          }

          const backendMessage =
            error instanceof HttpErrorResponse ? this.extractBackendMessage(error.error) : '';
          this.errorMessage = backendMessage || 'No fue posible planificar la ruta.';
          this.cdr.detectChanges();
        },
      });
  }

  private extractBackendMessage(payload: unknown): string {
    if (typeof payload === 'string') return payload;
    if (payload && typeof payload === 'object' && 'message' in payload) {
      const message = (payload as { message?: unknown }).message;
      return typeof message === 'string' ? message : '';
    }
    return '';
  }

  focusRoute(loadId: number | null): void {
    if (this.focusedLoadId === loadId) {
      return;
    }

    this.focusedLoadId = loadId;
    this.cdr.markForCheck();
    void this.renderRouteMap();
  }

  /** Solo geometría real de Google: la polilínea del servidor o, sin ella, DirectionsService. */
  private async renderRouteMap(): Promise<void> {
    if (!this.map || !this.routeResponse) {
      return;
    }

    const token = ++this.renderToken;
    const map = this.map;

    for (const marker of this.markers) {
      marker.setMap(null);
    }
    this.markers.length = 0;

    for (const polyline of this.polylines) {
      polyline.setMap(null);
    }
    this.polylines.length = 0;
    this.motion.clearRoutes();

    const bounds = new google.maps.LatLngBounds();
    const geocoder = new google.maps.Geocoder();

    // Paradas sin coordenadas utilizables ((0,0), fuera de la península o el centro por defecto): se ubican por dirección.
    await Promise.all(
      this.routeResponse.routePlans
        .flatMap((route) => route.stops)
        .filter((stop) => !usablePoint(stop.latitude, stop.longitude))
        .map(async (stop) => {
          const location = await this.geocodeAddress(geocoder, stop.deliveryAddress);
          stop.latitude = location ? location.lat() : null;
          stop.longitude = location ? location.lng() : null;
        }),
    );

    if (token !== this.renderToken) return;

    const visible = this.routeResponse.routePlans.filter((plan) => this.focusedLoadId === null || plan.loadId === this.focusedLoadId);
    const notices: string[] = [];
    const traces: Promise<void>[] = [];
    const warehousePins = new Set<string>();

    for (const route of visible) {
      const color = routeColor(route.loadId);
      const { origin, stops, destination } = routeWaypoints(route);

      if (route.polyline) {
        const path = google.maps.geometry.encoding.decodePath(route.polyline).map((point) => point.toJSON());
        this.drawFlow(path, color);
        path.forEach((point) => bounds.extend(point));
      } else {
        // Salida → paradas → retorno: sin los almacenes la ruta empezaba en el primer cliente.
        const points: RoutePoint[] = [...(origin ? [origin] : []), ...stops, ...(destination ? [destination] : [])];
        if (points.length >= 2) {
          traces.push(this.traceInBrowser(map, route, points, color, bounds, token, notices));
        }
      }

      // Pines diferenciados del almacén: S (salida) y R (retorno, si es otro).
      const returnsElsewhere = route.returnWarehouseId !== null && route.returnWarehouseId !== (this.routeResponse.origin?.id ?? route.returnWarehouseId);
      this.addWarehousePin(map, bounds, warehousePins, route.originLatitude, route.originLongitude, 'S',
        `Salida · ${this.routeResponse.origin?.name ?? route.originAddress ?? 'almacén'}`);
      if (returnsElsewhere) {
        this.addWarehousePin(map, bounds, warehousePins, route.returnLatitude, route.returnLongitude, 'R', `Retorno · ${route.returnName ?? ''}`);
      }

      const ordered = [...route.stops].sort((a, b) => a.sequence - b.sequence);
      const placed = spreadOverlappingPins(ordered.map((stop) => usablePoint(stop.latitude, stop.longitude)));
      const missing = ordered.filter((_, index) => !placed[index]).map((stop) => `${stop.sequence}. ${stop.customer}`);
      if (missing.length > 0) notices.push(`${route.vehicleName}: sin ubicar en el mapa (revisa la dirección) ${missing.join(', ')}`);

      for (const [index, stop] of ordered.entries()) {
        const position = placed[index];
        if (!position) {
          continue;
        }

        const marker = new google.maps.Marker({
          map,
          position,
          label: pinLabel(String(stop.sequence)),
          icon: stopPinIcon(color),
          zIndex: 100 + stop.sequence,
          title: `${route.vehicleName} · parada ${stop.sequence} · Pedido #${stop.orderId} · ${stop.customer}` +
            (stop.regeocoded ? ' · ubicación corregida con Google' : ''),
        });

        this.markers.push(marker);
        bounds.extend(position);
      }
    }

    if (!bounds.isEmpty()) {
      fitWithin(map, bounds, 80);
    }

    await Promise.all(traces);
    if (token !== this.renderToken) return;

    this.routeNotice = notices.length > 0 ? notices.join(' ') : null;
    if (traces.length > 0 && !bounds.isEmpty()) fitWithin(map, bounds, 80);
    this.cdr.markForCheck();
    this.zone.run(() => this.cdr.detectChanges());
  }

  /** DirectionsService en tramos de 25 puntos, con reintentos y sin reordenar. */
  private async traceInBrowser(
    map: google.maps.Map,
    route: RoutePlan,
    points: RoutePoint[],
    color: string,
    bounds: google.maps.LatLngBounds,
    token: number,
    notices: string[],
  ): Promise<void> {
    const trace = await traceRoadRoute(points, () => token !== this.renderToken);
    if (token !== this.renderToken) return;

    for (const segment of trace.segments) {
      if (segment.byRoad) {
        this.drawFlow(segment.path, color);
      } else {
        this.polylines.push(new google.maps.Polyline({ map, path: segment.path, ...straightSegmentOptions(color) }));
      }
      segment.path.forEach((point) => bounds.extend(point));
    }

    // Distancia y tiempo de Google solo si todos los tramos fueron por calles; si no, se conserva el estimado.
    if (trace.straightLegs === 0 && trace.distanceMeters > 0) {
      route.distance = trace.distanceMeters / 1000;
      route.duration = trace.durationSeconds / 60;
    }

    const note = traceMessage(trace);
    if (note) notices.push(`${route.vehicleName}: ${note}`);
  }

  private geocodeAddress(
    geocoder: google.maps.Geocoder,
    address: string,
  ): Promise<google.maps.LatLng | null> {
    const candidates = this.mapAddressCandidates(address);
    const tryCandidate = (index: number): Promise<google.maps.LatLng | null> =>
      new Promise((resolve) => {
        if (index >= candidates.length) {
          resolve(null);
          return;
        }
        geocoder.geocode({ address: candidates[index], region: 'MX' }, (results, status) => {
          if (status === 'OK' && results?.[0]) {
            resolve(results[0].geometry.location);
            return;
          }
          void tryCandidate(index + 1).then(resolve);
        });
      });
    return tryCandidate(0);
  }

  private drawFlow(path: google.maps.LatLngLiteral[], color: string): void {
    if (!this.map || path.length < 2) return;
    const layers = [
      new google.maps.Polyline({ map: this.map, path, ...routeHalo() }),
      new google.maps.Polyline({ map: this.map, path, ...routeStroke(color) }),
      new google.maps.Polyline({ map: this.map, path, ...routeFlow() }),
    ];
    this.polylines.push(...layers);
    this.motion.flow(layers[2]);
    this.motion.reveal(layers, path);
  }

  private addWarehousePin(
    map: google.maps.Map,
    bounds: google.maps.LatLngBounds,
    drawn: Set<string>,
    lat: number | null,
    lng: number | null,
    label: string,
    title: string,
  ): void {
    const position = usablePoint(lat, lng);
    if (!position) return;
    const key = `${label}:${position.lat.toFixed(5)},${position.lng.toFixed(5)}`;
    bounds.extend(position);
    if (drawn.has(key)) return;
    drawn.add(key);
    this.markers.push(new google.maps.Marker({
      map, position, title, label: pinLabel(label), icon: warehousePinIcon(WAREHOUSE_PIN_COLOR), zIndex: 50,
    }));
  }

  private mapAddressCandidates(address: string): string[] {
    const normalized = address.trim();
    const candidates = [
      normalizeMapAddress(normalized),
      `${normalized}, Yucatán, México`,
      `${normalized}, Mérida, Yucatán, México`,
    ];
    return [...new Set(candidates)];
  }

  totalWeight(route: RoutePlan): string {
    return route.totalWeight.toFixed(2);
  }

  distanceInKilometers(route: RoutePlan): string {
    return route.distance.toFixed(2);
  }

  durationInMinutes(route: RoutePlan): string {
    return route.duration.toFixed(0);
  }
}
