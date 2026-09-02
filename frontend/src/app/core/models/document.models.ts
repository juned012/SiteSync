// src/app/core/models/document.models.ts

export interface DocumentResponseDto {
  id: number;
  orgId: number;
  projectId?: number;
  projectName?: string;
  relatedEntity?: string;
  relatedEntityId?: number;
  fileName: string;
  fileUrl: string;
  fileType?: string;
  fileSizeBytes: number;
  category?: 'DRAWING' | 'CONTRACT' | 'BILL' | 'INVOICE' | 'RECEIPT' | 'PHOTO' | 'REPORT' | 'OTHER';
  uploadedBy: number;
  uploadedByName?: string;
  createdAt: string;
}

export interface DocumentFilterDto {
  projectId?: number;
  category?: string;
  relatedEntity?: string;
  relatedEntityId?: number;
  search?: string;
  page?: number;
  pageSize?: number;
}
