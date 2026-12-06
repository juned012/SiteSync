// src/app/core/services/theme.service.ts
import { Injectable, signal, effect } from '@angular/core';

export type AppTheme = 'light' | 'dark';

@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly STORAGE_KEY = 'sitesync_theme';
  private readonly LEGACY_KEY = 'camber_theme';

  readonly currentTheme = signal<AppTheme>(this.getInitialTheme());

  constructor() {
    // Apply theme whenever signal changes
    effect(() => {
      const theme = this.currentTheme();
      document.documentElement.setAttribute('data-theme', theme);
      document.documentElement.style.colorScheme = theme;
      localStorage.setItem(this.STORAGE_KEY, theme);
      localStorage.setItem(this.LEGACY_KEY, theme);
    });
  }

  toggleTheme(): void {
    this.currentTheme.update(t => (t === 'dark' ? 'light' : 'dark'));
  }

  setTheme(theme: AppTheme): void {
    this.currentTheme.set(theme);
  }

  isDark(): boolean {
    return this.currentTheme() === 'dark';
  }

  private getInitialTheme(): AppTheme {
    try {
      const saved = localStorage.getItem(this.STORAGE_KEY) || localStorage.getItem(this.LEGACY_KEY);
      if (saved === 'light' || saved === 'dark') {
        return saved;
      }
      return 'dark'; // Default to enterprise dark mode
    } catch {
      return 'dark';
    }
  }
}
