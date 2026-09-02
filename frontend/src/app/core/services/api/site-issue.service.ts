// src/app/core/services/api/site-issue.service.ts
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApiResponse, PagedResponse } from '../../models/common.models';
import { IssueResponseDto, CreateIssueDto, UpdateIssueDto, UpdateIssueStatusDto, IssueFilterDto } from '../../models/site-issue.models';

const BASE = environment.apiUrl;

@Injectable({ providedIn: 'root' })
export class SiteIssueService {
  private http = inject(HttpClient);

  getAll(filter: IssueFilterDto = {}): Observable<PagedResponse<IssueResponseDto>> {
    let params = new HttpParams();
    if (filter.projectId) params = params.set('projectId', filter.projectId.toString());
    if (filter.status) params = params.set('status', filter.status);
    if (filter.priority) params = params.set('priority', filter.priority);
    if (filter.page) params = params.set('page', filter.page.toString());
    if (filter.pageSize) params = params.set('pageSize', filter.pageSize.toString());
    return this.http.get<PagedResponse<IssueResponseDto>>(`${BASE}/siteissues`, { params });
  }

  getById(id: number): Observable<IssueResponseDto> {
    return this.http.get<ApiResponse<IssueResponseDto>>(`${BASE}/siteissues/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  create(dto: CreateIssueDto): Observable<IssueResponseDto> {
    return this.http.post<ApiResponse<IssueResponseDto>>(`${BASE}/siteissues`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  update(id: number, dto: UpdateIssueDto): Observable<string> {
    return this.http.put<ApiResponse<string>>(`${BASE}/siteissues/${id}`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  updateStatus(id: number, dto: UpdateIssueStatusDto): Observable<string> {
    return this.http.patch<ApiResponse<string>>(`${BASE}/siteissues/${id}/status`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  delete(id: number): Observable<string> {
    return this.http.delete<ApiResponse<string>>(`${BASE}/siteissues/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }
}
