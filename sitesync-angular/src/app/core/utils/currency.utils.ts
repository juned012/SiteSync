// src/app/core/utils/currency.utils.ts

/**
 * Formats a number into Indian Rupee (INR) representation with ₹ symbol
 */
export function formatInr(amount: number | string | null | undefined, showSymbol = true): string {
  if (amount === null || amount === undefined || isNaN(Number(amount))) {
    return showSymbol ? '₹0.00' : '0.00';
  }

  const num = Number(amount);
  const formatted = num.toLocaleString('en-IN', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  });

  return showSymbol ? `₹${formatted}` : formatted;
}
