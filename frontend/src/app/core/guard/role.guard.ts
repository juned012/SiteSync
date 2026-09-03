// src/app/core/guard/role.guard.ts
import { inject } from '@angular/core';
import { CanActivateFn, ActivatedRouteSnapshot, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';
import { UserRole } from '../models/auth.models';

export const roleGuard: CanActivateFn = (route: ActivatedRouteSnapshot) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  const allowedRoles = route.data['roles'] as UserRole[] | undefined;

  if (!allowedRoles || allowedRoles.length === 0) {
    return true;
  }

  const userRole = auth.role();
  if (userRole === 'SUPER_ADMIN') {
    return true;
  }

  if (userRole && allowedRoles.includes(userRole)) {
    return true;
  }

  // If unauthorized for this specific route, navigate to root/role landing
  router.navigate(['/']);
  return false;
};