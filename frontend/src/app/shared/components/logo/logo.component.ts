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
        <!-- SiteSync Signature Amber Gradient -->
        <linearGradient [id]="gradId + '-amber'" x1="0%" y1="0%" x2="100%" y2="100%">
          <stop offset="0%" stop-color="#fde68a" />
          <stop offset="25%" stop-color="#fbbf24" />
          <stop offset="70%" stop-color="#f59e0b" />
          <stop offset="100%" stop-color="#d97706" />
        </linearGradient>

        <!-- Subtle Ambient Tile Sheen -->
        <linearGradient [id]="gradId + '-tile'" x1="0%" y1="0%" x2="100%" y2="100%">
          <stop offset="0%" stop-color="#182235" />
          <stop offset="50%" stop-color="#0f1626" />
          <stop offset="100%" stop-color="#090d16" />
        </linearGradient>

        <!-- Inner Bevel Accent -->
        <linearGradient [id]="gradId + '-border'" x1="0%" y1="0%" x2="100%" y2="100%">
          <stop offset="0%" stop-color="rgba(255, 255, 255, 0.2)" />
          <stop offset="60%" stop-color="rgba(255, 255, 255, 0.05)" />
          <stop offset="100%" stop-color="rgba(245, 158, 11, 0.15)" />
        </linearGradient>
      </defs>

      <!-- Precision Matte Base Tile with 1px Micro-Border -->
      <rect
        x="0.5"
        y="0.5"
        width="39"
        height="39"
        rx="9.5"
        [attr.fill]="'url(#' + gradId + '-tile)'"
        [attr.stroke]="'url(#' + gradId + '-border)'"
        stroke-width="1"
      />

      <!-- Structural Civil Foundation & 'S' Monogram -->
      <!-- Upper Beam Anchor -->
      <path
        d="M11 16.5V13C11 10.2386 13.2386 8 16 8H26C27.6569 8 29 9.34315 29 11C29 12.6569 27.6569 14 26 14H18.5C16.567 14 15 15.567 15 17.5C15 19.433 16.567 21 18.5 21H23.5C26.5376 21 29 23.4624 29 26.5C29 29.5376 26.5376 32 23.5 32H14C12.3431 32 11 30.6569 11 29C11 27.3431 12.3431 26 14 26H21.5C23.433 26 25 24.433 25 22.5C25 20.567 23.433 19 21.5 19H16.5C13.4624 19 11 16.5376 11 16.5Z"
        [attr.fill]="'url(#' + gradId + '-amber)'"
      />

      <!-- Precision Synchronized Coordinate Dot (Construction Grid Node) -->
      <circle cx="28.5" cy="11" r="1.5" fill="#fde68a" opacity="0.9" />
      <circle cx="11.5" cy="29" r="1.5" fill="#f59e0b" opacity="0.75" />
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
      transition: transform 0.2s cubic-bezier(0.16, 1, 0.3, 1), filter 0.2s ease;
      filter: drop-shadow(0 1px 3px rgba(0, 0, 0, 0.12));
    }

    :host(:hover) .sitesync-app-logo {
      transform: scale(1.05);
      filter: drop-shadow(0 4px 12px var(--brand-amber-subtle, rgba(245, 158, 11, 0.25)));
    }
  `]
})
export class LogoComponent {
  @Input() size = 36;
  gradId = 'ss-logo-' + Math.random().toString(36).substring(2, 9);
}
