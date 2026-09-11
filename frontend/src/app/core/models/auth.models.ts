// src/app/core/models/auth.models.ts

export type UserRole = 'SUPER_ADMIN' | 'COMPANY_OWNER' | 'ADMIN' | 'MANAGER' | 'SUPERVISOR' | 'LABOUR';

export interface LoginRequest {
  username: string;
  password: string;
}

export interface LoginResponse {
  token: string;
  userId: number;
  orgId: number | null;
  username: string;
  role: UserRole;
  fullName: string;
  mustChangePassword: boolean;
  expires: string;
}

export interface AuthUser {
  userId: number;
  orgId: number | null;
  username: string;
  fullName: string;
  role: UserRole;
  token: string;
  mustChangePassword?: boolean;
  expires: string;
}

export interface RegisterContractorDto {
  fullName: string;
  email: string;
  phone: string;
  password: string;
  companyName: string;
  businessAddress?: string;
  city?: string;
  state?: string;
  gstNumber?: string;
}

export interface ChangePasswordDto {
  currentPassword: string;
  newPassword: string;
}

export interface AdminResetPasswordDto {
  newPassword: string;
  forceChangeOnLogin: boolean;
}
