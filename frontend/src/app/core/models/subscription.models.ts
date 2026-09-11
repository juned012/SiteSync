// src/app/core/models/subscription.models.ts

export interface SubscriptionPlanResponseDto {
  id: number;
  name: string;
  displayName: string;
  maxProjects: number;
  maxEmployees: number;
  maxStorageMB: number;
  storageFormatted?: string;
  features?: string;
  priceMonthly: number;
  priceYearly: number;
  billingCycle: string;
  isActive: boolean;
  trialDays: number;
  subscriberCount: number;
  createdAt: string;
}

export interface CreateSubscriptionPlanDto {
  name: string;
  displayName: string;
  maxProjects: number;
  maxEmployees: number;
  maxStorageMB: number;
  features?: string;
  priceMonthly: number;
  priceYearly: number;
  billingCycle: string;
  trialDays: number;
  isActive?: boolean;
}

export interface UpdateSubscriptionPlanDto extends CreateSubscriptionPlanDto {
  isActive: boolean;
}

export type SubscriptionStatus = 'ACTIVE' | 'EXPIRED' | 'CANCELLED' | 'TRIAL' | 'SUSPENDED' | 'NONE';

export interface SubscriptionResponseDto {
  id: number;
  orgId: number;
  orgName?: string;
  adminName?: string;
  planId: number;
  planName?: string;
  planDisplayName?: string;
  planPriceMonthly?: number;
  planPriceYearly?: number;
  planMaxProjects?: number;
  planMaxEmployees?: number;
  planMaxStorageMB?: number;
  planMaxStorageFormatted?: string;
  planFeatures?: string;
  status: SubscriptionStatus;
  billingCycle?: string;
  startDate: string;
  endDate?: string;
  trialEndsAt?: string;
  scheduledDowngradePlanId?: number;
  scheduledDowngradePlanName?: string;
  scheduledDowngradePlanDisplayName?: string;
  scheduledDowngradeAt?: string;
  hasUsedTrial?: boolean;
  isTrialEligible?: boolean;
  createdAt: string;
  currentProjects: number;
  currentEmployees: number;
}

export interface AssignSubscriptionDto {
  orgId: number;
  planId: number;
  endDate?: string;
}

export interface SubscribePlanDto {
  planId: number;
  billingCycle: 'MONTHLY' | 'YEARLY';
  paymentMethod?: string;
  paymentReference?: string;
  confirmDowngrade?: boolean;
}

export interface ScheduleDowngradeDto {
  planId: number;
  confirmQuotaExcess?: boolean;
  reason?: string;
}

export interface AdminChangeSubscriptionDto {
  orgId: number;
  planId: number;
  endDate?: string;
  billingCycle: string;
  customAmount?: number;
  notes?: string;
  confirmDowngrade?: boolean;
  paymentReference?: string;
}

export interface AdminSuspendDto {
  orgId: number;
  reason?: string;
}

export interface AdminReactivateDto {
  orgId: number;
  newEndDate?: string;
  notes?: string;
}

export interface SubscriptionUsageDto {
  orgId: number;
  planId?: number;
  planName?: string;
  planDisplayName?: string;
  status: SubscriptionStatus;
  startDate: string;
  endDate?: string;
  trialEndsAt?: string;
  maxProjects: number;
  maxEmployees: number;
  maxStorageMB: number;
  features?: string;
  priceMonthly: number;
  priceYearly: number;
  billingCycle: string;
  trialDays: number;
  currentProjects: number;
  currentEmployees: number;
  currentStorageBytes: number;
  maxStorageBytes?: number;
  remainingStorageBytes?: number;
  storageUsagePercent?: number;
  maxStorageFormatted?: string;
  currentStorageFormatted?: string;
  remainingStorageFormatted?: string;
  daysRemaining: number;
  isExpiringSoon: boolean;
  projectsUsagePercent: number;
  employeesUsagePercent: number;
  scheduledDowngradePlanId?: number;
  scheduledDowngradePlanName?: string;
  scheduledDowngradePlanDisplayName?: string;
  scheduledDowngradeAt?: string;
  hasUsedTrial?: boolean;
  isTrialEligible?: boolean;
}

export interface BillingInvoiceDto {
  id: number;
  orgId: number;
  orgName?: string;
  subscriptionId?: number;
  invoiceNumber?: string;
  paymentReference?: string;
  paymentMethod?: string;
  planId: number;
  planName: string;
  billingCycle: string;
  amount: number;
  currency: string;
  status: string;
  periodStart: string;
  periodEnd?: string;
  notes?: string;
  createdByName?: string;
  createdAt: string;
}

export interface PlanDistributionDto {
  planName: string;
  planDisplayName: string;
  count: number;
  revenue: number;
}

export interface PlatformAnalyticsDto {
  totalOrganizations: number;
  activeSubscriptions: number;
  trialSubscriptions: number;
  expiredSubscriptions: number;
  suspendedSubscriptions: number;
  cancelledSubscriptions: number;
  upcomingExpirations: number;
  estimatedMrrInr: number;
  planDistribution: PlanDistributionDto[];
}

export interface SubscriptionDetailDto {
  orgId: number;
  orgName: string;
  orgEmail?: string;
  orgCity?: string;
  orgStatus: string;
  adminName?: string;
  adminEmail?: string;
  subscriptionId: number;
  planId: number;
  planName: string;
  planDisplayName: string;
  subscriptionStatus: SubscriptionStatus;
  startDate: string;
  endDate?: string;
  trialEndsAt?: string;
  daysRemaining: number;
  maxProjects: number;
  maxEmployees: number;
  currentProjects: number;
  currentEmployees: number;
  planPriceMonthly: number;
  subscriptionCreatedAt: string;
}

export interface SubscriptionFeatureDto {
  id: number;
  key: string;
  name: string;
  description?: string;
  category: string;
  isActive: boolean;
  createdAt: string;
  updatedAt?: string;
}

export interface CreateSubscriptionFeatureDto {
  key: string;
  name: string;
  description?: string;
  category: string;
  isActive: boolean;
}

export interface UpdateSubscriptionFeatureDto {
  name: string;
  description?: string;
  category: string;
  isActive: boolean;
}

// ── Razorpay Subscription & Payment DTOs ──────────────

export interface CreateCheckoutSessionDto {
  planId: number;
  billingCycle: 'MONTHLY' | 'YEARLY';
  confirmDowngrade?: boolean;
}

export interface RazorpayPrefillDto {
  name?: string;
  email?: string;
  contact?: string;
}

export interface CheckoutSessionResponseDto {
  keyId: string;
  subscriptionId?: string;
  orderId?: string;
  planId: number;
  planName: string;
  planDisplayName: string;
  amount: number;
  amountSubunits: number;
  currency: string;
  billingCycle: 'MONTHLY' | 'YEARLY';
  companyName: string;
  prefill: RazorpayPrefillDto;
  notes: Record<string, string>;
  isFreeTrial: boolean;
}

export interface VerifyPaymentDto {
  planId: number;
  billingCycle: 'MONTHLY' | 'YEARLY';
  razorpayPaymentId: string;
  razorpaySubscriptionId?: string;
  razorpayOrderId?: string;
  razorpaySignature: string;
}

export interface SubscriptionPaymentDto {
  id: number;
  orgId: number;
  orgName?: string;
  subscriptionId?: number;
  planId: number;
  planName?: string;
  planDisplayName?: string;
  billingCycle: string;
  amount: number;
  currency: string;
  status: string;
  razorpayOrderId?: string;
  razorpayPaymentId?: string;
  razorpaySubscriptionId?: string;
  paymentMethod?: string;
  failureReason?: string;
  paidAt?: string;
  createdAt: string;
}

export interface SyncPlanRazorpayDto {
  planId: number;
  planName: string;
  razorpayPlanIdMonthly?: string;
  razorpayPlanIdYearly?: string;
  message: string;
}

