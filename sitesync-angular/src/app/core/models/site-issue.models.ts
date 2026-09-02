// src/app/core/models/site-issue.models.ts

export interface IssueResponseDto {
  id: number;
  orgId: number;
  projectId: number;
  projectName?: string;
  title: string;
  description?: string;
  priority: 'LOW' | 'MEDIUM' | 'HIGH' | 'CRITICAL';
  status: 'OPEN' | 'IN_PROGRESS' | 'RESOLVED' | 'CLOSED';
  reportedBy: number;
  reportedByName?: string;
  assignedTo?: number;
  assignedToName?: string;
  resolutionNotes?: string;
  createdAt: string;
  updatedAt: string;
}

export interface CreateIssueDto {
  projectId: number;
  title: string;
  description?: string;
  priority: string;
  assignedTo?: number;
}

export interface UpdateIssueDto {
  title: string;
  description?: string;
  priority: string;
  status: string;
  assignedTo?: number;
  resolutionNotes?: string;
}

export interface UpdateIssueStatusDto {
  status: string;
  resolutionNotes?: string;
}

export interface IssueFilterDto {
  projectId?: number;
  status?: string;
  priority?: string;
  page?: number;
  pageSize?: number;
}

export type SiteIssueResponseDto = IssueResponseDto;
export type CreateSiteIssueDto = CreateIssueDto;
export type UpdateSiteIssueDto = UpdateIssueStatusDto;
