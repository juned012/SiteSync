// src/app/features/audit/audit.component.ts
import {
  Component,
  OnInit,
  inject,
  signal,
  computed,
  ChangeDetectionStrategy,
} from "@angular/core";
import { CommonModule } from "@angular/common";
import { FormsModule } from "@angular/forms";
import { AuditLogService, OrganizationService } from "../../core/services/api.services";
import { AuthService } from "../../core/services/auth.service";
import {
  AuditLogResponseDto,
  AuditLogFilterDto,
  AuditLogAnalyticsDto,
  OrganizationResponseDto,
} from "../../core/models/domain.models";
import {
  AvatarComponent,
  ModalComponent,
  EmptyStateComponent,
  SkeletonComponent,
  ToastService,
  CustomSelectComponent,
  CustomSelectOption,
} from "../../shared/components/ui.components";
import { SsDatePipe } from "../../shared/pipes/format.pipe";
import { exportToCsv, getRoleBadgeClass, getEntityIcon } from "../../core/utils";
import { getDateRangeFilter } from "../../core/utils/date.utils";
import { BRAND_CONFIG } from "../../core/constants/brand.constants";

@Component({
  selector: "ss-audit",
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CommonModule,
    FormsModule,
    AvatarComponent,
    ModalComponent,
    EmptyStateComponent,
    SkeletonComponent,
    CustomSelectComponent,
    SsDatePipe,
  ],
  templateUrl: "./audit.component.html",
  styleUrl: "./audit.component.scss",
})
export class AuditComponent implements OnInit {
  readonly brand = BRAND_CONFIG;
  private auditSvc = inject(AuditLogService);
  private orgSvc = inject(OrganizationService);
  auth = inject(AuthService);
  private toast = inject(ToastService);

  // ── State Signals ───────────────────────────────────
  logs = signal<AuditLogResponseDto[]>([]);
  totalCount = signal(0);
  loading = signal(true);
  error = signal("");

  // Analytics Signal
  analytics = signal<AuditLogAnalyticsDto | null>(null);

  // Organizations list for SuperAdmin dropdown
  organizations = signal<OrganizationResponseDto[]>([]);
  orgOptions = signal<CustomSelectOption[]>([]);

  // Filters
  searchTerm = signal("");
  selectedOrgId = signal<number | null>(null);
  selectedRole = signal<string>("");
  selectedEntity = signal("");
  selectedAction = signal("");
  selectedStatus = signal<string>("");
  selectedDateRange = signal<"all" | "today" | "7days" | "30days">("all");
  currentPage = signal(1);
  pageSize = signal(25);

  availableRoles = computed<CustomSelectOption[]>(() => {
    const isSuper = this.auth.isSuperAdmin();
    const opts: CustomSelectOption[] = [
      { value: "", label: "All Roles", icon: "group" },
    ];
    if (isSuper) {
      opts.push({ value: "SUPER_ADMIN", label: "Super Admin", icon: "shield_person" });
    }
    opts.push(
      { value: "COMPANY_OWNER", label: "Company Owner", icon: "admin_panel_settings" },
      { value: "MANAGER", label: "Project Manager", icon: "manage_accounts" },
      { value: "SUPERVISOR", label: "Site Supervisor", icon: "engineering" },
      { value: "LABOUR", label: "Laborer / Field Worker", icon: "handyman" },
      { value: "SYSTEM", label: "System / Automated", icon: "memory" }
    );
    return opts;
  });

  statusOptions: CustomSelectOption[] = [
    { value: "", label: "All Results", icon: "tune" },
    { value: "SUCCESS", label: "Success", icon: "check_circle" },
    { value: "FAILED", label: "Failed / Error", icon: "warning" },
  ];

  dateRangeOptions: CustomSelectOption[] = [
    { value: "all", label: "All Time", icon: "all_inclusive" },
    { value: "today", label: "Today Only", icon: "today" },
    { value: "7days", label: "Last 7 Days", icon: "date_range" },
    { value: "30days", label: "Last 30 Days", icon: "calendar_month" },
  ];

  pageSizeOptions: CustomSelectOption[] = [
    { value: 25, label: "25 per page" },
    { value: 50, label: "50 per page" },
    { value: 100, label: "100 per page" },
  ];

  // Details Modal
  selectedLog = signal<AuditLogResponseDto | null>(null);
  detailsModalOpen = signal(false);

  // Filter options
  entities = [
    "Projects",
    "Tasks",
    "Users",
    "Expenses",
    "Payments",
    "Materials",
    "MaterialRequests",
    "DailyReports",
    "SiteIssues",
    "Documents",
    "Organizations",
    "Subscriptions",
    "Attendance",
    "Auth",
  ];

  popularEntities = [
    "Projects",
    "Tasks",
    "Expenses",
    "Payments",
    "Materials",
    "Users",
    "Auth",
  ];

  actions = [
    "CREATED",
    "UPDATED",
    "DELETED",
    "STATUS_CHANGED",
    "LOGIN",
    "FAILED_LOGIN",
    "PASSWORD_RESET",
    "ASSIGNED",
    "UNASSIGNED",
    "APPROVED",
    "REJECTED",
    "RESOLVED",
    "STOCK_MOVEMENT",
    "PAYMENT",
  ];

  // Computed KPIs (falling back to analytics if loaded)
  totalLogsCount = computed(() => this.analytics()?.totalLogs ?? this.totalCount());
  todayEventsCount = computed(() => this.analytics()?.todayLogs ?? 0);
  securityEventsCount = computed(() => this.analytics()?.securityEvents ?? 0);
  activeUsersCount = computed(() => this.analytics()?.activeUsersCount ?? 0);

  hasActiveFilters = computed(() => {
    return (
      !!this.searchTerm() ||
      this.selectedOrgId() !== null ||
      !!this.selectedRole() ||
      !!this.selectedEntity() ||
      !!this.selectedAction() ||
      !!this.selectedStatus() ||
      this.selectedDateRange() !== "all"
    );
  });

  filteredLogs = computed(() => this.logs());

  totalPages = computed(() => {
    return Math.ceil(this.totalCount() / this.pageSize()) || 1;
  });

  ngOnInit() {
    if (this.auth.isSuperAdmin()) {
      this.loadOrganizations();
    }
    this.loadAnalytics();
    this.loadLogs();
  }

  loadOrganizations() {
    this.orgSvc.getAll({ page: 1, pageSize: 100 }).subscribe({
      next: (res) => {
        const orgs = res.data || [];
        this.organizations.set(orgs);
        const opts: CustomSelectOption[] = [
          { value: null as any, label: "All Organizations (Global)", icon: "globe" },
          ...orgs.map((o) => ({
            value: o.id,
            label: o.name + (o.city ? ` (${o.city})` : ""),
            icon: "domain",
          })),
        ];
        this.orgOptions.set(opts);
      },
      error: () => {},
    });
  }

  loadAnalytics() {
    const orgId = this.auth.isSuperAdmin() ? (this.selectedOrgId() || undefined) : undefined;
    this.auditSvc.getAnalytics(orgId).subscribe({
      next: (res) => {
        if (res.data) {
          this.analytics.set(res.data);
        }
      },
      error: () => {},
    });
  }

  loadLogs() {
    this.loading.set(true);
    this.error.set("");

    const filter: AuditLogFilterDto = {
      page: this.currentPage(),
      pageSize: this.pageSize(),
      orgId: this.auth.isSuperAdmin() ? (this.selectedOrgId() || undefined) : undefined,
      role: this.selectedRole() || undefined,
      entity: this.selectedEntity() || undefined,
      action: this.selectedAction() || undefined,
      status: this.selectedStatus() || undefined,
      search: this.searchTerm().trim() || undefined,
    };

    const range = this.selectedDateRange();
    if (range && range !== "all") {
      const dates = getDateRangeFilter(range as 'today' | '7days' | '30days' | 'all');
      if (dates.startDate) filter.startDate = dates.startDate;
      if (dates.endDate) filter.endDate = dates.endDate;
    }

    this.auditSvc.getAll(filter).subscribe({
      next: (res) => {
        this.logs.set(res.data || []);
        this.totalCount.set(res.totalCount || 0);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(
          err?.error?.message || "Failed to load audit logs. Please check your permissions."
        );
        this.loading.set(false);
      },
    });
  }

  onOrgChange(orgId: number | null) {
    this.selectedOrgId.set(orgId);
    this.currentPage.set(1);
    this.loadAnalytics();
    this.loadLogs();
  }

  onRoleChange(role: string) {
    this.selectedRole.set(role);
    this.currentPage.set(1);
    this.loadLogs();
  }

  onStatusChange(status: string) {
    this.selectedStatus.set(status);
    this.currentPage.set(1);
    this.loadLogs();
  }

  onSearchChange(term: string) {
    this.searchTerm.set(term);
    this.currentPage.set(1);
    this.loadLogs();
  }

  onEntityChange(entity: string) {
    this.selectedEntity.set(entity);
    this.currentPage.set(1);
    this.loadLogs();
  }

  onActionChange(action: string) {
    this.selectedAction.set(action);
    this.currentPage.set(1);
    this.loadLogs();
  }

  onDateRangeChange(range: "all" | "today" | "7days" | "30days") {
    this.selectedDateRange.set(range);
    this.currentPage.set(1);
    this.loadLogs();
  }

  resetFilters() {
    this.searchTerm.set("");
    this.selectedOrgId.set(null);
    this.selectedRole.set("");
    this.selectedEntity.set("");
    this.selectedAction.set("");
    this.selectedStatus.set("");
    this.selectedDateRange.set("all");
    this.currentPage.set(1);
    this.loadAnalytics();
    this.loadLogs();
  }

  onPageChange(page: number) {
    if (page < 1 || page > this.totalPages()) return;
    this.currentPage.set(page);
    this.loadLogs();
  }

  onPageSizeChange(size: number) {
    this.pageSize.set(size);
    this.currentPage.set(1);
    this.loadLogs();
  }

  openDetailsModal(log: AuditLogResponseDto) {
    this.selectedLog.set(log);
    this.detailsModalOpen.set(true);
  }

  copyPayload(text?: string) {
    if (!text) return;
    navigator.clipboard.writeText(text).then(() => {
      this.toast.success("Payload copied to clipboard.");
    }).catch(() => {
      this.toast.info("Failed to copy payload.");
    });
  }

  exportCsv() {
    const data = this.filteredLogs();
    if (data.length === 0) {
      this.toast.info("No audit log records to export.");
      return;
    }

    const headers = ["ID", "Timestamp (UTC)", "Actor", "Role", "Organization", "Action", "Entity", "Entity ID", "Status", "IP Address", "Details"];
    const rows = data.map((l) => [
      l.id,
      l.createdAt,
      l.userName || "System",
      l.userRole || "SYSTEM",
      l.orgName || (l.orgId ? "Org #" + l.orgId : "Global"),
      l.action,
      l.entity,
      l.entityId || "",
      l.status || "SUCCESS",
      l.ipAddress || "",
      l.details || "",
    ]);

    const filename = `${this.brand.reportsPrefix.toLowerCase()}-audit-log-${new Date().toISOString().split("T")[0]}.csv`;
    exportToCsv(filename, headers, rows);
    this.toast.success("Audit log report exported to CSV.");
  }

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

  getRoleBadgeClass = getRoleBadgeClass;
  getEntityIcon = getEntityIcon;

  getParsedDetails(details?: string): any {
    if (!details) return { summary: 'No details recorded', isJson: false };
    try {
      const parsed = JSON.parse(details);
      if (typeof parsed === 'object' && parsed !== null) {
        return {
          summary: parsed.summary || details,
          diffs: parsed.diffs || null,
          payload: parsed.payload || null,
          previousState: parsed.previousState || null,
          rawJson: JSON.stringify(parsed, null, 2),
          isJson: true
        };
      }
      return { summary: details, isJson: false };
    } catch {
      return { summary: details, isJson: false };
    }
  }

  getSummaryText(details?: string): string {
    if (!details) return 'System operation executed';
    const parsed = this.getParsedDetails(details);
    return parsed.summary || details;
  }

  hasDiffs(details?: string): boolean {
    const p = this.getParsedDetails(details);
    return !!p.diffs && Object.keys(p.diffs).length > 0;
  }

  getDiffKeys(details?: string): string[] {
    const p = this.getParsedDetails(details);
    return p.diffs ? Object.keys(p.diffs) : [];
  }

  getDiffItem(details?: string, key?: string): { old: any; new: any } {
    if (!details || !key) return { old: null, new: null };
    const p = this.getParsedDetails(details);
    const item = p.diffs?.[key];
    if (!item) return { old: null, new: null };
    return {
      old: item.Old !== undefined ? item.Old : item.old,
      new: item.New !== undefined ? item.New : item.new
    };
  }

  hasPayload(details?: string): boolean {
    const p = this.getParsedDetails(details);
    return !!p.payload || !!p.previousState;
  }

  formatValue(val: any): string {
    if (val === null || val === undefined) return 'null';
    if (typeof val === 'boolean') return val ? 'true' : 'false';
    if (typeof val === 'object') {
      if (Array.isArray(val)) {
        return val.join(', ') || '[]';
      }
      return JSON.stringify(val);
    }
    return String(val);
  }

  formatDetailsJson(details?: string): string {
    if (!details) return "No payload data recorded.";
    try {
      const parsed = JSON.parse(details);
      return JSON.stringify(parsed, null, 2);
    } catch {
      return details;
    }
  }
}
