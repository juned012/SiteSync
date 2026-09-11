// src/app/features/subscription/subscription-plans.component.ts
import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  inject,
  signal,
} from "@angular/core";
import { CommonModule } from "@angular/common";
import { Router, RouterLink } from "@angular/router";
import { FormsModule } from "@angular/forms";
import { SubscriptionService } from "../../core/services/api/subscription.service";
import { AuthService } from "../../core/services/auth.service";
import {
  SubscriptionPlanResponseDto,
  SubscriptionUsageDto,
  SubscriptionResponseDto,
  SubscribePlanDto,
  SubscriptionFeatureDto,
  CheckoutSessionResponseDto,
  VerifyPaymentDto,
} from "../../core/models/subscription.models";
import {
  ToastService,
  BadgeComponent,
} from "../../shared/components/ui.components";
import { InrFormatPipe, SsDatePipe } from "../../shared/pipes/format.pipe";
import { BRAND_CONFIG } from "../../core/constants/brand.constants";
import { formatStorage, formatBytesToStorage } from "../../core/utils/storage.utils";

export type PlanActionType =
  | 'CURRENT'
  | 'SWITCH_CYCLE'
  | 'UPGRADE'
  | 'DOWNGRADE'
  | 'DOWNGRADE_SCHEDULED'
  | 'RENEW'
  | 'TRIAL_COMPLETED';

export interface PlanActionInfo {
  type: PlanActionType;
  label: string;
  shortLabel: string;
  icon?: string;
  disabled: boolean;
  tooltip?: string;
  cssClass: string;
}

export interface FeatureMatrixItem {
  key: string;
  name: string;
  description: string;
  category: 'core' | 'operations' | 'finance' | 'governance';
}

@Component({
  selector: "ss-subscription-plans",
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CommonModule,
    FormsModule,
    BadgeComponent,
    InrFormatPipe,
    SsDatePipe,
  ],
  templateUrl: "./subscription-plans.component.html",
  styleUrl: "./subscription-plans.component.scss",
})
export class SubscriptionPlansComponent implements OnInit {
  readonly brand = BRAND_CONFIG;
  private subService = inject(SubscriptionService);
  auth = inject(AuthService);
  private toast = inject(ToastService);
  private router = inject(Router);

  // ── State Signals ──────────────────────────────────────────
  loading = signal<boolean>(true);
  error = signal<string>("");
  plans = signal<SubscriptionPlanResponseDto[]>([]);
  subUsage = signal<SubscriptionUsageDto | null>(null);
  currentSub = signal<SubscriptionResponseDto | null>(null);

  readonly formatStorage = formatStorage;
  readonly formatBytesToStorage = formatBytesToStorage;

  // Billing Cycle Toggle: MONTHLY or YEARLY
  billingCycle = signal<'MONTHLY' | 'YEARLY'>('MONTHLY');
  userToggledCycle = signal<boolean>(false);

  currentBillingCycle = computed<'MONTHLY' | 'YEARLY'>(() => {
    const cycle = this.subUsage()?.billingCycle || this.currentSub()?.billingCycle;
    return cycle?.toUpperCase() === 'YEARLY' ? 'YEARLY' : 'MONTHLY';
  });

  setBillingCycle(cycle: 'MONTHLY' | 'YEARLY'): void {
    this.userToggledCycle.set(true);
    this.billingCycle.set(cycle);
  }

  // Checkout Modal State
  selectedPlan = signal<SubscriptionPlanResponseDto | null>(null);
  showCheckoutModal = signal<boolean>(false);
  paymentMethod = signal<'UPI' | 'CARD' | 'NET_BANKING'>('UPI');
  confirmDowngrade = signal<boolean>(false);
  processing = signal<boolean>(false);
  verifyingPayment = signal<boolean>(false);
  checkoutError = signal<string>("");

  // Simulated Payment Inputs
  upiId = signal<string>("contractor@okaxis");
  cardNumber = signal<string>("4532 8921 4432 8821");
  cardExpiry = signal<string>("10/28");
  cardCvv = signal<string>("892");
  cardHolder = signal<string>("");
  selectedBank = signal<string>("HDFC Bank");

  // Success Confirmation State
  showSuccessModal = signal<boolean>(false);
  purchasedPlan = signal<SubscriptionResponseDto | null>(null);
  invoiceNumber = signal<string>("");

  isPurchasedPlanCurrentTier = computed<boolean>(() => {
    const p = this.purchasedPlan();
    if (!p) return false;
    return this.currentPlanId() === p.planId;
  });

  // ── Dynamic Feature Registry ───────────────────────────────
  featuresList = signal<SubscriptionFeatureDto[]>([]);

  private readonly defaultFeatureMatrix: FeatureMatrixItem[] = [
    { key: 'projects', name: 'Site & Project Management', description: 'Real-time project tracking, site codes, milestones & timelines', category: 'core' },
    { key: 'tasks', name: 'Tasks & Work Orders', description: 'Supervisor task dispatch, priorities, due dates & checklist tracking', category: 'operations' },
    { key: 'attendance', name: 'Workforce Attendance', description: 'Daily crew check-in, present/absent logs, half-days & supervisor logs', category: 'operations' },
    { key: 'reports', name: 'Daily Progress Reports', description: 'Weather logs, site photos, daily execution logs & supervisor submissions', category: 'operations' },
    { key: 'issues', name: 'Site Hazards & Issue Logs', description: 'Safety incident logging, severity triage, photo proofs & resolution tracking', category: 'operations' },
    { key: 'materials', name: 'Materials & Requisitions', description: 'Material inventory, reorder alerts, jobsite requisitions & issue slips', category: 'operations' },
    { key: 'documents', name: 'Drawings & Cloud Documents', description: 'Architectural blueprints, contracts, compliance PDFs & CAD storage', category: 'core' },
    { key: 'expenses', name: 'Petty Cash & Project Expenses', description: 'Site petty cash, fuel/vendor receipts, categorized budget allocations', category: 'finance' },
    { key: 'payments', name: 'Labor Wages & Payroll', description: 'Daily/weekly wage calculations, payment history & payout records', category: 'finance' },
    { key: 'analytics', name: 'Analytics & Executive Reports', description: 'Cross-project KPI dashboards and exportable financial summaries', category: 'governance' },
    { key: 'audit', name: 'Audit Trail & Activity Log', description: 'Immutable record of security, quota, and operational updates', category: 'governance' },
  ];

  featureMatrix = computed<FeatureMatrixItem[]>(() => {
    const list = this.featuresList();
    if (list && list.length > 0) {
      return list.map((f) => ({
        key: f.key,
        name: f.name,
        description: f.description || '',
        category: (f.category as any) || 'operations',
      }));
    }
    return this.defaultFeatureMatrix;
  });

  gridClass = computed(() => {
    const count = this.plans().length;
    if (count === 4) return 'grid-4-cards';
    if (count === 3) return 'grid-3-cards';
    return '';
  });

  // ── Computed Signals ───────────────────────────────────────
  currentPlanId = computed(() => {
    return this.subUsage()?.planId || this.currentSub()?.planId || 1;
  });

  currentPlanName = computed(() => {
    return (
      this.subUsage()?.planDisplayName ||
      this.subUsage()?.planName ||
      this.currentSub()?.planDisplayName ||
      'Free Trial'
    );
  });

  currentPlanPrice = computed(() => {
    return this.subUsage()?.priceMonthly ?? 0;
  });

  isTrialActive = computed(() => {
    return this.subUsage()?.status === 'TRIAL';
  });

  isExpired = computed(() => {
    return this.subUsage()?.status === 'EXPIRED';
  });

  isSuspended = computed(() => {
    return this.subUsage()?.status === 'SUSPENDED';
  });

  daysRemaining = computed(() => {
    return this.subUsage()?.daysRemaining ?? 0;
  });

  isExpiringSoon = computed<boolean>(() => {
    return (
      !this.isExpired() &&
      !this.isSuspended() &&
      this.daysRemaining() > 0 &&
      this.daysRemaining() <= 5
    );
  });

  projectUsagePercent = computed<number>(() => {
    const u = this.subUsage();
    if (!u || !u.maxProjects || u.maxProjects <= 0) return 0;
    return Math.min(100, Math.round((u.currentProjects / u.maxProjects) * 100));
  });

  employeeUsagePercent = computed<number>(() => {
    const u = this.subUsage();
    if (!u || !u.maxEmployees || u.maxEmployees <= 0) return 0;
    return Math.min(100, Math.round((u.currentEmployees / u.maxEmployees) * 100));
  });

  currentStorageMB = computed<number>(() => {
    const bytes = this.subUsage()?.currentStorageBytes || 0;
    return Math.round((bytes / (1024 * 1024)) * 10) / 10;
  });

  storageUsagePercent = computed<number>(() => {
    const u = this.subUsage();
    if (u?.storageUsagePercent !== undefined && u?.storageUsagePercent !== null) {
      return u.storageUsagePercent;
    }
    if (!u || !u.maxStorageMB || u.maxStorageMB <= 0) return 0;
    const currentBytes = u.currentStorageBytes || 0;
    const maxBytes = u.maxStorageMB * 1024 * 1024;
    return Number(((currentBytes / maxBytes) * 100).toFixed(2));
  });

  storageUsageFormatted = computed<string>(() => {
    const u = this.subUsage();
    if (!u) return '0 B / 0 MB';
    const currentStr = u.currentStorageFormatted || formatBytesToStorage(u.currentStorageBytes || 0);
    const maxStr = u.maxStorageFormatted || formatStorage(u.maxStorageMB || 0);
    return `${currentStr} / ${maxStr}`;
  });

  topPlanFeatures(plan: SubscriptionPlanResponseDto): string[] {
    const all = this.parseFeatures(plan.features);
    const matrix = this.featureMatrix();
    const names = all
      .map((k) => matrix.find((m) => m.key.toLowerCase() === k.toLowerCase())?.name)
      .filter((n): n is string => !!n);

    if (names.length > 0) {
      return names.slice(0, 4);
    }

    const pName = plan.name?.toUpperCase() || '';
    if (pName === 'FREE_TRIAL') {
      return [
        'Site & Project Management',
        'Tasks & Work Orders',
        'Workforce Attendance',
        'Daily Progress Reports',
      ];
    } else if (pName === 'BASIC') {
      return [
        'Up to 5 Active Sites',
        'Crew Attendance Tracking',
        'Petty Cash & Expenses',
        'Site Requisitions & Materials',
      ];
    } else if (pName === 'PROFESSIONAL') {
      return [
        'Up to 15 Active Sites',
        'Labor Wages & Payroll',
        'Safety Incident & Hazard Logs',
        'CAD & Drawing ' + BRAND_CONFIG.vaultName,
      ];
    } else {
      return [
        'Multi-Site Project Vaults',
        'Cross-Project KPI Analytics',
        'Immutable Security Audit Log',
        'Priority Platform Support',
      ];
    }
  }

  // Price calculations for selected checkout plan (All-inclusive authoritative pricing)
  checkoutTotalAmount = computed(() => {
    const plan = this.selectedPlan();
    if (!plan) return 0;
    return this.billingCycle() === 'YEARLY' ? plan.priceYearly : plan.priceMonthly;
  });

  checkoutBasePrice = computed(() => {
    const total = this.checkoutTotalAmount();
    if (total === 0) return 0;
    // Base fee before 18% GST (tax inclusive)
    return Math.round((total / 1.18) * 100) / 100;
  });

  checkoutGstAmount = computed(() => {
    const total = this.checkoutTotalAmount();
    const base = this.checkoutBasePrice();
    return Math.round((total - base) * 100) / 100;
  });

  checkoutRenewalDate = computed(() => {
    const now = new Date();
    if (this.billingCycle() === 'YEARLY') {
      now.setFullYear(now.getFullYear() + 1);
    } else {
      now.setMonth(now.getMonth() + 1);
    }
    return now;
  });

  ngOnInit(): void {
    this.loadData();
    if (this.auth.fullName()) {
      this.cardHolder.set(this.auth.fullName()!);
    }
  }

  loadData(): void {
    this.loading.set(true);
    this.error.set("");

    // 1. Fetch platform registered features dynamically
    this.subService.getFeatures().subscribe({
      next: (feats) => {
        if (feats && feats.length > 0) {
          this.featuresList.set(feats.filter((f) => f.isActive));
        }
      },
      error: () => {},
    });

    // 2. Fetch available customer plans dynamically
    this.subService.getPlans(false).subscribe({
      next: (plans) => {
        // Sort plans by price ascending (Free Trial -> Basic -> Professional -> Enterprise)
        const sorted = [...plans].sort((a, b) => a.priceMonthly - b.priceMonthly);
        this.plans.set(sorted);

        // 3. Fetch current tenant usage and subscription
        this.fetchCurrentStatus();
      },
      error: (err) => {
        this.loading.set(false);
        this.error.set(
          err?.error?.message || "Failed to load subscription plans. Please try again."
        );
      },
    });
  }

  fetchCurrentStatus(): void {
    if (this.auth.isSuperAdmin()) {
      this.loading.set(false);
      return;
    }

    this.subService.getMyUsage().subscribe({
      next: (usage) => {
        this.subUsage.set(usage);
        if (!this.userToggledCycle() && usage?.billingCycle) {
          this.billingCycle.set(usage.billingCycle.toUpperCase() === 'YEARLY' ? 'YEARLY' : 'MONTHLY');
        }
        this.loading.set(false);
      },
      error: () => {
        // Fallback to getMySubscription
        this.subService.getMySubscription().subscribe({
          next: (sub) => {
            this.currentSub.set(sub);
            if (!this.userToggledCycle() && sub?.billingCycle) {
              this.billingCycle.set(sub.billingCycle.toUpperCase() === 'YEARLY' ? 'YEARLY' : 'MONTHLY');
            }
            this.loading.set(false);
          },
          error: () => {
            this.loading.set(false);
          },
        });
      },
    });
  }

  // ── Scheduled Downgrade State ──────────────────────────────
  showDowngradeModal = signal<boolean>(false);
  downgradeTargetPlan = signal<SubscriptionPlanResponseDto | null>(null);
  downgradeProcessing = signal<boolean>(false);
  downgradeError = signal<string>("");
  confirmExcessUsage = signal<boolean>(false);
  cancellingDowngrade = signal<boolean>(false);

  // ── Plan Helpers ───────────────────────────────────────────

  isCurrentPlan(plan: SubscriptionPlanResponseDto): boolean {
    const usage = this.subUsage();
    if (usage) {
      if (usage.planId && usage.planId === plan.id) return true;
      if (usage.planName && plan.name && usage.planName.toUpperCase() === plan.name.toUpperCase()) return true;
    }
    const sub = this.currentSub();
    if (sub) {
      if (sub.planId === plan.id) return true;
      if (sub.planName && plan.name && sub.planName.toUpperCase() === plan.name.toUpperCase()) return true;
    }
    return false;
  }

  isFreeTrialPlan(plan: SubscriptionPlanResponseDto): boolean {
    return plan.name?.toUpperCase() === 'FREE_TRIAL' || (plan.priceMonthly === 0 && plan.priceYearly === 0);
  }

  getPlanAction(plan: SubscriptionPlanResponseDto): PlanActionInfo {
    const usage = this.subUsage();
    const sub = this.currentSub();
    const status = usage?.status || sub?.status || 'NONE';
    const isExpired = status === 'EXPIRED';
    const isSuspended = status === 'SUSPENDED';
    const isInactive = isExpired || isSuspended;

    const currentCycle = this.currentBillingCycle();
    const selectedCycle = this.billingCycle();
    const isSame = this.isCurrentPlan(plan);
    const isFreeTrial = this.isFreeTrialPlan(plan);

    // 1. Pending scheduled downgrade to this plan
    if (this.isScheduledDowngrade(plan)) {
      return {
        type: 'DOWNGRADE_SCHEDULED',
        label: 'Downgrade Scheduled (Cancel)',
        shortLabel: 'Downgrade Scheduled (Cancel)',
        icon: 'schedule',
        disabled: false,
        tooltip: `Downgrade to '${plan.displayName}' is scheduled for your next renewal date. Click to cancel and retain your current plan.`,
        cssClass: 'btn-scheduled-downgrade',
      };
    }

    // 2. Active plan match
    if (isSame) {
      if (isInactive) {
        return {
          type: 'RENEW',
          label: `Renew ${plan.displayName}`,
          shortLabel: 'Renew',
          icon: 'refresh',
          disabled: false,
          tooltip: `Reactivate your ${plan.displayName} subscription.`,
          cssClass: 'btn-renew',
        };
      }

      // Free trial has no cycle switching
      if (isFreeTrial) {
        return {
          type: 'CURRENT',
          label: 'Current Plan',
          shortLabel: 'Current Plan',
          icon: 'check_circle',
          disabled: true,
          tooltip: 'This is your active subscription plan.',
          cssClass: 'btn-current',
        };
      }

      // If viewing the same billing cycle as currently subscribed
      if (selectedCycle === currentCycle) {
        return {
          type: 'CURRENT',
          label: 'Current Plan',
          shortLabel: 'Current Plan',
          icon: 'check_circle',
          disabled: true,
          tooltip: `This is your current active plan (${currentCycle === 'YEARLY' ? 'Annual' : 'Monthly'} Billing).`,
          cssClass: 'btn-current',
        };
      }

      // Viewing different billing cycle for current plan -> allow switching billing cycle!
      const targetCycleName = selectedCycle === 'YEARLY' ? 'Annual' : 'Monthly';
      return {
        type: 'SWITCH_CYCLE',
        label: `Switch to ${targetCycleName}`,
        shortLabel: `Switch to ${targetCycleName}`,
        icon: 'swap_horiz',
        disabled: false,
        tooltip: `Switch your ${plan.displayName} subscription to ${targetCycleName.toLowerCase()} billing.`,
        cssClass: 'btn-switch-cycle',
      };
    }

    // 3. Free Trial tier (when user is not currently on active Free Trial)
    if (isFreeTrial) {
      return {
        type: 'TRIAL_COMPLETED',
        label: 'Trial Completed',
        shortLabel: 'Trial Completed',
        icon: 'check',
        disabled: true,
        tooltip: 'Free trial was already completed by your organization and cannot be re-activated.',
        cssClass: 'btn-trial-used',
      };
    }

    // 4. Inactive subscription (expired / suspended / none) on other paid plans
    if (isInactive) {
      return {
        type: 'UPGRADE',
        label: `Subscribe to ${plan.displayName}`,
        shortLabel: 'Subscribe',
        icon: 'rocket_launch',
        disabled: false,
        tooltip: `Subscribe to ${plan.displayName}.`,
        cssClass: 'btn-upgrade',
      };
    }

    // 5. Active subscription on a different plan: calculate upgrade vs downgrade
    const currentPlanObj = this.plans().find((p) => this.isCurrentPlan(p));
    const currentMonthlyPrice = currentPlanObj ? currentPlanObj.priceMonthly : this.currentPlanPrice();
    const targetMonthlyPrice = plan.priceMonthly;

    if (targetMonthlyPrice > currentMonthlyPrice) {
      return {
        type: 'UPGRADE',
        label: `Upgrade to ${plan.displayName}`,
        shortLabel: 'Upgrade',
        icon: 'rocket_launch',
        disabled: false,
        tooltip: `Upgrade to ${plan.displayName} with higher limits and immediate activation.`,
        cssClass: 'btn-upgrade',
      };
    } else if (targetMonthlyPrice < currentMonthlyPrice) {
      return {
        type: 'DOWNGRADE',
        label: `Downgrade to ${plan.displayName}`,
        shortLabel: 'Downgrade',
        icon: 'arrow_downward',
        disabled: false,
        tooltip: `Schedule a downgrade to ${plan.displayName} for your next billing cycle with ₹0 charged today.`,
        cssClass: 'btn-downgrade',
      };
    } else {
      // Same price tier (fallback to resource limits comparison)
      const isHigherResource = plan.maxProjects > (currentPlanObj?.maxProjects ?? 0);
      return {
        type: isHigherResource ? 'UPGRADE' : 'DOWNGRADE',
        label: isHigherResource ? `Upgrade to ${plan.displayName}` : `Downgrade to ${plan.displayName}`,
        shortLabel: isHigherResource ? 'Upgrade' : 'Downgrade',
        icon: isHigherResource ? 'rocket_launch' : 'arrow_downward',
        disabled: false,
        tooltip: `${isHigherResource ? 'Upgrade' : 'Downgrade'} to ${plan.displayName}.`,
        cssClass: isHigherResource ? 'btn-upgrade' : 'btn-downgrade',
      };
    }
  }

  handlePlanAction(plan: SubscriptionPlanResponseDto): void {
    const action = this.getPlanAction(plan);
    if (action.disabled) return;

    switch (action.type) {
      case 'DOWNGRADE_SCHEDULED':
        this.cancelDowngrade();
        break;
      case 'DOWNGRADE':
        this.openDowngradeModal(plan);
        break;
      case 'UPGRADE':
      case 'SWITCH_CYCLE':
      case 'RENEW':
        this.openCheckout(plan);
        break;
    }
  }

  isTrialCompletedOrExpired(plan: SubscriptionPlanResponseDto): boolean {
    return this.getPlanAction(plan).type === 'TRIAL_COMPLETED';
  }

  isTrialCompleted(plan: SubscriptionPlanResponseDto): boolean {
    return this.isTrialCompletedOrExpired(plan);
  }

  isScheduledDowngrade(plan: SubscriptionPlanResponseDto): boolean {
    const u = this.subUsage() || this.currentSub();
    return u?.scheduledDowngradePlanId === plan.id;
  }

  isRecommended(plan: SubscriptionPlanResponseDto): boolean {
    return (
      plan.name?.toUpperCase() === 'PROFESSIONAL' ||
      plan.displayName?.toLowerCase().includes('professional') ||
      plan.displayName?.toLowerCase().includes('pro')
    );
  }

  isUpgrade(plan: SubscriptionPlanResponseDto): boolean {
    return this.getPlanAction(plan).type === 'UPGRADE';
  }

  isDowngrade(plan: SubscriptionPlanResponseDto): boolean {
    return this.getPlanAction(plan).type === 'DOWNGRADE';
  }

  hasExcessUsage(plan: SubscriptionPlanResponseDto): boolean {
    const usage = this.subUsage();
    if (!usage) return false;
    const excessProjects = plan.maxProjects > 0 && usage.currentProjects > plan.maxProjects;
    const excessWorkers = plan.maxEmployees > 0 && usage.currentEmployees > plan.maxEmployees;
    return excessProjects || excessWorkers;
  }

  parseFeatures(featuresJson?: string): string[] {
    if (!featuresJson) return [];
    try {
      const parsed = JSON.parse(featuresJson);
      return Array.isArray(parsed) ? parsed : [];
    } catch {
      return featuresJson.split(",").map((f) => f.trim().toLowerCase());
    }
  }

  planHasFeature(plan: SubscriptionPlanResponseDto, featureKey: string): boolean {
    const feats = this.parseFeatures(plan.features);
    return feats.includes(featureKey.toLowerCase());
  }

  // ── Downgrade Flow ─────────────────────────────────────────

  openDowngradeModal(plan: SubscriptionPlanResponseDto): void {
    this.downgradeTargetPlan.set(plan);
    this.downgradeError.set("");
    this.confirmExcessUsage.set(false);
    this.showDowngradeModal.set(true);
  }

  closeDowngradeModal(): void {
    if (this.downgradeProcessing()) return;
    this.showDowngradeModal.set(false);
    this.downgradeTargetPlan.set(null);
    this.downgradeError.set("");
  }

  confirmScheduledDowngrade(): void {
    const plan = this.downgradeTargetPlan();
    if (!plan) return;

    if (this.hasExcessUsage(plan) && !this.confirmExcessUsage()) {
      this.downgradeError.set(
        "Please acknowledge that quota adjustments will apply when the downgrade takes effect."
      );
      return;
    }

    this.downgradeProcessing.set(true);
    this.downgradeError.set("");

    this.subService.scheduleDowngrade({
      planId: plan.id,
      confirmQuotaExcess: this.confirmExcessUsage(),
      reason: "Customer requested downgrade via pricing page",
    }).subscribe({
      next: () => {
        this.downgradeProcessing.set(false);
        this.showDowngradeModal.set(false);
        this.downgradeTargetPlan.set(null);
        this.toast.success(
          `Downgrade to '${plan.displayName}' scheduled for your next billing cycle. No payment charged today.`
        );
        this.fetchCurrentStatus();
      },
      error: (err: any) => {
        this.downgradeProcessing.set(false);
        this.downgradeError.set(
          err?.error?.message || "Failed to schedule downgrade. Please try again."
        );
      },
    });
  }

  cancelDowngrade(): void {
    this.cancellingDowngrade.set(true);
    this.subService.cancelScheduledDowngrade().subscribe({
      next: () => {
        this.cancellingDowngrade.set(false);
        this.toast.success(
          "Scheduled downgrade has been cancelled. Your current plan will renew normally."
        );
        this.fetchCurrentStatus();
      },
      error: (err: any) => {
        this.cancellingDowngrade.set(false);
        this.toast.error(
          err?.error?.message || "Failed to cancel scheduled downgrade."
        );
      },
    });
  }

  // ── Checkout Flow ──────────────────────────────────────────

  openCheckout(plan: SubscriptionPlanResponseDto): void {
    const action = this.getPlanAction(plan);
    if (action.disabled) {
      return;
    }
    this.selectedPlan.set(plan);
    this.checkoutError.set("");
    this.confirmDowngrade.set(false);
    this.showCheckoutModal.set(true);
  }

  closeCheckout(): void {
    if (this.processing()) return;
    this.showCheckoutModal.set(false);
    this.selectedPlan.set(null);
    this.checkoutError.set("");
  }

  async confirmSubscription(): Promise<void> {
    const plan = this.selectedPlan();
    if (!plan) return;

    // Check downgrade confirmation guard
    if (this.hasExcessUsage(plan) && !this.confirmDowngrade()) {
      this.checkoutError.set(
        "Please acknowledge and confirm the downgrade policy before proceeding."
      );
      return;
    }

    this.processing.set(true);
    this.checkoutError.set("");

    // 1. Initialize Authoritative Razorpay Checkout Session on Backend
    this.subService.createCheckoutSession({
      planId: plan.id,
      billingCycle: this.billingCycle(),
      confirmDowngrade: this.confirmDowngrade()
    }).subscribe({
      next: async (session: CheckoutSessionResponseDto) => {
        // Free Trial: activates without gateway charge
        if (session.isFreeTrial) {
          this.verifyAndActivatePayment({
            planId: plan.id,
            billingCycle: 'MONTHLY',
            razorpayPaymentId: 'FREE_TRIAL_ALLOCATION',
            razorpaySignature: 'FREE_TRIAL_ALLOCATION'
          });
          return;
        }

        // Load official Razorpay Checkout SDK
        const isLoaded = await this.subService.loadRazorpayScript();

        if (isLoaded && typeof (window as any).Razorpay !== 'undefined' && session.keyId) {
          try {
            const options: any = {
              key: session.keyId,
              name: this.brand.name || 'SiteSync',
              description: `${session.planDisplayName} (${session.billingCycle}) Plan`,
              prefill: {
                name: session.prefill?.name || '',
                email: session.prefill?.email || '',
                contact: session.prefill?.contact || ''
              },
              notes: session.notes,
              theme: {
                color: '#f97316'
              },
              handler: (response: any) => {
                // Critical Security Rule: Never trust frontend popup alone.
                // Always post cryptographic signature to backend for authoritative verification!
                this.verifyAndActivatePayment({
                  planId: session.planId,
                  billingCycle: session.billingCycle,
                  razorpayPaymentId: response.razorpay_payment_id,
                  razorpayOrderId: response.razorpay_order_id || session.orderId,
                  razorpaySubscriptionId: response.razorpay_subscription_id || session.subscriptionId,
                  razorpaySignature: response.razorpay_signature
                });
              },
              modal: {
                ondismiss: () => {
                  this.processing.set(false);
                  this.toast.info('Razorpay checkout window was closed.');
                }
              }
            };

            // If an Order ID is present, attach order_id, amount, and currency for Universal checkout (UPI, QR, Cards, Netbanking)
            if (session.orderId) {
              options.order_id = session.orderId;
              options.amount = session.amountSubunits;
              options.currency = session.currency || 'INR';
            } else if (session.subscriptionId) {
              // Recurring subscription mode fallback
              options.subscription_id = session.subscriptionId;
            }

            const rzp = new (window as any).Razorpay(options);
            rzp.on('payment.failed', (failResponse: any) => {
              this.processing.set(false);
              const reason = failResponse.error?.description || 'Payment was declined by payment gateway/bank.';
              this.checkoutError.set(reason);
              this.toast.error(`Payment failed: ${reason}`);
            });
            rzp.open();
            return;
          } catch (err: any) {
            console.error("Could not launch Razorpay popup:", err);
            this.checkoutError.set(`Could not open Razorpay checkout: ${err?.message || err}`);
            this.processing.set(false);
            return;
          }
        }

        // If KeyId is empty, notify the user with clear instructions
        if (!session.keyId) {
          this.processing.set(false);
          this.checkoutError.set(
            "Razorpay payment gateway is not yet configured. Please set RAZORPAY_KEY_ID and RAZORPAY_KEY_SECRET in backend/.env to enable live/test checkout."
          );
          return;
        }

        this.processing.set(false);
        this.checkoutError.set("Failed to load Razorpay checkout script. Please check your internet connection.");
      },
      error: (err) => {
        this.processing.set(false);
        this.checkoutError.set(
          err?.error?.message ||
            "Unable to initialize payment session. Please verify details and try again."
        );
      }
    });
  }

  verifyAndActivatePayment(dto: VerifyPaymentDto): void {
    this.verifyingPayment.set(true);
    this.subService.verifyPayment(dto).subscribe({
      next: (res) => {
        this.verifyingPayment.set(false);
        this.processing.set(false);
        this.showCheckoutModal.set(false);
        this.purchasedPlan.set(res);
        this.invoiceNumber.set(
          `INV-${new Date().getFullYear()}${String(new Date().getMonth() + 1).padStart(2, "0")}-${String(res.orgId).padStart(3, "0")}-${String(res.id).padStart(3, "0")}`
        );
        this.showSuccessModal.set(true);
        this.toast.success(
          `Subscription to '${res.planDisplayName}' successfully verified and activated!`
        );

        // Refresh subscription usage data in background
        this.fetchCurrentStatus();
      },
      error: (err) => {
        this.verifyingPayment.set(false);
        this.processing.set(false);
        this.checkoutError.set(
          err?.error?.message ||
            "Payment verification failed. If money was debited, it will be refunded or synced via webhook."
        );
        this.toast.error("Payment verification failed.");
      }
    });
  }

  closeSuccessModal(): void {
    this.showSuccessModal.set(false);
  }

  goToSettings(): void {
    this.showSuccessModal.set(false);
    this.router.navigate(["/settings"], { queryParams: { tab: "subscription" } });
  }

  goToDashboard(): void {
    this.showSuccessModal.set(false);
    this.router.navigate(["/"]);
  }

  scrollToPlans(): void {
    const el = document.getElementById("available-plans");
    if (el) {
      el.scrollIntoView({ behavior: "smooth", block: "start" });
    }
  }

  scrollToFeatures(): void {
    const el = document.getElementById("feature-matrix-table");
    if (el) {
      el.scrollIntoView({ behavior: "smooth", block: "start" });
    }
  }

  renewCurrentPlan(): void {
    const current = this.plans().find((p) => this.isCurrentPlan(p));
    if (current) {
      this.openCheckout(current);
    } else {
      this.scrollToPlans();
    }
  }
}
