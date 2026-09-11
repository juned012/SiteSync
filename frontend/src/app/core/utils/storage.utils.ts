// src/app/core/utils/storage.utils.ts

/**
 * Formats a storage limit (given in MB) into a human-readable display string.
 * Follows binary conversion (1 GB = 1024 MB).
 *
 * Conversion & Rounding rules:
 * - If value <= 1024 MB: keep as MB (e.g. 100 MB, 500 MB, 1024 MB).
 * - If value > 1024 MB: convert to GB (MB / 1024), rounded to 2 decimal places (e.g. 1600 MB -> 1.56 GB, 2048 MB -> 2 GB).
 */
export function formatStorage(mb: number | null | undefined): string {
  if (mb === null || mb === undefined || isNaN(mb) || mb <= 0) {
    return '0 MB';
  }

  if (mb <= 1024) {
    return `${mb} MB`;
  }

  const gb = mb / 1024;
  const formattedGb = Number(gb.toFixed(2));
  return `${formattedGb} GB`;
}

/**
 * Formats raw storage bytes into a human-readable string.
 * Converts to B (< 1 KB), KB (< 1 MB), MB (<= 1024 MB), or GB (> 1024 MB).
 * Follows binary conversion (1 GB = 1024 MB).
 * Examples: 0 B, 500 B, 1 KB, 500 KB, 1 MB, 500 MB, 1024 MB, 1.56 GB, 2 GB.
 */
export function formatBytesToStorage(bytes: number | null | undefined): string {
  if (bytes === null || bytes === undefined || isNaN(bytes) || bytes <= 0) {
    return '0 B';
  }

  if (bytes < 1024) {
    return `${Math.round(bytes)} B`;
  }

  const kb = bytes / 1024;
  if (kb < 1024) {
    const roundedKb = Number(kb.toFixed(1));
    return `${roundedKb} KB`;
  }

  const mb = kb / 1024;
  if (mb <= 1024) {
    const roundedMb = Number(mb.toFixed(1));
    return `${roundedMb} MB`;
  }

  const gb = mb / 1024;
  const formattedGb = Number(gb.toFixed(2));
  return `${formattedGb} GB`;
}
