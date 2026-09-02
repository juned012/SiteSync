// src/app/core/guard/guest.guard.ts
import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';

/**
 * GuestGuard: Prevents authenticated users from navigating to guest-only routes like /login and /register.
 * When a user is already logged in, they are immediately redirected to the active dashboard.
 */
export const guestGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  if (!auth.isLoggedIn()) {
    return true;
  }

  const role = auth.role();
  const targetUrl = role === 'SUPER_ADMIN' ? '/super-admin' : '/';
  return router.createUrlTree([targetUrl]);
};
