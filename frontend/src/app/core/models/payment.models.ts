// src/app/core/models/payment.models.ts

export interface PaymentResponseDto {
  id: number;
  orgId: number;
  userId: number;
  userName?: string;
  projectId?: number;
  projectName?: string;
  amount: number;
  paymentDate: string;
  paymentType: 'DAILY' | 'WEEKLY' | 'MONTHLY' | 'ADVANCE' | 'BONUS' | 'DEDUCTION';
  paymentMethod?: 'CASH' | 'UPI' | 'BANK_TRANSFER' | 'CHEQUE' | 'CARD' | 'OTHER';
  referenceNumber?: string;
  notes?: string;
  paidBy?: number;
  paidByName?: string;
  createdAt: string;
}

export interface CreatePaymentDto {
  userId: number;
  projectId?: number;
  amount: number;
  paymentDate: string;
  paymentType: string;
  paymentMethod?: string;
  referenceNumber?: string;
  notes?: string;
}

export interface WageSummaryDto {
  userId: number;
  userName: string;
  dailyWage: number;
  daysWorked: number;
  halfDays: number;
  totalEarned: number;
  totalPaid: number;
  advancePaid: number;
  pendingAmount: number;
}

export interface PaymentFilterDto {
  userId?: number;
  projectId?: number;
  paymentType?: string;
  startDate?: string;
  endDate?: string;
  page?: number;
  pageSize?: number;
}

export type LabourWageSummaryDto = WageSummaryDto;
