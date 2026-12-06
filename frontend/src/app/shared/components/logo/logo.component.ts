// src/app/shared/components/logo/logo.component.ts
import { Component, Input, ChangeDetectionStrategy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { BRAND_CONFIG } from '../../../core/constants/brand.constants';

export type LogoVariant = 'icon' | 'lockup' | 'monochrome';

@Component({
  selector: 'ss-logo',
  standalone: true,
  imports: [CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div
      class="ss-logo-container"
      [class.variant-lockup]="variant === 'lockup'"
      [class.variant-monochrome]="variant === 'monochrome'"
      [attr.aria-label]="brand.name + ' Logo'"
      role="img"
    >
      <!-- Geometric SiteSync Interlocking Synchronized Vector Mark -->
      <svg
        [attr.width]="size"
        [attr.height]="size"
        viewBox="0 0 40 40"
        fill="none"
        xmlns="http://www.w3.org/2000/svg"
        class="ss-mark-svg"
      >
        <defs>
          <!-- Subtle dynamic gradient for the structural amber keystone -->
          <linearGradient [id]="gradId + '-amber'" x1="7" y1="18" x2="33" y2="33" gradientUnits="userSpaceOnUse">
            <stop offset="0%" stop-color="var(--brand-amber-light, #fbbf24)" />
            <stop offset="100%" stop-color="var(--brand-amber, #f59e0b)" />
          </linearGradient>

          <!-- High-contrast gradient for the upper structural span -->
          <linearGradient [id]="gradId + '-primary'" x1="7" y1="7" x2="33" y2="22" gradientUnits="userSpaceOnUse">
            <stop offset="0%" stop-color="var(--text-primary, #09090b)" />
            <stop offset="100%" stop-color="var(--text-primary, #09090b)" />
          </linearGradient>
        </defs>

        <!-- 1. Upper Architectural Span -->
        <path
          d="M31 7H13C9.68629 7 7 9.68629 7 13V16C7 19.3137 9.68629 22 13 22H20.5L16.5 18H13C11.8954 18 11 17.1046 11 16V13C11 11.8954 11.8954 11 13 11H31C32.1046 11 33 10.1046 33 9C33 7.89543 32.1046 7 31 7Z"
          class="mark-primary-span"
          [attr.fill]="variant === 'monochrome' ? 'currentColor' : 'url(#' + gradId + '-primary)'"
        />

        <!-- 2. Lower Grounding Foundation (Keystone) -->
        <path
          d="M9 33H27C30.3137 33 33 30.3137 33 27V24C33 20.6863 30.3137 18 27 18H19.5L23.5 22H27C28.1046 22 29 22.8954 29 24V27C29 28.1046 28.1046 29 27 29H9C7.89543 29 7 29.8954 7 31C7 32.1046 7.89543 33 9 33Z"
          class="mark-amber-keystone"
          [attr.fill]="variant === 'monochrome' ? 'currentColor' : 'url(#' + gradId + '-amber)'"
        />

        <!-- 3. Optical Alignment Pivot (Micro Coordinate Node) -->
        @if (variant !== 'monochrome') {
          <circle cx="31" cy="9" r="1.25" class="mark-accent-node" />
        }
      </svg>

      <!-- Optional Wordmark for Lockup Variant -->
      @if (variant === 'lockup' || showText) {
        <span class="ss-wordmark" [style.fontSize.px]="wordmarkFontSize">
          {{ brand.name }}
        </span>
      }
    </div>
  `,
  styles: [`
    :host {
      display: inline-flex;
      align-items: center;
      vertical-align: middle;
      line-height: 0;
    }

    .ss-logo-container {
      display: inline-flex;
      align-items: center;
      gap: 9px;
      user-select: none;
      transition: transform 0.16s cubic-bezier(0.16, 1, 0.3, 1);
    }

    :host(:hover) .ss-logo-container {
      transform: scale(1.02);
    }

    .ss-mark-svg {
      display: block;
      flex-shrink: 0;
      overflow: visible;
    }

    .mark-primary-span {
      transition: fill 0.18s ease;
    }

    .mark-amber-keystone {
      transition: fill 0.18s ease;
    }

    .mark-accent-node {
      fill: var(--brand-amber-light, #fbbf24);
      opacity: 0.9;
    }

    .ss-wordmark {
      font-family: var(--font-brand, -apple-system, BlinkMacSystemFont, 'Inter', sans-serif);
      font-weight: 700;
      letter-spacing: -0.035em;
      color: var(--text-primary);
      line-height: 1;
      white-space: nowrap;
    }

    .variant-monochrome {
      color: currentColor;

      .mark-primary-span,
      .mark-amber-keystone {
        fill: currentColor;
      }
    }
  `]
})
export class LogoComponent {
  @Input() size = 32;
  @Input() variant: LogoVariant = 'icon';
  @Input() showText = false;

  readonly brand = BRAND_CONFIG;
  readonly gradId = 'sitesync-logo-' + Math.random().toString(36).substring(2, 9);

  get wordmarkFontSize(): number {
    return Math.round(this.size * 0.52);
  }
}
