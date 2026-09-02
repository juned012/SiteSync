// src/app/core/models/subscription.models.ts

export interface SubscriptionPlanResponseDto {
  id: number;
  name: string;
  displayName: string;
  maxProjects: number;
  maxEmployees: number;
  maxStorageMB: number;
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
}

export interface UpdateSubscriptionPlanDto extends CreateSubscriptionPlanDto {
  isActive: boolean;
}

export interface SubscriptionResponseDto {
  id: number;
  orgId: number;
  orgName?: string;
  planId: number;
  planName?: string;
  planDisplayName?: string;
  status: 'ACTIVE' | 'EXPIRED' | 'CANCELLED' | 'TRIAL';
  startDate: string;
  endDate?: string;
  trialEndsAt?: string;
  createdAt: string;
}

export interface AssignSubscriptionDto {
  orgId: number;
  planId: number;
  endDate?: string;
}
