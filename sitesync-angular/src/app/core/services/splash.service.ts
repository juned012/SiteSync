// src/app/core/services/splash.service.ts
import { Injectable, inject, NgZone } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class SplashService {
  private ngZone = inject(NgZone);
  private splashDismissed = false;

  /**
   * Gracefully dismisses the initial HTML splash screen
   * @param minDelayMs Minimum duration to prevent rapid flickering
   */
  dismissInitialSplash(minDelayMs = 280): void {
    if (this.splashDismissed) return;
    this.splashDismissed = true;

    this.ngZone.runOutsideAngular(() => {
      setTimeout(() => {
        const splashEl = document.getElementById('app-splash');
        if (splashEl) {
          // Trigger clean fade-out CSS transition
          splashEl.classList.add('splash-dismissed');

          // Clean up element from DOM
          setTimeout(() => {
            splashEl.remove();
          }, 350);
        }
      }, minDelayMs);
    });
  }
}
