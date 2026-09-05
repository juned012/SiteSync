// src/app/shared/components/skeleton/skeleton.component.ts
import { Component, Input, ChangeDetectionStrategy } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'ss-skeleton',
  standalone: true,
  imports: [CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="skeleton"
         [style.width]="width"
         [style.height]="height"
         [style.border-radius]="radius"></div>`
})
export class SkeletonComponent {
  @Input() width = '100%';
  @Input() height = '18px';
  @Input() radius = 'var(--r-sm)';
}

@Component({
  selector: 'ss-spinner, ss-loading-spinner',
  standalone: true,
  imports: [CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="ss-spinner" [style.width.px]="size" [style.height.px]="size"></div>
  `,
  styles: [`
    .ss-spinner {
      border: 2.5px solid var(--brand-amber-border);
      border-top-color: var(--brand-amber);
      border-radius: var(--r-full);
      animation: ssSpin 0.75s linear infinite;
    }
    @keyframes ssSpin {
      to { transform: rotate(360deg); }
    }
  `]
})
export class LoadingSpinnerComponent {
  @Input() size = 24;
}
