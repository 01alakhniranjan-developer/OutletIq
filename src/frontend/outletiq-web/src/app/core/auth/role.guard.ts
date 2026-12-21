import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { Role } from '../models';
import { NotificationService } from '../notifications/notification.service';
import { AuthService } from './auth.service';

/**
 * Checks the `roles` array in the route's data:
 *
 *   { path: 'audit', canActivate: [roleGuard], data: { roles: ['AreaManager', 'Admin'] } }
 *
 * A route without `roles` is open to every signed-in user. This is only a UX guard:
 * the API enforces the same rules and returns 403, which is the real security boundary.
 */
export const roleGuard: CanActivateFn = (route) => {
  const auth = inject(AuthService);
  const roles = (route.data['roles'] as Role[] | undefined) ?? [];

  if (roles.length === 0 || auth.hasRole(...roles)) {
    return true;
  }

  inject(NotificationService).error('Access denied', 'Your role cannot open that page.');
  // '/' redirects to the user's own home page (POS or dashboard).
  return inject(Router).createUrlTree(['/']);
};
