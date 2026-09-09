// src/app/shared/components/avatar/avatar.component.ts
import { Component, Input, ChangeDetectionStrategy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { InitialsPipe, avatarColor } from '../../pipes/format.pipe';

@Component({
  selector: 'ss-avatar',
  standalone: true,
  imports: [CommonModule, InitialsPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="ss-avatar"
         [style.width.px]="size"
         [style.height.px]="size"
         [style.background]="avatarColor(name || index)"
         [style.border-radius]="rounded ? '50%' : '6px'"
         [style.font-size.px]="fontSize > 0 ? fontSize : (size * 0.36)">
      {{ name | initials }}
    </div>`,
  styles: [`
    .ss-avatar {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      font-family: inherit;
      font-weight: 600;
      color: #ffffff;
      flex-shrink: 0;
      user-select: none;
      box-shadow: 0 1px 2px rgba(0, 0, 0, 0.1);
      letter-spacing: 0.02em;
    }
  `]
})
export class AvatarComponent {
  @Input() name = '';
  @Input() size = 36;
  @Input() index: string | number = 0;
  @Input() rounded = true;
  @Input() fontSize = 0;
  avatarColor = avatarColor;
}
