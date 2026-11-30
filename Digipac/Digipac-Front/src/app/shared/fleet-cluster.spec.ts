import { FleetClusterer, clusterPoints } from './fleet-cluster';
import { lerpAngle, resolveHeading } from './map-motion';

describe('FleetClusterer.dispose', () => {
  it('does not throw when Google rejected the key and addListener returned undefined', () => {
    // Con gm_authFailure (RefererNotAllowedMapError) la API de Maps queda desactivada.
    const map = { addListener: () => undefined } as unknown as google.maps.Map;
    const clusterer = new FleetClusterer(map, () => new Map());

    expect(() => clusterer.dispose()).not.toThrow();
    expect(() => clusterer.dispose()).not.toThrow();
  });

  it('removes the idle listener exactly once', () => {
    const remove = vi.fn();
    const map = { addListener: () => ({ remove }) } as unknown as google.maps.Map;
    const clusterer = new FleetClusterer(map, () => new Map());

    clusterer.dispose();
    clusterer.dispose();
    expect(remove).toHaveBeenCalledTimes(1);
  });
});

describe('fleet-cluster', () => {
  it('groups units that overlap on screen and keeps distant ones apart', () => {
    const clusters = clusterPoints([
      { id: 1, x: 100, y: 100 },
      { id: 2, x: 120, y: 110 },
      { id: 3, x: 130, y: 90 },
      { id: 4, x: 600, y: 400 },
    ], 52);

    expect(clusters.map((cluster) => cluster.ids)).toEqual([[1, 2, 3], [4]]);
    expect(clusters[0].x).toBeCloseTo(116.67, 1);
  });

  it('is stable regardless of the order positions arrive in', () => {
    const points = [{ id: 3, x: 0, y: 0 }, { id: 1, x: 10, y: 0 }, { id: 2, x: 500, y: 0 }];
    expect(clusterPoints(points)).toEqual(clusterPoints([...points].reverse()));
  });
});

describe('vehicle heading', () => {
  it('turns by the shortest way', () => {
    expect(lerpAngle(350, 10, 0.5)).toBeCloseTo(0);
    expect(lerpAngle(10, 350, 0.5)).toBeCloseTo(0);
    expect(lerpAngle(90, 180, 1)).toBeCloseTo(180);
  });

  it('uses the GPS heading, else the movement bearing, else keeps the last one', () => {
    const a = { lat: 20.97, lng: -89.62 };
    const north = { lat: 20.98, lng: -89.62 };
    const east = { lat: 20.97, lng: -89.61 };

    expect(resolveHeading(270, a, north, 0)).toBe(270);
    expect(resolveHeading(null, a, north, 120)).toBeCloseTo(0, 0);
    expect(resolveHeading(null, a, east, 0)).toBeCloseTo(90, 0);
    // Ruido de GPS con la unidad detenida (< 8 m): conserva el rumbo anterior.
    expect(resolveHeading(null, a, { lat: 20.97002, lng: -89.62 }, 135)).toBe(135);
  });
});
