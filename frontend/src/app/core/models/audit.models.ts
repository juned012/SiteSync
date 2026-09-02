// src/app/core/models/audit.models.ts

export interface AuditLogResponseDto {
  id: number;
  orgId?: number;
  orgName?: string;
  userId?: number;
  userName?: string;
  userRole?: string;
  action: string;
  entity: string;
  entityId?: number;
  details?: string;
  ipAddress?: string;
  status: string;
  createdAt: string;
}

export interface AuditLogFilterDto {
  orgId?: number;
  userId?: number;
  role?: string;
  action?: string;
  entity?: string;
  status?: string;
  search?: string;
  startDate?: string;
  endDate?: string;
  sortBy?: string;
  sortOrder?: string;
  page?: number;
  pageSize?: number;
}

export interface AuditLogAnalyticsDto {
  totalLogs: number;
  todayLogs: number;
  securityEvents: number;
  activeUsersCount: number;
  activitiesByRole: { role: string; count: number }[];
  activitiesByAction: { action: string; count: number }[];
  activitiesByEntity: { entity: string; count: number }[];
  recentTimeline: { date: string; count: number }[];
  topActors: { userId?: number; userName: string; userRole?: string; orgName?: string; count: number }[];
}
