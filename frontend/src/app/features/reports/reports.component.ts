// src/app/features/reports/reports.component.ts
import {
  Component,
  OnInit,
  DestroyRef,
  inject,
  signal,
  computed,
  ChangeDetectionStrategy,
} from "@angular/core";
import { takeUntilDestroyed } from "@angular/core/rxjs-interop";
import { CommonModule } from "@angular/common";
import { FormsModule, ReactiveFormsModule, FormBuilder, Validators } from "@angular/forms";
import { ActivatedRoute, Router } from "@angular/router";
import {
  ReportService,
  ProjectService,
  SubscriptionService,
} from "../../core/services/api.services";
import { AuthService } from "../../core/services/auth.service";
import { ConfirmService } from "../../shared/components/confirm-modal.component";
import {
  DailyReportResponseDto,
  CreateDailyReportDto,
  UpdateDailyReportDto,
  ReportSummaryType,
  ProjectResponseDto,
  ExpenseResponseDto,
  WageSummaryDto,
  MaterialResponseDto,
  AttendanceResponseDto,
} from "../../core/models/domain.models";
import {
  BadgeComponent,
  ProgressBarComponent,
  SkeletonComponent,
  EmptyStateComponent,
  CustomSelectComponent,
  CustomSelectOption,
  ModalComponent,
  ToastService,
} from "../../shared/components/ui.components";
import { InrFormatPipe, SsDatePipe, getLocalDateString } from "../../shared/pipes/format.pipe";
import { toIsoDateString } from "../../core/utils/date.utils";
import { BRAND_CONFIG } from "../../core/constants/brand.constants";

export type UnifiedReportTab = "daily" | ReportSummaryType;

@Component({
  selector: "ss-reports",
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CommonModule,
    FormsModule,
    ReactiveFormsModule,
    BadgeComponent,
    ProgressBarComponent,
    SkeletonComponent,
    EmptyStateComponent,
    CustomSelectComponent,
    ModalComponent,
    InrFormatPipe,
    SsDatePipe,
  ],
  templateUrl: "./reports.component.html",
  styleUrl: "./reports.component.scss",
})
export class ReportsComponent implements OnInit {
  readonly brand = BRAND_CONFIG;
  private reportSvc = inject(ReportService);
  private projectSvc = inject(ProjectService);
  private subSvc = inject(SubscriptionService);
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private confirm = inject(ConfirmService);
  private fb = inject(FormBuilder);
  private destroyRef = inject(DestroyRef);
  auth = inject(AuthService);
  private toast = inject(ToastService);

  // ── State Signals ───────────────────────────────────
  selectedReportType = signal<UnifiedReportTab>("daily");
  selectedProjectId = signal<number | null>(null);
  startDate = signal<string>("");
  endDate = signal<string>("");
  searchTerm = signal<string>("");

  projects = signal<ProjectResponseDto[]>([]);
  loading = signal(false);
  error = signal("");

  // Daily Reports State
  dailyReports = signal<DailyReportResponseDto[]>([]);
  dailyTotalCount = signal(0);

  // Analytical Summary Data
  projectsData = signal<ProjectResponseDto[]>([]);
  attendanceData = signal<AttendanceResponseDto[]>([]);
  wageData = signal<WageSummaryDto[]>([]);
  expenseData = signal<ExpenseResponseDto[]>([]);
  materialData = signal<MaterialResponseDto[]>([]);

  // Modals (Daily Reports CRUD)
  formModalOpen = signal(false);
  detailModalOpen = signal(false);
  actionLoading = signal(false);
  editingReport = signal<DailyReportResponseDto | null>(null);
  selectedReport = signal<DailyReportResponseDto | null>(null);

  weatherOptions: CustomSelectOption[] = [
    { value: "Sunny", label: "Sunny / Clear", icon: "sunny" },
    { value: "Cloudy", label: "Cloudy / Overcast", icon: "cloud" },
    { value: "Rainy", label: "Rainy / Wet", icon: "rainy" },
    { value: "Extreme Heat", label: "Extreme Heat", icon: "thermostat" },
    { value: "Windy", label: "Windy / Dust Storm", icon: "air" },
  ];

  dailyReportForm = this.fb.group({
    projectId: [null as number | null, [Validators.required]],
    reportDate: [getLocalDateString(), [Validators.required]],
    workCompleted: ["", [Validators.required]],
    workInProgress: [""],
    plannedWork: [""],
    labourCount: [0, [Validators.required, Validators.min(0)]],
    weather: ["Sunny"],
    issues: [""],
    delays: [""],
    materialsUsed: [""],
    attendanceSummary: [""],
  });

  hasAnalyticsAccess = computed(() => {
    if (!this.auth.isManagerOrAbove()) return false;
    if (this.auth.isSuperAdmin()) return true;
    return this.subSvc.hasFeature("analytics");
  });

  hasActiveFilters = computed(
    () =>
      this.selectedProjectId() !== null ||
      !!this.startDate() ||
      !!this.endDate() ||
      !!this.searchTerm()
  );

  isCurrentDataEmpty = computed(() => {
    const type = this.selectedReportType();
    if (type === "daily") return this.dailyReports().length === 0;
    if (type === "projects") return this.projectsData().length === 0;
    if (type === "wages") return this.wageData().length === 0;
    if (type === "expenses") return this.expenseData().length === 0;
    if (type === "attendance") return this.attendanceData().length === 0;
    if (type === "materials") return this.materialData().length === 0;
    return false;
  });

  private searchTimer?: ReturnType<typeof setTimeout>;

  ngOnInit() {
    this.route.queryParams
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((params) => {
        const tab = params["tab"] as UnifiedReportTab | undefined;
        const validTabs: UnifiedReportTab[] = [
          "daily",
          "projects",
          "wages",
          "expenses",
          "attendance",
          "materials",
        ];
        if (tab && validTabs.includes(tab)) {
          if (tab !== "daily" && !this.auth.isManagerOrAbove()) {
            this.selectedReportType.set("daily");
          } else {
            this.selectedReportType.set(tab);
          }
          this.loadActiveReport();
        }
      });

    this.loadProjects();
    this.loadActiveReport();
  }

  navigateTo(path: string) {
    this.router.navigate([path]);
  }

  loadProjects() {
    this.projectSvc.getAll({ pageSize: 100 }).subscribe({
      next: (res) => this.projects.set(res.data || []),
    });
  }

  setReportType(type: UnifiedReportTab) {
    if (type !== "daily" && !this.auth.isManagerOrAbove()) return;
    this.selectedReportType.set(type);

    // Default a 30-day window when switching to date-scoped analytics if dates aren't set yet
    if (type !== "daily" && !this.startDate() && !this.endDate()) {
      this.startDate.set(toIsoDateString(new Date(Date.now() - 30 * 86400000)));
      this.endDate.set(toIsoDateString());
    }

    this.loadActiveReport();
  }

  onProjectFilter(val: number | string | null) {
    this.selectedProjectId.set(val ? Number(val) : null);
    this.loadActiveReport();
  }

  onDateFilterChange() {
    this.loadActiveReport();
  }

  onSearch(term: string) {
    this.searchTerm.set(term);
    clearTimeout(this.searchTimer);
    if (!term) {
      this.loadActiveReport();
      return;
    }
    this.searchTimer = setTimeout(() => {
      this.loadActiveReport();
    }, 280);
  }

  resetFilters() {
    this.selectedProjectId.set(null);
    this.searchTerm.set("");
    if (this.selectedReportType() === "daily") {
      this.startDate.set("");
      this.endDate.set("");
    } else {
      this.startDate.set(toIsoDateString(new Date(Date.now() - 30 * 86400000)));
      this.endDate.set(toIsoDateString());
    }
    this.loadActiveReport();
  }

  loadActiveReport() {
    const type = this.selectedReportType();
    this.error.set("");

    if (type === "daily") {
      this.loadDailyReports();
      return;
    }

    if (!this.hasAnalyticsAccess()) {
      this.loading.set(false);
      return;
    }

    this.loading.set(true);
    const pid = this.selectedProjectId() || undefined;
    const start = this.startDate() ? `${this.startDate()}T00:00:00Z` : undefined;
    const end = this.endDate() ? `${this.endDate()}T23:59:59Z` : undefined;
    const search = this.searchTerm().trim() || undefined;

    this.reportSvc
      .getSummary<any>({
        type,
        projectId: pid,
        startDate: start,
        endDate: end,
        search,
      })
      .subscribe({
        next: (res) => {
          const rows = res?.data || [];
          if (type === "projects") this.projectsData.set(rows);
          else if (type === "wages") this.wageData.set(rows);
          else if (type === "expenses") this.expenseData.set(rows);
          else if (type === "attendance") this.attendanceData.set(rows);
          else if (type === "materials") this.materialData.set(rows);
          this.loading.set(false);
        },
        error: (err) => {
          this.error.set(err?.error?.message || "Failed to load report data.");
          this.loading.set(false);
        },
      });
  }

  loadDailyReports() {
    this.loading.set(true);
    this.error.set("");

    this.reportSvc
      .getDailyReports({
        projectId: this.selectedProjectId() || undefined,
        startDate: this.startDate() ? `${this.startDate()}T00:00:00Z` : undefined,
        endDate: this.endDate() ? `${this.endDate()}T23:59:59Z` : undefined,
        search: this.searchTerm().trim() || undefined,
        pageSize: 100,
      })
      .subscribe({
        next: (res) => {
          this.dailyReports.set(res.data || []);
          this.dailyTotalCount.set(res.totalCount || 0);
          this.loading.set(false);
        },
        error: (err) => {
          this.error.set(err?.error?.message || "Failed to load daily reports.");
          this.loading.set(false);
        },
      });
  }

  // ── Daily Reports CRUD Modals ───────────────────────
  openCreateModal() {
    this.editingReport.set(null);
    const defaultProjId =
      this.selectedProjectId() ||
      (this.projects().length > 0 ? this.projects()[0].id : null);
    this.dailyReportForm.reset({
      projectId: defaultProjId,
      reportDate: getLocalDateString(),
      workCompleted: "",
      workInProgress: "",
      plannedWork: "",
      labourCount: 10,
      weather: "Sunny",
      issues: "",
      delays: "",
      materialsUsed: "",
      attendanceSummary: "",
    });
    this.formModalOpen.set(true);
  }

  openEditModal(r: DailyReportResponseDto, e?: Event) {
    e?.stopPropagation();
    this.detailModalOpen.set(false);
    this.editingReport.set(r);

    const datePart = r.reportDate ? r.reportDate.split("T")[0] : getLocalDateString();
    this.dailyReportForm.reset({
      projectId: r.projectId,
      reportDate: datePart,
      workCompleted: r.workCompleted || "",
      workInProgress: r.workInProgress || "",
      plannedWork: r.plannedWork || "",
      labourCount: r.labourCount,
      weather: r.weather || "Sunny",
      issues: r.issues || "",
      delays: r.delays || "",
      materialsUsed: r.materialsUsed || "",
      attendanceSummary: r.attendanceSummary || "",
    });
    this.formModalOpen.set(true);
  }

  canEditReport(r: DailyReportResponseDto): boolean {
    if (this.auth.isManagerOrAbove()) return true;
    return this.auth.isSupervisor() && r.submittedBy === this.auth.userId();
  }

  submitDailyReport() {
    if (this.dailyReportForm.invalid) return;
    this.actionLoading.set(true);

    const v = this.dailyReportForm.value;
    const editing = this.editingReport();

    if (editing) {
      const dto: UpdateDailyReportDto = {
        projectId: Number(v.projectId),
        reportDate: v.reportDate!,
        workCompleted: v.workCompleted || undefined,
        workInProgress: v.workInProgress || undefined,
        plannedWork: v.plannedWork || undefined,
        labourCount: Number(v.labourCount) || 0,
        weather: v.weather || undefined,
        issues: v.issues || undefined,
        delays: v.delays || undefined,
        materialsUsed: v.materialsUsed || undefined,
        attendanceSummary: v.attendanceSummary || undefined,
      };
      this.reportSvc.updateDailyReport(editing.id, dto).subscribe({
        next: () => {
          this.actionLoading.set(false);
          this.formModalOpen.set(false);
          this.toast.success("Daily report updated.");
          this.loadDailyReports();
        },
        error: (err) => {
          this.actionLoading.set(false);
          this.toast.error(err?.error?.message || "Failed to update daily report.");
        },
      });
    } else {
      const dto: CreateDailyReportDto = {
        projectId: Number(v.projectId),
        reportDate: v.reportDate!,
        workCompleted: v.workCompleted || undefined,
        workInProgress: v.workInProgress || undefined,
        plannedWork: v.plannedWork || undefined,
        labourCount: Number(v.labourCount) || 0,
        weather: v.weather || undefined,
        issues: v.issues || undefined,
        delays: v.delays || undefined,
        materialsUsed: v.materialsUsed || undefined,
        attendanceSummary: v.attendanceSummary || undefined,
      };
      this.reportSvc.createDailyReport(dto).subscribe({
        next: () => {
          this.actionLoading.set(false);
          this.formModalOpen.set(false);
          this.toast.success("Daily report submitted.");
          this.selectedReportType.set("daily");
          this.loadDailyReports();
        },
        error: (err) => {
          this.actionLoading.set(false);
          this.toast.error(err?.error?.message || "Failed to submit daily report.");
        },
      });
    }
  }

  openDetailModal(r: DailyReportResponseDto) {
    this.selectedReport.set(r);
    this.detailModalOpen.set(true);
  }

  async deleteReport(r: DailyReportResponseDto, e?: Event) {
    e?.stopPropagation();
    const confirmed = await this.confirm.open({
      title: "Delete Daily Report",
      message: `Delete daily report for ${r.projectName} (${r.reportDate?.split("T")[0]})? This record will be removed from project history.`,
      confirmLabel: "Delete Report",
      danger: true,
    });

    if (confirmed) {
      this.reportSvc.deleteDailyReport(r.id).subscribe({
        next: () => {
          this.detailModalOpen.set(false);
          this.toast.success("Report deleted.");
          this.loadDailyReports();
        },
        error: (err) => {
          this.toast.error(err?.error?.message || "Failed to delete report.");
        },
      });
    }
  }

  // ── Exports ─────────────────────────────────────────
  private csvCell(val: unknown): string {
    const str = val === null || val === undefined ? "" : String(val);
    return `"${str.replace(/"/g, '""').replace(/\r?\n/g, " ")}"`;
  }

  exportPdf() {
    if (this.isCurrentDataEmpty()) {
      this.toast.error("No data available in the current report to export.");
      return;
    }
    window.print();
    this.toast.success("Printing report to PDF...");
  }

  exportCsv() {
    if (this.isCurrentDataEmpty()) {
      this.toast.error("No data available in the current report to export.");
      return;
    }

    const type = this.selectedReportType();
    const lines: string[] = [];
    const filename = `${this.brand.reportsPrefix.toLowerCase()}_${type}_report_${Date.now()}.csv`;

    if (type === "daily") {
      lines.push("ID,Project,Date,Labour Count,Weather,Work Completed,Work In Progress,Materials Used,Issues,Delays,Planned Work,Submitted By");
      this.dailyReports().forEach((r) => {
        lines.push([
          this.csvCell(r.id),
          this.csvCell(r.projectName || ""),
          this.csvCell(r.reportDate?.split("T")[0] || ""),
          this.csvCell(r.labourCount),
          this.csvCell(r.weather || ""),
          this.csvCell(r.workCompleted || ""),
          this.csvCell(r.workInProgress || ""),
          this.csvCell(r.materialsUsed || ""),
          this.csvCell(r.issues || ""),
          this.csvCell(r.delays || ""),
          this.csvCell(r.plannedWork || ""),
          this.csvCell(r.submittedByName || ""),
        ].join(","));
      });
    } else if (type === "projects") {
      lines.push("ID,Project Name,Client,City,Budget,Total Spent,Progress,Status");
      this.projectsData().forEach((p) => {
        lines.push([
          this.csvCell(p.id),
          this.csvCell(p.name),
          this.csvCell(p.clientName || ""),
          this.csvCell(p.city || ""),
          this.csvCell(p.budget),
          this.csvCell(p.totalExpenses),
          this.csvCell(`${p.progress}%`),
          this.csvCell(p.status),
        ].join(","));
      });
    } else if (type === "wages") {
      lines.push("Worker,Daily Wage,Days Worked,Half Days,Total Earned,Total Paid,Advance,Pending Balance");
      this.wageData().forEach((w) => {
        lines.push([
          this.csvCell(w.userName),
          this.csvCell(w.dailyWage),
          this.csvCell(w.daysWorked),
          this.csvCell(w.halfDays),
          this.csvCell(w.totalEarned),
          this.csvCell(w.totalPaid),
          this.csvCell(w.advancePaid),
          this.csvCell(w.pendingAmount),
        ].join(","));
      });
    } else if (type === "expenses") {
      lines.push("ID,Project,Category,Amount,Date,Payment Method,Description");
      this.expenseData().forEach((e) => {
        lines.push([
          this.csvCell(e.id),
          this.csvCell(e.projectName),
          this.csvCell(e.category),
          this.csvCell(e.amount),
          this.csvCell(e.date),
          this.csvCell(e.paymentMethod || ""),
          this.csvCell(e.description || ""),
        ].join(","));
      });
    } else if (type === "materials") {
      lines.push("Material SKU,Category,Available Qty,Unit,Min Stock Level,Unit Price,Total Valuation");
      this.materialData().forEach((m) => {
        lines.push([
          this.csvCell(m.name),
          this.csvCell(m.category),
          this.csvCell(m.availableQty),
          this.csvCell(m.unit),
          this.csvCell(m.minStockLevel),
          this.csvCell(m.unitPrice),
          this.csvCell(m.availableQty * m.unitPrice),
        ].join(","));
      });
    } else if (type === "attendance") {
      lines.push("Date,Worker,Project,Status,Hours Worked,Marked By");
      this.attendanceData().forEach((a) => {
        lines.push([
          this.csvCell(a.date),
          this.csvCell(a.userName),
          this.csvCell(a.projectName || ""),
          this.csvCell(a.status),
          this.csvCell(a.hoursWorked),
          this.csvCell(a.markedByName || ""),
        ].join(","));
      });
    }

    const blob = new Blob([lines.join("\n")], { type: "text/csv;charset=utf-8;" });
    const url = URL.createObjectURL(blob);
    const link = document.createElement("a");
    link.setAttribute("href", url);
    link.setAttribute("download", filename);
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
    URL.revokeObjectURL(url);
    this.toast.success("CSV file downloaded successfully.");
  }
}
