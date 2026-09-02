// src/app/core/utils/password.validator.ts
import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

export const STRONG_PASSWORD_PATTERN = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z\d]).{8,}$/;

export const PASSWORD_REQUIREMENTS_MSG =
  'Password must be at least 8 characters long and contain at least one uppercase letter (A-Z), one lowercase letter (a-z), one number (0-9), and one special character (e.g. !?<>@#$%).';

export function strongPasswordValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = control.value;
    if (!value) return null; // Required validator will handle empty values

    const hasMinLength = value.length >= 8;
    const hasUpperCase = /[A-Z]/.test(value);
    const hasLowerCase = /[a-z]/.test(value);
    const hasNumeric = /\d/.test(value);
    const hasSpecialChar = /[^a-zA-Z\d]/.test(value);

    const valid = hasMinLength && hasUpperCase && hasLowerCase && hasNumeric && hasSpecialChar;

    if (!valid) {
      return {
        strongPassword: {
          hasMinLength,
          hasUpperCase,
          hasLowerCase,
          hasNumeric,
          hasSpecialChar,
          message: PASSWORD_REQUIREMENTS_MSG,
        },
      };
    }

    return null;
  };
}

export function generateSecurePassword(prefix = 'Site'): string {
  const specials = ['@', '#', '$', '!', '*', '%', '?', '<', '>'];
  const lowers = 'abcdefghjkmnpqrstuvwxyz';
  const special = specials[Math.floor(Math.random() * specials.length)];
  const lower = lowers[Math.floor(Math.random() * lowers.length)];
  const num = Math.floor(1000 + Math.random() * 9000);
  return `${prefix}${special}${num}${lower}!`;
}
