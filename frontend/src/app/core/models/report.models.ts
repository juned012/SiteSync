// src/app/core/models/report.models.ts

export interface DailyReportResponseDto {
  id: number;
  orgId: number;
  projectId: number;
  projectName?: string;
  reportDate: string;
  workCompleted?: string;
  workInProgress?: string;
  labourCount: number;
  attendanceSummary?: string;
  materialsUsed?: string;
  issues?: string;
  delays?: string;
  weather?: string;
  plannedWork?: string;
  submittedBy: number;
  submittedByName?: string;
  createdAt: string;
}

export interface CreateDailyReportDto {
  projectId: number;
  reportDate: string;
  workCompleted?: string;
  workInProgress?: string;
  labourCount: number;
  attendanceSummary?: string;
  materialsUsed?: string;
  issues?: string;
  delays?: string;
  weather?: string;
  plannedWork?: string;
}

export interface UpdateDailyReportDto extends CreateDailyReportDto {}

export interface DailyReportFilterDto {
  projectId?: number;
  startDate?: string;
  endDate?: string;
  submittedBy?: number;
  search?: string;
  page?: number;
  pageSize?: number;
}

export type ReportSummaryType = 'projects' | 'wages' | 'expenses' | 'attendance' | 'materials';

export interface ReportSummaryFilterDto {
  type: ReportSummaryType;
  projectId?: number;
  startDate?: string;
  endDate?: string;
  search?: string;
}

export interface ReportSummaryResponseDto<T = unknown> {
  type: ReportSummaryType;
  data: T[];
  totalCount: number;
}
