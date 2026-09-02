// src/app/core/services/api/payment.service.ts
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApiResponse, PagedResponse } from '../../models/common.models';
import { PaymentResponseDto, CreatePaymentDto, WageSummaryDto, PaymentFilterDto } from '../../models/payment.models';

const BASE = environment.apiUrl;

@Injectable({ providedIn: 'root' })
export class PaymentService {
  private http = inject(HttpClient);

  getAll(filter: PaymentFilterDto = {}): Observable<PagedResponse<PaymentResponseDto>> {
    let params = new HttpParams();
    if (filter.userId) params = params.set('userId', filter.userId.toString());
    if (filter.projectId) params = params.set('projectId', filter.projectId.toString());
    if (filter.paymentType) params = params.set('paymentType', filter.paymentType);
    if (filter.startDate) params = params.set('startDate', filter.startDate);
    if (filter.endDate) params = params.set('endDate', filter.endDate);
    if (filter.page) params = params.set('page', filter.page.toString());
    if (filter.pageSize) params = params.set('pageSize', filter.pageSize.toString());
    return this.http.get<PagedResponse<PaymentResponseDto>>(`${BASE}/payments`, { params });
  }

  create(dto: CreatePaymentDto): Observable<PaymentResponseDto> {
    return this.http.post<ApiResponse<PaymentResponseDto>>(`${BASE}/payments`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  delete(id: number): Observable<string> {
    return this.http.delete<ApiResponse<string>>(`${BASE}/payments/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  getWageSummary(startDate: string, endDate: string, projectId?: number): Observable<WageSummaryDto[]> {
    let params = new HttpParams()
      .set('startDate', startDate)
      .set('endDate', endDate);
    if (projectId) params = params.set('projectId', projectId.toString());
    return this.http.get<ApiResponse<WageSummaryDto[]>>(`${BASE}/payments/wage-summary`, { params }).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  getLabourWageSummary(projectId?: number): Observable<WageSummaryDto[]> {
    const today = new Date().toISOString();
    const startOfMonth = new Date(new Date().getFullYear(), new Date().getMonth(), 1).toISOString();
    return this.getWageSummary(startOfMonth, today, projectId);
  }

  getMyPayments(filter: PaymentFilterDto = {}): Observable<PagedResponse<PaymentResponseDto>> {
    let params = new HttpParams();
    if (filter.page) params = params.set('page', filter.page.toString());
    if (filter.pageSize) params = params.set('pageSize', filter.pageSize.toString());
    return this.http.get<PagedResponse<PaymentResponseDto>>(`${BASE}/payments/my-payments`, { params });
  }
}
