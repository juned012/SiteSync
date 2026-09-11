// src/app/core/constants/app.constants.ts

/**
 * Global application roles
 */
export const UserRoles = {
  SuperAdmin: 'SUPER_ADMIN',
  CompanyOwner: 'COMPANY_OWNER',
  Admin: 'ADMIN',
  Manager: 'MANAGER',
  Supervisor: 'SUPERVISOR',
  Labour: 'LABOUR',
} as const;

export type UserRoleType = typeof UserRoles[keyof typeof UserRoles];

/**
 * Project execution statuses
 */
export const ProjectStatuses = {
  Planned: 'PLANNED',
  Active: 'ACTIVE',
  OnHold: 'ON_HOLD',
  Completed: 'COMPLETED',
  Cancelled: 'CANCELLED',
} as const;

/**
 * Attendance status options
 */
export const AttendanceStatuses = {
  Present: 'PRESENT',
  Absent: 'ABSENT',
  HalfDay: 'HALF_DAY',
  Leave: 'LEAVE',
  Late: 'LATE',
} as const;

/**
 * Task workflows
 */
export const TaskStatuses = {
  Todo: 'TODO',
  InProgress: 'IN_PROGRESS',
  Blocked: 'BLOCKED',
  Completed: 'COMPLETED',
} as const;

export const TaskPriorities = {
  Low: 'LOW',
  Medium: 'MEDIUM',
  High: 'HIGH',
  Urgent: 'URGENT',
} as const;

/**
 * Financial & Expense categories
 */
export const ExpenseCategories = {
  Labour: 'LABOUR',
  Material: 'MATERIAL',
  Equipment: 'EQUIPMENT',
  Transport: 'TRANSPORT',
  Fuel: 'FUEL',
  ContractorPayment: 'CONTRACTOR_PAYMENT',
  Maintenance: 'MAINTENANCE',
  Food: 'FOOD',
  Miscellaneous: 'MISCELLANEOUS',
} as const;

export const PaymentTypes = {
  Daily: 'DAILY',
  Weekly: 'WEEKLY',
  Monthly: 'MONTHLY',
  Advance: 'ADVANCE',
  Bonus: 'BONUS',
  Deduction: 'DEDUCTION',
} as const;

export const PaymentMethods = {
  Cash: 'CASH',
  Upi: 'UPI',
  BankTransfer: 'BANK_TRANSFER',
  Cheque: 'CHEQUE',
  Card: 'CARD',
  Other: 'OTHER',
} as const;

/**
 * Material request workflows
 */
export const MaterialRequestStatuses = {
  Pending: 'PENDING',
  Approved: 'APPROVED',
  Rejected: 'REJECTED',
  PartiallyIssued: 'PARTIALLY_ISSUED',
  Issued: 'ISSUED',
} as const;

/**
 * Site Issue workflows
 */
export const IssueStatuses = {
  Open: 'OPEN',
  InProgress: 'IN_PROGRESS',
  Resolved: 'RESOLVED',
  Closed: 'CLOSED',
} as const;

export const IssuePriorities = {
  Low: 'LOW',
  Medium: 'MEDIUM',
  High: 'HIGH',
  Critical: 'CRITICAL',
} as const;

/**
 * Organization & Subscription statuses
 */
export const OrgStatuses = {
  Active: 'ACTIVE',
  Suspended: 'SUSPENDED',
  Inactive: 'INACTIVE',
} as const;

export const SubscriptionStatuses = {
  Active: 'ACTIVE',
  Expired: 'EXPIRED',
  Cancelled: 'CANCELLED',
  Trial: 'TRIAL',
} as const;

/**
 * Document & Asset categories
 */
export const DocumentCategories = {
  Drawing: 'DRAWING',
  Contract: 'CONTRACT',
  Bill: 'BILL',
  Invoice: 'INVOICE',
  Receipt: 'RECEIPT',
  Photo: 'PHOTO',
  Report: 'REPORT',
  Other: 'OTHER',
} as const;

/**
 * Audit Action Types
 */
export const AuditActions = {
  Created: 'CREATED',
  Updated: 'UPDATED',
  Deleted: 'DELETED',
  Login: 'LOGIN',
  Logout: 'LOGOUT',
  FailedLogin: 'FAILED_LOGIN',
  Registered: 'REGISTERED',
  PasswordReset: 'PASSWORD_RESET',
  StatusChanged: 'STATUS_CHANGED',
  Assigned: 'ASSIGNED',
  Unassigned: 'UNASSIGNED',
  Approved: 'APPROVED',
  Rejected: 'REJECTED',
  Resolved: 'RESOLVED',
  Payment: 'PAYMENT',
  StockMovement: 'STOCK_MOVEMENT',
  PlanChanged: 'PLAN_CHANGED',
  CommentAdded: 'COMMENT_ADDED',
} as const;

/**
 * Application LocalStorage Keys
 */
export const StorageKeys = {
  AuthUser: 'ss_auth_user',
  Theme: 'camber_theme',
  LegacyTheme: 'sitesync_theme',
} as const;
