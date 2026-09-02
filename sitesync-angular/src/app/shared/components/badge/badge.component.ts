// src/app/shared/components/badge/badge.component.ts
import { Component, Input, ChangeDetectionStrategy, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { statusBadgeClass } from '../../pipes/format.pipe';

@Component({
  selector: 'ss-badge',
  standalone: true,
  imports: [CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <span class="badge" [ngClass]="badgeClass()">
      <span class="badge-dot"></span>
      {{ label || status }}
    </span>`
})
export class BadgeComponent {
  @Input() status = '';
  @Input() label = '';
  badgeClass = computed(() => statusBadgeClass(this.status));
}

// Backward compatibility alias for ss-pill
@Component({
  selector: 'ss-pill',
  standalone: true,
  imports: [BadgeComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ss-badge [status]="status" [label]="label"></ss-badge>`
})
export class PillComponent {
  @Input() status = '';
  @Input() label = '';
}
