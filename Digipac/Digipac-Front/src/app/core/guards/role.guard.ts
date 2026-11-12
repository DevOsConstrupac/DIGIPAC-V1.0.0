import { CanActivateFn, Router } from '@angular/router';
import { inject } from '@angular/core';
import { Auth } from '../services/auth';
import { hasAnyRole } from '../security/access';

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
