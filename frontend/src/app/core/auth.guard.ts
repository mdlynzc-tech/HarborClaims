import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';
import { Role, homeFor } from '../shared/models';

export const authGuard: CanActivateFn = (route) => {
  const auth = inject(AuthService); const router = inject(Router);
  if (!auth.token || !auth.user()) { auth.clear(); return router.createUrlTree(['/login']); }
  const roles = route.data['roles'] as Role[] | undefined;
  if (roles && !roles.includes(auth.user()!.role)) return router.createUrlTree([homeFor(auth.user()!.role)]);
  return true;
};
export const landingGuard: CanActivateFn = () => {
  const auth = inject(AuthService); const router = inject(Router);
  return router.createUrlTree([auth.token && auth.user() ? homeFor(auth.user()!.role) : '/login']);
};
