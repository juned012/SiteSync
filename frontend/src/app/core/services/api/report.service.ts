// src/app/core/services/api/report.service.ts
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApiResponse, PagedResponse } from '../../models/common.models';
import {
  DailyReportResponseDto,
  CreateDailyReportDto,
  UpdateDailyReportDto,
  DailyReportFilterDto,
  ReportSummaryFilterDto,
  ReportSummaryResponseDto,
} from '../../models/report.models';

const BASE = environment.apiUrl;

@Injectable({ providedIn: 'root' })
export class ReportService {
  private http = inject(HttpClient);

  // ── Daily Site Progress Reports ─────────────────────────
  getDailyReports(filter: DailyReportFilterDto = {}): Observable<PagedResponse<DailyReportResponseDto>> {
    let params = new HttpParams();
    if (filter.projectId) params = params.set('projectId', filter.projectId.toString());
    if (filter.startDate) params = params.set('startDate', filter.startDate);
    if (filter.endDate) params = params.set('endDate', filter.endDate);
    if (filter.submittedBy) params = params.set('submittedBy', filter.submittedBy.toString());
    if (filter.search) params = params.set('search', filter.search);
    if (filter.page) params = params.set('page', filter.page.toString());
    if (filter.pageSize) params = params.set('pageSize', filter.pageSize.toString());
    return this.http.get<PagedResponse<DailyReportResponseDto>>(`${BASE}/reports/daily`, { params });
  }

  getDailyReportById(id: number): Observable<DailyReportResponseDto> {
    return this.http.get<ApiResponse<DailyReportResponseDto>>(`${BASE}/reports/daily/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  createDailyReport(dto: CreateDailyReportDto): Observable<DailyReportResponseDto> {
    return this.http.post<ApiResponse<DailyReportResponseDto>>(`${BASE}/reports/daily`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  updateDailyReport(id: number, dto: UpdateDailyReportDto): Observable<DailyReportResponseDto> {
    return this.http.put<ApiResponse<DailyReportResponseDto>>(`${BASE}/reports/daily/${id}`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  deleteDailyReport(id: number): Observable<string> {
    return this.http.delete<ApiResponse<string>>(`${BASE}/reports/daily/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  // ── Analytical Summary Reports ──────────────────────────
  getSummary<T = unknown>(filter: ReportSummaryFilterDto): Observable<ReportSummaryResponseDto<T>> {
    let params = new HttpParams().set('type', filter.type);
    if (filter.projectId) params = params.set('projectId', filter.projectId.toString());
    if (filter.startDate) params = params.set('startDate', filter.startDate);
    if (filter.endDate) params = params.set('endDate', filter.endDate);
    if (filter.search) params = params.set('search', filter.search);
    return this.http.get<ApiResponse<ReportSummaryResponseDto<T>>>(`${BASE}/reports/summary`, { params }).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }
}
