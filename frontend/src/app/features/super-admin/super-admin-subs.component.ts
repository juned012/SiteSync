// src/app/features/super-admin/super-admin-subs.component.ts
import {
  Component,
  OnInit,
  inject,
  signal,
  ChangeDetectionStrategy,
} from "@angular/core";
import { CommonModule } from "@angular/common";
import { ReactiveFormsModule, FormBuilder, Validators } from "@angular/forms";
import { SubscriptionService } from "../../core/services/api.services";
import { ToastService } from "../../shared/components/ui.components";
import {
  SubscriptionPlanResponseDto,
  CreateSubscriptionPlanDto,
  UpdateSubscriptionPlanDto,
} from "../../core/models/domain.models";
import {
  BadgeComponent,
  ModalComponent,
  EmptyStateComponent,
  SkeletonComponent,
} from "../../shared/components/ui.components";
import { InrFormatPipe } from "../../shared/pipes/format.pipe";

@Component({
  selector: "ss-super-admin-subs",
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    ModalComponent,
    SkeletonComponent,
    InrFormatPipe,
  ],
  template: `
    <div class="subs-page animate-page">
      <!-- Header -->
      <div class="page-actions-header">
        <div>
          <h3 class="fw-800 text-lg">Subscription Tier Plans</h3>
          <p class="text-xs text-muted">Configure SaaS pricing tiers, project quotas, and workforce limits.</p>
        </div>

        <button class="btn btn-primary" (click)="openCreateModal()">
          <span class="material-symbols-outlined">add_card</span>
          <span>Create New Plan</span>
        </button>
      </div>

      <!-- Loading State -->
      @if (loading()) {
        <div class="plans-grid">
          @for (i of [1, 2, 3]; track i) {
            <div class="ss-card">
              <ss-skeleton height="28px" width="60%" class="mb-3"></ss-skeleton>
              <ss-skeleton height="36px" width="40%" class="mb-4"></ss-skeleton>
              <ss-skeleton height="80px" width="100%"></ss-skeleton>
            </div>
          }
        </div>
      }

      <!-- Plans Grid -->
      @if (!loading() && plans().length > 0) {
        <div class="plans-grid">
          @for (p of plans(); track p.id) {
            <div class="ss-card plan-card" [class.popular]="p.name.includes('Pro')">
              <div class="d-flex justify-between align-center mb-2">
                <span class="plan-name">{{ p.displayName || p.name }}</span>
                <span class="badge" [class.badge-success]="p.isActive" [class.badge-neutral]="!p.isActive">
                  {{ p.isActive ? 'Active Plan' : 'Archived' }}
                </span>
              </div>

              <div class="plan-price-row">
                <span class="plan-price">{{ p.priceMonthly | inrFormat }}</span>
                <span class="plan-cycle">/ month</span>
              </div>

              <p class="plan-desc text-xs text-muted mb-4">{{ p.features || 'Complete contractor access tier' }}</p>

              <div class="plan-features-list">
                <div class="feat-item">
                  <span class="material-symbols-outlined check-icon">check</span>
                  <span>Up to <strong>{{ p.maxProjects }} Projects</strong></span>
                </div>
                <div class="feat-item">
                  <span class="material-symbols-outlined check-icon">check</span>
                  <span>Up to <strong>{{ p.maxEmployees }} Workforce Users</strong></span>
                </div>
                <div class="feat-item">
                  <span class="material-symbols-outlined check-icon">check</span>
                  <span>Storage: <strong>{{ p.maxStorageMB }} MB</strong></span>
                </div>
                <div class="feat-item">
                  <span class="material-symbols-outlined check-icon">check</span>
                  <span>Trial Period: <strong>{{ p.trialDays }} Days</strong></span>
                </div>
              </div>

              <div class="plan-card-footer mt-6">
                <button class="btn btn-secondary w-full" (click)="openEditModal(p)">
                  <span class="material-symbols-outlined">edit</span>
                  <span>Edit Plan Limits</span>
                </button>
              </div>
            </div>
          }
        </div>
      }

      <!-- Create / Edit Plan Modal -->
      <ss-modal [open]="modalOpen()" [title]="isEditing() ? 'Edit Subscription Plan' : 'Create New Subscription Plan'" size="md" (closed)="modalOpen.set(false)">
        <form [formGroup]="planForm" (ngSubmit)="submitPlan()">
          <div class="form-grid-2">
            <div class="form-group">
              <label>Plan Code / System Name *</label>
              <input type="text" class="form-control" formControlName="name" placeholder="e.g. ENTERPRISE_PRO" />
            </div>
            <div class="form-group">
              <label>Display Name *</label>
              <input type="text" class="form-control" formControlName="displayName" placeholder="e.g. Enterprise Pro" />
            </div>
          </div>

          <div class="form-grid-2">
            <div class="form-group">
              <label>Monthly Price (₹) *</label>
              <input type="number" class="form-control" formControlName="priceMonthly" />
            </div>

            <div class="form-group">
              <label>Yearly Price (₹) *</label>
              <input type="number" class="form-control" formControlName="priceYearly" />
            </div>
          </div>

          <div class="form-grid-2">
            <div class="form-group">
              <label>Max Projects Allowed *</label>
              <input type="number" class="form-control" formControlName="maxProjects" />
            </div>

            <div class="form-group">
              <label>Max Workforce Users *</label>
              <input type="number" class="form-control" formControlName="maxEmployees" />
            </div>
          </div>

          <div class="form-grid-2">
            <div class="form-group">
              <label>Storage Quota (MB) *</label>
              <input type="number" class="form-control" formControlName="maxStorageMB" />
            </div>

            <div class="form-group">
              <label>Trial Period (Days) *</label>
              <input type="number" class="form-control" formControlName="trialDays" />
            </div>
          </div>

          <div class="form-group">
            <label>Features Bullet List</label>
            <textarea class="form-textarea" rows="2" formControlName="features"></textarea>
          </div>

          <div class="form-group">
            <label class="d-flex align-center gap-2 cursor-pointer">
              <input type="checkbox" formControlName="isActive" />
              <span>Available for public contractor assignment</span>
            </label>
          </div>

          <div class="modal-actions-clean mt-6">
            <button type="button" class="btn btn-secondary" (click)="modalOpen.set(false)">Cancel</button>
            <button type="submit" class="btn btn-primary" [disabled]="planForm.invalid || actionLoading()">
              <span>{{ isEditing() ? 'Save Changes' : 'Create Plan' }}</span>
            </button>
          </div>
        </form>
      </ss-modal>
    </div>
  `,
  styles: [`
    .subs-page { display: flex; flex-direction: column; gap: 20px; }
    .page-actions-header { display: flex; align-items: center; justify-content: space-between; gap: 16px; flex-wrap: wrap; }
    .plans-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(280px, 1fr)); gap: 20px; }
    .plan-card { display: flex; flex-direction: column; padding: 24px; border-radius: var(--r-xl);
      &.popular { border-color: var(--brand-amber-border); background: var(--brand-amber-subtle); }
    }
    .plan-name { font-size: 18px; font-weight: 800; color: var(--text-primary); }
    .plan-price-row { display: flex; align-items: baseline; gap: 6px; margin: 12px 0 6px; }
    .plan-price { font-size: 28px; font-weight: 800; color: var(--text-primary); }
    .plan-cycle { font-size: 13px; color: var(--text-muted); }
    .plan-features-list { display: flex; flex-direction: column; gap: 10px; }
    .feat-item { display: flex; align-items: center; gap: 8px; font-size: 13px; color: var(--text-secondary);
      .check-icon { font-size: 16px; color: var(--success); }
    }
    .form-grid-2 { display: grid; grid-template-columns: repeat(2, 1fr); gap: 14px; }
    .text-xs { font-size: 11px; }
    .w-full { width: 100%; }
    .cursor-pointer { cursor: pointer; }
  `]
})
export class SuperAdminSubsComponent implements OnInit {
  private subSvc = inject(SubscriptionService);
  private toast = inject(ToastService);
  private fb = inject(FormBuilder);

  plans = signal<SubscriptionPlanResponseDto[]>([]);
  loading = signal(true);
  error = signal("");

  modalOpen = signal(false);
  isEditing = signal(false);
  actionLoading = signal(false);
  selectedPlanId = signal<number | null>(null);

  planForm = this.fb.group({
    name: ["", [Validators.required]],
    displayName: ["", [Validators.required]],
    priceMonthly: [2999, [Validators.required, Validators.min(0)]],
    priceYearly: [29990, [Validators.required, Validators.min(0)]],
    billingCycle: ["MONTHLY", [Validators.required]],
    maxProjects: [10, [Validators.required, Validators.min(1)]],
    maxEmployees: [25, [Validators.required, Validators.min(1)]],
    maxStorageMB: [5120, [Validators.required, Validators.min(100)]],
    trialDays: [14, [Validators.required, Validators.min(0)]],
    features: [""],
    isActive: [true],
  });

  ngOnInit() {
    this.loadPlans();
  }

  loadPlans() {
    this.loading.set(true);
    this.subSvc.getPlans(true).subscribe({
      next: (plans) => {
        this.plans.set(plans || []);
        this.loading.set(false);
      },
      error: (err: any) => {
        this.error.set(err?.error?.message || "Failed to load plans.");
        this.loading.set(false);
      },
    });
  }

  openCreateModal() {
    this.isEditing.set(false);
    this.selectedPlanId.set(null);
    this.planForm.reset({
      name: "ENTERPRISE",
      displayName: "Enterprise Tier",
      priceMonthly: 4999,
      priceYearly: 49990,
      billingCycle: "MONTHLY",
      maxProjects: 25,
      maxEmployees: 100,
      maxStorageMB: 10240,
      trialDays: 14,
      features: "Unlimited Site Progress Reports, Real-time Stock Movements, CSV/PDF Export",
      isActive: true,
    });
    this.modalOpen.set(true);
  }

  openEditModal(p: SubscriptionPlanResponseDto) {
    this.isEditing.set(true);
    this.selectedPlanId.set(p.id);
    this.planForm.patchValue({
      name: p.name,
      displayName: p.displayName || p.name,
      priceMonthly: p.priceMonthly,
      priceYearly: p.priceYearly,
      billingCycle: p.billingCycle,
      maxProjects: p.maxProjects,
      maxEmployees: p.maxEmployees,
      maxStorageMB: p.maxStorageMB,
      trialDays: p.trialDays,
      features: p.features || "",
      isActive: p.isActive,
    });
    this.modalOpen.set(true);
  }

  submitPlan() {
    if (this.planForm.invalid) return;
    this.actionLoading.set(true);

    const v = this.planForm.value;

    if (this.isEditing()) {
      const updateDto: UpdateSubscriptionPlanDto = {
        name: v.name!,
        displayName: v.displayName!,
        priceMonthly: Number(v.priceMonthly),
        priceYearly: Number(v.priceYearly),
        billingCycle: v.billingCycle!,
        maxProjects: Number(v.maxProjects),
        maxEmployees: Number(v.maxEmployees),
        maxStorageMB: Number(v.maxStorageMB),
        trialDays: Number(v.trialDays),
        features: v.features || undefined,
        isActive: v.isActive ?? true,
      };

      this.subSvc.updatePlan(this.selectedPlanId()!, updateDto).subscribe({
        next: () => {
          this.actionLoading.set(false);
          this.modalOpen.set(false);
          this.toast.success("Subscription plan updated ✓");
          this.loadPlans();
        },
        error: (err: any) => {
          this.actionLoading.set(false);
          this.toast.error(err?.error?.message || "Failed to update plan.");
        },
      });
    } else {
      const createDto: CreateSubscriptionPlanDto = {
        name: v.name!,
        displayName: v.displayName!,
        priceMonthly: Number(v.priceMonthly),
        priceYearly: Number(v.priceYearly),
        billingCycle: v.billingCycle!,
        maxProjects: Number(v.maxProjects),
        maxEmployees: Number(v.maxEmployees),
        maxStorageMB: Number(v.maxStorageMB),
        trialDays: Number(v.trialDays),
        features: v.features || undefined,
      };

      this.subSvc.createPlan(createDto).subscribe({
        next: () => {
          this.actionLoading.set(false);
          this.modalOpen.set(false);
          this.toast.success("New subscription plan created ✓");
          this.loadPlans();
        },
        error: (err: any) => {
          this.actionLoading.set(false);
          this.toast.error(err?.error?.message || "Failed to create plan.");
        },
      });
    }
  }
}
