// src/app/shared/components/progress-bar/progress-bar.component.ts
import { Component, Input, ChangeDetectionStrategy } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'ss-progress, ss-progress-bar',
  standalone: true,
  imports: [CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="progress-wrap">
      <div class="progress-track" [style.height.px]="height">
        <div class="progress-fill"
             [style.width.%]="progress"
             [style.background]="color || defaultColor()"></div>
      </div>
      @if (showLabel) {
        <span class="progress-text">{{ progress }}%</span>
      }
    </div>`,
  styles: [`
    .progress-wrap {
      display: flex;
      align-items: center;
      gap: 8px;
      width: 100%;
    }
    .progress-track {
      flex: 1;
      background: var(--bg-subtle);
      border: 1px solid var(--border);
      border-radius: var(--r-full);
      overflow: hidden;
    }
    .progress-fill {
      height: 100%;
      border-radius: var(--r-full);
      transition: width 0.35s ease;
    }
    .progress-text {
      font-size: 11px;
      font-weight: 600;
      color: var(--text-secondary);
      min-width: 32px;
      text-align: right;
    }
  `]
})
export class ProgressBarComponent {
  @Input() progress = 0;
  @Input() status = '';
  @Input() color = '';
  @Input() height = 6;
  @Input() showLabel = true;

  defaultColor(): string {
    if (this.status) {
      if (this.status === 'COMPLETED') return 'var(--success)';
      if (this.status === 'ON_HOLD' || this.status === 'BLOCKED') return 'var(--danger)';
    }
    if (this.progress >= 100) return 'var(--success)';
    if (this.progress >= 60) return 'var(--brand-amber)';
    return 'var(--info)';
  }
}
