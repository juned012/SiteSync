// src/app/shared/components/kpi-card/kpi-card.component.ts
import { Component, Input, Output, EventEmitter, ChangeDetectionStrategy } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'ss-kpi, ss-kpi-card',
  standalone: true,
  imports: [CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="kpi-card" [class.interactive]="clickable" (click)="clickable && clicked.emit()">
      <div class="kpi-top">
        <div class="kpi-icon-box" [style.background]="iconBg" [style.color]="iconColor">
          <span class="material-symbols-outlined">{{ icon }}</span>
        </div>
        @if (trend) {
          <span class="trend-badge" [class.up]="trendUp" [class.dn]="!trendUp">
            <span class="material-symbols-outlined trend-icon">{{ trendUp ? 'trending_up' : 'trending_down' }}</span>
            {{ trend }}
          </span>
        }
      </div>
      <div class="kpi-content">
        <div class="kpi-value">{{ value }}</div>
        <div class="kpi-label">{{ label }}</div>
        @if (subtext) {
          <div class="kpi-subtext">{{ subtext }}</div>
        }
      </div>
    </div>`,
  styles: [`
    .kpi-card {
      background: var(--surface);
      border: 1px solid var(--border);
      border-radius: var(--r-lg);
      padding: 20px 22px;
      display: flex;
      flex-direction: column;
      gap: 14px;
      box-shadow: var(--shadow-sm);
      transition: all 0.2s ease;
      position: relative;

      &.interactive {
        cursor: pointer;
        &:hover {
          border-color: var(--border-subtle);
          transform: translateY(-2px);
          box-shadow: var(--shadow-md);
        }
      }
    }
    .kpi-top {
      display: flex;
      align-items: center;
      justify-content: space-between;
    }
    .kpi-icon-box {
      width: 44px;
      height: 44px;
      border-radius: var(--r-md);
      display: flex;
      align-items: center;
      justify-content: center;
      .material-symbols-outlined { font-size: 24px; }
    }
    .trend-badge {
      display: inline-flex;
      align-items: center;
      gap: 4px;
      font-size: 11.5px;
      font-weight: 600;
      line-height: 1.3;
      padding: 3px 9px;
      border-radius: var(--r-full);
      &.up { background: var(--success-bg); color: var(--success-text); }
      &.dn { background: var(--danger-bg); color: var(--danger-text); }
      .trend-icon { font-size: 14px; }
    }
    .kpi-value {
      font-family: var(--font-heading);
      font-size: 26px;
      font-weight: 800;
      color: var(--text-primary);
      line-height: 1.2;
      letter-spacing: -0.025em;
    }
    .kpi-label {
      font-size: 13px;
      font-weight: 600;
      line-height: 1.4;
      color: var(--text-secondary);
      margin-top: 6px;
    }
    .kpi-subtext {
      font-size: 12px;
      line-height: 1.45;
      color: var(--text-muted);
      margin-top: 4px;
    }
  `]
})
export class KpiCardComponent {
  @Input() value: string | number = '';
  @Input() label = '';
  @Input() icon = 'analytics';
  @Input() iconColor = 'var(--brand-amber)';
  @Input() iconBg = 'var(--brand-amber-subtle)';
  @Input() trend = '';
  @Input() trendUp = true;
  @Input() subtext = '';
  @Input() clickable = false;
  @Output() clicked = new EventEmitter<void>();
}
