// src/app/core/models/task.models.ts

export interface TaskResponseDto {
  id: number;
  orgId: number;
  projectId: number;
  projectName?: string;
  title: string;
  description?: string;
  assignedTo?: number;
  assignedToName?: string;
  assignedBy?: number;
  assignedByName?: string;
  priority: 'LOW' | 'MEDIUM' | 'HIGH' | 'URGENT';
  status: 'TODO' | 'IN_PROGRESS' | 'BLOCKED' | 'COMPLETED';
  progress: number;
  startDate?: string;
  dueDate?: string;
  completionDate?: string;
  createdAt: string;
  updatedAt: string;
  isOverdue: boolean;
}

export interface CreateTaskDto {
  projectId: number;
  title: string;
  description?: string;
  assignedTo?: number;
  priority: string;
  startDate?: string;
  dueDate?: string;
}

export interface UpdateTaskDto {
  title: string;
  description?: string;
  assignedTo?: number;
  priority: string;
  status: string;
  progress: number;
  startDate?: string;
  dueDate?: string;
  completionDate?: string;
}

export interface UpdateTaskStatusDto {
  status: string;
  progress?: number;
}

export interface TaskCommentResponseDto {
  id: number;
  taskId: number;
  userId: number;
  userName?: string;
  comment: string;
  createdAt: string;
}

export interface TaskFilterDto {
  projectId?: number;
  assignedTo?: number;
  status?: string;
  priority?: string;
  search?: string;
  overdue?: boolean;
  page?: number;
  pageSize?: number;
}

export type TaskCommentDto = TaskCommentResponseDto;
