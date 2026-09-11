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

  if (userRole && allowedRoles.includes(userRole)) {
    return true;
  }

  // Cross-compatibility during role migration (COMPANY_OWNER <-> ADMIN)
  if (userRole && (
    (userRole === 'COMPANY_OWNER' && allowedRoles.includes('ADMIN' as UserRole)) ||
    (userRole === 'ADMIN' && allowedRoles.includes('COMPANY_OWNER' as UserRole))
  )) {
    return true;
  }

  // If unauthorized for this specific route, redirect to role-appropriate home
  if (userRole === 'SUPER_ADMIN') {
    router.navigate(['/super-admin']);
  } else {
    router.navigate(['/']);
  }
  return false;
};