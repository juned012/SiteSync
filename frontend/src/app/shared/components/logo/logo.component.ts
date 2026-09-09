// src/app/shared/components/logo/logo.component.ts
import { Component, Input, ChangeDetectionStrategy } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'ss-logo',
  standalone: true,
  imports: [CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <svg
      [attr.width]="size"
      [attr.height]="size"
      viewBox="0 0 40 40"
      fill="none"
      xmlns="http://www.w3.org/2000/svg"
      class="sitesync-app-logo"
      aria-label="SiteSync Logo"
      role="img"
    >
      <defs>
        <linearGradient [id]="gradId + '-amber'" x1="0%" y1="0%" x2="100%" y2="100%">
          <stop offset="0%" stop-color="#f59e0b" />
          <stop offset="100%" stop-color="#d97706" />
        </linearGradient>

        <linearGradient [id]="gradId + '-tile'" x1="0%" y1="0%" x2="100%" y2="100%">
          <stop offset="0%" stop-color="#18181b" />
          <stop offset="100%" stop-color="#09090b" />
        </linearGradient>
      </defs>

      <!-- Precision Matte Base Tile with 1px Border -->
      <rect
        x="0.5"
        y="0.5"
        width="39"
        height="39"
        rx="9.5"
        [attr.fill]="'url(#' + gradId + '-tile)'"
        stroke="rgba(255, 255, 255, 0.12)"
        stroke-width="1"
      />

      <!-- Structural Civil Foundation & 'S' Monogram -->
      <path
        d="M11 16.5V13C11 10.2386 13.2386 8 16 8H26C27.6569 8 29 9.34315 29 11C29 12.6569 27.6569 14 26 14H18.5C16.567 14 15 15.567 15 17.5C15 19.433 16.567 21 18.5 21H23.5C26.5376 21 29 23.4624 29 26.5C29 29.5376 26.5376 32 23.5 32H14C12.3431 32 11 30.6569 11 29C11 27.3431 12.3431 26 14 26H21.5C23.433 26 25 24.433 25 22.5C25 20.567 23.433 19 21.5 19H16.5C13.4624 19 11 16.5376 11 16.5Z"
        [attr.fill]="'url(#' + gradId + '-amber)'"
      />

      <!-- Precision Synchronized Coordinate Dots -->
      <circle cx="28.5" cy="11" r="1.5" fill="#fde68a" opacity="0.9" />
      <circle cx="11.5" cy="29" r="1.5" fill="#f59e0b" opacity="0.85" />
    </svg>
  `,
  styles: [`
    :host {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      vertical-align: middle;
      line-height: 0;
    }

    .sitesync-app-logo {
      display: block;
      transition: transform 0.16s ease;
    }

    :host(:hover) .sitesync-app-logo {
      transform: scale(1.03);
    }
  `]
})
export class LogoComponent {
  @Input() size = 36;
  gradId = 'ss-logo-' + Math.random().toString(36).substring(2, 9);
}
