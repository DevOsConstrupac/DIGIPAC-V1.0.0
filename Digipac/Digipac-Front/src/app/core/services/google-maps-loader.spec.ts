import { GoogleMapsLoader, mapsAuthFailureMessage } from './google-maps-loader';

describe('GoogleMapsLoader auth failure', () => {
  afterEach(() => {
    delete window.gm_authFailure;
  });

  it('notifies subscribers when Google rejects the key, and late subscribers immediately', () => {
    const loader = new GoogleMapsLoader();
    const early = vi.fn();
    loader.onAuthFailure(early);

    expect(loader.authFailed).toBe(false);
    window.gm_authFailure?.();

    expect(loader.authFailed).toBe(true);
    expect(early).toHaveBeenCalledTimes(1);

    const late = vi.fn();
    loader.onAuthFailure(late);
    expect(late).toHaveBeenCalledTimes(1);
  });

  it('keeps a previously installed gm_authFailure handler and supports unsubscribing', () => {
    const previous = vi.fn();
    window.gm_authFailure = previous;
    const loader = new GoogleMapsLoader();
    const handler = vi.fn();
    const stop = loader.onAuthFailure(handler);

    stop();
    window.gm_authFailure?.();

    expect(previous).toHaveBeenCalledTimes(1);
    expect(handler).not.toHaveBeenCalled();
  });

  it('tells the user which origin to authorise', () => {
    expect(mapsAuthFailureMessage('http://localhost:4280')).toContain('http://localhost:4280/*');
  });
});
