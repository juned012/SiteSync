// src/app/core/services/api/audit.service.ts
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApiResponse, PagedResponse } from '../../models/common.models';
import { AuditLogResponseDto, AuditLogFilterDto, AuditLogAnalyticsDto } from '../../models/audit.models';

const BASE = environment.apiUrl;

@Injectable({ providedIn: 'root' })
export class AuditLogService {
  private http = inject(HttpClient);

  getAll(filter: AuditLogFilterDto = {}): Observable<PagedResponse<AuditLogResponseDto>> {
    let params = new HttpParams();
    if (filter.orgId) params = params.set('orgId', filter.orgId.toString());
    if (filter.userId) params = params.set('userId', filter.userId.toString());
    if (filter.role) params = params.set('role', filter.role);
    if (filter.action) params = params.set('action', filter.action);
    if (filter.entity) params = params.set('entity', filter.entity);
    if (filter.status) params = params.set('status', filter.status);
    if (filter.search) params = params.set('search', filter.search);
    if (filter.startDate) params = params.set('startDate', filter.startDate);
    if (filter.endDate) params = params.set('endDate', filter.endDate);
    if (filter.sortBy) params = params.set('sortBy', filter.sortBy);
    if (filter.sortOrder) params = params.set('sortOrder', filter.sortOrder);
    if (filter.page) params = params.set('page', filter.page.toString());
    if (filter.pageSize) params = params.set('pageSize', filter.pageSize.toString());
    return this.http.get<PagedResponse<AuditLogResponseDto>>(`${BASE}/auditlogs`, { params });
  }

  getAnalytics(orgId?: number): Observable<ApiResponse<AuditLogAnalyticsDto>> {
    let params = new HttpParams();
    if (orgId) params = params.set('orgId', orgId.toString());
    return this.http.get<ApiResponse<AuditLogAnalyticsDto>>(`${BASE}/auditlogs/analytics`, { params });
  }
}
