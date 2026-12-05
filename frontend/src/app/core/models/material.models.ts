// src/app/core/models/material.models.ts

export interface MaterialResponseDto {
  id: number;
  orgId: number;
  name: string;
  materialCode?: string;
  category?: string;
  unit: string;
  availableQty: number;
  minStockLevel: number;
  unitPrice: number;
  supplier?: string;
  storageLocation?: string;
  isActive: boolean;
  isLowStock: boolean;
  createdAt: string;
}

export interface CreateMaterialDto {
  name: string;
  materialCode?: string;
  category?: string;
  unit: string;
  availableQty: number;
  minStockLevel: number;
  unitPrice: number;
  supplier?: string;
  storageLocation?: string;
}

export interface UpdateMaterialDto extends CreateMaterialDto {
  isActive: boolean;
}

export interface StockMovementDto {
  materialId: number;
  projectId?: number;
  movementType: 'IN' | 'OUT';
  quantity: number;
  notes?: string;
}

export interface StockMovementResponseDto {
  id: number;
  materialId: number;
  materialName?: string;
  projectId?: number;
  projectName?: string;
  movementType: string;
  quantity: number;
  notes?: string;
  movedBy?: number;
  movedByName?: string;
  createdAt: string;
}

export interface CreateMaterialRequestDto {
  projectId: number;
  materialId: number;
  requestedQty: number;
  reason?: string;
}

export interface UpdateMaterialRequestDto extends CreateMaterialRequestDto {}

export interface ReviewMaterialRequestDto {
  status: 'APPROVED' | 'REJECTED' | 'ISSUED' | 'PARTIALLY_ISSUED';
  issuedQty?: number;
  reviewRemarks?: string;
}

export interface MaterialRequestResponseDto {
  id: number;
  orgId: number;
  projectId: number;
  projectName?: string;
  materialId: number;
  materialName?: string;
  materialCode?: string;
  unit?: string;
  requestedQty: number;
  issuedQty?: number;
  reason?: string;
  status: 'PENDING' | 'APPROVED' | 'REJECTED' | 'PARTIALLY_ISSUED' | 'ISSUED';
  requestedBy: number;
  requestedByName?: string;
  reviewedBy?: number;
  reviewedByName?: string;
  reviewRemarks?: string;
  issuedDate?: string;
  createdAt: string;
}

export interface MaterialFilterDto {
  category?: string;
  isActive?: boolean;
  lowStock?: boolean;
  search?: string;
  page?: number;
  pageSize?: number;
}

export interface MaterialRequestFilterDto {
  projectId?: number;
  status?: string;
  search?: string;
  page?: number;
  pageSize?: number;
}

export type RecordStockMovementDto = StockMovementDto;
