// src/app/core/utils/role-badge.utils.ts

/**
 * Returns standardized CSS class for user role badges across the application
 */
export function getRoleBadgeClass(role?: string | null): string {
  const r = (role || '').toUpperCase();
  switch (r) {
    case 'SUPER_ADMIN':
      return 'badge-purple';
    case 'COMPANY_OWNER':
    case 'ADMIN':
      return 'badge-amber';
    case 'MANAGER':
      return 'badge-blue';
    case 'SUPERVISOR':
      return 'badge-teal';
    case 'LABOUR':
      return 'badge-green';
    default:
      return 'badge-neutral';
  }
}

/**
 * Returns icon name for entity types
 */
export function getEntityIcon(entity?: string | null): string {
  const ent = (entity || '').toLowerCase();
  if (ent.includes('project')) return 'construction';
  if (ent.includes('task')) return 'task_alt';
  if (ent.includes('user') || ent.includes('employee') || ent.includes('workforce')) return 'badge';
  if (ent.includes('expense')) return 'receipt_long';
  if (ent.includes('payment') || ent.includes('wage')) return 'payments';
  if (ent.includes('material')) return 'inventory_2';
  if (ent.includes('report')) return 'history_edu';
  if (ent.includes('issue')) return 'report_problem';
  if (ent.includes('document')) return 'folder';
  if (ent.includes('org')) return 'domain';
  if (ent.includes('auth')) return 'lock';
  if (ent.includes('attendance')) return 'fact_check';
  if (ent.includes('sub')) return 'card_membership';
  return 'history';
}
