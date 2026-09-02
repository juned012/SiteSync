// src/app/core/models/daily-report.models.ts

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
  page?: number;
  pageSize?: number;
}
