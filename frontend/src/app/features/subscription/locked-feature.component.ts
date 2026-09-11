import {
  Component,
  OnInit,
  ChangeDetectionStrategy,
  inject,
  signal,
  computed,
  DestroyRef,
} from "@angular/core";
import { takeUntilDestroyed } from "@angular/core/rxjs-interop";
import { CommonModule } from "@angular/common";
import { ActivatedRoute, Router, Params } from "@angular/router";
import { AuthService } from "../../core/services/auth.service";
import { SubscriptionService } from "../../core/services/api/subscription.service";
import { BRAND_CONFIG } from "../../core/constants/brand.constants";

interface FeatureDetail {
  key: string;
  name: string;
  icon: string;
  badge: string;
  minPlan: string;
  description: string;
  benefits: string[];
}

@Component({
  selector: "ss-locked-feature",
  standalone: true,
  imports: [CommonModule],
  templateUrl: "./locked-feature.component.html",
  styleUrl: "./locked-feature.component.scss",
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LockedFeatureComponent implements OnInit {
  readonly brand = BRAND_CONFIG;
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private destroyRef = inject(DestroyRef);
  auth = inject(AuthService);
  subSvc = inject(SubscriptionService);

  featureKey = signal<string>("feature");

  private readonly featureCatalog: Record<string, FeatureDetail> = {
    tasks: {
      key: "tasks",
      name: "Tasks & Work Orders",
      icon: "task_alt",
      badge: "Basic, Professional & Enterprise",
      minPlan: "Basic",
      description:
        "Assign daily construction tasks, track real-time field progress, manage work orders, and verify crew execution.",
      benefits: [
        "Create, prioritize, and assign daily work orders to crews and supervisors",
        "Track live task completion rates with status boards and checklists",
        "Manage subtasks, field deadlines, and supervisor sign-offs",
        "Integrated linking with site progress reports and workforce turnout",
      ],
    },
    attendance: {
      key: "attendance",
      name: "Workforce Attendance",
      icon: "fact_check",
      badge: "Basic, Professional & Enterprise",
      minPlan: "Basic",
      description:
        "Digital crew check-in, shift tracking, overtime records, and daily turnout tracking for accurate wage computation.",
      benefits: [
        "Daily digital crew attendance with one-click bulk check-in",
        "Shift hours, half-day tracking, and overtime hour computations",
        "Real-time visibility into active on-site workforce headcount",
        "Direct automated integration with labor payroll and payments",
      ],
    },
    projects: {
      key: "projects",
      name: "Projects & Site Management",
      icon: "construction",
      badge: "Basic, Professional & Enterprise",
      minPlan: "Basic",
      description:
        "Centralized multi-site operational control, phase milestones, client specifications, and workforce allocations.",
      benefits: [
        "Multi-project lifecycle setup, geo-location, and status tracking",
        "Phase breakdown, milestone scheduling, and deliverables management",
        "Site supervisor and field crew workforce allocations",
        "Unified site document repository and real-time activity stream",
      ],
    },
    reports: {
      key: "reports",
      name: "Daily Progress Reports",
      icon: "history_edu",
      badge: "Professional & Enterprise",
      minPlan: "Professional",
      description:
        "Comprehensive site progress tracking with weather logs, execution narratives, workforce turnout, and photo documentation.",
      benefits: [
        "Digital site diaries and multi-section progress reporting",
        "Supervisor-to-manager submission and approval workflows",
        "Automated PDF export for client distribution and audits",
        "Historical worklogs with photo evidence and sign-offs",
      ],
    },
    materials: {
      key: "materials",
      name: "Materials & Inventory Management",
      icon: "inventory_2",
      badge: "Professional & Enterprise",
      minPlan: "Professional",
      description:
        "End-to-end inventory control, material requisitions, stock receipts, and consumption tracking for all job sites.",
      benefits: [
        "Real-time stock level monitoring across multiple store rooms",
        "Material request approvals and dispatch tracking",
        "Low-stock alerts to prevent costly project work stoppages",
        "Usage ledger and wastage analytics per project",
      ],
    },
    documents: {
      key: "documents",
      name: "Drawings & Engineering Vault",
      icon: "folder",
      badge: "Professional & Enterprise",
      minPlan: "Professional",
      description:
        "Centralized, version-controlled " + BRAND_CONFIG.vaultName + " for architectural blueprints, structural drawings, contracts, and permits.",
      benefits: [
        "Instant site access to CAD files, structural revisions, and drawings",
        "Granular folder organization per project and phase",
        "Revision tracking to ensure crews build with approved specs",
        "Secure digital compliance storage with full download encryption",
      ],
    },
    expenses: {
      key: "expenses",
      name: "Site Expenses & Budgeting",
      icon: "receipt_long",
      badge: "Basic, Professional & Enterprise",
      minPlan: "Basic",
      description:
        "Site-level expenditure tracking, petty cash management, fuel receipts, and categorized budget monitoring.",
      benefits: [
        "Receipt image uploads with instantaneous mobile submission",
        "Categorized expense ledgers by vendor, material, and site",
        "Budget threshold notifications and variance analysis",
        "Complete export for accounting reconciliations and tax filing",
      ],
    },
    payments: {
      key: "payments",
      name: "Labor Wages & Payroll",
      icon: "payments",
      badge: "Basic, Professional & Enterprise",
      minPlan: "Basic",
      description:
        "Automated wage computations, weekly payouts, pay stubs, advances, and payment records.",
      benefits: [
        "Attendance-linked daily and overtime wage calculations",
        "Direct wage payment tracking with transaction proofs",
        "Advance payment ledgers and worker settlement summaries",
        "Labor payroll compliance records and batch receipts",
      ],
    },
    issues: {
      key: "issues",
      name: "Site Hazards & Incident Logging",
      icon: "report_problem",
      badge: "Enterprise",
      minPlan: "Enterprise",
      description:
        "Safety incident documentation, hazard triage, priority assignment, and photo-proven corrective resolutions.",
      benefits: [
        "Immediate safety incident escalation to senior management",
        "Severity matrix with SLA tracking for corrective actions",
        "Photo proof verification prior to incident closure",
        "Zero-accident compliance tracking across sites",
      ],
    },
    analytics: {
      key: "analytics",
      name: "Advanced Reports & Analytics",
      icon: "analytics",
      badge: "Enterprise",
      minPlan: "Enterprise",
      description:
        "Executive business intelligence, cross-project margin analytics, burn rates, and workforce productivity insights.",
      benefits: [
        "Cross-project KPI dashboards and margin health charts",
        "Vendor cost trends and material consumption forecasts",
        "Workforce productivity heatmaps and attendance ratios",
        "Executive PDF export for board and investor reporting",
      ],
    },
    audit: {
      key: "audit",
      name: "Audit Trail & Compliance Logs",
      icon: "history",
      badge: "Enterprise",
      minPlan: "Enterprise",
      description:
        "Immutable enterprise-grade audit trail recording every entity change, role action, and security event.",
      benefits: [
        "Complete chronological activity audit with diff snapshots",
        "User accountability with IP address and timestamp forensic records",
        "Compliance readiness for ISO and regulatory audits",
        "Tamper-proof storage of sensitive corporate events",
      ],
    },
  };

  featureInfo = computed(() => {
    const rawKey = this.featureKey() || "feature";
    const key = rawKey.toLowerCase().trim();
    return (
      this.featureCatalog[key] || {
        key,
        name: key.toUpperCase() + " Module",
        icon: "lock",
        badge: "Premium Upgrade",
        minPlan: "Higher Tier",
        description:
          "This specialized module is not enabled in your organization's current subscription tier.",
        benefits: [
          "Enhanced operational workflows and specialized site tooling",
          "Automated cloud data synchronization and team access",
          "Role-based permission integration and field controls",
          "Priority operational performance and support",
        ],
      }
    );
  });

  hasActiveSubscription = computed(() => {
    const usage = this.subSvc.subUsage();
    return (
      !!usage &&
      usage.status !== "NONE" &&
      usage.status !== "EXPIRED" &&
      usage.status !== "SUSPENDED" &&
      !!(usage.planName || usage.planDisplayName)
    );
  });

  currentPlanName = computed(() => {
    const usage = this.subSvc.subUsage();
    if (!usage || usage.status === "NONE" || (!usage.planName && !usage.planDisplayName)) {
      return "No Active Plan";
    }
    if (usage.status === "EXPIRED") {
      return `${usage.planDisplayName || usage.planName} (Expired)`;
    }
    if (usage.status === "SUSPENDED") {
      return `${usage.planDisplayName || usage.planName} (Suspended)`;
    }
    return usage.planDisplayName || usage.planName || "Free Trial";
  });

  ngOnInit(): void {
    this.route.queryParams
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((params: Params) => {
        if (params["feature"]) {
          this.featureKey.set(params["feature"]);
        }
      });

    // Ensure subscription usage is loaded to show correct current plan
    this.subSvc
      .ensureFeaturesLoaded()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe();
  }

  goToUpgrade(): void {
    this.router.navigate(["/subscription"]);
  }

  goBack(): void {
    this.router.navigate(["/"]);
  }
}
