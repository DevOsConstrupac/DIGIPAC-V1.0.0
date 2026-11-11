/// <reference types="google.maps" />

/** Por encima de este zoom no se agrupa: cada unidad se ve por separado. */
export const CLUSTER_MAX_ZOOM = 14;
/** Distancia en pantalla (px) por debajo de la cual dos unidades se agrupan. */
export const CLUSTER_RADIUS_PX = 52;
/** Zoom máximo al ajustar el mapa a un grupo o a la flota (evita acercamientos excesivos con un solo punto). */
export const FIT_MAX_ZOOM = 16;

export interface ScreenPoint {
  id: number;
  x: number;
  y: number;
}

export interface PointCluster {
  ids: number[];
  x: number;
  y: number;
}

/**
 * Agrupación voraz por distancia en pantalla (O(n·k)): cada punto se une al primer grupo cuyo centro está a menos
 * de `radius` px; el centro se recalcula como promedio. Suficiente y estable para flotas de cientos de unidades.
 */
export function clusterPoints(points: readonly ScreenPoint[], radius = CLUSTER_RADIUS_PX): PointCluster[] {
  const clusters: PointCluster[] = [];
  const limit = radius * radius;

  for (const point of [...points].sort((a, b) => a.id - b.id)) {
    const target = clusters.find((cluster) => (cluster.x - point.x) ** 2 + (cluster.y - point.y) ** 2 < limit);
    if (target) {
      const n = target.ids.length;
      target.x = (target.x * n + point.x) / (n + 1);
      target.y = (target.y * n + point.y) / (n + 1);
      target.ids.push(point.id);
    } else {
      clusters.push({ ids: [point.id], x: point.x, y: point.y });
    }
  }

  return clusters;
}

/** Ícono del grupo: círculo con el número de unidades; crece suavemente con el tamaño de la flota agrupada. */
export function clusterIcon(count: number): google.maps.Symbol {
  return {
    path: google.maps.SymbolPath.CIRCLE,
    scale: Math.min(26, 13 + Math.log2(count) * 3),
    fillColor: '#1e293b',
    fillOpacity: 0.92,
    strokeColor: '#faf7f2',
    strokeWeight: 2.5,
  };
}

/**
 * Agrupa los marcadores de las unidades cuando el zoom es lejano. Oculta los miembros de cada grupo (y su halo)
 * y muestra un marcador con el conteo; al pulsarlo, el mapa se ajusta a esas unidades.
 */
export class FleetClusterer {
  private readonly clusterMarkers: google.maps.Marker[] = [];
  private timer: ReturnType<typeof setTimeout> | null = null;
  private readonly idleListener: google.maps.MapsEventListener;

  constructor(
    private readonly map: google.maps.Map,
    /** Marcadores de unidades por id de vehículo, con su halo (si tiene). */
    private readonly markers: () => ReadonlyMap<number, { marker: google.maps.Marker; halo?: google.maps.Marker }>,
  ) {
    this.idleListener = map.addListener('idle', () => this.update());
  }

  /** Recalcula en el siguiente cuadro tranquilo (agrupa muchas actualizaciones de GPS seguidas). */
  schedule(): void {
    if (this.timer !== null) return;
    this.timer = setTimeout(() => {
      this.timer = null;
      this.update();
    }, 250);
  }

  update(): void {
    const projection = this.map.getProjection();
    const zoom = this.map.getZoom() ?? 0;
    const current = this.markers();
    const entries = [...current];
    this.clearClusters();

    if (!projection || zoom > CLUSTER_MAX_ZOOM || entries.length < 2) {
      for (const [, item] of entries) this.setVisible(item, true);
      return;
    }

    const scale = 2 ** zoom;
    const points: ScreenPoint[] = [];
    for (const [id, item] of entries) {
      const position = item.marker.getPosition();
      const world = position ? projection.fromLatLngToPoint(position) : null;
      if (world) points.push({ id, x: world.x * scale, y: world.y * scale });
    }

    for (const cluster of clusterPoints(points)) {
      const members = cluster.ids
        .map((id) => current.get(id))
        .filter((item): item is { marker: google.maps.Marker; halo?: google.maps.Marker } => !!item);
      if (members.length < 2) {
        for (const item of members) this.setVisible(item, true);
        continue;
      }

      for (const item of members) this.setVisible(item, false);
      const bounds = new google.maps.LatLngBounds();
      for (const item of members) {
        const position = item.marker.getPosition();
        if (position) bounds.extend(position);
      }

      const marker = new google.maps.Marker({
        map: this.map,
        position: bounds.getCenter(),
        icon: clusterIcon(members.length),
        label: { text: String(members.length), color: '#faf7f2', fontSize: '12px', fontWeight: '700' },
        title: `${members.length} unidades · acercar`,
        zIndex: 1100,
      });
      marker.addListener('click', () => fitWithin(this.map, bounds));
      this.clusterMarkers.push(marker);
    }
  }

  dispose(): void {
    if (this.timer !== null) clearTimeout(this.timer);
    this.idleListener.remove();
    this.clearClusters();
  }

  private setVisible(item: { marker: google.maps.Marker; halo?: google.maps.Marker }, visible: boolean): void {
    if (item.marker.getVisible() !== visible) item.marker.setVisible(visible);
    if (item.halo && item.halo.getVisible() !== visible) item.halo.setVisible(visible);
  }

  private clearClusters(): void {
    for (const marker of this.clusterMarkers) marker.setMap(null);
    this.clusterMarkers.length = 0;
  }
}

/** `fitBounds` con un tope de acercamiento: un solo punto no termina a nivel de calle. */
export function fitWithin(map: google.maps.Map, bounds: google.maps.LatLngBounds, padding = 72, maxZoom = FIT_MAX_ZOOM): void {
  if (bounds.isEmpty()) return;
  google.maps.event.addListenerOnce(map, 'idle', () => {
    if ((map.getZoom() ?? 0) > maxZoom) map.setZoom(maxZoom);
  });
  map.fitBounds(bounds, padding);
}
