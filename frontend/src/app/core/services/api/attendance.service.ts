// src/app/core/services/api/attendance.service.ts
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApiResponse, PagedResponse } from '../../models/common.models';
import { AttendanceResponseDto, MarkAttendanceDto, BulkAttendanceDto, AttendanceSummaryDto, AttendanceFilterDto } from '../../models/attendance.models';

const BASE = environment.apiUrl;

@Injectable({ providedIn: 'root' })
export class AttendanceService {
  private http = inject(HttpClient);

  getAll(filter: AttendanceFilterDto = {}): Observable<PagedResponse<AttendanceResponseDto>> {
    let params = new HttpParams();
    if (filter.userId) params = params.set('userId', filter.userId.toString());
    if (filter.projectId) params = params.set('projectId', filter.projectId.toString());
    if (filter.startDate) params = params.set('startDate', filter.startDate);
    if (filter.endDate) params = params.set('endDate', filter.endDate);
    if (filter.status) params = params.set('status', filter.status);
    if (filter.page) params = params.set('page', filter.page.toString());
    if (filter.pageSize) params = params.set('pageSize', filter.pageSize.toString());
    return this.http.get<PagedResponse<AttendanceResponseDto>>(`${BASE}/attendance`, { params });
  }

  mark(dto: MarkAttendanceDto): Observable<string> {
    return this.http.post<ApiResponse<string>>(`${BASE}/attendance`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  bulkMark(dto: BulkAttendanceDto): Observable<number> {
    return this.http.post<ApiResponse<number>>(`${BASE}/attendance/bulk`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  getSummary(userId: number, startDate: string, endDate: string): Observable<AttendanceSummaryDto> {
    const params = new HttpParams()
      .set('startDate', startDate)
      .set('endDate', endDate);
    return this.http.get<ApiResponse<AttendanceSummaryDto>>(`${BASE}/attendance/summary/${userId}`, { params }).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  getMySummary(): Observable<AttendanceSummaryDto> {
    return this.http.get<ApiResponse<AttendanceSummaryDto>>(`${BASE}/attendance/my-summary`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }
}
