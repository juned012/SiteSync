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
      class="camber-logo-container"
      [class.variant-lockup]="variant === 'lockup'"
      [class.variant-monochrome]="variant === 'monochrome'"
      [attr.aria-label]="brand.name + ' Logo'"
      role="img"
    >
      <!-- Geometric Camber Dual-Cantilever Vector Mark -->
      <svg
        [attr.width]="size"
        [attr.height]="size"
        viewBox="0 0 40 40"
        fill="none"
        xmlns="http://www.w3.org/2000/svg"
        class="camber-mark-svg"
      >
        <defs>
          <!-- Subtle dynamic gradient for the structural amber keystone -->
          <linearGradient [id]="gradId + '-amber'" x1="7" y1="18" x2="33" y2="33" gradientUnits="userSpaceOnUse">
            <stop offset="0%" stop-color="var(--brand-amber-light, #fbbf24)" />
            <stop offset="100%" stop-color="var(--brand-amber, #f59e0b)" />
          </linearGradient>

          <!-- High-contrast gradient for the upper structural span -->
          <linearGradient [id]="gradId + '-primary'" x1="7" y1="7" x2="33" y2="21" gradientUnits="userSpaceOnUse">
            <stop offset="0%" stop-color="var(--text-primary, #09090b)" />
            <stop offset="100%" stop-color="var(--text-primary, #09090b)" />
          </linearGradient>
        </defs>

        <!-- 1. Upper Architectural Span (Cantilever) -->
        <path
          d="M31.5 7H15C10.5817 7 7 10.5817 7 15V15.5L13 21.5V13C13 11.8954 13.8954 11 15 11H31.5C32.3284 11 33 10.1046 33 9C33 7.89543 32.3284 7 31.5 7Z"
          class="mark-primary-span"
          [attr.fill]="variant === 'monochrome' ? 'currentColor' : 'url(#' + gradId + '-primary)'"
        />

        <!-- 2. Lower Grounding Foundation (Keystone) -->
        <path
          d="M7 19.5V25C7 29.4183 10.5817 33 15 33H31.5C32.3284 33 33 32.1046 33 31C33 29.8954 32.3284 29 31.5 29H15C13.8954 29 13 28.1046 13 27V25.5L7 19.5Z"
          class="mark-amber-keystone"
          [attr.fill]="variant === 'monochrome' ? 'currentColor' : 'url(#' + gradId + '-amber)'"
        />

        <!-- 3. Optical Alignment Pivot (Micro Coordinate Node) -->
        @if (variant !== 'monochrome') {
          <circle cx="31.5" cy="9" r="1.25" class="mark-accent-node" />
        }
      </svg>

      <!-- Optional Wordmark for Lockup Variant -->
      @if (variant === 'lockup' || showText) {
        <span class="camber-wordmark" [style.fontSize.px]="wordmarkFontSize">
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

    .camber-logo-container {
      display: inline-flex;
      align-items: center;
      gap: 9px;
      user-select: none;
      transition: transform 0.16s cubic-bezier(0.16, 1, 0.3, 1);
    }

    :host(:hover) .camber-logo-container {
      transform: scale(1.02);
    }

    .camber-mark-svg {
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

    .camber-wordmark {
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
  readonly gradId = 'camber-logo-' + Math.random().toString(36).substring(2, 9);

  get wordmarkFontSize(): number {
    return Math.round(this.size * 0.52);
  }
}
