// src/app/features/super-admin/super-admin-subs.component.ts
import {
  Component,
  OnInit,
  inject,
  signal,
  computed,
  ChangeDetectionStrategy,
  DestroyRef,
} from "@angular/core";
import { takeUntilDestroyed } from "@angular/core/rxjs-interop";
import { CommonModule } from "@angular/common";
import { ReactiveFormsModule, FormsModule, FormBuilder, Validators } from "@angular/forms";
import { SubscriptionService } from "../../core/services/api.services";
import { ToastService } from "../../shared/components/ui.components";
import {
  SubscriptionPlanResponseDto,
  CreateSubscriptionPlanDto,
  UpdateSubscriptionPlanDto,
  SubscriptionDetailDto,
  PlatformAnalyticsDto,
  SubscriptionResponseDto,
  BillingInvoiceDto,
  AdminChangeSubscriptionDto,
  AdminSuspendDto,
  AdminReactivateDto,
  SubscriptionFeatureDto,
  CreateSubscriptionFeatureDto,
  UpdateSubscriptionFeatureDto,
  SubscriptionPaymentDto,
} from "../../core/models/domain.models";
import {
  BadgeComponent,
  ModalComponent,
  EmptyStateComponent,
  SkeletonComponent,
  KpiCardComponent,
  AvatarComponent,
  CustomSelectComponent,
  CustomSelectOption,
} from "../../shared/components/ui.components";
import { InrFormatPipe, SsDatePipe, getLocalDateString } from "../../shared/pipes/format.pipe";
import { formatStorage } from "../../core/utils/storage.utils";

@Component({
  selector: "ss-super-admin-subs",
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    FormsModule,
    ModalComponent,
    SkeletonComponent,
    EmptyStateComponent,
    BadgeComponent,
    KpiCardComponent,
    AvatarComponent,
    CustomSelectComponent,
    InrFormatPipe,
    SsDatePipe,
  ],
  templateUrl: "./super-admin-subs.component.html",
  styleUrl: "./super-admin-subs.component.scss",
})
export class SuperAdminSubsComponent implements OnInit {
  private subSvc = inject(SubscriptionService);
  private toast = inject(ToastService);
  private fb = inject(FormBuilder);
  private destroyRef = inject(DestroyRef);

  // ── Tab & State ─────────────────────────────────────
  activeTab = signal<"subscribers" | "plans" | "features" | "payments">("subscribers");
  loading = signal(true);
  subscribersLoading = signal(true);
  featuresLoading = signal(false);
  paymentsLoading = signal(false);
  actionLoading = signal(false);

  plans = signal<SubscriptionPlanResponseDto[]>([]);
  subscribers = signal<SubscriptionDetailDto[]>([]);
  registeredFeatures = signal<SubscriptionFeatureDto[]>([]);
  payments = signal<SubscriptionPaymentDto[]>([]);
  selectedPlanFeatures = signal<string[]>([]);
  analytics = signal<PlatformAnalyticsDto | null>(null);

  readonly formatStorage = formatStorage;

  // ── Filters ─────────────────────────────────────────
  searchTerm = signal("");
  statusFilter = signal<string>("ALL");

  filteredSubscribers = computed(() => {
    let list = this.subscribers();
    const query = this.searchTerm().trim().toLowerCase();
    const status = this.statusFilter();

    if (status !== "ALL") {
      list = list.filter(
        (s) => (s.subscriptionStatus || "").toUpperCase() === status.toUpperCase()
      );
    }

    if (query) {
      list = list.filter(
        (s) =>
          s.orgName.toLowerCase().includes(query) ||
          (s.adminName && s.adminName.toLowerCase().includes(query)) ||
          (s.adminEmail && s.adminEmail.toLowerCase().includes(query)) ||
          (s.planDisplayName && s.planDisplayName.toLowerCase().includes(query)) ||
          (s.orgCity && s.orgCity.toLowerCase().includes(query))
      );
    }

    return list;
  });

  // ── Modal States ────────────────────────────────────
  planModalOpen = signal(false);
  isEditingPlan = signal(false);
  selectedPlanId = signal<number | null>(null);
  deletePlanModalOpen = signal(false);
  planToDelete = signal<SubscriptionPlanResponseDto | null>(null);

  changePlanModalOpen = signal(false);
  targetSubscriber = signal<SubscriptionDetailDto | null>(null);

  suspendModalOpen = signal(false);
  reactivateModalOpen = signal(false);

  historyModalOpen = signal(false);
  historySubTab = signal<"subs" | "invoices">("subs");
  historySubs = signal<SubscriptionResponseDto[]>([]);
  historyInvoices = signal<BillingInvoiceDto[]>([]);
  historyLoading = signal(false);

  // ── Platform Features Management State ──────────────
  featureModalOpen = signal(false);
  isEditingFeature = signal(false);
  selectedFeatureId = signal<number | null>(null);
  deleteFeatureModalOpen = signal(false);
  featureToDelete = signal<SubscriptionFeatureDto | null>(null);

  featureForm = this.fb.group({
    key: ["", [Validators.required, Validators.pattern(/^[a-z0-9_-]+$/)]],
    name: ["", [Validators.required]],
    category: ["operations", [Validators.required]],
    description: [""],
    isActive: [true],
  });

  categoryOptions: CustomSelectOption[] = [
    { value: "core", label: "Core Workspace", icon: "construction" },
    { value: "operations", label: "Site Operations", icon: "history_edu" },
    { value: "finance", label: "Financial & Payroll", icon: "payments" },
    { value: "governance", label: "Governance & Audit", icon: "history" },
    { value: "analytics", label: "Analytics & BI", icon: "analytics" },
  ];

  // ── Forms ───────────────────────────────────────────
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

  changePlanForm = this.fb.group({
    planId: [0, [Validators.required, Validators.min(1)]],
    endDate: ["", [Validators.required]],
    billingCycle: ["MONTHLY", [Validators.required]],
    customAmount: [null as number | null],
    paymentReference: [""],
    confirmDowngrade: [false],
    notes: [""],
  });

  suspendForm = this.fb.group({
    reason: [""],
  });

  reactivateForm = this.fb.group({
    newEndDate: ["", [Validators.required]],
    notes: [""],
  });

  statusOptions: CustomSelectOption[] = [
    { value: "ALL", label: "All Statuses", icon: "all_inclusive" },
    { value: "ACTIVE", label: "Active Only", icon: "verified", badge: "Active", badgeStatus: "ACTIVE" },
    { value: "TRIAL", label: "In Trial Only", icon: "hourglass_top", badge: "Trial", badgeStatus: "TRIAL" },
    { value: "EXPIRED", label: "Expired Only", icon: "lock_clock", badge: "Expired", badgeStatus: "EXPIRED" },
    { value: "SUSPENDED", label: "Suspended Only", icon: "pause_circle", badge: "Suspended", badgeStatus: "SUSPENDED" },
  ];

  billingCycleOptions: CustomSelectOption[] = [
    { value: "MONTHLY", label: "Monthly Billing", subtext: "Standard 30-day term", icon: "calendar_today" },
    { value: "YEARLY", label: "Yearly Billing", subtext: "Annual billing term", icon: "event_repeat" },
    { value: "CUSTOM", label: "Custom Period", subtext: "Negotiated ad-hoc term", icon: "tune" },
  ];

  selectedPlanIdSignal = signal<number>(0);

  planSelectOptions = computed<CustomSelectOption[]>(() => {
    return this.plans().map((p) => ({
      value: p.id,
      label: p.displayName || p.name,
      subtext: `₹${p.priceMonthly.toLocaleString("en-IN")}/mo • Max ${p.maxProjects} Proj, ${p.maxEmployees} Users, ${formatStorage(p.maxStorageMB)}`,
      icon: "card_membership",
      badge: p.isActive ? "Active" : "Archived",
      badgeStatus: p.isActive ? "ACTIVE" : "EXPIRED",
    }));
  });

  // Selected plan in change form (for limit comparison)
  selectedNewPlan = computed(() => {
    const planId = this.selectedPlanIdSignal();
    return this.plans().find((p) => p.id === planId) || null;
  });

  isDowngradeQuotaRisk = computed(() => {
    const target = this.targetSubscriber();
    const newPlan = this.selectedNewPlan();
    if (!target || !newPlan) return false;
    return (
      target.currentProjects > newPlan.maxProjects ||
      target.currentEmployees > newPlan.maxEmployees
    );
  });

  ngOnInit() {
    this.changePlanForm
      .get("planId")
      ?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((id) => {
        this.selectedPlanIdSignal.set(Number(id));
      });
    this.loadAll();
  }

  loadAll() {
    this.loadAnalytics();
    this.loadSubscribers();
    this.loadPlans();
    this.loadFeatures();
  }

  loadAnalytics() {
    this.subSvc.getPlatformAnalytics().subscribe({
      next: (res) => this.analytics.set(res),
      error: () => {},
    });
  }

  loadSubscribers() {
    this.subscribersLoading.set(true);
    this.subSvc.getAllSubscriptionsWithDetails().subscribe({
      next: (subs) => {
        this.subscribers.set(subs || []);
        this.subscribersLoading.set(false);
      },
      error: (err: any) => {
        this.toast.error(err?.error?.message || "Failed to load subscribers.");
        this.subscribersLoading.set(false);
      },
    });
  }

  loadPlans() {
    this.loading.set(true);
    this.subSvc.getPlans(true).subscribe({
      next: (plans) => {
        this.plans.set(plans || []);
        this.loading.set(false);
      },
      error: (err: any) => {
        this.toast.error(err?.error?.message || "Failed to load plans.");
        this.loading.set(false);
      },
    });
  }

  loadFeatures() {
    this.featuresLoading.set(true);
    this.subSvc.getFeatures().subscribe({
      next: (feats) => {
        this.registeredFeatures.set(feats || []);
        this.featuresLoading.set(false);
      },
      error: (err: any) => {
        this.toast.error(err?.error?.message || "Failed to load platform features.");
        this.featuresLoading.set(false);
      },
    });
  }

  setPaymentsTab() {
    this.activeTab.set('payments');
    if (this.payments().length === 0) {
      this.loadPayments();
    }
  }

  loadPayments() {
    this.paymentsLoading.set(true);
    this.subSvc.getAllPayments().subscribe({
      next: (data) => {
        this.payments.set(data || []);
        this.paymentsLoading.set(false);
      },
      error: (err: any) => {
        this.toast.error(err?.error?.message || "Failed to load payment records.");
        this.paymentsLoading.set(false);
      }
    });
  }

  syncPlanRazorpay(plan: SubscriptionPlanResponseDto) {
    this.actionLoading.set(true);
    this.subSvc.syncPlanRazorpay(plan.id).subscribe({
      next: (res) => {
        this.actionLoading.set(false);
        this.toast.success(`Plan '${plan.displayName}' synced with Razorpay! (Monthly: ${res.razorpayPlanIdMonthly || 'N/A'}, Yearly: ${res.razorpayPlanIdYearly || 'N/A'})`);
        this.loadPlans();
      },
      error: (err: any) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to synchronize plan with Razorpay.");
      }
    });
  }

  // ── Plan CRUD Modals ─────────────────────────────────

  openCreatePlanModal() {
    this.isEditingPlan.set(false);
    this.selectedPlanId.set(null);
    this.selectedPlanFeatures.set(["projects", "tasks", "attendance"]);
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
      features: "",
      isActive: true,
    });
    if (this.registeredFeatures().length === 0) {
      this.loadFeatures();
    }
    this.planModalOpen.set(true);
  }

  openEditPlanModal(p: SubscriptionPlanResponseDto) {
    this.isEditingPlan.set(true);
    this.selectedPlanId.set(p.id);
    const parsed = this.getParsedFeatures(p.features).map((f) => f.toLowerCase().trim());
    this.selectedPlanFeatures.set(parsed);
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
    if (this.registeredFeatures().length === 0) {
      this.loadFeatures();
    }
    this.planModalOpen.set(true);
  }

  togglePlanFeature(key: string) {
    const cur = this.selectedPlanFeatures();
    const k = key.toLowerCase().trim();
    if (cur.includes(k)) {
      this.selectedPlanFeatures.set(cur.filter((x) => x !== k));
    } else {
      this.selectedPlanFeatures.set([...cur, k]);
    }
  }

  isPlanFeatureSelected(key: string): boolean {
    return this.selectedPlanFeatures().includes(key.toLowerCase().trim());
  }

  submitPlan() {
    if (this.planForm.invalid) return;
    this.actionLoading.set(true);

    const v = this.planForm.value;
    const featuresJson = JSON.stringify(this.selectedPlanFeatures());

    if (this.isEditingPlan()) {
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
        features: featuresJson,
        isActive: v.isActive ?? true,
      };

      this.subSvc.updatePlan(this.selectedPlanId()!, updateDto).subscribe({
        next: () => {
          this.actionLoading.set(false);
          this.planModalOpen.set(false);
          this.toast.success("Subscription plan updated successfully.");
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
        features: featuresJson,
        isActive: v.isActive ?? true,
      };

      this.subSvc.createPlan(createDto).subscribe({
        next: () => {
          this.actionLoading.set(false);
          this.planModalOpen.set(false);
          this.toast.success("Subscription plan created successfully.");
          this.loadPlans();
        },
        error: (err: any) => {
          this.actionLoading.set(false);
          this.toast.error(err?.error?.message || "Failed to create plan.");
        },
      });
    }
  }

  togglePublish(p: SubscriptionPlanResponseDto) {
    const actionLabel = p.isActive ? "Unpublishing" : "Publishing";
    this.subSvc.togglePlanPublish(p.id).subscribe({
      next: (isNowActive) => {
        p.isActive = isNowActive;
        this.toast.success(
          isNowActive
            ? `Plan '${p.displayName}' is now Published and available for purchase.`
            : `Plan '${p.displayName}' is now Unpublished (hidden from new customers).`
        );
        this.loadPlans();
      },
      error: (err: any) => {
        this.toast.error(err?.error?.message || `Failed to toggle publish status.`);
      },
    });
  }

  // ── Platform Feature Registry Management ─────────────

  openCreateFeatureModal() {
    this.isEditingFeature.set(false);
    this.selectedFeatureId.set(null);
    this.featureForm.reset({
      key: "",
      name: "",
      category: "operations",
      description: "",
      isActive: true,
    });
    this.featureModalOpen.set(true);
  }

  openEditFeatureModal(f: SubscriptionFeatureDto) {
    this.isEditingFeature.set(true);
    this.selectedFeatureId.set(f.id);
    this.featureForm.patchValue({
      key: f.key,
      name: f.name,
      category: f.category,
      description: f.description || "",
      isActive: f.isActive,
    });
    this.featureModalOpen.set(true);
  }

  submitFeature() {
    if (this.featureForm.invalid) return;
    this.actionLoading.set(true);
    const v = this.featureForm.value;

    if (this.isEditingFeature()) {
      const updateDto: UpdateSubscriptionFeatureDto = {
        name: v.name!,
        description: v.description || undefined,
        category: v.category!,
        isActive: v.isActive ?? true,
      };
      this.subSvc.updateFeature(this.selectedFeatureId()!, updateDto).subscribe({
        next: () => {
          this.actionLoading.set(false);
          this.featureModalOpen.set(false);
          this.toast.success("Platform feature updated successfully.");
          this.loadFeatures();
        },
        error: (err: any) => {
          this.actionLoading.set(false);
          this.toast.error(err?.error?.message || "Failed to update feature.");
        },
      });
    } else {
      const createDto: CreateSubscriptionFeatureDto = {
        key: v.key!.toLowerCase().trim(),
        name: v.name!,
        description: v.description || undefined,
        category: v.category!,
        isActive: v.isActive ?? true,
      };
      this.subSvc.createFeature(createDto).subscribe({
        next: () => {
          this.actionLoading.set(false);
          this.featureModalOpen.set(false);
          this.toast.success("Platform feature registered successfully.");
          this.loadFeatures();
        },
        error: (err: any) => {
          this.actionLoading.set(false);
          this.toast.error(err?.error?.message || "Failed to create feature.");
        },
      });
    }
  }

  confirmDeleteFeature(f: SubscriptionFeatureDto) {
    this.featureToDelete.set(f);
    this.deleteFeatureModalOpen.set(true);
  }

  executeDeleteFeature() {
    const f = this.featureToDelete();
    if (!f) return;
    this.actionLoading.set(true);

    this.subSvc.deleteFeature(f.id).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.deleteFeatureModalOpen.set(false);
        this.featureToDelete.set(null);
        this.toast.success(`Feature "${f.name}" deleted successfully.`);
        this.loadFeatures();
      },
      error: (err: any) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to delete feature. It may still be in use by subscription plans.");
      },
    });
  }

  confirmDeletePlan(plan: SubscriptionPlanResponseDto) {
    this.planToDelete.set(plan);
    this.deletePlanModalOpen.set(true);
  }

  initiateDeleteFromEdit() {
    const planId = this.selectedPlanId();
    const plan = this.plans().find((p) => p.id === planId) || null;
    if (plan) {
      this.planModalOpen.set(false);
      this.confirmDeletePlan(plan);
    }
  }

  executeDeletePlan() {
    const plan = this.planToDelete();
    if (!plan) return;

    this.actionLoading.set(true);
    this.subSvc.deletePlan(plan.id).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.deletePlanModalOpen.set(false);
        this.planToDelete.set(null);
        this.toast.success(`Subscription plan '${plan.displayName}' deleted successfully.`);
        this.loadPlans();
      },
      error: (err: any) => {
        this.actionLoading.set(false);
        this.deletePlanModalOpen.set(false);
        this.planToDelete.set(null);
        this.toast.error(err?.error?.message || "Failed to delete subscription plan.");
        this.loadPlans();
      },
    });
  }

  // ── Change Plan Modal ────────────────────────────────

  openChangePlanModal(sub: SubscriptionDetailDto) {
    this.targetSubscriber.set(sub);

    // Default validity to 1 month from now
    const d = new Date();
    d.setMonth(d.getMonth() + 1);
    const defaultDate = getLocalDateString(d);

    this.changePlanForm.reset({
      planId: sub.planId,
      endDate: defaultDate,
      billingCycle: "MONTHLY",
      customAmount: null,
      paymentReference: "",
      confirmDowngrade: false,
      notes: "",
    });

    this.selectedPlanIdSignal.set(sub.planId);
    this.changePlanModalOpen.set(true);
  }

  setPresetValidity(months: number) {
    const d = new Date();
    d.setMonth(d.getMonth() + months);
    this.changePlanForm.patchValue({
      endDate: getLocalDateString(d),
      billingCycle: months >= 12 ? "YEARLY" : "MONTHLY",
    });
  }

  submitChangePlan() {
    if (this.changePlanForm.invalid) return;
    const target = this.targetSubscriber();
    if (!target) return;

    this.actionLoading.set(true);
    const v = this.changePlanForm.value;

    const dto: AdminChangeSubscriptionDto = {
      orgId: target.orgId,
      planId: Number(v.planId),
      endDate: v.endDate || undefined,
      billingCycle: v.billingCycle || "MONTHLY",
      customAmount: v.customAmount != null ? Number(v.customAmount) : undefined,
      notes: v.notes || undefined,
      paymentReference: v.paymentReference?.trim() || undefined,
      confirmDowngrade: !!v.confirmDowngrade,
    };

    this.subSvc.adminChangeSubscription(dto).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.changePlanModalOpen.set(false);
        this.toast.success(`Subscription updated for ${target.orgName}.`);
        this.loadAll();
      },
      error: (err: any) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to update subscription.");
      },
    });
  }

  // ── Suspend Modal ────────────────────────────────────

  openSuspendModal(sub: SubscriptionDetailDto) {
    this.targetSubscriber.set(sub);
    this.suspendForm.reset({ reason: "" });
    this.suspendModalOpen.set(true);
  }

  submitSuspend() {
    const target = this.targetSubscriber();
    if (!target) return;

    this.actionLoading.set(true);
    const dto: AdminSuspendDto = {
      orgId: target.orgId,
      reason: this.suspendForm.value.reason || undefined,
    };

    this.subSvc.adminSuspend(dto).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.suspendModalOpen.set(false);
        this.toast.warning(`Subscription suspended for ${target.orgName}`);
        this.loadAll();
      },
      error: (err: any) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to suspend subscription.");
      },
    });
  }

  // ── Reactivate Modal ─────────────────────────────────

  openReactivateModal(sub: SubscriptionDetailDto) {
    this.targetSubscriber.set(sub);

    const d = new Date();
    d.setMonth(d.getMonth() + 1);
    this.reactivateForm.reset({
      newEndDate: getLocalDateString(d),
      notes: "",
    });

    this.reactivateModalOpen.set(true);
  }

  submitReactivate() {
    const target = this.targetSubscriber();
    if (!target) return;

    this.actionLoading.set(true);
    const v = this.reactivateForm.value;

    const dto: AdminReactivateDto = {
      orgId: target.orgId,
      newEndDate: v.newEndDate || undefined,
      notes: v.notes || undefined,
    };

    this.subSvc.adminReactivate(dto).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.reactivateModalOpen.set(false);
        this.toast.success(`Subscription reactivated for ${target.orgName}.`);
        this.loadAll();
      },
      error: (err: any) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to reactivate subscription.");
      },
    });
  }

  // ── History & Invoices Modal ─────────────────────────

  openHistoryModal(sub: SubscriptionDetailDto) {
    this.targetSubscriber.set(sub);
    this.historySubTab.set("subs");
    this.historyModalOpen.set(true);
    this.historyLoading.set(true);

    this.subSvc.getOrgSubscriptionHistory(sub.orgId).subscribe({
      next: (subs) => {
        this.historySubs.set(subs || []);
      },
    });

    this.subSvc.getOrgBillingHistory(sub.orgId).subscribe({
      next: (invoices) => {
        this.historyInvoices.set(invoices || []);
        this.historyLoading.set(false);
      },
      error: () => {
        this.historyLoading.set(false);
      },
    });
  }

  getParsedFeatures(featuresStr?: string): string[] {
    if (!featuresStr) return [];
    try {
      if (featuresStr.trim().startsWith('[')) {
        const arr = JSON.parse(featuresStr);
        if (Array.isArray(arr)) return arr.map((f: any) => String(f).trim()).filter(Boolean);
      }
      return featuresStr.split(',').map((f: string) => f.trim()).filter(Boolean);
    } catch {
      return featuresStr.split(',').map((f: string) => f.trim()).filter(Boolean);
    }
  }
}

