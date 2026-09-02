// src/app/core/services/api/subscription.service.ts
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApiResponse } from '../../models/common.models';
import {
  SubscriptionPlanResponseDto, CreateSubscriptionPlanDto, UpdateSubscriptionPlanDto,
  SubscriptionResponseDto, AssignSubscriptionDto,
} from '../../models/subscription.models';

const BASE = environment.apiUrl;

@Injectable({ providedIn: 'root' })
export class SubscriptionService {
  private http = inject(HttpClient);

  getPlans(includeInactive: boolean = false): Observable<SubscriptionPlanResponseDto[]> {
    const params = new HttpParams().set('includeInactive', includeInactive.toString());
    return this.http.get<ApiResponse<SubscriptionPlanResponseDto[]>>(`${BASE}/subscriptions/plans`, { params }).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  getPlanById(id: number): Observable<SubscriptionPlanResponseDto> {
    return this.http.get<ApiResponse<SubscriptionPlanResponseDto>>(`${BASE}/subscriptions/plans/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  createPlan(dto: CreateSubscriptionPlanDto): Observable<SubscriptionPlanResponseDto> {
    return this.http.post<ApiResponse<SubscriptionPlanResponseDto>>(`${BASE}/subscriptions/plans`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  updatePlan(id: number, dto: UpdateSubscriptionPlanDto): Observable<string> {
    return this.http.put<ApiResponse<string>>(`${BASE}/subscriptions/plans/${id}`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  getAllSubscriptions(): Observable<SubscriptionResponseDto[]> {
    return this.http.get<ApiResponse<SubscriptionResponseDto[]>>(`${BASE}/subscriptions`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  getMySubscription(): Observable<SubscriptionResponseDto> {
    return this.http.get<ApiResponse<SubscriptionResponseDto>>(`${BASE}/subscriptions/mine`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  assignSubscription(dto: AssignSubscriptionDto): Observable<number> {
    return this.http.post<ApiResponse<number>>(`${BASE}/subscriptions/assign`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }
}
