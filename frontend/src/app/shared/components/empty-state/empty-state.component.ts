// src/app/shared/components/empty-state/empty-state.component.ts
import { Component, Input, Output, EventEmitter, ChangeDetectionStrategy } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'ss-empty, ss-empty-state',
  standalone: true,
  imports: [CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="empty-state">
      <div class="empty-icon-wrap">
        <span class="material-symbols-outlined empty-icon">{{ icon }}</span>
      </div>
      <h3 class="empty-title">{{ title }}</h3>
      @if (subtitle) {
        <p class="empty-subtitle">{{ subtitle }}</p>
      }
      @if (actionLabel) {
        <button class="btn btn-primary btn-sm" (click)="action.emit()">
          <span class="material-symbols-outlined">{{ actionIcon }}</span>
          {{ actionLabel }}
        </button>
      }
    </div>`,
  styles: [`
    .empty-state {
      text-align: center;
      padding: 38px 20px;
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
    }
    .empty-icon-wrap {
      width: 46px;
      height: 46px;
      border-radius: var(--r-md);
      background: var(--bg-subtle);
      border: 1px solid var(--border);
      display: flex;
      align-items: center;
      justify-content: center;
      margin-bottom: 12px;
      .empty-icon {
        font-size: 24px;
        color: var(--text-muted);
      }
    }
    .empty-title {
      font-size: 15px;
      font-weight: 700;
      line-height: 1.35;
      color: var(--text-primary);
      margin-bottom: 4px;
    }
    .empty-subtitle {
      font-size: 12.5px;
      line-height: 1.5;
      color: var(--text-muted);
      max-width: 400px;
      margin-bottom: 16px;
    }
  `]
})
export class EmptyStateComponent {
  @Input() icon = 'folder_open';
  @Input() title = 'No records found';
  @Input() subtitle = 'There is no data to display right now.';
  @Input() actionLabel = '';
  @Input() actionIcon = 'add';
  @Output() action = new EventEmitter<void>();
}
