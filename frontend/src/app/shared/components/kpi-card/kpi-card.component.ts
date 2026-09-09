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
        <div class="kpi-value tabular-nums">{{ value }}</div>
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
      border-radius: var(--r-md);
      padding: 16px 18px;
      display: flex;
      flex-direction: column;
      gap: 12px;
      box-shadow: var(--shadow-card);
      transition: border-color 0.14s ease, box-shadow 0.14s ease;
      position: relative;

      &.interactive {
        cursor: pointer;
        &:hover {
          border-color: var(--border-strong);
          box-shadow: var(--shadow-sm);
        }
      }
    }
    .kpi-top {
      display: flex;
      align-items: center;
      justify-content: space-between;
    }
    .kpi-icon-box {
      width: 34px;
      height: 34px;
      border-radius: var(--r-sm);
      border: 1px solid var(--border);
      display: flex;
      align-items: center;
      justify-content: center;
      flex-shrink: 0;
      .material-symbols-outlined { font-size: 18px; }
    }
    .trend-badge {
      display: inline-flex;
      align-items: center;
      gap: 3px;
      font-size: 11px;
      font-weight: 500;
      line-height: 1.3;
      padding: 2px 7px;
      border-radius: var(--r-full);
      &.up {
        background: var(--success-bg);
        color: var(--success-text);
        border: 1px solid var(--success-border);
      }
      &.dn {
        background: var(--danger-bg);
        color: var(--danger-text);
        border: 1px solid var(--danger-border);
      }
      .trend-icon { font-size: 13px; }
    }
    .kpi-value {
      font-family: var(--font-heading);
      font-size: 24px;
      font-weight: 700;
      color: var(--text-primary);
      line-height: 1.2;
      letter-spacing: -0.025em;
      font-variant-numeric: tabular-nums;
    }
    .kpi-label {
      font-size: 12.5px;
      font-weight: 500;
      line-height: 1.4;
      color: var(--text-secondary);
      margin-top: 4px;
    }
    .kpi-subtext {
      font-size: 11px;
      line-height: 1.4;
      color: var(--text-muted);
      margin-top: 2px;
    }
  `]
})
export class KpiCardComponent {
  @Input() value: string | number = '';
  @Input() label = '';
  @Input() icon = 'analytics';
  @Input() iconColor = 'var(--text-secondary)';
  @Input() iconBg = 'var(--bg-subtle)';
  @Input() trend = '';
  @Input() trendUp = true;
  @Input() subtext = '';
  @Input() clickable = false;
  @Output() clicked = new EventEmitter<void>();
}
