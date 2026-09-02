// src/app/core/models/attendance.models.ts

export interface AttendanceResponseDto {
  id: number;
  orgId: number;
  userId: number;
  userName?: string;
  projectId?: number;
  projectName?: string;
  date: string;
  status: 'PRESENT' | 'ABSENT' | 'HALF_DAY' | 'LEAVE' | 'LATE';
  hoursWorked: number;
  markedBy?: number;
  markedByName?: string;
  notes?: string;
  createdAt: string;
}

export interface MarkAttendanceDto {
  userId: number;
  projectId?: number;
  date: string;
  status: string;
  hoursWorked: number;
  notes?: string;
}

export interface BulkAttendanceItemDto {
  userId: number;
  status: string;
  hoursWorked: number;
  notes?: string;
}

export interface BulkAttendanceDto {
  date: string;
  projectId?: number;
  entries: BulkAttendanceItemDto[];
}

export interface AttendanceSummaryDto {
  totalDays: number;
  presentDays: number;
  absentDays: number;
  halfDays: number;
  leaveDays: number;
  lateDays: number;
  totalHoursWorked: number;
}

export interface AttendanceFilterDto {
  userId?: number;
  projectId?: number;
  startDate?: string;
  endDate?: string;
  status?: string;
  page?: number;
  pageSize?: number;
}
