import { Pipe, PipeTransform, inject } from '@angular/core';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';

@Pipe({ name: 'safeUrl', standalone: true })
export class SafeUrlPipe implements PipeTransform {
  private sanitizer = inject(DomSanitizer);

  transform(url: string | null | undefined): SafeResourceUrl {
    if (!url) return '';
    return this.sanitizer.bypassSecurityTrustResourceUrl(url);
  }
}

@Pipe({ name: 'inrFormat', standalone: true })
export class InrFormatPipe implements PipeTransform {
  transform(value: number | null | undefined): string {
    if (value == null) return '₹0';
    if (Math.abs(value) >= 10_000_000) return `₹${(value / 10_000_000).toFixed(2)} Cr`;
    if (Math.abs(value) >= 100_000) return `₹${(value / 100_000).toFixed(2)} L`;
    return `₹${value.toLocaleString('en-IN')}`;
  }
}

@Pipe({ name: 'ssDate', standalone: true })
export class SsDatePipe implements PipeTransform {
  transform(value: string | Date | null | undefined, format: 'short' | 'medium' | 'time' = 'medium'): string {
    if (!value) return '—';
    try {
      let d: Date;
      if (typeof value === 'string') {
        const trimmed = value.trim();
        if (/^\d{4}-\d{2}-\d{2}/.test(trimmed)) {
          const datePart = trimmed.split('T')[0];
          const [year, month, day] = datePart.split('-').map(Number);
          if (trimmed.includes('T') && !trimmed.endsWith('T00:00:00') && !trimmed.endsWith('T00:00:00Z')) {
            d = new Date(trimmed);
          } else {
            d = new Date(year, month - 1, day);
          }
        } else {
          d = new Date(trimmed);
        }
      } else {
        d = new Date(value);
      }
      if (isNaN(d.getTime())) return String(value);
      if (format === 'short') {
        return d.toLocaleDateString('en-IN', { day: '2-digit', month: 'short' });
      }
      if (format === 'time') {
        return d.toLocaleTimeString('en-IN', { hour: '2-digit', minute: '2-digit' });
      }
      return d.toLocaleDateString('en-IN', { day: '2-digit', month: 'short', year: 'numeric' });
    } catch {
      return String(value);
    }
  }
}

@Pipe({ name: 'initials', standalone: true })
export class InitialsPipe implements PipeTransform {
  transform(name: string | null | undefined): string {
    if (!name) return 'SS';
    return name
      .trim()
      .split(' ')
      .filter(Boolean)
      .map(w => w[0] ?? '')
      .join('')
      .toUpperCase()
      .slice(0, 2);
  }
}

@Pipe({ name: 'fileSize', standalone: true })
export class FileSizePipe implements PipeTransform {
  transform(bytes: number | null | undefined): string {
    if (bytes == null || bytes === 0) return '0 B';
    const k = 1024;
    const sizes = ['B', 'KB', 'MB', 'GB'];
    const i = Math.floor(Math.log(bytes) / Math.log(k));
    return parseFloat((bytes / Math.pow(k, i)).toFixed(1)) + ' ' + sizes[i];
  }
}

// ── UTILITY FUNCTIONS ──

/**
 * Returns a date string in local timezone format: YYYY-MM-DD
 * Prevents UTC timezone shift issues where toISOString() outputs next/previous day.
 */
export function getLocalDateString(d: Date = new Date()): string {
  const year = d.getFullYear();
  const month = String(d.getMonth() + 1).padStart(2, '0');
  const day = String(d.getDate()).padStart(2, '0');
  return `${year}-${month}-${day}`;
}

export function avatarColor(nameOrId: string | number): string {
  const colors = ['#f59e0b', '#3b82f6', '#10b981', '#8b5cf6', '#ec4899', '#06b6d4', '#f97316'];
  if (typeof nameOrId === 'number') {
    return colors[nameOrId % colors.length];
  }
  let hash = 0;
  for (let i = 0; i < (nameOrId || '').length; i++) {
    hash = nameOrId.charCodeAt(i) + ((hash << 5) - hash);
  }
  return colors[Math.abs(hash) % colors.length];
}

export function statusColor(status: string): string {
  const s = (status || '').toUpperCase();
  const map: Record<string, string> = {
    ACTIVE: '#10b981',
    COMPLETED: '#10b981',
    APPROVED: '#10b981',
    ISSUED: '#10b981',
    PRESENT: '#10b981',
    RESOLVED: '#10b981',
    CLOSED: '#64748b',
    PLANNED: '#3b82f6',
    IN_PROGRESS: '#3b82f6',
    PARTIALLY_ISSUED: '#3b82f6',
    ON_HOLD: '#f59e0b',
    PENDING: '#f59e0b',
    TODO: '#f59e0b',
    HALF_DAY: '#f59e0b',
    SUSPENDED: '#f59e0b',
    TRIAL: '#f59e0b',
    ABSENT: '#ef4444',
    BLOCKED: '#ef4444',
    REJECTED: '#ef4444',
    CANCELLED: '#ef4444',
    EXPIRED: '#ef4444',
    CRITICAL: '#ef4444',
    URGENT: '#ef4444',
    HIGH: '#f97316',
    MEDIUM: '#f59e0b',
    LOW: '#10b981',
  };
  return map[s] ?? '#8e9db3';
}

export function statusBadgeClass(status: string): string {
  const s = (status || '').toUpperCase();
  switch (s) {
    case 'ACTIVE':
    case 'COMPLETED':
    case 'APPROVED':
    case 'ISSUED':
    case 'PRESENT':
    case 'RESOLVED':
      return 'badge-success';
    case 'ON_HOLD':
    case 'PENDING':
    case 'TODO':
    case 'HALF_DAY':
    case 'SUSPENDED':
    case 'TRIAL':
    case 'MEDIUM':
      return 'badge-warning';
    case 'ABSENT':
    case 'BLOCKED':
    case 'REJECTED':
    case 'CANCELLED':
    case 'EXPIRED':
    case 'CRITICAL':
    case 'URGENT':
      return 'badge-danger';
    case 'IN_PROGRESS':
    case 'PLANNED':
    case 'PARTIALLY_ISSUED':
    case 'HIGH':
      return 'badge-info';
    default:
      return 'badge-neutral';
  }
}
