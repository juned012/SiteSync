// src/app/core/services/api/project.service.ts
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApiResponse, PagedResponse } from '../../models/common.models';
import { ProjectResponseDto, CreateProjectDto, UpdateProjectDto, ProjectAssignment, ProjectFilterDto } from '../../models/project.models';

const BASE = environment.apiUrl;

@Injectable({ providedIn: 'root' })
export class ProjectService {
  private http = inject(HttpClient);

  getAll(filter: ProjectFilterDto = {}): Observable<PagedResponse<ProjectResponseDto>> {
    let params = new HttpParams();
    if (filter.status) params = params.set('status', filter.status);
    if (filter.search) params = params.set('search', filter.search);
    if (filter.page) params = params.set('page', filter.page.toString());
    if (filter.pageSize) params = params.set('pageSize', filter.pageSize.toString());
    return this.http.get<PagedResponse<ProjectResponseDto>>(`${BASE}/projects`, { params });
  }

  getById(id: number): Observable<ProjectResponseDto> {
    return this.http.get<ApiResponse<ProjectResponseDto>>(`${BASE}/projects/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  create(dto: CreateProjectDto): Observable<ProjectResponseDto> {
    return this.http.post<ApiResponse<ProjectResponseDto>>(`${BASE}/projects`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  update(id: number, dto: UpdateProjectDto): Observable<string> {
    return this.http.put<ApiResponse<string>>(`${BASE}/projects/${id}`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  delete(id: number): Observable<string> {
    return this.http.delete<ApiResponse<string>>(`${BASE}/projects/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  getTeam(id: number): Observable<ProjectAssignment[]> {
    return this.http.get<ApiResponse<ProjectAssignment[]>>(`${BASE}/projects/${id}/team`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  assignUser(id: number, userId: number): Observable<string> {
    return this.http.post<ApiResponse<string>>(`${BASE}/projects/${id}/team`, { userId }).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  unassignUser(id: number, userId: number): Observable<string> {
    return this.http.delete<ApiResponse<string>>(`${BASE}/projects/${id}/team/${userId}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  getNextCode(): Observable<string> {
    return this.http.get<ApiResponse<string>>(`${BASE}/projects/next-code`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }
}
