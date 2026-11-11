import { MAX_POINTS_PER_REQUEST, chunkPoints, withCountry } from './road-route';
import { OrderStatus, orderStatusPhase } from '../core/models/order-status';

describe('chunkPoints', () => {
  it('keeps short routes in a single request', () => {
    const points = Array.from({ length: MAX_POINTS_PER_REQUEST }, (_, i) => i);
    expect(chunkPoints(points)).toEqual([points]);
  });

  it('splits long routes into chunks that share endpoints and never drop a stop', () => {
    const points = Array.from({ length: 60 }, (_, i) => i);
    const chunks = chunkPoints(points);

    for (const chunk of chunks) expect(chunk.length).toBeLessThanOrEqual(MAX_POINTS_PER_REQUEST);
    for (let i = 1; i < chunks.length; i++) {
      expect(chunks[i][0]).toBe(chunks[i - 1][chunks[i - 1].length - 1]);
    }
    expect([...new Set(chunks.flat())]).toEqual(points);
  });
});

describe('withCountry', () => {
  it('appends México only when missing', () => {
    expect(withCountry('Calle 60, Mérida')).toBe('Calle 60, Mérida, México');
    expect(withCountry('Calle 60, Mérida, Yucatán, Mexico')).toBe('Calle 60, Mérida, Yucatán, Mexico');
  });
});

describe('orderStatusPhase', () => {
  it('groups specific statuses into operational phases', () => {
    expect(orderStatusPhase(OrderStatus.PendingValidation).phase).toBe('pending');
    expect(orderStatusPhase(OrderStatus.InPreparation).phase).toBe('preparation');
    expect(orderStatusPhase(OrderStatus.InTransit).phase).toBe('transit');
    expect(orderStatusPhase(OrderStatus.Finished).phase).toBe('delivered');
    expect(orderStatusPhase(OrderStatus.Cancelled)).toEqual({ phase: 'cancelled', label: 'Cancelada', step: 0 });
  });

  it('maps every known status', () => {
    for (const status of Object.values(OrderStatus)) {
      expect(orderStatusPhase(status).label).toBeTruthy();
    }
  });
});
