// src/app/core/services/api/daily-report.service.ts
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApiResponse, PagedResponse } from '../../models/common.models';
import { DailyReportResponseDto, CreateDailyReportDto, UpdateDailyReportDto, DailyReportFilterDto } from '../../models/daily-report.models';

const BASE = environment.apiUrl;

@Injectable({ providedIn: 'root' })
export class DailyReportService {
  private http = inject(HttpClient);

  getAll(filter: DailyReportFilterDto = {}): Observable<PagedResponse<DailyReportResponseDto>> {
    let params = new HttpParams();
    if (filter.projectId) params = params.set('projectId', filter.projectId.toString());
    if (filter.startDate) params = params.set('startDate', filter.startDate);
    if (filter.endDate) params = params.set('endDate', filter.endDate);
    if (filter.submittedBy) params = params.set('submittedBy', filter.submittedBy.toString());
    if (filter.page) params = params.set('page', filter.page.toString());
    if (filter.pageSize) params = params.set('pageSize', filter.pageSize.toString());
    return this.http.get<PagedResponse<DailyReportResponseDto>>(`${BASE}/dailyreports`, { params });
  }

  getById(id: number): Observable<DailyReportResponseDto> {
    return this.http.get<ApiResponse<DailyReportResponseDto>>(`${BASE}/dailyreports/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  create(dto: CreateDailyReportDto): Observable<DailyReportResponseDto> {
    return this.http.post<ApiResponse<DailyReportResponseDto>>(`${BASE}/dailyreports`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  update(id: number, dto: UpdateDailyReportDto): Observable<string> {
    return this.http.put<ApiResponse<string>>(`${BASE}/dailyreports/${id}`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  delete(id: number): Observable<string> {
    return this.http.delete<ApiResponse<string>>(`${BASE}/dailyreports/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }
}
