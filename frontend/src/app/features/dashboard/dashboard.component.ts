// src/app/features/dashboard/dashboard.component.ts
import {
  Component,
  OnInit,
  inject,
  signal,
  computed,
  ChangeDetectionStrategy,
} from "@angular/core";
import { CommonModule } from "@angular/common";
import { Router, RouterLink } from "@angular/router";
import { DashboardService } from "../../core/services/api.services";
import { AuthService } from "../../core/services/auth.service";
import {
  KpiCardComponent,
  AvatarComponent,
  BadgeComponent,
  ProgressBarComponent,
  EmptyStateComponent,
  SkeletonComponent,
} from "../../shared/components/ui.components";
import { InrFormatPipe, SsDatePipe } from "../../shared/pipes/format.pipe";
import { getRoleBadgeClass, getEntityIcon } from "../../core/utils";
import { getRelativeTimeAgo } from "../../core/utils/date.utils";
import {
  SuperAdminDashboardDto,
  AdminDashboardDto,
  ManagerDashboardDto,
  SupervisorDashboardDto,
  LabourDashboardDto,
  RecentActivityDto,
} from "../../core/models/domain.models";

@Component({
  selector: "ss-dashboard",
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CommonModule,
    RouterLink,
    KpiCardComponent,
    AvatarComponent,
    BadgeComponent,
    ProgressBarComponent,
    EmptyStateComponent,
    SkeletonComponent,
    InrFormatPipe,
    SsDatePipe,
  ],
  templateUrl: "./dashboard.component.html",
  styleUrl: "./dashboard.component.scss",
})
export class DashboardComponent implements OnInit {
  private svc = inject(DashboardService);
  auth = inject(AuthService);
  private router = inject(Router);

  role = this.auth.role;
  fullName = this.auth.fullName;
  username = this.auth.username;

  loading = signal(true);
  error = signal("");

  // Role-specific data signals
  superAdminData = signal<SuperAdminDashboardDto | null>(null);
  adminData = signal<AdminDashboardDto | null>(null);
  managerData = signal<ManagerDashboardDto | null>(null);
  supervisorData = signal<SupervisorDashboardDto | null>(null);
  labourData = signal<LabourDashboardDto | null>(null);

  // Greeting based on time of day
  greeting = computed(() => {
    const hour = new Date().getHours();
    if (hour < 12) return "Good morning";
    if (hour < 17) return "Good afternoon";
    return "Good evening";
  });

  todayFormatted = computed(() => {
    return new Date().toLocaleDateString("en-IN", {
      weekday: "long",
      day: "numeric",
      month: "short",
      year: "numeric",
    });
  });

  ngOnInit() {
    this.loadDashboardData();
  }

  loadDashboardData() {
    this.loading.set(true);
    this.error.set("");

    this.svc.getDashboard().subscribe({
      next: (data) => {
        const userRole = this.role();
        if (userRole === "SUPER_ADMIN") {
          this.superAdminData.set(data as SuperAdminDashboardDto);
        } else if (userRole === "COMPANY_OWNER" || userRole === "ADMIN") {
          this.adminData.set(data as AdminDashboardDto);
        } else if (userRole === "MANAGER") {
          this.managerData.set(data as ManagerDashboardDto);
        } else if (userRole === "SUPERVISOR") {
          this.supervisorData.set(data as SupervisorDashboardDto);
        } else if (userRole === "LABOUR") {
          this.labourData.set(data as LabourDashboardDto);
        } else {
          this.adminData.set(data as AdminDashboardDto);
        }
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(err?.error?.message || "Failed to load dashboard data. Please check your connection.");
        this.loading.set(false);
      },
    });
  }

  navigateTo(path: string, queryParams?: Record<string, unknown>) {
    this.router.navigate([path], queryParams ? { queryParams } : undefined);
  }

  getEntityIcon = getEntityIcon;
  getRoleBadgeClass = getRoleBadgeClass;

  getActionBadgeClass(action: string, status?: string): string {
    if (status === "FAILED") return "badge-action-failed";
    const act = (action || "").toUpperCase();
    if (act.includes("CREATE") || act.includes("ADD") || act.includes("REGISTER")) return "badge-action-create";
    if (act.includes("DELETE") || act.includes("REMOVE") || act.includes("SUSPEND")) return "badge-action-delete";
    if (act.includes("UPDATE") || act.includes("EDIT") || act.includes("ASSIGN")) return "badge-action-update";
    if (act.includes("APPROVE") || act.includes("RESOLVE") || act.includes("COMPLETE")) return "badge-action-approve";
    if (act.includes("LOGIN") || act.includes("LOGOUT") || act.includes("AUTH")) return "badge-action-auth";
    if (act.includes("PAYMENT") || act.includes("WAGE")) return "badge-action-finance";
    return "badge-action-default";
  }

  getActivitySummary(act: RecentActivityDto): string {
    if (act.summary) return act.summary;
    if (act.details && !act.details.startsWith('{')) return act.details;
    const actor = act.userName || 'System';
    const entity = act.entity || 'record';
    const idStr = act.entityId ? ` #${act.entityId}` : '';
    return `${actor} performed ${act.action} on ${entity}${idStr}`;
  }

  /**
   * Compute relative time-ago client-side from UTC createdAt timestamp.
   * This replaces the buggy server-side GetTimeAgo which compared IST wall-clock vs UtcNow.
   */
  getTimeAgo(createdAt: string | Date | null | undefined): string {
    return getRelativeTimeAgo(createdAt);
  }
}
