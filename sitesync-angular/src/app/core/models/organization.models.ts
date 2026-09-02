// src/app/core/models/organization.models.ts

export interface OrganizationResponseDto {
  id: number;
  name: string;
  email?: string;
  phone?: string;
  address?: string;
  city?: string;
  state?: string;
  gstNumber?: string;
  logoUrl?: string;
  status: 'ACTIVE' | 'SUSPENDED' | 'INACTIVE';
  createdAt: string;
  userCount: number;
  projectCount: number;
  adminName?: string;
  planName?: string;
  subscriptionStatus?: string;
}

export interface UpdateOrganizationDto {
  name: string;
  email?: string;
  phone?: string;
  address?: string;
  city?: string;
  state?: string;
  gstNumber?: string;
}

export interface OrganizationFilterDto {
  status?: string;
  search?: string;
  page?: number;
  pageSize?: number;
}
