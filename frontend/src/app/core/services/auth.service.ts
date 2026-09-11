// src/app/core/services/auth.service.ts
import { Injectable, inject, signal, computed } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { tap, Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  AuthUser,
  LoginRequest,
  LoginResponse,
  RegisterContractorDto,
  ChangePasswordDto,
  AdminResetPasswordDto,
  UserRole,
} from '../models/auth.models';
import { ApiResponse } from '../models/common.models';

const STORAGE_KEY = 'ss_auth_user';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private http = inject(HttpClient);
  private router = inject(Router);

  // ── Signals ───────────────────────────────────────────
  private _user = signal<AuthUser | null>(this.loadFromStorage());

  readonly user = this._user.asReadonly();
  readonly isLoggedIn = computed(() => !!this._user());
  readonly role = computed(() => this._user()?.role ?? null);
  readonly fullName = computed(() => this._user()?.fullName ?? '');
  readonly username = computed(() => this._user()?.username ?? '');
  readonly token = computed(() => this._user()?.token ?? '');
  readonly userId = computed(() => this._user()?.userId ?? 0);
  readonly orgId = computed(() => this._user()?.orgId ?? null);
  readonly mustChangePassword = computed(() => this._user()?.mustChangePassword ?? false);

  // ── Login ─────────────────────────────────────────────
  login(req: LoginRequest): Observable<ApiResponse<LoginResponse>> {
    return this.http
      .post<ApiResponse<LoginResponse>>(`${environment.apiUrl}/auth/login`, req)
      .pipe(
        tap(res => {
          if (res.success && res.data) {
            const user: AuthUser = {
              userId: res.data.userId,
              orgId: res.data.orgId,
              username: res.data.username,
              fullName: res.data.fullName,
              role: res.data.role,
              token: res.data.token,
              mustChangePassword: res.data.mustChangePassword,
              expires: res.data.expires,
            };
            this._user.set(user);
            localStorage.removeItem('ss_sub_cache');
            localStorage.setItem(STORAGE_KEY, JSON.stringify(user));
            this.redirectByRole(user.role);
          }
        })
      );
  }

  // ── Register Contractor (Org + Admin + Trial) ────────
  registerContractor(dto: RegisterContractorDto): Observable<ApiResponse<LoginResponse>> {
    return this.http
      .post<ApiResponse<LoginResponse>>(`${environment.apiUrl}/auth/register`, dto)
      .pipe(
        tap(res => {
          if (res.success && res.data) {
            const user: AuthUser = {
              userId: res.data.userId,
              orgId: res.data.orgId,
              username: res.data.username,
              fullName: res.data.fullName,
              role: res.data.role,
              token: res.data.token,
              mustChangePassword: res.data.mustChangePassword,
              expires: res.data.expires,
            };
            this._user.set(user);
            localStorage.removeItem('ss_sub_cache');
            localStorage.setItem(STORAGE_KEY, JSON.stringify(user));
            this.router.navigate(['/onboarding'], { replaceUrl: true });
          }
        })
      );
  }

  // ── Change Password ───────────────────────────────────
  changePassword(dto: ChangePasswordDto): Observable<ApiResponse<string>> {
    return this.http
      .post<ApiResponse<string>>(`${environment.apiUrl}/auth/change-password`, dto)
      .pipe(
        tap(res => {
          if (res.success) {
            const current = this._user();
            if (current) {
              const updated = { ...current, mustChangePassword: false };
              this._user.set(updated);
              localStorage.setItem(STORAGE_KEY, JSON.stringify(updated));
            }
          }
        })
      );
  }

  // ── Admin Reset Password ──────────────────────────────
  adminResetPassword(targetUserId: number, dto: AdminResetPasswordDto): Observable<ApiResponse<string>> {
    return this.http.post<ApiResponse<string>>(
      `${environment.apiUrl}/users/${targetUserId}/reset-password`,
      dto
    );
  }

  // ── Update Current User Info In-Memory ────────────────
  updateCurrentUser(partial: Partial<AuthUser>): void {
    const current = this._user();
    if (current) {
      const updated = { ...current, ...partial };
      this._user.set(updated);
      localStorage.setItem(STORAGE_KEY, JSON.stringify(updated));
    }
  }

  // ── Logout ────────────────────────────────────────────
  logout(): void {
    const token = this.token();
    if (token) {
      // Notify backend to record LOGOUT audit log
      this.http.post<ApiResponse<string>>(`${environment.apiUrl}/auth/logout`, {}).subscribe({
        next: () => {},
        error: () => {},
      });
    }
    this._user.set(null);
    localStorage.removeItem(STORAGE_KEY);
    localStorage.removeItem('ss_sub_cache');
    this.router.navigate(['/login'], { replaceUrl: true });
  }

  // ── Role Helpers ──────────────────────────────────────
  isSuperAdmin(): boolean { return this.role() === 'SUPER_ADMIN'; }
  isCompanyOwner(): boolean { const r = this.role(); return r === 'COMPANY_OWNER' || r === 'ADMIN'; }
  isAdmin(): boolean { return this.isCompanyOwner(); }
  isManager(): boolean { return this.role() === 'MANAGER'; }
  isSupervisor(): boolean { return this.role() === 'SUPERVISOR'; }
  isLabour(): boolean { return this.role() === 'LABOUR'; }

  isCompanyOwnerOrAbove(): boolean {
    const r = this.role();
    return r === 'SUPER_ADMIN' || r === 'COMPANY_OWNER' || r === 'ADMIN';
  }

  isManagerOrAbove(): boolean {
    const r = this.role();
    return r === 'SUPER_ADMIN' || r === 'COMPANY_OWNER' || r === 'ADMIN' || r === 'MANAGER';
  }

  isSupervisorOrAbove(): boolean {
    const r = this.role();
    return r === 'SUPER_ADMIN' || r === 'COMPANY_OWNER' || r === 'ADMIN' || r === 'MANAGER' || r === 'SUPERVISOR';
  }

  // ── Automated Navigation Redirection ──────────────────
  redirectByRole(role: UserRole): void {
    switch (role) {
      case 'SUPER_ADMIN':
        this.router.navigate(['/super-admin'], { replaceUrl: true });
        break;
      case 'COMPANY_OWNER':
      case 'ADMIN':
      case 'MANAGER':
      case 'SUPERVISOR':
      case 'LABOUR':
      default:
        this.router.navigate(['/'], { replaceUrl: true });
        break;
    }
  }

  // ── Restore from localStorage ─────────────────────────
  private loadFromStorage(): AuthUser | null {
    try {
      const raw = localStorage.getItem(STORAGE_KEY);
      if (!raw) return null;
      const user: AuthUser = JSON.parse(raw);
      if (new Date(user.expires) <= new Date()) {
        localStorage.removeItem(STORAGE_KEY);
        return null;
      }
      return user;
    } catch {
      return null;
    }
  }
}