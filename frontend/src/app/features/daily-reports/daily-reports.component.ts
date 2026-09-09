// src/app/features/daily-reports/daily-reports.component.ts
import {
  Component,
  OnInit,
  inject,
  signal,
  ChangeDetectionStrategy,
} from "@angular/core";
import { CommonModule } from "@angular/common";
import { ReactiveFormsModule, FormBuilder, Validators, FormsModule } from "@angular/forms";
import { DailyReportService, ProjectService } from "../../core/services/api.services";
import { AuthService } from "../../core/services/auth.service";
import { ToastService } from "../../shared/components/ui.components";
import { ConfirmService } from "../../shared/components/confirm-modal.component";
import {
  DailyReportResponseDto,
  CreateDailyReportDto,
  ProjectResponseDto,
} from "../../core/models/domain.models";
import {
  ModalComponent,
  EmptyStateComponent,
  SkeletonComponent,
  CustomSelectComponent,
  CustomSelectOption,
} from "../../shared/components/ui.components";
import { SsDatePipe, getLocalDateString } from "../../shared/pipes/format.pipe";

@Component({
  selector: "ss-daily-reports",
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    FormsModule,
    ModalComponent,
    EmptyStateComponent,
    SkeletonComponent,
    CustomSelectComponent,
    SsDatePipe,
  ],
  templateUrl: "./daily-reports.component.html",
  styleUrl: "./daily-reports.component.scss",
})
export class DailyReportsComponent implements OnInit {
  private reportSvc = inject(DailyReportService);
  private projectSvc = inject(ProjectService);
  auth = inject(AuthService);
  private toast = inject(ToastService);
  private confirm = inject(ConfirmService);
  private fb = inject(FormBuilder);

  // ── State Signals ───────────────────────────────────
  reports = signal<DailyReportResponseDto[]>([]);
  totalCount = signal(0);
  projects = signal<ProjectResponseDto[]>([]);
  loading = signal(true);
  error = signal("");

  // Filters
  selectedProjectId = signal<number | null>(null);
  selectedDate = signal<string>("");

  weatherOptions: CustomSelectOption[] = [
    { value: "Sunny", label: "Sunny / Clear", icon: "sunny" },
    { value: "Cloudy", label: "Cloudy / Overcast", icon: "cloud" },
    { value: "Rainy", label: "Rainy / Wet", icon: "rainy" },
    { value: "Extreme Heat", label: "Extreme Heat", icon: "thermostat" },
    { value: "Windy", label: "Windy / Dust Storm", icon: "air" },
  ];

  // Modals
  createModalOpen = signal(false);
  detailModalOpen = signal(false);
  actionLoading = signal(false);
  selectedReport = signal<DailyReportResponseDto | null>(null);

  // Form
  createForm = this.fb.group({
    projectId: [null as number | null, [Validators.required]],
    reportDate: [getLocalDateString(), [Validators.required]],
    workCompleted: ["", [Validators.required]],
    workInProgress: [""],
    plannedTomorrow: [""],
    labourCount: [0, [Validators.required, Validators.min(0)]],
    weatherCondition: ["Sunny"],
    delaysOrIssues: [""],
    materialsUsed: [""],
    attendanceSummary: [""],
  });

  ngOnInit() {
    this.loadProjects();
    this.loadReports();
  }

  loadProjects() {
    this.projectSvc.getAll({ pageSize: 100 }).subscribe({
      next: (res) => this.projects.set(res.data || []),
    });
  }

  loadReports() {
    this.loading.set(true);
    this.error.set("");

    this.reportSvc
      .getAll({
        projectId: this.selectedProjectId() || undefined,
        startDate: this.selectedDate() ? `${this.selectedDate()}T00:00:00Z` : undefined,
        endDate: this.selectedDate() ? `${this.selectedDate()}T23:59:59Z` : undefined,
        pageSize: 50,
      })
      .subscribe({
        next: (res) => {
          this.reports.set(res.data || []);
          this.totalCount.set(res.totalCount || 0);
          this.loading.set(false);
        },
        error: (err) => {
          this.error.set(err?.error?.message || "Failed to load daily reports.");
          this.loading.set(false);
        },
      });
  }

  onProjectFilter(val: string) {
    this.selectedProjectId.set(val ? Number(val) : null);
    this.loadReports();
  }

  onDateFilter(date: string) {
    this.selectedDate.set(date);
    this.loadReports();
  }

  openCreateModal() {
    const defaultProjId = this.selectedProjectId() || (this.projects().length > 0 ? this.projects()[0].id : null);
    this.createForm.reset({
      projectId: defaultProjId,
      reportDate: getLocalDateString(),
      workCompleted: "",
      workInProgress: "",
      plannedTomorrow: "",
      labourCount: 10,
      weatherCondition: "Sunny",
      delaysOrIssues: "",
      materialsUsed: "",
      attendanceSummary: "",
    });
    this.createModalOpen.set(true);
  }

  submitCreate() {
    if (this.createForm.invalid) return;
    this.actionLoading.set(true);

    const v = this.createForm.value;
    const dto: CreateDailyReportDto = {
      projectId: Number(v.projectId),
      reportDate: v.reportDate!,
      workCompleted: v.workCompleted || undefined,
      workInProgress: v.workInProgress || undefined,
      plannedWork: v.plannedTomorrow || undefined,
      labourCount: Number(v.labourCount) || 0,
      weather: v.weatherCondition || undefined,
      issues: v.delaysOrIssues || undefined,
      materialsUsed: v.materialsUsed || undefined,
      attendanceSummary: v.attendanceSummary || undefined,
    };

    this.reportSvc.create(dto).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.createModalOpen.set(false);
        this.toast.success("Daily report submitted.");
        this.loadReports();
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to submit daily report.");
      },
    });
  }

  openDetailModal(r: DailyReportResponseDto) {
    this.selectedReport.set(r);
    this.detailModalOpen.set(true);
  }

  async deleteReport(r: DailyReportResponseDto, e: Event) {
    e.stopPropagation();
    const confirmed = await this.confirm.open({
      title: "Delete Daily Report",
      message: `Delete daily report for ${r.projectName} (${r.reportDate})? This record will be removed from project history.`,
      confirmLabel: "Delete Report",
      danger: true,
    });

    if (confirmed) {
      this.reportSvc.delete(r.id).subscribe({
        next: () => {
          this.toast.success("Report deleted.");
          this.loadReports();
        },
        error: (err) => {
          this.toast.error(err?.error?.message || "Failed to delete report.");
        },
      });
    }
  }
}
