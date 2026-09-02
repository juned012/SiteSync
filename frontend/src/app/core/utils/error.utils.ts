// src/app/core/utils/error.utils.ts

/**
 * Safely extracts user-friendly error messages from API HttpErrorResponses
 */
export function extractErrorMessage(error: any, fallback = 'An unexpected error occurred. Please try again.'): string {
  if (!error) return fallback;

  if (typeof error === 'string') return error;

  if (error.error) {
    if (typeof error.error === 'string') return error.error;
    if (error.error.message) return error.error.message;
    if (error.error.errors && typeof error.error.errors === 'object') {
      const firstKey = Object.keys(error.error.errors)[0];
      if (firstKey && Array.isArray(error.error.errors[firstKey]) && error.error.errors[firstKey].length > 0) {
        return error.error.errors[firstKey][0];
      }
    }
  }

  if (error.message) return error.message;

  return fallback;
}
