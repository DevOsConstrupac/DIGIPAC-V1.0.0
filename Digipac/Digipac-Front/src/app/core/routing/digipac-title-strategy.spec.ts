import { APP_NAME, pageTitle } from './digipac-title-strategy';
import { routes } from '../../app.routes';

describe('Títulos de pestaña Digipac', () => {
  it('compone «Vista · Digipac» y usa solo el nombre de la app si la vista no define título', () => {
    expect(APP_NAME).toBe('Digipac');
    expect(pageTitle('Ventas')).toBe('Ventas · Digipac');
    expect(pageTitle('  ')).toBe('Digipac');
    expect(pageTitle(undefined)).toBe('Digipac');
  });

  it('toda ruta navegable (no redirección) declara su título', () => {
    const navigable = routes.filter((route) => !route.redirectTo && route.path !== '**');
    expect(navigable.length).toBeGreaterThan(0);
    expect(navigable.filter((route) => !route.title).map((route) => route.path)).toEqual([]);
  });
});
