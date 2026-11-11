/// <reference types="google.maps" />
import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import {
  AfterViewInit,
  ChangeDetectorRef,
  Component,
  DestroyRef,
  ElementRef,
  OnInit,
  ViewChild,
  inject,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { DeliveryOrder, orderStatusLabels } from '../../../../core/models/orders.model';
import { CLOSED_STOP_STATUSES, OrderStatus, TRACKED_STATUSES } from '../../../../core/models/order-status';
import { Load, LoadRoute } from '../../../../core/models/loads.model';
import { LoadsService } from '../../../../core/services/loads';
import { Observable, forkJoin, of } from 'rxjs';
import { catchError, map as mapResult, switchMap } from 'rxjs/operators';
import { RoadTrace, RoutePoint, resolvePoint, straightSegmentOptions, traceMessage, traceRoadRoute } from '../../../../shared/road-route';
import { TrackingSnapshot } from '../../../../core/services/tracking';

/** Agrega al snapshot la ruta completa de cada carga (sin cargas, no hay peticiones extra). */
function mergeRoutes(fetch: (loads: Load[]) => Observable<Array<LoadRoute | null>>) {
  return (source: Observable<TrackingSnapshot>) => source.pipe(
    switchMap((snapshot) => (snapshot.loads.length ? fetch(snapshot.loads) : of([] as Array<LoadRoute | null>)).pipe(
      mapResult((routes) => ({ ...snapshot, routes })),
    )),
  );
}
import { Vehicle } from '../../../../core/models/vehicles.model';
import { TelemetryStatus, VehiclePosition } from '../../../../core/models/telemetry.model';
import { TrackingService } from '../../../../core/services/tracking';
import { GoogleMapsLoader } from '../../../../core/services/google-maps-loader';
import { TelemetryService } from '../../../../core/services/telemetry';
import { NotificationsService } from '../../../../core/services/notifications';
import { normalizeUtc, timeAgo } from '../../../../shared/time-ago';
import { UtcDatePipe } from '../../../../shared/utc-date.pipe';
import {
  CLOSED_STOP_COLOR,
  WAREHOUSE_PIN_COLOR,
  pinLabel,
  routeColor,
  routeFlow,
  routeHalo,
  routeStroke,
  stopPinIcon,
  vehicleIcon,
  warehousePinIcon,
} from '../../../../shared/route-palette';
import { MapMotion, resolveHeading } from '../../../../shared/map-motion';
import { FIT_MAX_ZOOM, FleetClusterer, fitWithin } from '../../../../shared/fleet-cluster';

/** Filtro de la pantalla de seguimiento. Cadena vacía / null = sin filtro. */
interface TrackingFilter {
  text: string;
  sector: string;
  vehicleId: number | null;
  priority: 'all' | 'priority' | 'normal';
  gps: 'all' | 'with-gps' | 'without-gps';
}

const EMPTY_FILTER: TrackingFilter = { text: '', sector: '', vehicleId: null, priority: 'all', gps: 'all' };

/** Unidad en ruta: su carga, su color en el mapa y su última posición GPS. */
export interface RouteUnit {
  load: Load;
  vehicle: Vehicle | null;
  color: string;
  orders: DeliveryOrder[];
  position: VehiclePosition | null;
  /** Ruta completa de la carga (salida, TODAS sus paradas y retorno); null si no se pudo consultar. */
  route: LoadRoute | null;
}

/** Punto ubicado en el mapa (salida, parada o retorno). */
interface MapPoint {
  position: google.maps.LatLngLiteral;
  title: string;
}

interface MapStop extends MapPoint {
  orderId: number;
  sequence: number;
  closed: boolean;
}

/** Geometría ya geocodificada de una unidad: salida → N paradas en orden → retorno. */
interface UnitGeometry {
  origin: MapPoint | null;
  stops: MapStop[];
  destination: MapPoint | null;
  unresolved: number;
}

/**
 * Seguimiento de pedidos EN RUTA. Un solo mapa de telemetría reúne las rutas (un color por camión),
 * los pines numerados de las paradas pendientes y la posición GPS en vivo de cada unidad.
 */
@Component({
  selector: 'app-tracking-page',
  imports: [DatePipe, DecimalPipe, FormsModule, RouterLink, UtcDatePipe],
  templateUrl: './tracking-page.html',
  styleUrl: './tracking-page.scss',
})
export class TrackingPage implements OnInit, AfterViewInit {
  private readonly mapsLoader = inject(GoogleMapsLoader);
  private readonly trackingService = inject(TrackingService);
  private readonly telemetry = inject(TelemetryService);
  private readonly notifications = inject(NotificationsService);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly Status = OrderStatus;
  readonly statusLabels = orderStatusLabels;

  orders: DeliveryOrder[] = [];
  loads: Load[] = [];
  vehicles: Vehicle[] = [];

  isLoading = false;
  errorMessage = '';
  lastUpdated: Date | null = null;

  filter: TrackingFilter = { ...EMPTY_FILTER };
  filteredOrders: DeliveryOrder[] = [];
  sectorOptions: string[] = [];

  /** Unidades visibles (con al menos un pedido que pasa el filtro). */
  units: RouteUnit[] = [];
  selectedOrderId: number | null = null;
  selectedLoadId: number | null = null;

  telemetryStatus: TelemetryStatus | null = null;
  telemetryError = '';
  readonly positions = new Map<number, VehiclePosition>();

  mapError = '';
  @ViewChild('mapContainer') private mapContainer?: ElementRef<HTMLDivElement>;
  private map: google.maps.Map | null = null;
  private overlays: Array<google.maps.Marker | google.maps.Polyline> = [];
  private readonly vehicleMarkers = new Map<number, google.maps.Marker>();
  /** Halo que late alrededor de cada unidad con señal vigente. */
  private readonly vehicleHalos = new Map<number, google.maps.Marker>();
  /** Desplazamiento fluido de las unidades, flujo sobre la ruta y trazo progresivo. */
  private readonly motion = new MapMotion();
  /** Agrupa unidades cercanas cuando el zoom es lejano (flotas numerosas). */
  private clusterer: FleetClusterer | null = null;
  /** Último rumbo mostrado por unidad (se conserva si el GPS no envía heading y el camión está detenido). */
  private readonly headings = new Map<number, number>();
  /** Cargas cuya ruta ya se trazó con animación en esta consulta (las siguientes se dibujan completas). */
  private readonly revealedLoads = new Set<number>();
  private readonly loadsApi = inject(LoadsService);
  /** Ruta completa de cada carga en curso (para dibujar todas sus paradas, no solo las filtradas). */
  private readonly loadRoutes = new Map<number, LoadRoute>();
  private readonly geometries = new Map<number, UnitGeometry>();
  private readonly traces = new Map<number, RoadTrace>();
  private readonly tracesPending = new Set<number>();
  /** Avisos de trazado por carga (tramos sin camino por calles o direcciones no localizadas). */
  routeNotices: string[] = [];
  private renderToken = 0;
  private fitPending = true;

  ngOnInit(): void {
    this.loadTracking();
    this.loadTelemetry();

    this.notifications.vehiclePositions$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((position) => this.upsertPosition({ ...position, isStale: false }));

    // Las posiciones envejecen aunque no lleguen eventos: se reevalúa cada minuto.
    const staleTimer = setInterval(() => this.refreshStaleness(), 60_000);
    this.destroyRef.onDestroy(() => {
      clearInterval(staleTimer);
      this.motion.dispose();
      this.clusterer?.dispose();
      this.clearOverlays();
      for (const marker of this.vehicleMarkers.values()) marker.setMap(null);
      for (const halo of this.vehicleHalos.values()) halo.setMap(null);
      this.vehicleMarkers.clear();
      this.vehicleHalos.clear();
    });
  }

  ngAfterViewInit(): void {
    void this.initializeMap();
  }

  // ---------------------------------------------------------------- Lectura

  loadTracking(): void {
    this.isLoading = true;
    this.errorMessage = '';

    this.trackingService.getSnapshot().pipe(
      // Con el snapshot llega la ruta completa de cada carga: salida, todas sus paradas (en orden) y retorno.
      // Si una ruta no se puede consultar, esa unidad se dibuja solo con sus pedidos en ruta.
      mergeRoutes((loads) => forkJoin(loads.map((load) =>
        this.loadsApi.getRoute(load.id).pipe(catchError(() => of(null))),
      ))),
    ).subscribe({
      next: ({ orders, loads, vehicles, routes }) => {
        this.loadRoutes.clear();
        for (const route of routes) if (route) this.loadRoutes.set(route.loadId, route);
        this.geometries.clear();
        this.traces.clear();
        this.routeNotices = [];
        // El backend ya devuelve solo pedidos en ruta; el filtro local evita mostrar cerrados si
        // un pedido cambia de estatus entre la consulta y la respuesta.
        this.orders = orders
          .filter((order) => TRACKED_STATUSES.includes(order.status))
          .sort((a, b) => Number(b.isPriority) - Number(a.isPriority) || b.id - a.id);
        this.loads = loads;
        this.vehicles = vehicles;
        this.sectorOptions = [...new Set(this.orders.map((order) => order.sector).filter(Boolean))].sort();
        this.revealedLoads.clear();
        this.fitPending = true;

        this.applyFilter();
        this.lastUpdated = new Date();
        this.isLoading = false;
        this.cdr.detectChanges();
      },
      error: (error: unknown) => {
        this.isLoading = false;
        this.errorMessage =
          error instanceof HttpErrorResponse && error.status === 401
            ? 'Tu sesión expiró. Inicia sesión nuevamente.'
            : error instanceof HttpErrorResponse && error.status === 403
              ? 'No tienes permisos para consultar el seguimiento.'
              : 'No fue posible cargar el seguimiento.';
        this.cdr.detectChanges();
      },
    });
  }

  loadTelemetry(): void {
    this.telemetryError = '';

    this.telemetry.getStatus().subscribe({
      next: (status) => {
        this.telemetryStatus = status;
        this.cdr.markForCheck();
      },
      error: () => {
        this.telemetryError = 'No fue posible consultar el estado de la telemetría GPS.';
        this.cdr.markForCheck();
      },
    });

    this.telemetry.getLatest(24).subscribe({
      next: (positions) => {
        this.positions.clear();
        for (const position of positions) this.positions.set(position.vehicleId, position);
        this.applyFilter();
        this.cdr.markForCheck();
      },
      // Sin permisos o sin lecturas: el mapa se muestra sin unidades.
      error: () => this.cdr.markForCheck(),
    });
  }

  // ---------------------------------------------------------------- Filtro

  get hasActiveFilter(): boolean {
    const f = this.filter;
    return !!f.text.trim() || !!f.sector || f.vehicleId !== null || f.priority !== 'all' || f.gps !== 'all';
  }

  get liveUnits(): number {
    return this.units.filter((unit) => unit.position && !unit.position.isStale).length;
  }

  applyFilter(): void {
    const f = this.filter;
    const terms = f.text.trim().toLowerCase().split(/\s+/).filter(Boolean);

    this.filteredOrders = this.orders.filter((order) => {
      if (f.sector && order.sector !== f.sector) return false;
      if (f.priority === 'priority' && !order.isPriority) return false;
      if (f.priority === 'normal' && order.isPriority) return false;

      const vehicle = this.getVehicleForOrder(order.id);
      if (f.vehicleId !== null && vehicle?.id !== f.vehicleId) return false;

      if (f.gps !== 'all') {
        const hasGps = !!vehicle && this.positions.has(vehicle.id);
        if (f.gps === 'with-gps' ? !hasGps : hasGps) return false;
      }

      if (terms.length === 0) return true;

      const load = this.getLoadForOrder(order.id);
      const haystack = [
        `#${order.id}`, order.externalFolio ?? '', order.customer, order.deliveryAddress, order.sector,
        vehicle?.name ?? '', vehicle?.licensePlate ?? '', load ? `carga ${load.id}` : '',
      ].join(' ').toLowerCase();

      return terms.every((term) => haystack.includes(term));
    });

    this.units = this.buildUnits();
    if (this.selectedLoadId !== null && !this.units.some((unit) => unit.load.id === this.selectedLoadId)) {
      this.selectedLoadId = null;
      this.selectedOrderId = null;
    }
    void this.renderMap();
  }

  clearFilter(): void {
    this.filter = { ...EMPTY_FILTER };
    this.applyFilter();
  }

  private buildUnits(): RouteUnit[] {
    const visible = new Set(this.filteredOrders.map((order) => order.id));

    return this.loads
      .map((load): RouteUnit => {
        const vehicle = this.vehicles.find((item) => item.id === load.vehicleId) ?? null;
        const orders = [...load.orders]
          .sort((a, b) => a.sequence - b.sequence)
          .map((item) => this.orders.find((order) => order.id === item.orderId))
          .filter((order): order is DeliveryOrder => !!order && visible.has(order.id));
        return {
          load, vehicle, color: routeColor(load.id), orders,
          position: this.positions.get(load.vehicleId) ?? null,
          route: this.loadRoutes.get(load.id) ?? null,
        };
      })
      .filter((unit) => unit.orders.length > 0);
  }

  // ---------------------------------------------------------------- Selección

  selectOrder(order: DeliveryOrder): void {
    if (this.selectedOrderId === order.id) {
      this.selectedOrderId = null;
      this.selectedLoadId = null;
    } else {
      this.selectedOrderId = order.id;
      this.selectedLoadId = this.getLoadForOrder(order.id)?.id ?? null;
    }
    void this.renderMap();
    this.focusSelection();
  }

  selectUnit(unit: RouteUnit): void {
    this.selectedLoadId = this.selectedLoadId === unit.load.id ? null : unit.load.id;
    this.selectedOrderId = null;
    void this.renderMap();
    this.focusSelection();
  }

  focusVehicle(unit: RouteUnit, event: Event): void {
    event.stopPropagation();
    if (!this.map || !unit.position) return;
    this.map.panTo({ lat: Number(unit.position.latitude), lng: Number(unit.position.longitude) });
    this.map.setZoom(Math.max(this.map.getZoom() ?? 0, FIT_MAX_ZOOM - 1));
  }

  private focusSelection(): void {
    if (!this.map) return;
    const units = this.selectedLoadId === null ? this.units : this.units.filter((u) => u.load.id === this.selectedLoadId);
    const bounds = new google.maps.LatLngBounds();

    for (const unit of units) {
      const geometry = this.geometries.get(unit.load.id);
      if (geometry) {
        // Toda la ruta de la unidad: salida, sus N paradas y retorno (incluye las geocodificadas).
        for (const point of [geometry.origin, ...geometry.stops, geometry.destination]) {
          if (point) bounds.extend(point.position);
        }
      } else {
        for (const order of unit.orders) {
          if (order.deliveryLatitude !== null && order.deliveryLongitude !== null) {
            bounds.extend({ lat: Number(order.deliveryLatitude), lng: Number(order.deliveryLongitude) });
          }
        }
      }
      if (unit.position) bounds.extend({ lat: Number(unit.position.latitude), lng: Number(unit.position.longitude) });
    }

    if (!bounds.isEmpty()) fitWithin(this.map, bounds);
  }

  // ---------------------------------------------------------------- Ayudas de plantilla

  getVehicleForOrder(orderId: number): Vehicle | null {
    const load = this.getLoadForOrder(orderId);
    return load ? this.vehicles.find((vehicle) => vehicle.id === load.vehicleId) ?? null : null;
  }

  getLoadForOrder(orderId: number): Load | null {
    return this.loads.find((load) => load.orders.some((item) => item.orderId === orderId)) ?? null;
  }

  stopNumber(order: DeliveryOrder): number | null {
    const load = this.getLoadForOrder(order.id);
    return load?.orders.find((item) => item.orderId === order.id)?.sequence ?? null;
  }

  colorForOrder(order: DeliveryOrder): string {
    const load = this.getLoadForOrder(order.id);
    return load ? routeColor(load.id) : '#64748b';
  }

  positionForOrder(orderId: number): VehiclePosition | null {
    const vehicle = this.getVehicleForOrder(orderId);
    return vehicle ? this.positions.get(vehicle.id) ?? null : null;
  }

  positionAge(position: VehiclePosition): string {
    return timeAgo(position.recordedAtUtc);
  }

  getStatusLabel(status: number): string {
    return this.statusLabels[status] ?? `Estado ${status}`;
  }

  // ---------------------------------------------------------------- Telemetría en vivo

  private upsertPosition(position: VehiclePosition): void {
    this.positions.set(position.vehicleId, position);
    for (const unit of this.units) {
      if (unit.load.vehicleId === position.vehicleId) unit.position = position;
    }
    this.renderVehicleMarker(position);
    if (this.filter.gps !== 'all') this.applyFilter();
    this.cdr.markForCheck();
  }

  private refreshStaleness(): void {
    const staleMs = (this.telemetryStatus?.staleAfterMinutes ?? 10) * 60_000;

    for (const position of [...this.positions.values()]) {
      const stale = Date.now() - new Date(normalizeUtc(position.recordedAtUtc)).getTime() > staleMs;
      if (stale !== position.isStale) this.upsertPosition({ ...position, isStale: stale });
    }

    // Se refresca siempre para que "hace N min" avance.
    this.cdr.markForCheck();
  }

  // ---------------------------------------------------------------- Mapa único

  private async initializeMap(): Promise<void> {
    try {
      await this.mapsLoader.load();
    } catch {
      this.mapError = 'No se pudo cargar Google Maps. Verifica la clave y sus restricciones.';
      this.cdr.detectChanges();
      return;
    }

    if (!this.mapContainer) return;

    this.map = new google.maps.Map(this.mapContainer.nativeElement, {
      center: { lat: 20.9674, lng: -89.5926 },
      zoom: 11,
      mapTypeControl: false,
      streetViewControl: false,
      fullscreenControl: true,
      clickableIcons: false,
      gestureHandling: 'greedy',
      minZoom: 5,
      maxZoom: 19,
      // Estilo corporativo sobrio: sin puntos de interés ni transporte que compitan con rutas y pines.
      styles: [
        { featureType: 'poi', stylers: [{ visibility: 'off' }] },
        { featureType: 'transit', stylers: [{ visibility: 'off' }] },
        { featureType: 'road', elementType: 'labels.icon', stylers: [{ visibility: 'off' }] },
        { featureType: 'water', stylers: [{ saturation: -35 }] },
        { featureType: 'landscape', stylers: [{ saturation: -40 }, { lightness: 8 }] },
      ],
    });

    this.clusterer = new FleetClusterer(this.map, () => {
      const entries = new Map<number, { marker: google.maps.Marker; halo?: google.maps.Marker }>();
      for (const [id, marker] of this.vehicleMarkers) entries.set(id, { marker, halo: this.vehicleHalos.get(id) });
      return entries;
    });

    void this.renderMap();
  }

  private clearOverlays(): void {
    this.motion.clearRoutes();
    for (const overlay of this.overlays) overlay.setMap(null);
    this.overlays = [];
  }

  /**
   * Redibuja cada unidad visible con su ruta completa: salida (S) → sus N paradas numeradas en orden → retorno (R),
   * más el camión en su posición GPS real. Las paradas ya cerradas siguen visibles en gris para dar contexto.
   */
  private async renderMap(): Promise<void> {
    const map = this.map;
    if (!map) return;
    const token = ++this.renderToken;

    const geometries = await Promise.all(this.units.map((unit) => this.geometryFor(unit)));
    if (token !== this.renderToken) return;

    this.clearOverlays();
    const bounds = new google.maps.LatLngBounds();

    this.units.forEach((unit, index) => {
      const geometry = geometries[index];
      const dimmed = this.selectedLoadId !== null && this.selectedLoadId !== unit.load.id;
      const opacity = dimmed ? 0.35 : 1;

      if (geometry.origin) {
        bounds.extend(geometry.origin.position);
        this.overlays.push(this.warehouseMarker(map, geometry.origin, 'S', opacity));
      }

      for (const stop of geometry.stops) {
        bounds.extend(stop.position);
        const highlighted = stop.orderId === this.selectedOrderId;
        this.overlays.push(new google.maps.Marker({
          map,
          position: stop.position,
          label: pinLabel(String(stop.sequence)),
          icon: stopPinIcon(stop.closed && !highlighted ? CLOSED_STOP_COLOR : unit.color, { highlighted }),
          opacity: stop.closed && !highlighted ? opacity * 0.8 : opacity,
          zIndex: highlighted ? 500 : dimmed ? 50 : 100 + stop.sequence,
          title: `${unit.vehicle?.name ?? 'Unidad'} · ${stop.title}`,
        }));
      }

      if (geometry.destination) {
        bounds.extend(geometry.destination.position);
        this.overlays.push(this.warehouseMarker(map, geometry.destination, 'R', opacity));
      }

      this.traceRoute(map, unit, geometry, dimmed);
    });

    for (const position of this.positions.values()) {
      this.renderVehicleMarker(position);
      bounds.extend({ lat: Number(position.latitude), lng: Number(position.longitude) });
    }

    if (this.fitPending && !bounds.isEmpty()) {
      fitWithin(map, bounds);
      this.fitPending = false;
    }
  }

  private warehouseMarker(map: google.maps.Map, point: MapPoint, label: 'S' | 'R', opacity: number): google.maps.Marker {
    return new google.maps.Marker({
      map,
      position: point.position,
      label: pinLabel(label),
      icon: warehousePinIcon(WAREHOUSE_PIN_COLOR),
      opacity,
      zIndex: 60,
      title: point.title,
    });
  }

  /**
   * Ubica (una vez por consulta) la salida, todas las paradas y el retorno de la unidad. Usa la ruta completa de la
   * carga; si no se pudo consultar, recurre a los pedidos en ruta del snapshot. Las direcciones sin coordenadas se
   * geocodifican con caché; las que Google no encuentra se omiten y se avisan.
   */
  private async geometryFor(unit: RouteUnit): Promise<UnitGeometry> {
    const cached = this.geometries.get(unit.load.id);
    if (cached) return cached;

    const route = unit.route;
    const coords = (lat: number | null, lng: number | null, address: string): RoutePoint =>
      lat !== null && lng !== null ? { lat: Number(lat), lng: Number(lng) } : address;

    const sources = route
      ? [...route.stops].sort((a, b) => a.sequence - b.sequence).map((stop) => ({
          orderId: stop.orderId,
          sequence: stop.sequence,
          closed: CLOSED_STOP_STATUSES.includes(stop.status),
          title: `Parada ${stop.sequence} · Pedido #${stop.orderId} · ${stop.customer} · ${stop.statusLabel}`,
          point: coords(stop.latitude, stop.longitude, stop.deliveryAddress),
        }))
      : unit.orders.map((order, index) => ({
          orderId: order.id,
          sequence: this.stopNumber(order) ?? index + 1,
          closed: false,
          title: `Parada ${this.stopNumber(order) ?? index + 1} · Pedido #${order.id} · ${order.customer}`,
          point: coords(order.deliveryLatitude, order.deliveryLongitude, order.deliveryAddress),
        }));

    const originWarehouse = route?.origin ?? route?.returnDestination ?? null;
    const destinationWarehouse = route?.returnDestination ?? null;
    const warehousePoint = (w: LoadRoute['origin']): RoutePoint | null =>
      w ? coords(w.latitude, w.longitude, w.address) : null;
    const resolve = (point: RoutePoint | null) => (point === null ? Promise.resolve(null) : resolvePoint(point));

    const [origin, destination, ...stopPositions] = await Promise.all([
      resolve(warehousePoint(originWarehouse)),
      // Si sale y regresa al mismo almacén, el pin S basta.
      destinationWarehouse && destinationWarehouse.id !== originWarehouse?.id ? resolve(warehousePoint(destinationWarehouse)) : Promise.resolve(null),
      ...sources.map((source) => resolvePoint(source.point)),
    ]);

    const stops: MapStop[] = [];
    sources.forEach((source, index) => {
      const position = stopPositions[index];
      if (position) stops.push({ orderId: source.orderId, sequence: source.sequence, closed: source.closed, title: source.title, position });
    });

    const geometry: UnitGeometry = {
      origin: origin && originWarehouse ? { position: origin, title: `Salida · ${originWarehouse.name}` } : null,
      stops,
      destination: destination && destinationWarehouse ? { position: destination, title: `Retorno · ${destinationWarehouse.name}` } : null,
      unresolved: sources.length - stops.length,
    };
    this.geometries.set(unit.load.id, geometry);
    return geometry;
  }

  /** Trazo de la unidad: polilínea planeada del servidor o, si no existe, trazado robusto por calles (con caché). */
  private traceRoute(map: google.maps.Map, unit: RouteUnit, geometry: UnitGeometry, dimmed: boolean): void {
    const polyline = unit.load.plannedPolyline ?? unit.route?.polyline ?? null;
    if (polyline) {
      const path = google.maps.geometry.encoding.decodePath(polyline).map((point) => point.toJSON());
      this.drawPath(map, unit, path, dimmed);
      return;
    }

    const trace = this.traces.get(unit.load.id);
    if (trace) {
      this.drawTrace(map, unit, trace, dimmed);
      return;
    }

    const points = [
      geometry.origin?.position,
      ...geometry.stops.map((stop) => stop.position),
      geometry.destination?.position,
    ].filter((point): point is google.maps.LatLngLiteral => !!point);
    if (points.length < 2 || this.tracesPending.has(unit.load.id)) return;

    this.tracesPending.add(unit.load.id);
    const token = this.renderToken;
    void traceRoadRoute(points).then((result) => {
      this.tracesPending.delete(unit.load.id);
      // Si mientras tanto llegó una consulta nueva, la carga ya no es la misma: se descarta.
      if (!this.units.some((item) => item.load.id === unit.load.id)) return;
      result.unresolved += geometry.unresolved;
      this.traces.set(unit.load.id, result);
      this.updateNotices();
      if (token === this.renderToken) {
        this.drawTrace(map, unit, result, this.selectedLoadId !== null && this.selectedLoadId !== unit.load.id);
      }
      this.cdr.markForCheck();
    });
  }

  /** Tramos por calles con el estilo normal; los que no tienen camino, punteados (nunca toda la ruta en recta). */
  private drawTrace(map: google.maps.Map, unit: RouteUnit, trace: RoadTrace, dimmed: boolean): void {
    if (trace.straightLegs === 0) {
      this.drawPath(map, unit, trace.path, dimmed);
      return;
    }

    for (const segment of trace.segments) {
      if (segment.byRoad) {
        this.drawPath(map, unit, segment.path, dimmed);
      } else {
        this.overlays.push(new google.maps.Polyline({ map, path: segment.path, ...straightSegmentOptions(unit.color, dimmed ? 0.3 : 0.8) }));
      }
    }
  }

  private updateNotices(): void {
    this.routeNotices = this.units
      .map((unit) => {
        const trace = this.traces.get(unit.load.id);
        const message = trace ? traceMessage(trace) : null;
        return message ? `${unit.vehicle?.name ?? 'Unidad'} · Carga #${unit.load.id}: ${message}` : null;
      })
      .filter((message): message is string => !!message);
  }

  /**
   * Dibuja una ruta en tres capas: contorno blanco, trazo del color de la unidad y chevrones que fluyen en el
   * sentido del recorrido. La primera vez que aparece en esta consulta se traza de origen a destino.
   */
  private drawPath(map: google.maps.Map, unit: RouteUnit, path: google.maps.LatLngLiteral[], dimmed: boolean): void {
    if (path.length < 2) return;

    const stroke = new google.maps.Polyline({
      map, path, ...routeStroke(unit.color), ...(dimmed ? { strokeOpacity: 0.25, strokeWeight: 4 } : {}),
    });
    const layers = [stroke];

    if (!dimmed) {
      const halo = new google.maps.Polyline({ map, path, ...routeHalo() });
      const flow = new google.maps.Polyline({ map, path, ...routeFlow() });
      layers.push(halo, flow);
      this.motion.flow(flow);
    }

    this.overlays.push(...layers);

    if (!this.revealedLoads.has(unit.load.id)) {
      this.revealedLoads.add(unit.load.id);
      this.motion.reveal(layers, path);
    }
  }

  private renderVehicleMarker(position: VehiclePosition): void {
    if (!this.map) return;

    const load = this.loads.find((item) => item.vehicleId === position.vehicleId);
    const color = routeColor(load?.id ?? position.loadId ?? position.vehicleId);
    const latLng = { lat: Number(position.latitude), lng: Number(position.longitude) };
    const title =
      `${position.vehicleName} · ${position.licensePlate}` +
      (position.speedKmh !== null ? ` · ${Math.round(Number(position.speedKmh))} km/h` : '') +
      ` · ${this.positionAge(position)}`;
    let marker = this.vehicleMarkers.get(position.vehicleId);
    const previous = marker?.getPosition()?.toJSON() ?? null;
    // Rumbo del GPS o, si no llega, el del propio desplazamiento: la flecha apunta hacia donde avanza.
    const heading = resolveHeading(position.headingDegrees, previous, latLng, this.headings.get(position.vehicleId) ?? null);
    this.headings.set(position.vehicleId, heading);

    if (marker) {
      // Entre lecturas el camión se desliza y gira suavemente hasta su nueva posición en lugar de saltar.
      const shown = marker.getIcon() as google.maps.Symbol | undefined;
      marker.setIcon(vehicleIcon(color, shown?.rotation ?? heading, position.isStale));
      marker.setTitle(title);
      this.motion.glide(marker, latLng, heading);
    } else {
      const icon = vehicleIcon(color, heading, position.isStale);
      marker = new google.maps.Marker({ map: this.map, position: latLng, title, icon, zIndex: 1000 });
      this.vehicleMarkers.set(position.vehicleId, marker);
    }

    // Pulso "en vivo" solo con señal vigente; una lectura antigua queda quieta y en gris.
    let halo = this.vehicleHalos.get(position.vehicleId);
    if (position.isStale) {
      halo?.setMap(null);
      this.vehicleHalos.delete(position.vehicleId);
      this.motion.stopPulse(marker);
      this.clusterer?.schedule();
      return;
    }

    if (!halo) {
      halo = new google.maps.Marker({
        map: this.map, position: marker.getPosition() ?? latLng, clickable: false, zIndex: 999,
      });
      this.vehicleHalos.set(position.vehicleId, halo);
    }
    this.motion.pulse(marker, halo, color);
    this.clusterer?.schedule();
  }
}
