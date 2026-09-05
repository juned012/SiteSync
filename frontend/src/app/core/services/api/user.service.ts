// src/app/core/services/api/user.service.ts
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApiResponse, PagedResponse } from '../../models/common.models';
import { UserResponseDto, CreateUserDto, UpdateUserDto, UserFilterDto, UserProfileUpdateResponseDto } from '../../models/employee.models';

const BASE = environment.apiUrl;

@Injectable({ providedIn: 'root' })
export class UserService {
  private http = inject(HttpClient);

  getAll(filter: UserFilterDto = {}): Observable<PagedResponse<UserResponseDto>> {
    let params = new HttpParams();
    if (filter.orgId) params = params.set('orgId', filter.orgId.toString());
    if (filter.role) params = params.set('role', filter.role);
    if (filter.projectId) params = params.set('projectId', filter.projectId.toString());
    if (filter.isActive !== undefined) params = params.set('isActive', filter.isActive.toString());
    if (filter.search) params = params.set('search', filter.search);
    if (filter.page) params = params.set('page', filter.page.toString());
    if (filter.pageSize) params = params.set('pageSize', filter.pageSize.toString());
    return this.http.get<PagedResponse<UserResponseDto>>(`${BASE}/users`, { params });
  }

  getById(id: number): Observable<UserResponseDto> {
    return this.http.get<ApiResponse<UserResponseDto>>(`${BASE}/users/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  getMyProfile(): Observable<UserResponseDto> {
    return this.http.get<ApiResponse<UserResponseDto>>(`${BASE}/users/me`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  create(dto: CreateUserDto): Observable<UserResponseDto> {
    return this.http.post<ApiResponse<UserResponseDto>>(`${BASE}/users`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  update(id: number, dto: UpdateUserDto): Observable<string> {
    return this.http.put<ApiResponse<string>>(`${BASE}/users/${id}`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  updateMyProfile(dto: UpdateUserDto): Observable<UserProfileUpdateResponseDto> {
    return this.http.put<ApiResponse<UserProfileUpdateResponseDto>>(`${BASE}/users/me`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  toggleStatus(id: number, isActive: boolean): Observable<string> {
    const params = new HttpParams().set('isActive', isActive.toString());
    return this.http.patch<ApiResponse<string>>(`${BASE}/users/${id}/status`, {}, { params }).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  delete(id: number): Observable<string> {
    return this.http.delete<ApiResponse<string>>(`${BASE}/users/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }
}

// Alias for workforce terminology
export { UserService as EmployeeService };
