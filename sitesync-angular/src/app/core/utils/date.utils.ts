// src/app/core/utils/date.utils.ts

/**
 * Converts a Date or ISO string to relative time (e.g. "just now", "5m ago", "2h ago")
 */
export function getRelativeTimeAgo(dateInput?: string | Date | null): string {
  if (!dateInput) return '';
  const date = typeof dateInput === 'string' ? new Date(dateInput) : dateInput;
  if (isNaN(date.getTime())) return '';

  const now = new Date();
  const diffMs = now.getTime() - date.getTime();
  const diffSec = Math.floor(diffMs / 1000);
  const diffMin = Math.floor(diffSec / 60);
  const diffHours = Math.floor(diffMin / 60);
  const diffDays = Math.floor(diffHours / 24);

  if (diffSec < 60) return 'just now';
  if (diffMin < 60) return `${diffMin}m ago`;
  if (diffHours < 24) return `${diffHours}h ago`;
  if (diffDays === 1) return 'yesterday';
  if (diffDays < 30) return `${diffDays}d ago`;

  return date.toLocaleDateString('en-IN', { month: 'short', day: 'numeric', year: 'numeric' });
}

/**
 * Returns formatted ISO date range for quick filter presets
 */
export function getDateRangeFilter(preset: 'today' | '7days' | '30days' | 'all'): { startDate?: string; endDate?: string } {
  const now = new Date();
  if (preset === 'today') {
    const todayStr = now.toISOString().split('T')[0];
    return {
      startDate: `${todayStr}T00:00:00Z`,
      endDate: `${todayStr}T23:59:59Z`,
    };
  }
  if (preset === '7days') {
    const start = new Date(now.getTime() - 7 * 24 * 60 * 60 * 1000);
    return { startDate: start.toISOString() };
  }
  if (preset === '30days') {
    const start = new Date(now.getTime() - 30 * 24 * 60 * 60 * 1000);
    return { startDate: start.toISOString() };
  }
  return {};
}

/**
 * Safely formats a date to YYYY-MM-DD string
 */
export function toIsoDateString(date: Date = new Date()): string {
  return date.toISOString().split('T')[0];
}
