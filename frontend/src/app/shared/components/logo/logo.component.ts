// src/app/shared/components/logo/logo.component.ts
import { Component, Input, ChangeDetectionStrategy } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'ss-logo',
  standalone: true,
  imports: [CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <svg [attr.width]="size" [attr.height]="size" viewBox="0 0 40 40" fill="none" class="sitesync-app-logo">
      <defs>
        <linearGradient [id]="gradId + '-gold'" x1="0%" y1="0%" x2="100%" y2="100%">
          <stop offset="0%" stop-color="#fde68a"/>
          <stop offset="30%" stop-color="#fbbf24"/>
          <stop offset="70%" stop-color="#f59e0b"/>
          <stop offset="100%" stop-color="#d97706"/>
        </linearGradient>
      </defs>

      <!-- Professional Solid Dark Base Tile -->
      <rect width="40" height="40" rx="9.5" fill="#0b132b"/>

      <!-- Precision Geometric Structural 'S' Monogram -->
      <path d="M11 16.5V13C11 10.239 13.239 8 16 8H26C27.657 8 29 9.343 29 11C29 12.657 27.657 14 26 14H18.5C16.567 14 15 15.567 15 17.5C15 19.433 16.567 21 18.5 21H23.5C26.538 21 29 23.462 29 26.5C29 29.538 26.538 32 23.5 32H14C12.343 32 11 30.657 11 29C11 27.343 12.343 26 14 26H21.5C23.433 26 25 24.433 25 22.5C25 20.567 23.433 19 21.5 19H16.5C13.462 19 11 16.538 11 16.5Z"
            [attr.fill]="'url(#' + gradId + '-gold)'"/>
    </svg>
  `,
  styles: [`
    :host {
      display: inline-flex;
      align-items: center;
      justify-content: center;
    }
    .sitesync-app-logo {
      display: block;
      transition: transform 0.2s cubic-bezier(0.16, 1, 0.3, 1);
      filter: none !important;
      box-shadow: none !important;
    }
    :host(:hover) .sitesync-app-logo {
      transform: scale(1.05);
    }
  `]
})
export class LogoComponent {
  @Input() size = 36;
  gradId = 'ss-logo-' + Math.random().toString(36).substring(2, 9);
}
