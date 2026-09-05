// src/app/core/models/employee.models.ts
import { UserRole } from './auth.models';

export interface UserResponseDto {
  id: number;
  orgId?: number;
  orgName?: string;
  username: string;
  email?: string;
  phone?: string;
  fullName: string;
  role: UserRole;
  employeeId?: string;
  address?: string;
  city?: string;
  state?: string;
  skill?: string;
  dailyWage: number;
  joiningDate?: string;
  profileImageUrl?: string;
  emergencyContact?: string;
  isActive: boolean;
  lastLoginAt?: string;
  createdAt: string;
  assignedProjects?: string[];
  assignedProjectIds?: number[];
  attendanceDaysThisMonth?: number;
  totalPaymentsThisMonth?: number;
}

export interface CreateUserDto {
  fullName: string;
  username: string;
  email?: string;
  phone?: string;
  password: string;
  role: string;
  skill?: string;
  dailyWage: number;
  address?: string;
  city?: string;
  state?: string;
  emergencyContact?: string;
  joiningDate?: string;
  projectId?: number;
  assignedProjectIds?: number[];
}

export interface UpdateUserDto {
  fullName: string;
  username?: string;
  email?: string;
  phone?: string;
  role?: string;
  skill?: string;
  dailyWage: number;
  address?: string;
  city?: string;
  state?: string;
  emergencyContact?: string;
  isActive: boolean;
  assignedProjectIds?: number[];
}

export interface UserProfileUpdateResponseDto {
  token: string;
  user: UserResponseDto;
}

export interface UserFilterDto {
  orgId?: number;
  role?: string;
  projectId?: number;
  isActive?: boolean;
  search?: string;
  page?: number;
  pageSize?: number;
}
