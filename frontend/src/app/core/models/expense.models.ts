// src/app/core/models/expense.models.ts

export interface ExpenseResponseDto {
  id: number;
  orgId: number;
  projectId?: number;
  projectName?: string;
  category: string;
  amount: number;
  date: string;
  paymentMethod?: string;
  description?: string;
  receiptUrl?: string;
  approvalStatus: string;
  addedBy?: number;
  addedByName?: string;
  createdAt: string;
}

export interface CreateExpenseDto {
  projectId?: number;
  category: string;
  amount: number;
  date: string;
  paymentMethod?: string;
  description?: string;
}

export interface UpdateExpenseDto extends CreateExpenseDto {
  approvalStatus: string;
}

export interface CategoryExpenseDto {
  category: string;
  amount: number;
  count: number;
}

export interface ExpenseSummaryDto {
  totalExpenses: number;
  monthlyExpenses: number;
  byCategory: CategoryExpenseDto[];
}

export interface ExpenseFilterDto {
  projectId?: number;
  category?: string;
  startDate?: string;
  endDate?: string;
  search?: string;
  page?: number;
  pageSize?: number;
}

export type ExpenseCategorySummaryDto = CategoryExpenseDto;
