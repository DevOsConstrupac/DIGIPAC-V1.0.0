import { easeInOutCubic, lerpLatLng, slicePath } from './map-motion';

describe('map-motion', () => {
  it('eases smoothly from 0 to 1 without overshooting', () => {
    expect(easeInOutCubic(0)).toBe(0);
    expect(easeInOutCubic(0.5)).toBeCloseTo(0.5);
    expect(easeInOutCubic(1)).toBe(1);
    for (let t = 0; t <= 1; t += 0.1) {
      expect(easeInOutCubic(t)).toBeGreaterThanOrEqual(0);
      expect(easeInOutCubic(t)).toBeLessThanOrEqual(1);
    }
  });

  it('interpolates the truck position between two GPS readings', () => {
    const from = { lat: 20.96, lng: -89.62 };
    const to = { lat: 21.0, lng: -89.58 };
    expect(lerpLatLng(from, to, 0)).toEqual(from);
    const mid = lerpLatLng(from, to, 0.5);
    expect(mid.lat).toBeCloseTo(20.98);
    expect(mid.lng).toBeCloseTo(-89.6);
    // Por el camino corto al cruzar el antimeridiano.
    expect(lerpLatLng({ lat: 0, lng: 179 }, { lat: 0, lng: -179 }, 0.5).lng).toBeCloseTo(180);
  });

  it('reveals a route progressively from its origin', () => {
    const path = Array.from({ length: 10 }, (_, index) => index);
    expect(slicePath(path, 0)).toEqual([0, 1]);
    expect(slicePath(path, 0.5)).toEqual([0, 1, 2, 3, 4]);
    expect(slicePath(path, 1)).toEqual(path);
    expect(slicePath([1, 2], 0)).toEqual([1, 2]);
  });
});
