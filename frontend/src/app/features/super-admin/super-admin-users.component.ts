// src/app/features/super-admin/super-admin-users.component.ts
import {
  Component,
  OnInit,
  inject,
  signal,
  ChangeDetectionStrategy,
} from "@angular/core";
import { CommonModule } from "@angular/common";
import { ReactiveFormsModule, FormBuilder, Validators } from "@angular/forms";
import { UserService } from "../../core/services/api.services";
import { AuthService } from "../../core/services/auth.service";
import { ToastService } from "../../shared/components/ui.components";
import { ConfirmService } from "../../shared/components/confirm-modal.component";
import { UserResponseDto } from "../../core/models/domain.models";
import {
  AvatarComponent,
  BadgeComponent,
  ModalComponent,
  EmptyStateComponent,
  SkeletonComponent,
} from "../../shared/components/ui.components";
import { SsDatePipe } from "../../shared/pipes/format.pipe";
import { strongPasswordValidator, generateSecurePassword as createSecurePwd } from "../../core/utils/password.validator";

@Component({
  selector: "ss-super-admin-users",
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    AvatarComponent,
    BadgeComponent,
    ModalComponent,
    EmptyStateComponent,
    SkeletonComponent,
    SsDatePipe,
  ],
  template: `
    <div class="users-page animate-page">
      <!-- Header Controls -->
      <div class="page-actions-header">
        <div class="header-filters-left">
          <div class="input-icon-wrapper search-box">
            <span class="material-symbols-outlined input-icon">search</span>
            <input
              type="text"
              class="form-control"
              placeholder="Search users, email, role..."
              [value]="searchTerm()"
              (input)="onSearch($any($event.target).value)"
            />
            @if (searchTerm()) {
              <button class="btn-clear-search" (click)="onSearch('')" title="Clear search">
                <span class="material-symbols-outlined">cancel</span>
              </button>
            }
          </div>

          <div class="filter-pills-row">
            <button class="filter-pill" [class.active]="selectedRole() === ''" (click)="onFilterRole('')">All Roles</button>
            <button class="filter-pill" [class.active]="selectedRole() === 'COMPANY_OWNER' || selectedRole() === 'ADMIN'" (click)="onFilterRole('COMPANY_OWNER')">Company Owners</button>
            <button class="filter-pill" [class.active]="selectedRole() === 'MANAGER'" (click)="onFilterRole('MANAGER')">Managers</button>
            <button class="filter-pill" [class.active]="selectedRole() === 'SUPERVISOR'" (click)="onFilterRole('SUPERVISOR')">Supervisors</button>
            <button class="filter-pill" [class.active]="selectedRole() === 'LABOUR'" (click)="onFilterRole('LABOUR')">Laborers</button>
          </div>
        </div>
      </div>

      <!-- Error State -->
      @if (error()) {
        <div class="alert alert-danger d-flex align-center gap-2">
          <span class="material-symbols-outlined">error</span>
          <span>{{ error() }}</span>
        </div>
      }

      <!-- Loading State -->
      @if (loading()) {
        <div class="table-responsive">
          <div class="p-4">
            <ss-skeleton height="24px" width="100%" class="mb-3"></ss-skeleton>
            <ss-skeleton height="24px" width="100%" class="mb-3"></ss-skeleton>
          </div>
        </div>
      }

      <!-- Empty State -->
      @if (!loading() && users().length === 0) {
        <ss-empty icon="group" title="No platform users found" subtitle="No users matched your search criteria."></ss-empty>
      }

      <!-- Platform Users Table -->
      @if (!loading() && users().length > 0) {
        <div class="table-responsive">
          <table class="ss-table">
            <thead>
              <tr>
                <th>User</th>
                <th>Role</th>
                <th>Organization</th>
                <th>Contact</th>
                <th>Joined Date</th>
                <th>Status</th>
                <th style="text-align: right">Actions</th>
              </tr>
            </thead>
            <tbody>
              @for (u of users(); track u.id) {
                <tr>
                  <td>
                    <div class="d-flex align-center gap-2">
                      <ss-avatar [name]="u.fullName" [size]="32"></ss-avatar>
                      <div class="d-flex flex-column">
                        <span class="fw-700">{{ u.fullName }}</span>
                        <span class="text-xs text-muted font-mono">&#64;{{ u.username }}</span>
                      </div>
                    </div>
                  </td>
                  <td><ss-badge [status]="u.role === 'SUPER_ADMIN' ? 'CRITICAL' : (u.role === 'COMPANY_OWNER' || u.role === 'ADMIN') ? 'HIGH' : 'PLANNED'" [label]="u.role === 'COMPANY_OWNER' ? 'Company Owner' : (u.role === 'ADMIN' ? 'Company Owner' : u.role)"></ss-badge></td>
                  <td><span class="badge badge-neutral">{{ u.orgName || (u.orgId ? ('Org #' + u.orgId) : 'Global Admin') }}</span></td>
                  <td>
                    <div class="d-flex flex-column">
                      <span>{{ u.phone || '—' }}</span>
                      <span class="text-xs text-muted">{{ u.email || '—' }}</span>
                    </div>
                  </td>
                  <td class="text-xs text-muted">{{ u.createdAt | ssDate:'short' }}</td>
                  <td>
                    <span class="badge" [class.badge-success]="u.isActive" [class.badge-danger]="!u.isActive">
                      <span class="badge-dot"></span>
                      {{ u.isActive ? 'Active' : 'Inactive' }}
                    </span>
                  </td>
                  <td style="text-align: right">
                    <div class="d-flex justify-end gap-1">
                      <button class="btn btn-secondary btn-sm" (click)="openResetPwModal(u)" title="Reset Password">
                        <span>Reset Password</span>
                      </button>
                      <button class="btn btn-sm" [ngClass]="u.isActive ? 'btn-danger' : 'btn-primary'" (click)="toggleUserStatus(u)">
                        {{ u.isActive ? 'Deactivate' : 'Activate' }}
                      </button>
                    </div>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }

      <!-- Reset Password Modal -->
      <ss-modal [open]="resetPwModalOpen()" [title]="'Admin Reset Password for ' + (selectedUser()?.fullName || '')" size="md" (closed)="resetPwModalOpen.set(false)">
        <form [formGroup]="resetPwForm" (ngSubmit)="submitResetPw()">
          <div class="form-group">
            <label>New Password (Auto-Generated) *</label>
            <div class="input-with-action">
              <input [type]="showResetPassword() ? 'text' : 'password'" class="form-control font-mono cursor-default" formControlName="newPassword" readonly placeholder="Generating password..." />
              <div class="input-action-buttons">
                <button
                  type="button"
                  class="btn-input-action"
                  (click)="showResetPassword.set(!showResetPassword())"
                  [title]="showResetPassword() ? 'Hide password' : 'Show password'"
                >
                  <span class="material-symbols-outlined">{{ showResetPassword() ? 'visibility_off' : 'visibility' }}</span>
                </button>
                <button
                  type="button"
                  class="btn-input-action"
                  (click)="copyToClipboard(resetPwForm.value.newPassword, 'Reset password')"
                  title="Copy password to clipboard"
                >
                  <span class="material-symbols-outlined">content_copy</span>
                </button>
                <button
                  type="button"
                  class="btn-input-action"
                  (click)="generateResetPassword()"
                  title="Generate new secure password"
                >
                  <span class="material-symbols-outlined">refresh</span>
                </button>
              </div>
            </div>
          </div>

          <div class="form-group">
            <label class="d-flex align-center gap-2 cursor-pointer">
              <input type="checkbox" formControlName="forceChangeOnLogin" />
              <span>Force user to change password on login</span>
            </label>
          </div>

          <div class="modal-actions-clean mt-6">
            <button type="button" class="btn btn-secondary" (click)="resetPwModalOpen.set(false)">Cancel</button>
            <button type="submit" class="btn btn-primary" [disabled]="resetPwForm.invalid || actionLoading()">
              @if (actionLoading()) {
                <span class="material-symbols-outlined spin-icon">progress_activity</span>
                <span>Resetting...</span>
              } @else {
                <span>Reset Password</span>
              }
            </button>
          </div>
        </form>
      </ss-modal>
    </div>
  `,
  styles: [`
    .users-page { display: flex; flex-direction: column; gap: 20px; }
    .page-actions-header { display: flex; align-items: center; justify-content: space-between; gap: 16px; flex-wrap: wrap; }
    .header-filters-left { display: flex; align-items: center; gap: 10px; flex-wrap: wrap; flex: 1; }
    .search-box { width: 280px; position: relative; }
    .filter-pills-row { display: flex; align-items: center; gap: 6px; flex-wrap: wrap; }
    .filter-pill {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      padding: 0 12px;
      height: 30px;
      border-radius: var(--r-full);
      font-size: 12px;
      font-weight: 500;
      line-height: 1;
      background: var(--surface);
      border: 1px solid var(--border);
      color: var(--text-secondary);
      cursor: pointer;
      transition: all 0.14s ease;
      white-space: nowrap;
      flex-shrink: 0;
      user-select: none;

      &:hover {
        background: var(--surface-hover);
        color: var(--text-primary);
        border-color: var(--border-strong);
      }
      &.active {
        background: var(--primary);
        border-color: var(--primary-border);
        color: var(--primary-text);
        font-weight: 600;
        box-shadow: var(--shadow-xs);
      }
    }
    .table-responsive { width: 100%; overflow-x: auto; -webkit-overflow-scrolling: touch; }
    .ss-table { min-width: 760px; }
    .text-xs { font-size: 11px; }
    .justify-end { justify-content: flex-end; }
    .cursor-pointer { cursor: pointer; }

    @media (max-width: 640px) {
      .header-filters-left { flex-direction: column; align-items: stretch; width: 100%; }
      .search-box { width: 100%; }
      .filter-pills-row { overflow-x: auto; flex-wrap: nowrap; width: 100%; padding-bottom: 4px; }
    }
  `]
})
export class SuperAdminUsersComponent implements OnInit {
  private userSvc = inject(UserService);
  private auth = inject(AuthService);
  private toast = inject(ToastService);
  private confirm = inject(ConfirmService);
  private fb = inject(FormBuilder);

  users = signal<UserResponseDto[]>([]);
  loading = signal(true);
  error = signal("");
  totalCount = signal(0);
  activeCount = signal(0);

  searchTerm = signal("");
  selectedRole = signal("");
  selectedStatus = signal("");
  currentPage = signal(1);
  pageSize = signal(15);

  resetPwModalOpen = signal(false);
  actionLoading = signal(false);
  selectedUser = signal<UserResponseDto | null>(null);
  showResetPassword = signal(true);

  resetPwForm = this.fb.group({
    newPassword: ["", [Validators.required, Validators.minLength(8), strongPasswordValidator()]],
    forceChangeOnLogin: [true],
  });

  generateSecurePassword(prefix = "Pass"): string {
    return createSecurePwd(prefix);
  }

  generateResetPassword() {
    const pwd = this.generateSecurePassword("Pass");
    this.resetPwForm.patchValue({ newPassword: pwd });
    this.showResetPassword.set(true);
    this.toast.info(`Generated password: ${pwd}`);
  }

  copyToClipboard(text?: string | null, label = "Password") {
    if (!text) return;
    navigator.clipboard?.writeText(text);
    this.toast.success(`${label} copied to clipboard.`);
  }

  ngOnInit() {
    this.loadUsers();
  }

  loadUsers() {
    this.loading.set(true);
    this.userSvc
      .getAll({
        role: this.selectedRole() || undefined,
        search: this.searchTerm() || undefined,
        pageSize: 100,
      })
      .subscribe({
        next: (res) => {
          this.users.set(res.data || []);
          this.loading.set(false);
        },
        error: (err: any) => {
          this.error.set(err?.error?.message || "Failed to load platform users.");
          this.loading.set(false);
        },
      });
  }

  onFilterRole(role: string) {
    this.selectedRole.set(role);
    this.loadUsers();
  }

  private searchTimer?: any;

  onSearch(term: string) {
    this.searchTerm.set(term);
    clearTimeout(this.searchTimer);
    if (!term) {
      this.loadUsers();
      return;
    }
    this.searchTimer = setTimeout(() => {
      this.loadUsers();
    }, 280);
  }

  toggleUserStatus(u: UserResponseDto) {
    const newStatus = !u.isActive;
    this.userSvc.toggleStatus(u.id, newStatus).subscribe({
      next: () => {
        this.toast.success(`User status updated to ${newStatus ? "active" : "inactive"}.`);
        this.loadUsers();
      },
    });
  }

  openResetPwModal(u: UserResponseDto) {
    this.selectedUser.set(u);
    const initialPw = this.generateSecurePassword("Pass");
    this.resetPwForm.reset({ newPassword: initialPw, forceChangeOnLogin: true });
    this.showResetPassword.set(true);
    this.resetPwModalOpen.set(true);
  }

  async submitResetPw() {
    if (this.resetPwForm.invalid || !this.selectedUser()) return;

    const u = this.selectedUser()!;
    const v = this.resetPwForm.value;

    const confirmed = await this.confirm.open({
      title: "Reset User Password",
      message: `Are you sure you want to reset the login password for ${u.fullName} (@${u.username})? The temporary password will be set to: "${v.newPassword}".`,
      confirmLabel: "Reset Password",
      cancelLabel: "Cancel",
      danger: false,
    });

    if (!confirmed) return;

    this.actionLoading.set(true);

    this.auth
      .adminResetPassword(u.id, {
        newPassword: v.newPassword!,
        forceChangeOnLogin: v.forceChangeOnLogin ?? true,
      })
      .subscribe({
        next: () => {
          this.actionLoading.set(false);
          this.resetPwModalOpen.set(false);
          this.toast.success("Password reset successfully.");
        },
        error: (err: any) => {
          this.actionLoading.set(false);
          this.toast.error(err?.error?.message || "Failed to reset password.");
        },
      });
  }
}
