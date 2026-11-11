import { CanActivateFn, Router } from '@angular/router';
import { inject } from '@angular/core';
import { Auth } from '../services/auth';
import { hasAnyRole } from '../security/access';

/**
 * Protege una ruta por rol con la matriz de `core/security/access.ts`
 * (Administración, Dirección e IT siempre pasan). Sin sesión → login; sin permiso → panel principal.
 */
export const roleGuard = (allowedRoles: readonly string[]): CanActivateFn => {
  return () => {
    const auth = inject(Auth);
    const router = inject(Router);

    if (!auth.isAuthenticated()) {
      return router.createUrlTree(['/login']);
    }

    return hasAnyRole(auth.getRole(), allowedRoles) ? true : router.createUrlTree(['/dashboard']);
  };
};
