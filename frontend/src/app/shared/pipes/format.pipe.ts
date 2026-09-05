import { Pipe, PipeTransform, inject } from '@angular/core';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { parseDateSafe } from '../../core/utils/date.utils';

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
  transform(
    value: string | number | Date | null | undefined,
    format: 'short' | 'medium' | 'time' | 'datetime' | 'full' = 'medium'
  ): string {
    if (!value) return '—';
    const d = parseDateSafe(value);
    if (!d) return String(value);

    try {
      if (format === 'short') {
        return d.toLocaleDateString('en-IN', { day: '2-digit', month: 'short' });
      }
      if (format === 'time') {
        return d.toLocaleTimeString('en-IN', { hour: '2-digit', minute: '2-digit' });
      }
      if (format === 'datetime' || format === 'full') {
        return `${d.toLocaleDateString('en-IN', { day: '2-digit', month: 'short', year: 'numeric' })}, ${d.toLocaleTimeString('en-IN', { hour: '2-digit', minute: '2-digit' })}`;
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
  const colors = [
    'var(--brand-amber)',
    'var(--info)',
    'var(--success)',
    'var(--warning)',
    'var(--brand-navy-light)',
    'var(--text-secondary)'
  ];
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
    ACTIVE: 'var(--success)',
    COMPLETED: 'var(--success)',
    APPROVED: 'var(--success)',
    ISSUED: 'var(--success)',
    PRESENT: 'var(--success)',
    RESOLVED: 'var(--success)',
    CLOSED: 'var(--text-muted)',
    PLANNED: 'var(--info)',
    IN_PROGRESS: 'var(--info)',
    PARTIALLY_ISSUED: 'var(--info)',
    ON_HOLD: 'var(--warning)',
    PENDING: 'var(--warning)',
    TODO: 'var(--warning)',
    HALF_DAY: 'var(--warning)',
    SUSPENDED: 'var(--warning)',
    TRIAL: 'var(--brand-amber)',
    ABSENT: 'var(--danger)',
    BLOCKED: 'var(--danger)',
    REJECTED: 'var(--danger)',
    CANCELLED: 'var(--danger)',
    EXPIRED: 'var(--danger)',
    CRITICAL: 'var(--danger)',
    URGENT: 'var(--danger)',
    HIGH: 'var(--warning)',
    MEDIUM: 'var(--warning)',
    LOW: 'var(--success)',
  };
  return map[s] ?? 'var(--text-muted)';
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
