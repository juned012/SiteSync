// src/app/core/guard/feature.guard.ts
import { inject } from '@angular/core';
import { CanActivateFn, ActivatedRouteSnapshot, Router } from '@angular/router';
import { map } from 'rxjs';
import { AuthService } from '../services/auth.service';
import { SubscriptionService } from '../services/api/subscription.service';

export const featureGuard: CanActivateFn = (route: ActivatedRouteSnapshot) => {
  const auth = inject(AuthService);
  const subSvc = inject(SubscriptionService);
  const router = inject(Router);

  const requiredFeature = route.data['feature'] as string | undefined;

  // If no specific feature is required for this route, allow access
  if (!requiredFeature) {
    return true;
  }

  // Super Admin has unrestricted access to all platform features
  if (auth.isSuperAdmin()) {
    return true;
  }

  // Check if features are already loaded in memory
  if (subSvc.subUsage()) {
    if (subSvc.hasFeature(requiredFeature)) {
      return true;
    }
    router.navigate(['/locked-feature'], {
      queryParams: { feature: requiredFeature },
    });
    return false;
  }

  // Load current subscription features from backend and evaluate
  return subSvc.ensureFeaturesLoaded().pipe(
    map(() => {
      if (subSvc.hasFeature(requiredFeature)) {
        return true;
      }
      router.navigate(['/locked-feature'], {
        queryParams: { feature: requiredFeature },
      });
      return false;
    })
  );
};
