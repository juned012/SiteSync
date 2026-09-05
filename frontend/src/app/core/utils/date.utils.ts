// src/app/core/utils/date.utils.ts

/**
 * Safely parses any date input (ISO string, pure date string YYYY-MM-DD, timestamp number, or Date)
 * into a valid Date object.
 * Guarantees correct UTC/local handling across all browsers and devices:
 * - Pure calendar date (YYYY-MM-DD) is constructed as local midnight to prevent 1-day timezone shifting.
 * - Timestamps without explicit timezone or 'Z' are treated as UTC (PostgreSQL standard).
 * - Relative or ISO timestamps with timezone offsets are parsed with standard spec.
 */
export function parseDateSafe(input?: string | number | Date | null): Date | null {
  if (input === null || input === undefined || input === '') return null;
  if (input instanceof Date) return isNaN(input.getTime()) ? null : input;
  if (typeof input === 'number') {
    const d = new Date(input);
    return isNaN(d.getTime()) ? null : d;
  }

  const str = String(input).trim();
  if (!str) return null;

  // 1. Pure calendar date: YYYY-MM-DD
  const pureDateMatch = /^(\d{4})-(\d{2})-(\d{2})$/.exec(str);
  if (pureDateMatch) {
    const year = parseInt(pureDateMatch[1], 10);
    const month = parseInt(pureDateMatch[2], 10) - 1;
    const day = parseInt(pureDateMatch[3], 10);
    const d = new Date(year, month, day);
    return isNaN(d.getTime()) ? null : d;
  }

  // 2. ISO timestamp or space-separated timestamp
  // Normalize any culture-specific dot separators in the time component: THH.mm.ss -> THH:mm:ss
  let isoStr = str.replace(' ', 'T').replace(/T(\d{2})\.(\d{2})\.(\d{2})/, 'T$1:$2:$3');
  if (/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}/.test(isoStr)) {
    if (!/[zZ]$|[+-]\d{2}(:\d{2})?$/.test(isoStr)) {
      isoStr += 'Z';
    }
  }

  const parsed = new Date(isoStr);
  if (!isNaN(parsed.getTime())) return parsed;

  const fallback = new Date(str);
  return isNaN(fallback.getTime()) ? null : fallback;
}

/**
 * Converts a Date or ISO string to relative time (e.g. "just now", "5m ago", "2h ago")
 */
export function getRelativeTimeAgo(dateInput?: string | number | Date | null): string {
  const date = parseDateSafe(dateInput);
  if (!date) return '';

  const now = new Date();
  const diffMs = now.getTime() - date.getTime();
  const diffSec = Math.floor(diffMs / 1000);

  // If created just now or slight clock skew between client and server
  if (diffSec < 45) return 'just now';
  const diffMin = Math.floor(diffSec / 60);
  if (diffMin < 60) return `${diffMin}m ago`;
  const diffHours = Math.floor(diffMin / 60);
  if (diffHours < 24) return `${diffHours}h ago`;
  const diffDays = Math.floor(diffHours / 24);
  if (diffDays === 1) return 'yesterday';
  if (diffDays < 30) return `${diffDays}d ago`;

  return date.toLocaleDateString('en-IN', { month: 'short', day: 'numeric', year: 'numeric' });
}

/**
 * Formats a date or timestamp with standard localized options
 */
export function formatDate(
  dateInput?: string | number | Date | null,
  format: 'short' | 'medium' | 'time' | 'datetime' | 'full' = 'medium'
): string {
  const date = parseDateSafe(dateInput);
  if (!date) return '—';

  switch (format) {
    case 'short':
      return date.toLocaleDateString('en-IN', { day: '2-digit', month: 'short' });
    case 'time':
      return date.toLocaleTimeString('en-IN', { hour: '2-digit', minute: '2-digit' });
    case 'datetime':
    case 'full':
      return `${date.toLocaleDateString('en-IN', { day: '2-digit', month: 'short', year: 'numeric' })}, ${date.toLocaleTimeString('en-IN', { hour: '2-digit', minute: '2-digit' })}`;
    case 'medium':
    default:
      return date.toLocaleDateString('en-IN', { day: '2-digit', month: 'short', year: 'numeric' });
  }
}

/**
 * Returns formatted ISO date range for quick filter presets (using local calendar day bounds converted to UTC)
 */
export function getDateRangeFilter(preset: 'today' | '7days' | '30days' | 'all'): { startDate?: string; endDate?: string } {
  const now = new Date();
  if (preset === 'today') {
    const startOfDay = new Date(now.getFullYear(), now.getMonth(), now.getDate(), 0, 0, 0, 0);
    const endOfDay = new Date(now.getFullYear(), now.getMonth(), now.getDate(), 23, 59, 59, 999);
    return {
      startDate: startOfDay.toISOString(),
      endDate: endOfDay.toISOString(),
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
 * Safely formats a local date to YYYY-MM-DD string without UTC shift
 */
export function toIsoDateString(date: Date = new Date()): string {
  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${year}-${month}-${day}`;
}

