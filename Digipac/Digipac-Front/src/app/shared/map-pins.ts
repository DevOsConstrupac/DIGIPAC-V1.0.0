export interface LatLng {
  lat: number;
  lng: number;
}

/** ~12 m en Mérida: suficiente para que dos pines no se tapen y sin cambiar de cuadra. */
const SPREAD_DEGREES = 0.00011;

/**
 * Pedidos con la misma dirección caían en el mismo punto y un pin tapaba al otro, así que la ruta parecía tener menos
 * paradas. Cada repetición se coloca en un círculo alrededor del punto original; las paradas sin ubicar quedan en null.
 */
export function spreadOverlappingPins<T extends LatLng>(points: ReadonlyArray<T | null | undefined>): Array<LatLng | null> {
  const seen = new Map<string, number>();
  return points.map((point) => {
    if (!point) return null;
    const key = `${point.lat.toFixed(5)},${point.lng.toFixed(5)}`;
    const repeat = seen.get(key) ?? 0;
    seen.set(key, repeat + 1);
    if (repeat === 0) return { lat: point.lat, lng: point.lng };
    const angle = (repeat - 1) * (Math.PI / 3);
    const ring = Math.ceil(repeat / 6);
    return {
      lat: point.lat + Math.sin(angle) * SPREAD_DEGREES * ring,
      lng: point.lng + Math.cos(angle) * SPREAD_DEGREES * ring,
    };
  });
}
