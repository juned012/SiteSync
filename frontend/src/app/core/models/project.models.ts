// src/app/core/models/project.models.ts

export interface ProjectResponseDto {
  id: number;
  orgId: number;
  projectCode?: string;
  name: string;
  clientName?: string;
  clientPhone?: string;
  clientEmail?: string;
  projectType?: string;
  address?: string;
  city?: string;
  description?: string;
  startDate?: string;
  expectedEndDate?: string;
  actualEndDate?: string;
  budget: number;
  progress: number;
  status: 'PLANNED' | 'ACTIVE' | 'ON_HOLD' | 'COMPLETED' | 'CANCELLED';
  createdAt: string;
  updatedAt: string;
  totalExpenses: number;
  teamCount: number;
  taskCount: number;
}

export interface CreateProjectDto {
  name: string;
  projectCode?: string;
  clientName?: string;
  clientPhone?: string;
  clientEmail?: string;
  projectType?: string;
  address?: string;
  city?: string;
  description?: string;
  startDate?: string;
  expectedEndDate?: string;
  budget: number;
}

export interface UpdateProjectDto {
  name: string;
  clientName?: string;
  clientPhone?: string;
  clientEmail?: string;
  projectType?: string;
  address?: string;
  city?: string;
  description?: string;
  startDate?: string;
  expectedEndDate?: string;
  actualEndDate?: string;
  budget: number;
  progress: number;
  status: string;
}

export interface ProjectAssignment {
  id: number;
  projectId: number;
  userId: number;
  userName?: string;
  role?: string;
  assignedAt: string;
}

export interface ProjectFilterDto {
  status?: string;
  search?: string;
  page?: number;
  pageSize?: number;
}
