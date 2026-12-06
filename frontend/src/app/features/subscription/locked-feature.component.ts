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
  restrictionMessage: string;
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
        "Assign daily construction tasks, track field progress, and verify work completed by your crew.",
      restrictionMessage:
        "Tasks & Work Orders is not included in your {plan} plan. Upgrade your subscription to assign work orders and track daily task progress.",
      benefits: [
        "Create and assign daily tasks to crews and site supervisors.",
        "Track live task progress with simple status updates and checklists.",
        "Manage subtasks, deadlines, and supervisor sign-offs.",
        "Link tasks directly with daily reports and worker turnout.",
      ],
    },
    attendance: {
      key: "attendance",
      name: "Workforce Attendance",
      icon: "fact_check",
      badge: "Basic, Professional & Enterprise",
      minPlan: "Basic",
      description:
        "Mark daily crew attendance, track shift hours, and record overtime for accurate wage payouts.",
      restrictionMessage:
        "Your {plan} plan does not include Workforce Attendance. Upgrade your plan to record daily crew attendance and shift hours.",
      benefits: [
        "Mark daily crew attendance with quick bulk check-in.",
        "Track shift hours, half days, and overtime automatically.",
        "See live headcount across all active construction sites.",
        "Connect attendance records directly to labor wage calculations.",
      ],
    },
    projects: {
      key: "projects",
      name: "Projects & Site Management",
      icon: "construction",
      badge: "Basic, Professional & Enterprise",
      minPlan: "Basic",
      description:
        "Manage construction sites, project budgets, milestones, and assigned teams in one place.",
      restrictionMessage:
        "Projects & Site Management is not included in your {plan} plan. Upgrade your subscription to manage sites, budgets, and assigned teams.",
      benefits: [
        "Set up construction sites with locations, budgets, and status tracking.",
        "Track project progress, schedules, and key milestones.",
        "Assign supervisors and workers to specific project sites.",
        "Keep site activity and project files organized together.",
      ],
    },
    reports: {
      key: "reports",
      name: "Daily Progress Reports",
      icon: "history_edu",
      badge: "Professional & Enterprise",
      minPlan: "Professional",
      description:
        "Log daily site work, weather conditions, crew attendance, and progress photos from the field.",
      restrictionMessage:
        "Your {plan} plan does not include Daily Progress Reports. Upgrade your subscription to submit and review daily site reports.",
      benefits: [
        "Create structured daily site reports with weather and work logs.",
        "Review and approve supervisor submissions from the field.",
        "Export daily progress reports as PDFs for clients and records.",
        "Keep a complete history of daily work and site photos.",
      ],
    },
    materials: {
      key: "materials",
      name: "Materials & Inventory Management",
      icon: "inventory_2",
      badge: "Professional & Enterprise",
      minPlan: "Professional",
      description:
        "Track site material stock, approve material requests, and monitor inventory usage across projects.",
      restrictionMessage:
        "Materials & Inventory Management is not available on your {plan} plan. Upgrade your subscription to track stock and manage material requests.",
      benefits: [
        "Monitor live material stock levels across project sites.",
        "Review, approve, and track site material requests.",
        "Get low-stock alerts before work is delayed on site.",
        "Track material deliveries, issues, and usage per project.",
      ],
    },
    documents: {
      key: "documents",
      name: "Drawings & Engineering Vault",
      icon: "folder",
      badge: "Professional & Enterprise",
      minPlan: "Professional",
      description:
        "Store architectural drawings, blueprints, contracts, and site permits securely in one place.",
      restrictionMessage:
        "Your {plan} plan does not include Drawings & Engineering Vault. Upgrade your plan to store and share drawings and project documents.",
      benefits: [
        "Share blueprints, drawings, and project files with your site team.",
        "Organize documents cleanly into project folders.",
        "Keep track of drawing revisions so crews use the latest files.",
        "Store contracts, permits, and compliance files safely in the cloud.",
      ],
    },
    expenses: {
      key: "expenses",
      name: "Site Expenses & Budgeting",
      icon: "receipt_long",
      badge: "Basic, Professional & Enterprise",
      minPlan: "Basic",
      description:
        "Record daily site expenses, manage petty cash, upload bills, and monitor project budgets.",
      restrictionMessage:
        "Site Expenses & Budgeting is not included in your {plan} plan. Upgrade your plan to record site expenses and track project spending.",
      benefits: [
        "Upload expense bills and receipts directly from the site.",
        "Organize spending by category, vendor, and project.",
        "Compare site spending against your project budget.",
        "Keep clean expense records for accounts and reviews.",
      ],
    },
    payments: {
      key: "payments",
      name: "Labor Wages & Payroll",
      icon: "payments",
      badge: "Basic, Professional & Enterprise",
      minPlan: "Basic",
      description:
        "Calculate worker wages, track advance payments, and record payroll payouts clearly.",
      restrictionMessage:
        "Your {plan} plan does not include Labor Wages & Payroll. Upgrade your subscription to manage worker wages and payouts.",
      benefits: [
        "Calculate daily wages from attendance and overtime records.",
        "Record wage payouts with payment modes and reference numbers.",
        "Track worker advance payments and pending balances.",
        "View clear payment history and summaries for every worker.",
      ],
    },
    issues: {
      key: "issues",
      name: "Site Hazards & Incident Logging",
      icon: "report_problem",
      badge: "Enterprise",
      minPlan: "Enterprise",
      description:
        "Report safety issues, track incidents, and manage corrective actions.",
      restrictionMessage:
        "Your {plan} plan does not include Site Hazards & Incident Logging. Upgrade your plan to unlock this feature for your team.",
      benefits: [
        "Quickly report serious safety issues to senior managers.",
        "Track issue severity and deadlines for fixing problems.",
        "Add photos as proof before closing an incident.",
        "Track safety performance across all project sites.",
      ],
    },
    analytics: {
      key: "analytics",
      name: "Advanced Reports & Analytics",
      icon: "analytics",
      badge: "Enterprise",
      minPlan: "Enterprise",
      description:
        "View cross-project cost summaries, budget trends, and workforce productivity reports.",
      restrictionMessage:
        "Advanced Reports & Analytics is not included in your {plan} plan. Upgrade your subscription to view project and workforce analytics.",
      benefits: [
        "Compare budgets, expenses, and progress across all projects.",
        "Spot spending trends and material costs early.",
        "Review workforce attendance and productivity patterns.",
        "Export summary reports for management reviews.",
      ],
    },
    audit: {
      key: "audit",
      name: "Audit Trail & Compliance Logs",
      icon: "history",
      badge: "Enterprise",
      minPlan: "Enterprise",
      description:
        "Track every important update, user action, and security change across your company workspace.",
      restrictionMessage:
        "Your {plan} plan does not include Audit Trail & Compliance Logs. Upgrade your subscription to view workspace activity and audit logs.",
      benefits: [
        "Review a timeline of all key changes made across projects.",
        "See which user performed each action, along with time and IP details.",
        "Keep reliable records for internal reviews and compliance checks.",
        "Protect important workspace history in a tamper-resistant log.",
      ],
    },
  };

  featureInfo = computed(() => {
    const rawKey = this.featureKey() || "feature";
    const key = rawKey.toLowerCase().trim();
    const fallbackName = key.toUpperCase() + " Module";
    return (
      this.featureCatalog[key] || {
        key,
        name: fallbackName,
        icon: "lock",
        badge: "Premium Upgrade",
        minPlan: "Higher Tier",
        description:
          "This module is not included in your current subscription plan.",
        restrictionMessage: `${fallbackName} is not included in your {plan} plan. Upgrade your subscription to access it.`,
        benefits: [
          "Access specialized tools for your construction projects.",
          "Sync project updates across your field and office teams.",
          "Manage permissions cleanly by team role.",
          "Unlock full module capabilities in your workspace.",
        ],
      }
    );
  });

  ownerPlanMessage = computed(() => {
    const template = this.featureInfo().restrictionMessage;
    return template.replace("{plan}", this.currentPlanName());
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
