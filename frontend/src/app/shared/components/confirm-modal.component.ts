// src/app/shared/components/confirm-modal.component.ts
import {
  Component,
  Injectable,
  inject,
  signal,
  ChangeDetectionStrategy,
} from "@angular/core";
import { CommonModule } from "@angular/common";

export interface ConfirmOptions {
  title: string;
  message: string;
  confirmLabel?: string;
  cancelLabel?: string;
  danger?: boolean;
}

@Injectable({ providedIn: "root" })
export class ConfirmService {
  isOpen = signal(false);
  options = signal<ConfirmOptions | null>(null);

  private resolveFn?: (confirmed: boolean) => void;

  open(opts: ConfirmOptions): Promise<boolean> {
    this.options.set(opts);
    this.isOpen.set(true);
    return new Promise((resolve) => {
      this.resolveFn = resolve;
    });
  }

  confirm() {
    this.resolveFn?.(true);
    this.close();
  }

  cancel() {
    this.resolveFn?.(false);
    this.close();
  }

  private close() {
    this.isOpen.set(false);
    this.options.set(null);
    this.resolveFn = undefined;
  }
}

@Component({
  selector: "ss-confirm-modal",
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule],
  template: `
    @if (confirm.isOpen()) {
      <div class="modal-backdrop" (click)="confirm.cancel()">
        <div class="modal-dialog confirm-dialog" (click)="$event.stopPropagation()">
          <div class="confirm-icon-wrap" [class.danger]="confirm.options()?.danger">
            <span class="material-symbols-outlined">
              {{ confirm.options()?.danger ? "warning" : "help" }}
            </span>
          </div>

          <h3 class="confirm-title">{{ confirm.options()?.title }}</h3>
          <p class="confirm-msg">{{ confirm.options()?.message }}</p>

          <div class="confirm-actions">
            <button class="btn btn-secondary flex-1" (click)="confirm.cancel()">
              {{ confirm.options()?.cancelLabel ?? "Cancel" }}
            </button>
            <button
              class="btn flex-1"
              [ngClass]="confirm.options()?.danger ? 'btn-danger' : 'btn-primary'"
              (click)="confirm.confirm()"
            >
              {{ confirm.options()?.confirmLabel ?? "Confirm" }}
            </button>
          </div>
        </div>
      </div>
    }
  `,
  styles: [`
    .confirm-dialog {
      max-width: 400px;
      padding: 24px;
      display: flex;
      flex-direction: column;
      align-items: center;
      text-align: center;
    }
    .confirm-icon-wrap {
      width: 44px;
      height: 44px;
      border-radius: var(--r-full);
      background: var(--bg-subtle);
      border: 1px solid var(--border);
      color: var(--text-primary);
      display: flex;
      align-items: center;
      justify-content: center;
      margin-bottom: 14px;

      .material-symbols-outlined { font-size: 22px; }

      &.danger {
        background: var(--danger-bg);
        border-color: var(--danger-border);
        color: var(--danger);
      }
    }
    .confirm-title {
      font-size: 16px;
      font-weight: 600;
      color: var(--text-primary);
      margin-bottom: 6px;
    }
    .confirm-msg {
      font-size: 13px;
      color: var(--text-secondary);
      line-height: 1.5;
      margin-bottom: 20px;
    }
    .confirm-actions {
      display: flex;
      gap: 10px;
      width: 100%;
    }
  `]
})
export class ConfirmModalComponent {
  confirm = inject(ConfirmService);
}
