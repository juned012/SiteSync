// src/app/core/services/api/task.service.ts
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApiResponse, PagedResponse } from '../../models/common.models';
import { TaskResponseDto, CreateTaskDto, UpdateTaskDto, UpdateTaskStatusDto, TaskCommentResponseDto, TaskFilterDto } from '../../models/task.models';

const BASE = environment.apiUrl;

@Injectable({ providedIn: 'root' })
export class TaskService {
  private http = inject(HttpClient);

  getAll(filter: TaskFilterDto = {}): Observable<PagedResponse<TaskResponseDto>> {
    let params = new HttpParams();
    if (filter.projectId) params = params.set('projectId', filter.projectId.toString());
    if (filter.assignedTo) params = params.set('assignedTo', filter.assignedTo.toString());
    if (filter.status) params = params.set('status', filter.status);
    if (filter.priority) params = params.set('priority', filter.priority);
    if (filter.search) params = params.set('search', filter.search);
    if (filter.overdue !== undefined) params = params.set('overdue', filter.overdue.toString());
    if (filter.page) params = params.set('page', filter.page.toString());
    if (filter.pageSize) params = params.set('pageSize', filter.pageSize.toString());
    return this.http.get<PagedResponse<TaskResponseDto>>(`${BASE}/tasks`, { params });
  }

  getById(id: number): Observable<TaskResponseDto> {
    return this.http.get<ApiResponse<TaskResponseDto>>(`${BASE}/tasks/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  create(dto: CreateTaskDto): Observable<TaskResponseDto> {
    return this.http.post<ApiResponse<TaskResponseDto>>(`${BASE}/tasks`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  update(id: number, dto: UpdateTaskDto): Observable<string> {
    return this.http.put<ApiResponse<string>>(`${BASE}/tasks/${id}`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  updateStatus(id: number, dto: UpdateTaskStatusDto): Observable<string> {
    return this.http.patch<ApiResponse<string>>(`${BASE}/tasks/${id}/status`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  delete(id: number): Observable<string> {
    return this.http.delete<ApiResponse<string>>(`${BASE}/tasks/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  getComments(id: number): Observable<TaskCommentResponseDto[]> {
    return this.http.get<ApiResponse<TaskCommentResponseDto[]>>(`${BASE}/tasks/${id}/comments`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  addComment(id: number, comment: string): Observable<TaskCommentResponseDto> {
    return this.http.post<ApiResponse<TaskCommentResponseDto>>(`${BASE}/tasks/${id}/comments`, { comment }).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }
}
