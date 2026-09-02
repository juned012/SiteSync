// src/app/shared/components/toast/toast.service.ts
import { Injectable } from '@angular/core';
import { Subject } from 'rxjs';

export interface Toast {
  id: number;
  message: string;
  type: 'success' | 'error' | 'warning' | 'info';
  icon: string;
}

@Injectable({ providedIn: 'root' })
export class ToastService {
  private _toast$ = new Subject<Toast>();
  toast$ = this._toast$.asObservable();

  show(message: string, type: 'success' | 'error' | 'warning' | 'info' = 'success', icon?: string) {
    const defaultIcons = {
      success: 'check_circle',
      error: 'error',
      warning: 'warning',
      info: 'info'
    };
    this._toast$.next({
      id: Date.now(),
      message,
      type,
      icon: icon || defaultIcons[type]
    });
  }

  success(msg: string) { this.show(msg, 'success'); }
  error(msg: string) { this.show(msg, 'error'); }
  warning(msg: string) { this.show(msg, 'warning'); }
  info(msg: string) { this.show(msg, 'info'); }
}
