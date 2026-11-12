/// <reference types="google.maps" />

export const MOTION = {
  glideMs: 1400,
  revealMs: 900,
  flowPxPerSecond: 28,
  pulseMs: 2200,
} as const;

export function prefersReducedMotion(): boolean {
  return typeof window !== 'undefined' && !!window.matchMedia?.('(prefers-reduced-motion: reduce)').matches;
}

export function easeInOutCubic(t: number): number {
  return t < 0.5 ? 4 * t * t * t : 1 - (-2 * t + 2) ** 3 / 2;
}

/** Interpola tomando el camino corto en longitud. */
export function lerpLatLng(
  from: google.maps.LatLngLiteral,
  to: google.maps.LatLngLiteral,
  t: number,
): google.maps.LatLngLiteral {
  let deltaLng = to.lng - from.lng;
  if (deltaLng > 180) deltaLng -= 360;
  if (deltaLng < -180) deltaLng += 360;
  return { lat: from.lat + (to.lat - from.lat) * t, lng: from.lng + deltaLng * t };
}

/** 0–360°, 0 = norte, sentido horario. */
export function bearing(from: google.maps.LatLngLiteral, to: google.maps.LatLngLiteral): number {
  const rad = Math.PI / 180;
  const y = Math.sin((to.lng - from.lng) * rad) * Math.cos(to.lat * rad);
  const x =
    Math.cos(from.lat * rad) * Math.sin(to.lat * rad) -
    Math.sin(from.lat * rad) * Math.cos(to.lat * rad) * Math.cos((to.lng - from.lng) * rad);
  return (Math.atan2(y, x) / rad + 360) % 360;
}

export function distanceMeters(from: google.maps.LatLngLiteral, to: google.maps.LatLngLiteral): number {
  const rad = Math.PI / 180;
  const dLat = (to.lat - from.lat) * rad;
  const dLng = (to.lng - from.lng) * rad;
  const a = Math.sin(dLat / 2) ** 2 + Math.cos(from.lat * rad) * Math.cos(to.lat * rad) * Math.sin(dLng / 2) ** 2;
  return 2 * 6_371_000 * Math.asin(Math.min(1, Math.sqrt(a)));
}

/** Giro más corto: de 350° a 10° gira 20°, no 340°. */
export function lerpAngle(from: number, to: number, t: number): number {
  const delta = ((((to - from) % 360) + 540) % 360) - 180;
  return (from + delta * t + 360) % 360;
}

/** El del GPS si llega; si no, el del desplazamiento (solo si avanzó más de minMeters, para no girar con el ruido). */
export function resolveHeading(
  gpsHeading: number | null | undefined,
  previous: google.maps.LatLngLiteral | null,
  next: google.maps.LatLngLiteral,
  previousHeading: number | null,
  minMeters = 8,
): number {
  if (gpsHeading !== null && gpsHeading !== undefined && Number.isFinite(Number(gpsHeading))) return (Number(gpsHeading) + 360) % 360;
  if (previous && distanceMeters(previous, next) >= minMeters) return bearing(previous, next);
  return previousHeading ?? 0;
}

export function slicePath<T>(path: readonly T[], progress: number): T[] {
  if (path.length <= 2 || progress >= 1) return [...path];
  const count = Math.max(2, Math.ceil(path.length * Math.max(0, progress)));
  return path.slice(0, count);
}

export function pulseSymbol(color: string, t: number): google.maps.Symbol {
  return {
    path: google.maps.SymbolPath.CIRCLE,
    scale: 9 + 13 * t,
    fillColor: color,
    fillOpacity: 0.22 * (1 - t),
    strokeColor: color,
    strokeOpacity: 0.55 * (1 - t),
    strokeWeight: 1.5,
  };
}

interface Glide {
  from: google.maps.LatLngLiteral;
  to: google.maps.LatLngLiteral;
  start: number;
  duration: number;
  fromHeading: number | null;
  toHeading: number | null;
}

interface Reveal {
  polylines: google.maps.Polyline[];
  path: google.maps.LatLngLiteral[];
  start: number;
}

interface Pulse {
  halo: google.maps.Marker;
  color: string;
  phase: number;
}

/** Cada pantalla crea el suyo y llama a dispose() al destruirse. */
export class MapMotion {
  private readonly reduced = prefersReducedMotion();
  private readonly glides = new Map<google.maps.Marker, Glide>();
  private readonly flows = new Set<google.maps.Polyline>();
  private readonly reveals = new Set<Reveal>();
  private readonly pulses = new Map<google.maps.Marker, Pulse>();
  private frame: number | null = null;
  private flowOffset = 0;
  private lastTick = 0;

  glide(marker: google.maps.Marker, to: google.maps.LatLngLiteral, heading: number | null = null, duration: number = MOTION.glideMs): void {
    const current = marker.getPosition();
    const icon = marker.getIcon();
    const fromHeading = icon && typeof icon === 'object' && 'rotation' in icon ? Number(icon.rotation ?? 0) : null;

    if (this.reduced || !current) {
      this.glides.delete(marker);
      marker.setPosition(to);
      if (heading !== null) rotateMarker(marker, heading);
      this.pulses.get(marker)?.halo.setPosition(to);
      return;
    }

    // Si ya iba en camino, parte de donde está ahora para no "teletransportarse".
    const from = { lat: current.lat(), lng: current.lng() };
    const moved = Math.abs(from.lat - to.lat) > 1e-7 || Math.abs(from.lng - to.lng) > 1e-7;
    const turns = heading !== null && fromHeading !== null && Math.abs(lerpAngle(fromHeading, heading, 1) - fromHeading) > 0.5;
    if (!moved && !turns) return;
    this.glides.set(marker, { from, to, start: performance.now(), duration, fromHeading: heading === null ? null : fromHeading ?? heading, toHeading: heading });
    this.ensureRunning();
  }

  flow(polyline: google.maps.Polyline): void {
    if (this.reduced) return;
    this.flows.add(polyline);
    this.ensureRunning();
  }

  reveal(polylines: google.maps.Polyline[], path: google.maps.LatLngLiteral[]): void {
    if (this.reduced || path.length <= 2) {
      for (const polyline of polylines) polyline.setPath(path);
      return;
    }
    for (const polyline of polylines) polyline.setPath(slicePath(path, 0));
    this.reveals.add({ polylines, path, start: performance.now() });
    this.ensureRunning();
  }

  pulse(vehicle: google.maps.Marker, halo: google.maps.Marker, color: string): void {
    const existing = this.pulses.get(vehicle);
    if (existing) {
      existing.color = color;
      existing.halo = halo;
    } else {
      this.pulses.set(vehicle, { halo, color, phase: Math.random() });
    }

    if (this.reduced) {
      halo.setIcon(pulseSymbol(color, 0.35));
      return;
    }
    this.ensureRunning();
  }

  stopPulse(vehicle: google.maps.Marker): void {
    this.pulses.delete(vehicle);
  }

  clearRoutes(): void {
    this.flows.clear();
    this.reveals.clear();
  }

  dispose(): void {
    if (this.frame !== null && typeof cancelAnimationFrame === 'function') cancelAnimationFrame(this.frame);
    this.frame = null;
    this.glides.clear();
    this.flows.clear();
    this.reveals.clear();
    this.pulses.clear();
  }

  private ensureRunning(): void {
    if (this.frame === null && typeof requestAnimationFrame === 'function') {
      this.lastTick = performance.now();
      this.frame = requestAnimationFrame((now) => this.tick(now));
    }
  }

  private tick(now: number): void {
    const elapsed = Math.min(100, now - this.lastTick);
    this.lastTick = now;

    for (const [marker, glide] of this.glides) {
      const t = Math.min(1, (now - glide.start) / glide.duration);
      const position = lerpLatLng(glide.from, glide.to, easeInOutCubic(t));
      marker.setPosition(position);
      if (glide.toHeading !== null && glide.fromHeading !== null) {
        rotateMarker(marker, lerpAngle(glide.fromHeading, glide.toHeading, easeInOutCubic(Math.min(1, t * 1.6))));
      }
      this.pulses.get(marker)?.halo.setPosition(position);
      if (t >= 1) this.glides.delete(marker);
    }

    for (const reveal of this.reveals) {
      const t = Math.min(1, (now - reveal.start) / MOTION.revealMs);
      const partial = slicePath(reveal.path, easeInOutCubic(t));
      for (const polyline of reveal.polylines) polyline.setPath(partial);
      if (t >= 1) this.reveals.delete(reveal);
    }

    if (this.flows.size > 0) {
      this.flowOffset = (this.flowOffset + (MOTION.flowPxPerSecond * elapsed) / 1000) % 10_000;
      for (const polyline of this.flows) {
        const icons = polyline.get('icons') as google.maps.IconSequence[] | undefined;
        if (!icons?.length) continue;
        const repeat = parseFloat(String(icons[0].repeat ?? '24')) || 24;
        polyline.set('icons', icons.map((icon) => ({ ...icon, offset: `${this.flowOffset % repeat}px` })));
      }
    }

    for (const pulse of this.pulses.values()) {
      pulse.halo.setIcon(pulseSymbol(pulse.color, (now / MOTION.pulseMs + pulse.phase) % 1));
    }

    const busy = this.glides.size + this.flows.size + this.reveals.size + this.pulses.size > 0;
    this.frame = busy ? requestAnimationFrame((next) => this.tick(next)) : null;
  }
}

export function rotateMarker(marker: google.maps.Marker, rotation: number): void {
  const icon = marker.getIcon();
  if (icon && typeof icon === 'object' && 'path' in icon) marker.setIcon({ ...(icon as google.maps.Symbol), rotation });
}
