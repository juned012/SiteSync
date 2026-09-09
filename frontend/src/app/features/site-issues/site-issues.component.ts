// src/app/features/site-issues/site-issues.component.ts
import {
  Component,
  OnInit,
  inject,
  signal,
  ChangeDetectionStrategy,
} from "@angular/core";
import { CommonModule } from "@angular/common";
import { ReactiveFormsModule, FormsModule, FormBuilder, Validators } from "@angular/forms";
import { SiteIssueService, ProjectService, UserService } from "../../core/services/api.services";
import { AuthService } from "../../core/services/auth.service";
import { ToastService } from "../../shared/components/ui.components";
import { ConfirmService } from "../../shared/components/confirm-modal.component";
import {
  SiteIssueResponseDto,
  CreateSiteIssueDto,
  UpdateSiteIssueDto,
  ProjectResponseDto,
  UserResponseDto,
} from "../../core/models/domain.models";
import {
  AvatarComponent,
  BadgeComponent,
  ModalComponent,
  EmptyStateComponent,
  SkeletonComponent,
  CustomSelectComponent,
  CustomSelectOption,
} from "../../shared/components/ui.components";
import { SsDatePipe } from "../../shared/pipes/format.pipe";

@Component({
  selector: "ss-site-issues",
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
    CustomSelectComponent,
    SsDatePipe,
  ],
  templateUrl: "./site-issues.component.html",
  styleUrl: "./site-issues.component.scss",
})
export class SiteIssuesComponent implements OnInit {
  private issueSvc = inject(SiteIssueService);
  private projectSvc = inject(ProjectService);
  private userSvc = inject(UserService);
  auth = inject(AuthService);
  private toast = inject(ToastService);
  private confirm = inject(ConfirmService);
  private fb = inject(FormBuilder);

  // ── State Signals ───────────────────────────────────
  issues = signal<SiteIssueResponseDto[]>([]);
  totalCount = signal(0);
  projects = signal<ProjectResponseDto[]>([]);
  workforce = signal<UserResponseDto[]>([]);
  loading = signal(true);
  error = signal("");

  // Filters
  selectedStatus = signal<string>("");
  selectedPriority = signal<string>("");
  selectedProjectId = signal<number | null>(null);

  // Modals
  createModalOpen = signal(false);
  resolveModalOpen = signal(false);
  actionLoading = signal(false);
  selectedIssue = signal<SiteIssueResponseDto | null>(null);

  priorityOptions: CustomSelectOption[] = [
    { value: "CRITICAL", label: "CRITICAL (Immediate safety hazard)", badge: "CRITICAL", badgeStatus: "CRITICAL" },
    { value: "HIGH", label: "HIGH (Work blocked)", badge: "HIGH", badgeStatus: "HIGH" },
    { value: "MEDIUM", label: "MEDIUM (Minor delay)", badge: "MEDIUM", badgeStatus: "MEDIUM" },
    { value: "LOW", label: "LOW (Cosmetic / Observation)", badge: "LOW", badgeStatus: "LOW" },
  ];

  resolveStatusOptions: CustomSelectOption[] = [
    { value: "RESOLVED", label: "RESOLVED (Action taken & inspected)", badge: "RESOLVED", badgeStatus: "RESOLVED" },
    { value: "IN_PROGRESS", label: "IN_PROGRESS (Under repair)", badge: "IN_PROGRESS", badgeStatus: "IN_PROGRESS" },
    { value: "CLOSED", label: "CLOSED (Archived)", badge: "COMPLETED", badgeStatus: "COMPLETED" },
  ];

  // Forms
  createForm = this.fb.group({
    projectId: [null as number | null, [Validators.required]],
    title: ["", [Validators.required, Validators.maxLength(200)]],
    priority: ["MEDIUM", [Validators.required]],
    assignedTo: [null as number | null],
    description: ["", [Validators.required]],
  });

  resolveForm = this.fb.group({
    status: ["RESOLVED", [Validators.required]],
    resolutionNotes: ["", [Validators.required]],
  });

  ngOnInit() {
    this.loadProjects();
    this.loadWorkforce();
    this.loadIssues();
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

  loadIssues() {
    this.loading.set(true);
    this.error.set("");

    this.issueSvc
      .getAll({
        projectId: this.selectedProjectId() || undefined,
        status: this.selectedStatus() || undefined,
        priority: this.selectedPriority() || undefined,
        pageSize: 50,
      })
      .subscribe({
        next: (res) => {
          this.issues.set(res.data || []);
          this.totalCount.set(res.totalCount || 0);
          this.loading.set(false);
        },
        error: (err) => {
          this.error.set(err?.error?.message || "Failed to load issues.");
          this.loading.set(false);
        },
      });
  }

  onStatusFilter(status: string) {
    this.selectedStatus.set(status);
    this.loadIssues();
  }

  onPriorityFilter(priority: string) {
    this.selectedPriority.set(priority);
    this.loadIssues();
  }

  onProjectFilter(val: string) {
    this.selectedProjectId.set(val ? Number(val) : null);
    this.loadIssues();
  }

  openCreateModal() {
    const defaultProjId = this.selectedProjectId() || (this.projects().length > 0 ? this.projects()[0].id : null);
    this.createForm.reset({
      projectId: defaultProjId,
      title: "",
      priority: "HIGH",
      assignedTo: null,
      description: "",
    });
    this.createModalOpen.set(true);
  }

  submitCreate() {
    if (this.createForm.invalid) return;
    this.actionLoading.set(true);

    const v = this.createForm.value;
    const dto: CreateSiteIssueDto = {
      projectId: Number(v.projectId),
      title: v.title!,
      priority: v.priority || "MEDIUM",
      assignedTo: v.assignedTo ? Number(v.assignedTo) : undefined,
      description: v.description!,
    };

    this.issueSvc.create(dto).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.createModalOpen.set(false);
        this.toast.success("Incident reported.");
        this.loadIssues();
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to report issue.");
      },
    });
  }

  openResolveModal(issue: SiteIssueResponseDto) {
    this.selectedIssue.set(issue);
    this.resolveForm.patchValue({
      status: "RESOLVED",
      resolutionNotes: issue.resolutionNotes || "",
    });
    this.resolveModalOpen.set(true);
  }

  submitResolve() {
    if (this.resolveForm.invalid || !this.selectedIssue()) return;
    this.actionLoading.set(true);

    const issue = this.selectedIssue()!;
    const v = this.resolveForm.value;
    const dto: UpdateSiteIssueDto = {
      status: v.status!,
      resolutionNotes: v.resolutionNotes!,
    };

    this.issueSvc.updateStatus(issue.id, dto).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.resolveModalOpen.set(false);
        this.toast.success(`Issue status updated to ${v.status}.`);
        this.loadIssues();
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to update issue.");
      },
    });
  }

  async deleteIssue(issue: SiteIssueResponseDto) {
    const confirmed = await this.confirm.open({
      title: "Delete Incident Report",
      message: `Are you sure you want to delete "${issue.title}"? This record will be permanently removed.`,
      confirmLabel: "Delete Incident",
      danger: true,
    });

    if (confirmed) {
      this.issueSvc.delete(issue.id).subscribe({
        next: () => {
          this.toast.success("Issue deleted.");
          this.loadIssues();
        },
        error: (err) => {
          this.toast.error(err?.error?.message || "Failed to delete issue.");
        },
      });
    }
  }
}
