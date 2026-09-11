// src/app/core/services/api/subscription.service.ts
import { Injectable, inject, signal, computed } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map, tap, of, catchError, finalize, shareReplay } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApiResponse } from '../../models/common.models';
import {
  SubscriptionPlanResponseDto,
  CreateSubscriptionPlanDto,
  UpdateSubscriptionPlanDto,
  SubscriptionResponseDto,
  AssignSubscriptionDto,
  SubscribePlanDto,
  ScheduleDowngradeDto,
  AdminChangeSubscriptionDto,
  AdminSuspendDto,
  AdminReactivateDto,
  SubscriptionUsageDto,
  BillingInvoiceDto,
  PlatformAnalyticsDto,
  SubscriptionDetailDto,
  SubscriptionFeatureDto,
  CreateSubscriptionFeatureDto,
  UpdateSubscriptionFeatureDto,
  CreateCheckoutSessionDto,
  CheckoutSessionResponseDto,
  VerifyPaymentDto,
  SubscriptionPaymentDto,
  SyncPlanRazorpayDto,
} from '../../models/subscription.models';
import { AuthService } from '../auth.service';

const BASE = environment.apiUrl;
const SUB_CACHE_KEY = 'ss_sub_cache';

@Injectable({ providedIn: 'root' })
export class SubscriptionService {
  private http = inject(HttpClient);
  private auth = inject(AuthService);

  // Helper to load cached usage from localStorage
  private loadCachedUsage(): SubscriptionUsageDto | null {
    try {
      const raw = localStorage.getItem(SUB_CACHE_KEY);
      if (!raw) return null;
      const parsed = JSON.parse(raw) as SubscriptionUsageDto;
      // Guard against stale cross-organization cached data
      const currentOrgId = this.auth.orgId();
      if (currentOrgId && parsed.orgId && parsed.orgId !== currentOrgId) {
        localStorage.removeItem(SUB_CACHE_KEY);
        return null;
      }
      return parsed;
    } catch {
      return null;
    }
  }

  private cacheUsage(usage: SubscriptionUsageDto | null): void {
    try {
      if (usage) {
        localStorage.setItem(SUB_CACHE_KEY, JSON.stringify(usage));
      } else {
        localStorage.removeItem(SUB_CACHE_KEY);
      }
    } catch {}
  }

  // ── Centralized Feature Access State ─────────────────────────
  private readonly _subUsage = signal<SubscriptionUsageDto | null>(this.loadCachedUsage());
  readonly subUsage = this._subUsage.asReadonly();

  readonly isSubscriptionLoading = signal<boolean>(false);
  readonly isSubscriptionLoaded = signal<boolean>(!!this.loadCachedUsage());

  readonly activeFeatures = computed<string[]>(() => {
    const usage = this._subUsage();
    if (!usage) return [];
    if (usage.planName?.toUpperCase() === 'ENTERPRISE') {
      return ['projects', 'tasks', 'attendance', 'reports', 'materials', 'documents', 'issues', 'expenses', 'payments', 'analytics', 'audit'];
    }
    return this.parseFeatures(usage.features);
  });

  // ── Plans ───────────────────────────────────────────────────────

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

  deletePlan(id: number): Observable<string> {
    return this.http.delete<ApiResponse<string>>(`${BASE}/subscriptions/plans/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  togglePlanPublish(id: number): Observable<boolean> {
    return this.http.patch<ApiResponse<boolean>>(`${BASE}/subscriptions/plans/${id}/toggle-publish`, {}).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  // ── Platform Features Registry (Super Admin) ─────────────────

  getFeatures(): Observable<SubscriptionFeatureDto[]> {
    return this.http.get<ApiResponse<SubscriptionFeatureDto[]>>(`${BASE}/subscriptions/features`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  getFeatureById(id: number): Observable<SubscriptionFeatureDto> {
    return this.http.get<ApiResponse<SubscriptionFeatureDto>>(`${BASE}/subscriptions/features/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  createFeature(dto: CreateSubscriptionFeatureDto): Observable<SubscriptionFeatureDto> {
    return this.http.post<ApiResponse<SubscriptionFeatureDto>>(`${BASE}/subscriptions/features`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  updateFeature(id: number, dto: UpdateSubscriptionFeatureDto): Observable<string> {
    return this.http.put<ApiResponse<string>>(`${BASE}/subscriptions/features/${id}`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  deleteFeature(id: number): Observable<string> {
    return this.http.delete<ApiResponse<string>>(`${BASE}/subscriptions/features/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  // ── Contractor Admin Endpoints (Tenant-scoped) ───────────────────

  getMySubscription(): Observable<SubscriptionResponseDto> {
    return this.http.get<ApiResponse<SubscriptionResponseDto>>(`${BASE}/subscriptions/mine`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  private usageInFlight$: Observable<SubscriptionUsageDto> | null = null;

  getMyUsage(force = false): Observable<SubscriptionUsageDto> {
    if (!force && this.usageInFlight$) {
      return this.usageInFlight$;
    }

    this.isSubscriptionLoading.set(true);
    const obs$ = this.http.get<ApiResponse<SubscriptionUsageDto>>(`${BASE}/subscriptions/mine/usage`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res)),
      tap((usage: SubscriptionUsageDto) => {
        if (usage) {
          this._subUsage.set(usage);
          this.cacheUsage(usage);
        }
        this.isSubscriptionLoading.set(false);
        this.isSubscriptionLoaded.set(true);
      }),
      catchError((err) => {
        this.isSubscriptionLoading.set(false);
        this.isSubscriptionLoaded.set(true);
        throw err;
      }),
      finalize(() => {
        this.usageInFlight$ = null;
      }),
      shareReplay(1)
    );

    this.usageInFlight$ = obs$;
    return obs$;
  }

  getMyBillingHistory(): Observable<BillingInvoiceDto[]> {
    return this.http.get<ApiResponse<BillingInvoiceDto[]>>(`${BASE}/subscriptions/mine/history`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  getMySubscriptionHistory(): Observable<SubscriptionResponseDto[]> {
    return this.http.get<ApiResponse<SubscriptionResponseDto[]>>(`${BASE}/subscriptions/mine/subscription-history`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  subscribeToPlan(dto: SubscribePlanDto): Observable<SubscriptionResponseDto> {
    return this.http.post<ApiResponse<SubscriptionResponseDto>>(`${BASE}/subscriptions/mine/subscribe`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res)),
      tap(() => {
        // Automatically refresh usage and active features on subscription upgrade/change
        this.getMyUsage().subscribe({ error: () => {} });
      })
    );
  }

  scheduleDowngrade(dto: ScheduleDowngradeDto): Observable<SubscriptionResponseDto> {
    return this.http.post<ApiResponse<SubscriptionResponseDto>>(`${BASE}/subscriptions/mine/schedule-downgrade`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res)),
      tap(() => {
        this.getMyUsage().subscribe({ error: () => {} });
      })
    );
  }

  cancelScheduledDowngrade(): Observable<SubscriptionResponseDto> {
    return this.http.post<ApiResponse<SubscriptionResponseDto>>(`${BASE}/subscriptions/mine/cancel-downgrade`, {}).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res)),
      tap(() => {
        this.getMyUsage().subscribe({ error: () => {} });
      })
    );
  }

  clearSubscriptionCache(): void {
    this._subUsage.set(null);
    this.cacheUsage(null);
    this.isSubscriptionLoaded.set(false);
    this.isSubscriptionLoading.set(false);
  }

  // ── Super Admin Endpoints ───────────────────────────────────────

  getAllSubscriptions(): Observable<SubscriptionResponseDto[]> {
    return this.http.get<ApiResponse<SubscriptionResponseDto[]>>(`${BASE}/subscriptions`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  getPlatformAnalytics(): Observable<PlatformAnalyticsDto> {
    return this.http.get<ApiResponse<PlatformAnalyticsDto>>(`${BASE}/subscriptions/analytics`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  getAllSubscriptionsWithDetails(search?: string, status?: string): Observable<SubscriptionDetailDto[]> {
    let params = new HttpParams();
    if (search) params = params.set('search', search);
    if (status) params = params.set('status', status);

    return this.http.get<ApiResponse<SubscriptionDetailDto[]>>(`${BASE}/subscriptions/all-details`, { params }).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  getOrgSubscriptionHistory(orgId: number): Observable<SubscriptionResponseDto[]> {
    return this.http.get<ApiResponse<SubscriptionResponseDto[]>>(`${BASE}/subscriptions/org/${orgId}/history`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  getOrgBillingHistory(orgId: number): Observable<BillingInvoiceDto[]> {
    return this.http.get<ApiResponse<BillingInvoiceDto[]>>(`${BASE}/subscriptions/org/${orgId}/billing`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  getOrgUsage(orgId: number): Observable<SubscriptionUsageDto> {
    return this.http.get<ApiResponse<SubscriptionUsageDto>>(`${BASE}/subscriptions/org/${orgId}/usage`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  assignSubscription(dto: AssignSubscriptionDto): Observable<number> {
    return this.http.post<ApiResponse<number>>(`${BASE}/subscriptions/assign`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  adminChangeSubscription(dto: AdminChangeSubscriptionDto): Observable<SubscriptionResponseDto> {
    return this.http.post<ApiResponse<SubscriptionResponseDto>>(`${BASE}/subscriptions/admin/change`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  adminSuspend(dto: AdminSuspendDto): Observable<string> {
    return this.http.post<ApiResponse<string>>(`${BASE}/subscriptions/admin/suspend`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  adminReactivate(dto: AdminReactivateDto): Observable<SubscriptionResponseDto> {
    return this.http.post<ApiResponse<SubscriptionResponseDto>>(`${BASE}/subscriptions/admin/reactivate`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  // ── Two-Level Feature Authorization Helpers ───────────────────

  parseFeatures(featuresJson?: string): string[] {
    if (!featuresJson) return [];
    try {
      const parsed = typeof featuresJson === 'string' ? JSON.parse(featuresJson) : featuresJson;
      return Array.isArray(parsed) ? parsed.map((f: string) => f.toLowerCase().trim()) : [];
    } catch {
      return [];
    }
  }

  /**
   * Evaluates whether the user's organization has access to the specified feature.
   * Super Admins always have access to all features platform-wide.
   */
  hasFeature(featureKey: string): boolean {
    if (!featureKey) return true;
    if (this.auth.isSuperAdmin()) return true;

    const usage = this._subUsage();
    if (!usage) {
      // If subscription has not finished loading yet, do not falsely report locked
      if (!this.isSubscriptionLoaded()) return true;
      return false;
    }

    if (usage.status === 'SUSPENDED' || usage.status === 'NONE') return false;
    if (usage.planName?.toUpperCase() === 'ENTERPRISE') return true;

    const features = this.parseFeatures(usage.features);
    return features.includes(featureKey.toLowerCase().trim());
  }

  /**
   * Ensures the current organization's subscription usage/features are loaded from backend.
   */
  ensureFeaturesLoaded(): Observable<boolean> {
    if (this.auth.isSuperAdmin()) return of(true);
    if (this._subUsage() && this.isSubscriptionLoaded()) return of(true);

    return this.getMyUsage().pipe(
      map(() => true),
      catchError(() => of(false))
    );
  }

  // ── Razorpay Integration ──────────────────────────────────────

  loadRazorpayScript(): Promise<boolean> {
    return new Promise((resolve) => {
      if (typeof window !== 'undefined' && (window as any).Razorpay) {
        resolve(true);
        return;
      }
      const script = document.createElement('script');
      script.src = 'https://checkout.razorpay.com/v1/checkout.js';
      script.async = true;
      script.onload = () => resolve(true);
      script.onerror = () => resolve(false);
      document.body.appendChild(script);
    });
  }

  createCheckoutSession(dto: CreateCheckoutSessionDto): Observable<CheckoutSessionResponseDto> {
    return this.http.post<ApiResponse<CheckoutSessionResponseDto>>(`${BASE}/subscriptions/checkout`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  verifyPayment(dto: VerifyPaymentDto): Observable<SubscriptionResponseDto> {
    return this.http.post<ApiResponse<SubscriptionResponseDto>>(`${BASE}/subscriptions/verify-payment`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res)),
      tap(() => {
        // Automatically refresh usage and active features on successful payment verification
        this.getMyUsage(true).subscribe({ error: () => {} });
      })
    );
  }

  getMyPayments(): Observable<SubscriptionPaymentDto[]> {
    return this.http.get<ApiResponse<SubscriptionPaymentDto[]>>(`${BASE}/subscriptions/payments/mine`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  getAllPayments(): Observable<SubscriptionPaymentDto[]> {
    return this.http.get<ApiResponse<SubscriptionPaymentDto[]>>(`${BASE}/subscriptions/payments/all`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  syncPlanRazorpay(planId: number): Observable<SyncPlanRazorpayDto> {
    return this.http.post<ApiResponse<SyncPlanRazorpayDto>>(`${BASE}/subscriptions/plans/${planId}/sync-razorpay`, {}).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }
}
