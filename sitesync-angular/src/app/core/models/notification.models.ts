// src/app/core/models/notification.models.ts

export interface NotificationResponseDto {
  id: number;
  userId: number;
  title: string;
  message?: string;
  type: string;
  referenceEntity?: string;
  referenceId?: number;
  isRead: boolean;
  createdAt: string;
  timeAgo: string;
}

export interface AnnouncementResponseDto {
  id: number;
  orgId: number;
  title: string;
  message: string;
  targetRole?: string;
  projectId?: number;
  projectName?: string;
  createdBy: number;
  createdByName?: string;
  createdAt: string;
}

export interface CreateAnnouncementDto {
  title: string;
  message: string;
  targetRole?: string;
  projectId?: number;
}
