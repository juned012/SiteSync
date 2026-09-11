// src/app/features/super-admin/super-admin-orgs.component.ts
import {
  Component,
  OnInit,
  inject,
  signal,
  ChangeDetectionStrategy,
} from "@angular/core";
import { CommonModule } from "@angular/common";
import { ReactiveFormsModule, FormBuilder, Validators } from "@angular/forms";
import { OrganizationService, SubscriptionService } from "../../core/services/api.services";
import { ToastService } from "../../shared/components/ui.components";
import {
  OrganizationResponseDto,
  SubscriptionPlanResponseDto,
  AssignSubscriptionDto,
} from "../../core/models/domain.models";
import {
  BadgeComponent,
  ModalComponent,
  EmptyStateComponent,
  SkeletonComponent,
  CustomSelectComponent,
} from "../../shared/components/ui.components";
import { InrFormatPipe, SsDatePipe } from "../../shared/pipes/format.pipe";

@Component({
  selector: "ss-super-admin-orgs",
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    ModalComponent,
    EmptyStateComponent,
    SkeletonComponent,
    CustomSelectComponent,
    SsDatePipe,
  ],
  template: `
    <div class="orgs-page animate-page">
      <!-- Header Controls -->
      <div class="page-actions-header">
        <div class="header-filters-left">
          <div class="input-icon-wrapper search-box">
            <span class="material-symbols-outlined input-icon">search</span>
            <input
              type="text"
              class="form-control"
              placeholder="Search companies, Tax ID, city..."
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
            <button class="filter-pill" [class.active]="selectedStatus() === ''" (click)="onFilterStatus('')">All Statuses</button>
            <button class="filter-pill" [class.active]="selectedStatus() === 'ACTIVE'" (click)="onFilterStatus('ACTIVE')">Active</button>
            <button class="filter-pill" [class.active]="selectedStatus() === 'SUSPENDED'" (click)="onFilterStatus('SUSPENDED')">Suspended</button>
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
        <div class="table-container">
          <table class="ss-table">
            <thead>
              <tr>
                <th>Company / Organization</th>
                <th>Current Plan</th>
                <th>Limits Usage</th>
                <th>Status</th>
                <th>Joined</th>
                <th style="text-align: right">Actions</th>
              </tr>
            </thead>
            <tbody>
              @for (i of [1, 2, 3, 4, 5]; track i) {
                <tr>
                  <td>
                    <div class="d-flex align-items-center gap-3">
                      <ss-skeleton width="38px" height="38px" radius="8px"></ss-skeleton>
                      <div class="d-flex flex-column gap-1 flex-1">
                        <ss-skeleton width="140px" height="14px"></ss-skeleton>
                        <ss-skeleton width="90px" height="11px"></ss-skeleton>
                      </div>
                    </div>
                  </td>
                  <td>
                    <div class="d-flex flex-column gap-1">
                      <ss-skeleton width="100px" height="14px"></ss-skeleton>
                      <ss-skeleton width="70px" height="11px"></ss-skeleton>
                    </div>
                  </td>
                  <td>
                    <div class="d-flex align-items-center gap-2">
                      <ss-skeleton width="55px" height="18px" radius="4px"></ss-skeleton>
                      <ss-skeleton width="55px" height="18px" radius="4px"></ss-skeleton>
                    </div>
                  </td>
                  <td>
                    <ss-skeleton width="75px" height="22px" radius="12px"></ss-skeleton>
                  </td>
                  <td>
                    <ss-skeleton width="80px" height="13px"></ss-skeleton>
                  </td>
                  <td style="text-align: right">
                    <div class="d-flex justify-end gap-2">
                      <ss-skeleton width="95px" height="30px" radius="6px"></ss-skeleton>
                      <ss-skeleton width="75px" height="30px" radius="6px"></ss-skeleton>
                    </div>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }

      <!-- Empty State -->
      @if (!loading() && orgs().length === 0) {
        <ss-empty
          icon="domain_disabled"
          title="No organizations found"
          subtitle="No client organizations matched your search criteria."
        ></ss-empty>
      }

      <!-- Orgs Table View -->
      @if (!loading() && orgs().length > 0) {
        <div class="table-container">
          <table class="ss-table">
            <thead>
              <tr>
                <th>Company / Organization</th>
                <th>Current Plan</th>
                <th>Limits Usage</th>
                <th>Status</th>
                <th>Joined</th>
                <th style="text-align: right">Actions</th>
              </tr>
            </thead>
            <tbody>
              @for (org of orgs(); track org.id) {
                <tr>
                  <td>
                    <div class="org-name-cell">
                      <span class="org-title fw-700">{{ org.name }}</span>
                      <span class="org-sub text-xs text-muted">{{ org.city || 'No City' }} • Tax ID: {{ org.gstNumber || 'N/A' }}</span>
                    </div>
                  </td>
                  <td>
                    <div class="plan-tag">
                      <span class="badge badge-neutral font-mono">{{ org.planName || 'FREE_TIER' }}</span>
                    </div>
                  </td>
                  <td>
                    <div class="limits-text text-xs text-secondary font-mono">
                      <span>{{ org.projectCount }} Projects</span>
                      <span class="dot mx-1">•</span>
                      <span>{{ org.userCount }} Users</span>
                    </div>
                  </td>
                  <td>
                    <span class="badge" [class.badge-success]="org.status === 'ACTIVE'" [class.badge-danger]="org.status !== 'ACTIVE'">
                      <span class="badge-dot"></span>
                      {{ org.status }}
                    </span>
                  </td>
                  <td class="text-xs text-muted">{{ org.createdAt | ssDate }}</td>
                  <td style="text-align: right">
                    <div class="d-flex justify-end gap-2">
                      <button class="btn btn-secondary btn-sm" (click)="openAssignPlanModal(org)" title="Assign Plan">
                        <span>Plan</span>
                      </button>
                      <button class="btn btn-sm" [ngClass]="org.status === 'SUSPENDED' ? 'btn-primary' : 'btn-danger'" (click)="toggleOrgStatus(org)">
                        {{ org.status === 'SUSPENDED' ? 'Activate' : 'Suspend' }}
                      </button>
                    </div>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }

      <!-- ══════════════════════════════════════════════════════════════════════ -->
      <!-- ASSIGN SUBSCRIPTION MODAL                                             -->
      <!-- ══════════════════════════════════════════════════════════════════════ -->
      <ss-modal [open]="assignModalOpen()" [title]="'Assign Plan — ' + (selectedOrg()?.name || '')" size="md" (closed)="assignModalOpen.set(false)">
        <form [formGroup]="assignForm" (ngSubmit)="submitAssignPlan()">
          <div class="form-group">
            <label>Select Subscription Plan *</label>
            <ss-custom-select
              formControlName="planId"
              [options]="plans()"
              placeholder="Select Subscription Plan"
              valueKey="id"
              labelKey="name"
              icon="card_membership"
            ></ss-custom-select>
          </div>

          <div class="form-group">
            <label>Subscription End Date (Optional)</label>
            <input type="date" class="form-control" formControlName="endDate" />
          </div>

          <div class="modal-actions-clean mt-6">
            <button type="button" class="btn btn-secondary" (click)="assignModalOpen.set(false)">Cancel</button>
            <button type="submit" class="btn btn-primary" [disabled]="assignForm.invalid || actionLoading()">
              @if (actionLoading()) {
                <span class="material-symbols-outlined spin-icon">progress_activity</span>
                <span>Assigning...</span>
              } @else {
                <span>Assign Subscription</span>
              }
            </button>
          </div>
        </form>
      </ss-modal>
    </div>
  `,
  styles: [`
    .orgs-page { display: flex; flex-direction: column; gap: 20px; }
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
    .org-name-cell { display: flex; flex-direction: column; gap: 2px; }
    .table-container { width: 100%; overflow-x: auto; -webkit-overflow-scrolling: touch; }
    .ss-table { min-width: 680px; }
    .text-xs { font-size: 11px; }
    .justify-end { justify-content: flex-end; }

    @media (max-width: 640px) {
      .header-filters-left { flex-direction: column; align-items: stretch; width: 100%; }
      .search-box { width: 100%; }
      .filter-pills-row { overflow-x: auto; flex-wrap: nowrap; width: 100%; padding-bottom: 4px; }
    }
  `]
})
export class SuperAdminOrgsComponent implements OnInit {
  private orgSvc = inject(OrganizationService);
  private subSvc = inject(SubscriptionService);
  private toast = inject(ToastService);
  private fb = inject(FormBuilder);

  orgs = signal<OrganizationResponseDto[]>([]);
  plans = signal<SubscriptionPlanResponseDto[]>([]);
  loading = signal(true);
  error = signal("");

  selectedStatus = signal<string>("");
  searchTerm = signal<string>("");

  assignModalOpen = signal(false);
  actionLoading = signal(false);
  selectedOrg = signal<OrganizationResponseDto | null>(null);

  assignForm = this.fb.group({
    planId: [0, [Validators.required]],
    endDate: [""],
  });

  ngOnInit() {
    this.loadOrgs();
    this.loadPlans();
  }

  loadOrgs() {
    this.loading.set(true);
    this.orgSvc
      .getAll({
        status: this.selectedStatus() || undefined,
        search: this.searchTerm() || undefined,
        pageSize: 50,
      })
      .subscribe({
        next: (res) => {
          this.orgs.set(res.data || []);
          this.loading.set(false);
        },
        error: (err: any) => {
          this.error.set(err?.error?.message || "Failed to load organizations.");
          this.loading.set(false);
        },
      });
  }

  loadPlans() {
    this.subSvc.getPlans().subscribe({
      next: (plans) => this.plans.set(plans || []),
    });
  }

  onFilterStatus(status: string) {
    this.selectedStatus.set(status);
    this.loadOrgs();
  }

  private searchTimer?: any;

  onSearch(term: string) {
    this.searchTerm.set(term);
    clearTimeout(this.searchTimer);
    if (!term) {
      this.loadOrgs();
      return;
    }
    this.searchTimer = setTimeout(() => {
      this.loadOrgs();
    }, 280);
  }

  toggleOrgStatus(org: OrganizationResponseDto) {
    const newStatus = org.status === "SUSPENDED" ? "ACTIVE" : "SUSPENDED";
    this.orgSvc.updateStatus(org.id, newStatus).subscribe({
      next: () => {
        this.toast.success(`Organization ${org.name} status updated to ${newStatus.toLowerCase()}.`);
        this.loadOrgs();
      },
      error: (err: any) => {
        this.toast.error(err?.error?.message || "Failed to update organization status.");
      },
    });
  }

  openAssignPlanModal(org: OrganizationResponseDto) {
    this.selectedOrg.set(org);
    const firstPlan = this.plans()[0];
    this.assignForm.reset({
      planId: firstPlan?.id || 0,
      endDate: "",
    });
    this.assignModalOpen.set(true);
  }

  submitAssignPlan() {
    if (this.assignForm.invalid || !this.selectedOrg()) return;
    this.actionLoading.set(true);

    const org = this.selectedOrg()!;
    const v = this.assignForm.value;
    const dto: AssignSubscriptionDto = {
      orgId: org.id,
      planId: Number(v.planId),
      endDate: v.endDate ? `${v.endDate}T23:59:59Z` : undefined,
    };

    this.subSvc.assignSubscription(dto).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.assignModalOpen.set(false);
        this.toast.success(`Subscription assigned to ${org.name} successfully.`);
        this.loadOrgs();
      },
      error: (err: any) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to assign subscription.");
      },
    });
  }
}
