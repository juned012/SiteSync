// src/app/features/attendance/attendance.component.ts
import {
  Component,
  OnInit,
  inject,
  signal,
  ChangeDetectionStrategy,
} from "@angular/core";
import { CommonModule } from "@angular/common";
import { ReactiveFormsModule, FormBuilder, Validators, FormsModule } from "@angular/forms";
import { AttendanceService, ProjectService, UserService } from "../../core/services/api.services";
import { AuthService } from "../../core/services/auth.service";
import { ToastService } from "../../shared/components/ui.components";
import {
  AttendanceResponseDto,
  AttendanceSummaryDto,
  ProjectResponseDto,
  UserResponseDto,
  BulkAttendanceDto,
  BulkAttendanceItemDto,
  MarkAttendanceDto,
} from "../../core/models/domain.models";
import {
  AvatarComponent,
  BadgeComponent,
  ModalComponent,
  EmptyStateComponent,
  SkeletonComponent,
  KpiCardComponent,
  CustomSelectComponent,
  CustomSelectOption,
} from "../../shared/components/ui.components";
import { SsDatePipe, getLocalDateString } from "../../shared/pipes/format.pipe";
import { getWorkforceDefaults } from "../../shared/components/workforce-config.component";

interface BulkRowState {
  userId: number;
  userName: string;
  role: string;
  skill?: string;
  status: "PRESENT" | "ABSENT" | "HALF_DAY" | "LEAVE" | "LATE";
  hoursWorked: number;
  notes?: string;
}

@Component({
  selector: "ss-attendance",
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    FormsModule,
    AvatarComponent,
    BadgeComponent,
    ModalComponent,
    EmptyStateComponent,
    SkeletonComponent,
    KpiCardComponent,
    CustomSelectComponent,
    SsDatePipe,
  ],
  templateUrl: "./attendance.component.html",
  styleUrl: "./attendance.component.scss",
})
export class AttendanceComponent implements OnInit {
  private attendanceSvc = inject(AttendanceService);
  private projectSvc = inject(ProjectService);
  private userSvc = inject(UserService);
  auth = inject(AuthService);
  private toast = inject(ToastService);
  private fb = inject(FormBuilder);

  // ── State Signals ───────────────────────────────────
  attendanceList = signal<AttendanceResponseDto[]>([]);
  summary = signal<AttendanceSummaryDto | null>(null);
  projects = signal<ProjectResponseDto[]>([]);
  workforce = signal<UserResponseDto[]>([]);
  loading = signal(true);
  error = signal("");

  // Filters - Default to exact local date (YYYY-MM-DD)
  selectedDate = signal<string>(getLocalDateString());
  selectedProjectId = signal<number | null>(null);
  selectedStatus = signal<string>("");

  // Bulk Attendance Modal State
  bulkModalOpen = signal(false);
  bulkProjectId = signal<number | null>(null);
  bulkDate = signal<string>(getLocalDateString());
  bulkRows = signal<BulkRowState[]>([]);
  bulkLoading = signal(false);

  // Single Mark Modal State
  markModalOpen = signal(false);
  actionLoading = signal(false);
  markForm = this.fb.group({
    userId: [null as number | null, [Validators.required]],
    projectId: [null as number | null],
    date: [getLocalDateString(), [Validators.required]],
    status: ["PRESENT", [Validators.required]],
    hoursWorked: [8, [Validators.required, Validators.min(0), Validators.max(24)]],
    notes: [""],
  });

  statusOptions: CustomSelectOption[] = [
    { value: "PRESENT", label: "PRESENT (Full Day - 8 hrs)", badge: "PRESENT", badgeStatus: "PRESENT" },
    { value: "HALF_DAY", label: "HALF DAY (4 hrs)", badge: "HALF_DAY", badgeStatus: "HALF_DAY" },
    { value: "ABSENT", label: "ABSENT", badge: "ABSENT", badgeStatus: "ABSENT" },
    { value: "LEAVE", label: "ON APPROVED LEAVE", badge: "LEAVE", badgeStatus: "LEAVE" },
    { value: "LATE", label: "LATE ARRIVAL", badge: "LATE", badgeStatus: "LATE" },
  ];

  ngOnInit() {
    this.loadProjects();
    this.loadWorkforce();
    this.loadAttendanceData();
  }

  loadProjects() {
    this.projectSvc.getAll({ pageSize: 100 }).subscribe({
      next: (res) => this.projects.set(res.data || []),
    });
  }

  loadWorkforce() {
    this.userSvc.getAll({ pageSize: 100, isActive: true }).subscribe({
      next: (res) => this.workforce.set(res.data || []),
    });
  }

  loadAttendanceData() {
    this.loading.set(true);
    this.error.set("");

    const dateStr = this.selectedDate();
    const projectId = this.selectedProjectId() || undefined;
    const status = this.selectedStatus() || undefined;

    this.attendanceSvc
      .getAll({
        startDate: dateStr ? `${dateStr}T00:00:00` : undefined,
        endDate: dateStr ? `${dateStr}T23:59:59` : undefined,
        projectId,
        status,
        pageSize: 100,
      })
      .subscribe({
        next: (res) => {
          this.attendanceList.set(res.data || []);
          this.loading.set(false);
        },
        error: (err) => {
          this.error.set(err?.error?.message || "Failed to load attendance.");
          this.loading.set(false);
        },
      });

    // Also fetch summary if user is logged in
    this.attendanceSvc.getMySummary().subscribe({
      next: (sum) => this.summary.set(sum),
      error: () => {},
    });
  }

  onDateChange(date: string) {
    this.selectedDate.set(date || getLocalDateString());
    this.loadAttendanceData();
  }

  onProjectChange(val: string) {
    this.selectedProjectId.set(val ? Number(val) : null);
    this.loadAttendanceData();
  }

  onStatusFilter(status: string) {
    this.selectedStatus.set(status);
    this.loadAttendanceData();
  }

  // ── Bulk Attendance Workflow ─────────────────────────
  openBulkModal() {
    this.bulkDate.set(this.selectedDate() || getLocalDateString());
    this.bulkProjectId.set(this.selectedProjectId() || (this.projects()[0]?.id ?? null));
    this.bulkModalOpen.set(true);
    this.prepareBulkRows();
  }

  onBulkProjectChange(val: string) {
    this.bulkProjectId.set(val ? Number(val) : null);
    this.prepareBulkRows();
  }

  prepareBulkRows() {
    const shiftHours = getWorkforceDefaults(this.bulkProjectId()).shiftHours;
    const users = this.workforce();
    const rows: BulkRowState[] = users.map((u) => ({
      userId: u.id,
      userName: u.fullName,
      role: u.role,
      skill: u.skill,
      status: "PRESENT",
      hoursWorked: shiftHours,
      notes: "",
    }));
    this.bulkRows.set(rows);
  }

  setAllBulkStatus(status: "PRESENT" | "ABSENT" | "HALF_DAY") {
    const shiftHours = getWorkforceDefaults(this.bulkProjectId()).shiftHours;
    const hours = status === "PRESENT" ? shiftHours : status === "HALF_DAY" ? shiftHours / 2 : 0;
    this.bulkRows.update((rows) =>
      rows.map((r) => ({ ...r, status, hoursWorked: hours }))
    );
  }

  updateBulkRowStatus(index: number, status: any) {
    const shiftHours = getWorkforceDefaults(this.bulkProjectId()).shiftHours;
    const hours = status === "PRESENT" ? shiftHours : status === "HALF_DAY" ? shiftHours / 2 : 0;
    this.bulkRows.update((rows) => {
      const copy = [...rows];
      copy[index] = { ...copy[index], status, hoursWorked: hours };
      return copy;
    });
  }

  updateBulkRowHours(index: number, hours: number) {
    this.bulkRows.update((rows) => {
      const copy = [...rows];
      copy[index] = { ...copy[index], hoursWorked: Number(hours) || 0 };
      return copy;
    });
  }

  submitBulkAttendance() {
    if (this.bulkRows().length === 0) return;
    this.bulkLoading.set(true);

    const entries: BulkAttendanceItemDto[] = this.bulkRows().map((r) => ({
      userId: r.userId,
      status: r.status,
      hoursWorked: r.hoursWorked,
      notes: r.notes || undefined,
    }));

    const rawDate = this.bulkDate() || getLocalDateString();
    const dateStr = rawDate.split("T")[0];

    const dto: BulkAttendanceDto = {
      date: `${dateStr}T00:00:00`,
      projectId: this.bulkProjectId() || undefined,
      entries,
    };

    this.attendanceSvc.bulkMark(dto).subscribe({
      next: (count) => {
        this.bulkLoading.set(false);
        this.bulkModalOpen.set(false);
        this.toast.success(`Attendance saved for ${count} workers.`);
        this.loadAttendanceData();
      },
      error: (err) => {
        this.bulkLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to mark bulk attendance.");
      },
    });
  }

  // ── Single Attendance Mark ───────────────────────────
  openSingleMarkModal(att?: AttendanceResponseDto) {
    if (att) {
      this.markForm.patchValue({
        userId: att.userId,
        projectId: att.projectId || null,
        date: (att.date || "").split("T")[0] || getLocalDateString(),
        status: att.status,
        hoursWorked: att.hoursWorked,
        notes: att.notes || "",
      });
    } else {
      const pid = this.selectedProjectId() || null;
      this.markForm.reset({
        userId: this.workforce()[0]?.id ?? 0,
        projectId: pid,
        date: this.selectedDate() || getLocalDateString(),
        status: "PRESENT",
        hoursWorked: getWorkforceDefaults(pid).shiftHours,
      });
    }
    this.markModalOpen.set(true);
  }

  submitSingleMark() {
    if (this.markForm.invalid) return;
    this.actionLoading.set(true);

    const v = this.markForm.value;
    const rawDate = v.date || getLocalDateString();
    const dateStr = rawDate.split("T")[0];

    const dto: MarkAttendanceDto = {
      userId: Number(v.userId),
      projectId: v.projectId ? Number(v.projectId) : undefined,
      date: `${dateStr}T00:00:00`,
      status: v.status || "PRESENT",
      hoursWorked: Number(v.hoursWorked) || 8,
      notes: v.notes || undefined,
    };

    this.attendanceSvc.mark(dto).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.markModalOpen.set(false);
        this.toast.success("Attendance updated.");
        this.loadAttendanceData();
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to save attendance.");
      },
    });
  }
}
