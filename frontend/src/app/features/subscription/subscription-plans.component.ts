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
} from "../../core/models/subscription.models";
import {
  ToastService,
  BadgeComponent,
} from "../../shared/components/ui.components";
import { InrFormatPipe, SsDatePipe } from "../../shared/pipes/format.pipe";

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

  // Billing Cycle Toggle: MONTHLY or YEARLY
  billingCycle = signal<'MONTHLY' | 'YEARLY'>('MONTHLY');

  // Checkout Modal State
  selectedPlan = signal<SubscriptionPlanResponseDto | null>(null);
  showCheckoutModal = signal<boolean>(false);
  paymentMethod = signal<'UPI' | 'CARD' | 'NET_BANKING'>('UPI');
  confirmDowngrade = signal<boolean>(false);
  processing = signal<boolean>(false);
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

  // ── Dynamic Feature Registry ───────────────────────────────
  featuresList = signal<SubscriptionFeatureDto[]>([]);

  private readonly defaultFeatureMatrix: FeatureMatrixItem[] = [
    { key: 'projects', name: 'Site & Project Management', description: 'Real-time project tracking, site codes, milestones & timelines', category: 'core' },
    { key: 'tasks', name: 'Tasks & Work Orders', description: 'Supervisor task dispatch, priorities, due dates & checklist tracking', category: 'operations' },
    { key: 'attendance', name: 'Workforce Attendance & Roll', description: 'Daily muster roll, present/absent logs, half-days & supervisor check-in', category: 'operations' },
    { key: 'reports', name: 'Daily Progress Reports (DPR)', description: 'Weather logs, site photos, daily execution logs & supervisor submissions', category: 'operations' },
    { key: 'issues', name: 'Site Hazards & Issue Logs', description: 'Safety incident logging, severity triage, photo proofs & resolution tracking', category: 'operations' },
    { key: 'materials', name: 'Materials & Indent Requests', description: 'Material inventory, reorder alerts, site requisitions & issue slips', category: 'operations' },
    { key: 'documents', name: 'Drawings & Cloud Documents', description: 'Architectural blueprints, contracts, compliance PDFs & CAD storage', category: 'core' },
    { key: 'expenses', name: 'Petty Cash & Project Expenses', description: 'Site petty cash, fuel/vendor receipts, categorized budget allocations', category: 'finance' },
    { key: 'payments', name: 'Wage Disbursals & Labour Payroll', description: 'Daily/weekly wage calculations, payment history & cash payout records', category: 'finance' },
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

  // Price calculations for selected checkout plan
  checkoutBasePrice = computed(() => {
    const plan = this.selectedPlan();
    if (!plan) return 0;
    return this.billingCycle() === 'YEARLY' ? plan.priceYearly : plan.priceMonthly;
  });

  checkoutGstAmount = computed(() => {
    const base = this.checkoutBasePrice();
    if (base === 0) return 0;
    // 18% GST standard calculation
    return Math.round(base * 0.18);
  });

  checkoutTotalAmount = computed(() => {
    return this.checkoutBasePrice() + this.checkoutGstAmount();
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
    this.subService.getMyUsage().subscribe({
      next: (usage) => {
        this.subUsage.set(usage);
        this.loading.set(false);
      },
      error: () => {
        // Fallback to getMySubscription
        this.subService.getMySubscription().subscribe({
          next: (sub) => {
            this.currentSub.set(sub);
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

  isTrialCompletedOrExpired(plan: SubscriptionPlanResponseDto): boolean {
    if (!this.isFreeTrialPlan(plan)) return false;

    // If currently on active Free Trial, it is current plan
    if (this.isCurrentPlan(plan) && !this.isExpired() && this.isTrialActive()) {
      return false;
    }

    const usage = this.subUsage();
    if (usage?.hasUsedTrial === true || usage?.isTrialEligible === false) {
      return true;
    }

    const currentPrice = this.currentPlanPrice();
    const currentStatus = usage?.status || this.currentSub()?.status;
    if (currentPrice > 0 || currentStatus === 'ACTIVE' || currentStatus === 'EXPIRED') {
      return true;
    }

    return false;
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
    if (this.isCurrentPlan(plan)) return false;
    if (this.isFreeTrialPlan(plan)) return false;
    
    // If current subscription is expired or suspended, all paid plans are purchasable
    if (this.isExpired() || this.isSuspended()) return true;

    const currentPrice = this.currentPlanPrice();
    return plan.priceMonthly > currentPrice;
  }

  isDowngrade(plan: SubscriptionPlanResponseDto): boolean {
    if (this.isCurrentPlan(plan)) return false;
    if (this.isFreeTrialPlan(plan)) return false;
    if (this.isScheduledDowngrade(plan)) return false;

    // If expired or suspended, user has no active plan to downgrade from; it's a purchase
    if (this.isExpired() || this.isSuspended()) return false;

    const currentPrice = this.currentPlanPrice();
    return plan.priceMonthly < currentPrice;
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
    if (this.isCurrentPlan(plan) && !this.isExpired() && !this.isSuspended()) {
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

  confirmSubscription(): void {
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

    const ref = `SIM-${this.paymentMethod()}-${Date.now().toString().slice(-6)}`;

    const dto: SubscribePlanDto = {
      planId: plan.id,
      billingCycle: this.billingCycle(),
      paymentMethod: this.paymentMethod(),
      paymentReference: ref,
      confirmDowngrade: this.confirmDowngrade(),
    };

    this.subService.subscribeToPlan(dto).subscribe({
      next: (res) => {
        this.processing.set(false);
        this.showCheckoutModal.set(false);
        this.purchasedPlan.set(res);
        this.invoiceNumber.set(
          `INV-${new Date().getFullYear()}${String(new Date().getMonth() + 1).padStart(2, "0")}-${String(res.orgId).padStart(3, "0")}-${String(res.id).padStart(3, "0")}`
        );
        this.showSuccessModal.set(true);
        this.toast.success(
          `Subscription to '${plan.displayName}' successfully activated!`
        );

        // Refresh usage data in background
        this.fetchCurrentStatus();
      },
      error: (err) => {
        this.processing.set(false);
        this.checkoutError.set(
          err?.error?.message ||
            "Unable to process subscription. Please check your payment details or contact support."
        );
      },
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
}
