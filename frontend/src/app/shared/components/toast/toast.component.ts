// src/app/shared/components/toast/toast.component.ts
import {
  Component,
  OnInit,
  OnDestroy,
  inject,
  signal,
  ChangeDetectionStrategy,
} from "@angular/core";
import { CommonModule } from "@angular/common";
import { Subscription } from "rxjs";
import { Toast, ToastService } from "./toast.service";

export interface ActiveToastItem {
  id: number;
  toast: Toast;
  isExiting: boolean;
  timerId?: ReturnType<typeof setTimeout>;
}

@Component({
  selector: "ss-toast",
  standalone: true,
  imports: [CommonModule],
  templateUrl: "./toast.component.html",
  styleUrls: ["./toast.component.scss"],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ToastComponent implements OnInit, OnDestroy {
  private readonly toastService = inject(ToastService);
  private sub?: Subscription;

  // Track active toasts with signals for high-performance OnPush change detection
  readonly activeToasts = signal<ActiveToastItem[]>([]);

  // 3500ms default auto-dismiss preserves exact existing application timing
  private readonly AUTO_DISMISS_MS = 3500;
  private readonly EXIT_ANIM_MS = 180;
  private readonly MAX_STACK_SIZE = 3;

  ngOnInit(): void {
    this.sub = this.toastService.toast$.subscribe((toast) => {
      this.addToast(toast);
    });
  }

  ngOnDestroy(): void {
    this.sub?.unsubscribe();
    // Clean up all pending auto-dismiss timers
    for (const item of this.activeToasts()) {
      if (item.timerId) {
        clearTimeout(item.timerId);
      }
    }
  }

  private addToast(toast: Toast): void {
    const current = this.activeToasts();

    // Prevent excessive stacking by dismissing the oldest toast if limit is reached
    if (current.length >= this.MAX_STACK_SIZE) {
      this.dismiss(current[0].id);
    }

    const newItem: ActiveToastItem = {
      id: toast.id || Date.now(),
      toast,
      isExiting: false,
    };

    // Schedule auto-dismiss
    newItem.timerId = setTimeout(() => {
      this.dismiss(newItem.id);
    }, this.AUTO_DISMISS_MS);

    this.activeToasts.update((items) => [...items, newItem]);
  }

  dismiss(id: number): void {
    const items = this.activeToasts();
    const target = items.find((item) => item.id === id);
    if (!target || target.isExiting) return;

    if (target.timerId) {
      clearTimeout(target.timerId);
      target.timerId = undefined;
    }

    // Mark as exiting to trigger exit CSS animation
    this.activeToasts.update((list) =>
      list.map((item) => (item.id === id ? { ...item, isExiting: true } : item))
    );

    // After exit animation finishes, remove completely from DOM
    setTimeout(() => {
      this.activeToasts.update((list) => list.filter((item) => item.id !== id));
    }, this.EXIT_ANIM_MS);
  }
}
