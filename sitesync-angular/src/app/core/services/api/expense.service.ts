// src/app/core/services/api/expense.service.ts
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApiResponse, PagedResponse } from '../../models/common.models';
import { ExpenseResponseDto, CreateExpenseDto, UpdateExpenseDto, ExpenseSummaryDto, CategoryExpenseDto, ExpenseFilterDto } from '../../models/expense.models';

const BASE = environment.apiUrl;

@Injectable({ providedIn: 'root' })
export class ExpenseService {
  private http = inject(HttpClient);

  getAll(filter: ExpenseFilterDto = {}): Observable<PagedResponse<ExpenseResponseDto>> {
    let params = new HttpParams();
    if (filter.projectId) params = params.set('projectId', filter.projectId.toString());
    if (filter.category) params = params.set('category', filter.category);
    if (filter.startDate) params = params.set('startDate', filter.startDate);
    if (filter.endDate) params = params.set('endDate', filter.endDate);
    if (filter.search) params = params.set('search', filter.search);
    if (filter.page) params = params.set('page', filter.page.toString());
    if (filter.pageSize) params = params.set('pageSize', filter.pageSize.toString());
    return this.http.get<PagedResponse<ExpenseResponseDto>>(`${BASE}/expenses`, { params });
  }

  getById(id: number): Observable<ExpenseResponseDto> {
    return this.http.get<ApiResponse<ExpenseResponseDto>>(`${BASE}/expenses/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  create(dto: CreateExpenseDto): Observable<ExpenseResponseDto> {
    return this.http.post<ApiResponse<ExpenseResponseDto>>(`${BASE}/expenses`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  update(id: number, dto: UpdateExpenseDto): Observable<string> {
    return this.http.put<ApiResponse<string>>(`${BASE}/expenses/${id}`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  delete(id: number): Observable<string> {
    return this.http.delete<ApiResponse<string>>(`${BASE}/expenses/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  getSummary(projectId?: number): Observable<ExpenseSummaryDto> {
    let params = new HttpParams();
    if (projectId) params = params.set('projectId', projectId.toString());
    return this.http.get<ApiResponse<ExpenseSummaryDto>>(`${BASE}/expenses/summary`, { params }).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  getCategorySummary(projectId?: number): Observable<CategoryExpenseDto[]> {
    return this.getSummary(projectId).pipe(map((s) => s?.byCategory || []));
  }
}
