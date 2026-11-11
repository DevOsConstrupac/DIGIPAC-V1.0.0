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
  ViewChild,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { PlanRouteResponse, RoutePlan, routeOptimizationLabels } from '../../../../core/models/routes.model';
import { RoutesService } from '../../../../core/services/routes';
import { GoogleMapsLoader } from '../../../../core/services/google-maps-loader';
import { pinLabel, routeColor, routeFlow, routeHalo, routeStroke, stopPinIcon } from '../../../../shared/route-palette';
import { MapMotion } from '../../../../shared/map-motion';
import { fitWithin } from '../../../../shared/fleet-cluster';
import { RoutePoint, straightSegmentOptions, traceMessage, traceRoadRoute } from '../../../../shared/road-route';

@Component({
  selector: 'app-routes-page',
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './routes-page.html',
  styleUrl: './routes-page.scss',
})
export class RoutesPage implements AfterViewInit {
  private readonly routesService = inject(RoutesService);
  readonly optimizationLabels = routeOptimizationLabels;
  /** Color único por carga (mismo tono en seguimiento y en el mapa del pedido). */
  readonly routeColor = routeColor;
  /** Ruta enfocada en el mapa (null = todas). Con rutas cruzadas, el operador elige una a la vez. */
  focusedLoadId: number | null = null;
  private readonly mapsLoader = inject(GoogleMapsLoader);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly toasts = inject(ToastService);
  private readonly zone = inject(NgZone);

  // Fecha local (toISOString daría el día siguiente después de las 18:00 en UTC-6).
  routeDate = localDateIso();

  isLoading = false;
  errorMessage = '';

  routeResponse: PlanRouteResponse | null = null;
  private map: google.maps.Map | null = null;
  private readonly markers: google.maps.Marker[] = [];
  private readonly polylines: google.maps.Polyline[] = [];
  /** Se incrementa en cada dibujo: los trazos asíncronos de un dibujo anterior se descartan. */
  private renderToken = 0;
  /** Aviso cuando algún tramo no tiene camino por calles (se dibuja punteado y se explica aquí). */
  routeNotice: string | null = null;
  /** Flechas que fluyen en el sentido del recorrido y trazo progresivo de cada ruta planeada. */
  private readonly motion = new MapMotion();
  private readonly disposeMotion = inject(DestroyRef).onDestroy(() => this.motion.dispose());

  @ViewChild('routeMap')
  private routeMap?: ElementRef<HTMLDivElement>;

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

    this.routesService
      .plan({
        date: `${this.routeDate}T00:00:00`,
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

  /** Enfoca una ruta (o todas): las demás se ocultan y el mapa se ajusta a la elegida. */
  focusRoute(loadId: number | null): void {
    if (this.focusedLoadId === loadId) {
      return;
    }

    this.focusedLoadId = loadId;
    this.cdr.markForCheck();
    void this.renderRouteMap();
  }

  /**
   * Dibuja las rutas planeadas usando SOLO geometría real de Google:
   * - con polilínea del servidor (Routes API, calidad HIGH_QUALITY) se pinta tal cual, sin simplificar;
   * - sin ella, se traza en el navegador por calles (vértices de cada paso, respetando el orden planeado).
   * Un tramo que Google no puede unir por calles se dibuja punteado y se avisa; nunca se presenta como ruta real.
   */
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

    await Promise.all(
      this.routeResponse.routePlans
        .flatMap((route) => route.stops)
        .filter((stop) => stop.latitude === null || stop.longitude === null)
        .map(async (stop) => {
          const location = await this.geocodeAddress(geocoder, stop.deliveryAddress);

          if (location) {
            stop.latitude = location.lat();
            stop.longitude = location.lng();
          }
        }),
    );

    if (token !== this.renderToken) return;

    const visible = this.routeResponse.routePlans.filter((plan) => this.focusedLoadId === null || plan.loadId === this.focusedLoadId);
    const notices: string[] = [];
    const traces: Promise<void>[] = [];

    for (const route of visible) {
      const color = routeColor(route.loadId);

      if (route.polyline) {
        const path = google.maps.geometry.encoding.decodePath(route.polyline).map((point) => point.toJSON());
        this.drawFlow(path, color);
        path.forEach((point) => bounds.extend(point));
      } else {
        // Paradas en el orden planeado; las que no se ubicaron viajan como dirección y las resuelve el trazador.
        const points: RoutePoint[] = route.stops.map((stop) =>
          stop.latitude !== null && stop.longitude !== null
            ? { lat: Number(stop.latitude), lng: Number(stop.longitude) }
            : this.normalizeMapAddress(stop.deliveryAddress),
        );
        if (points.length >= 2) {
          traces.push(this.traceInBrowser(map, route, points, color, bounds, token, notices));
        }
      }

      for (const stop of route.stops) {
        if (stop.latitude === null || stop.longitude === null) {
          continue;
        }

        const position = {
          lat: Number(stop.latitude),
          lng: Number(stop.longitude),
        };

        const marker = new google.maps.Marker({
          map,
          position,
          label: pinLabel(String(stop.sequence)),
          icon: stopPinIcon(color),
          title: `${route.vehicleName} · parada ${stop.sequence} · Pedido #${stop.orderId} · ${stop.customer}`,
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

  /** Traza una ruta sin polilínea del servidor con DirectionsService (tramos de 25 puntos, reintentos, sin reordenar). */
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

    // Distancia y tiempo reales de Google (solo si todos los tramos fueron por calles; si no, se conserva el estimado).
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

  /** Ruta planeada en tres capas (contorno, color de la carga y flechas en movimiento) con trazo progresivo. */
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

  private normalizeMapAddress(address: string): string {
    const normalized = address.trim();
    if (/méxico|mexico/i.test(normalized)) return normalized;
    if (/yuc(at[aá]n)?/i.test(normalized)) return `${normalized}, México`;
    return `${normalized}, Mérida, Yucatán, México`;
  }

  private mapAddressCandidates(address: string): string[] {
    const normalized = address.trim();
    const candidates = [
      this.normalizeMapAddress(normalized),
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
