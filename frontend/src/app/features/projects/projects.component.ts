// src/app/features/projects/projects.component.ts
import {
  Component,
  OnInit,
  inject,
  signal,
  ChangeDetectionStrategy,
} from "@angular/core";
import { CommonModule } from "@angular/common";
import { ReactiveFormsModule, FormBuilder, Validators, FormsModule } from "@angular/forms";
import { ProjectService, UserService } from "../../core/services/api.services";
import { AuthService } from "../../core/services/auth.service";
import { ToastService } from "../../shared/components/ui.components";
import { ConfirmService } from "../../shared/components/confirm-modal.component";
import {
  ProjectResponseDto,
  CreateProjectDto,
  UpdateProjectDto,
  ProjectAssignment,
  UserResponseDto,
} from "../../core/models/domain.models";
import {
  BadgeComponent,
  ProgressBarComponent,
  ModalComponent,
  EmptyStateComponent,
  SkeletonComponent,
  SsPhoneInputComponent,
  CustomSelectComponent,
  CustomSelectOption,
} from "../../shared/components/ui.components";
import { InrFormatPipe, SsDatePipe } from "../../shared/pipes/format.pipe";
import { toIsoDateString } from "../../core/utils/date.utils";

@Component({
  selector: "ss-projects",
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    FormsModule,
    BadgeComponent,
    ProgressBarComponent,
    ModalComponent,
    EmptyStateComponent,
    SkeletonComponent,
    CustomSelectComponent,
    InrFormatPipe,
    SsPhoneInputComponent,
  ],
  templateUrl: "./projects.component.html",
  styleUrl: "./projects.component.scss",
})
export class ProjectsComponent implements OnInit {
  private projectSvc = inject(ProjectService);
  private userSvc = inject(UserService);
  auth = inject(AuthService);
  private toast = inject(ToastService);
  private confirm = inject(ConfirmService);
  private fb = inject(FormBuilder);

  // ── State Signals ───────────────────────────────────
  projects = signal<ProjectResponseDto[]>([]);
  totalCount = signal(0);
  loading = signal(true);
  error = signal("");

  // Filters & View Mode
  selectedStatus = signal<string>("");
  searchTerm = signal<string>("");
  viewMode = signal<"grid" | "table">("grid");

  // Modals State
  createModalOpen = signal(false);
  editModalOpen = signal(false);
  teamModalOpen = signal(false);
  actionLoading = signal(false);

  selectedProject = signal<ProjectResponseDto | null>(null);
  projectTeam = signal<ProjectAssignment[]>([]);
  availableUsers = signal<UserResponseDto[]>([]);
  loadingTeam = signal(false);
  selectedUserIdToAssign = signal<number | null>(null);
  projectTypeOptions: CustomSelectOption[] = [
    { value: "Commercial", label: "Commercial / Office", icon: "business" },
    { value: "Residential", label: "Residential Building", icon: "home" },
    { value: "Industrial", label: "Industrial / Warehouse", icon: "factory" },
    { value: "Infrastructure", label: "Infrastructure / Roadway", icon: "add_road" },
    { value: "Renovation", label: "Interior Fitout & Renovation", icon: "home_repair_service" },
  ];

  statusOptions: CustomSelectOption[] = [
    { value: "PLANNED", label: "PLANNED", badge: "PLANNED", badgeStatus: "PLANNED" },
    { value: "ACTIVE", label: "ACTIVE", badge: "ACTIVE", badgeStatus: "ACTIVE" },
    { value: "ON_HOLD", label: "ON_HOLD", badge: "ON_HOLD", badgeStatus: "ON_HOLD" },
    { value: "COMPLETED", label: "COMPLETED", badge: "COMPLETED", badgeStatus: "COMPLETED" },
    { value: "CANCELLED", label: "CANCELLED", badge: "CANCELLED", badgeStatus: "CANCELLED" },
  ];

  getAvailableStatuses(): CustomSelectOption[] {
    if (this.auth.isSupervisor()) {
      return this.statusOptions.filter((s) => s.value !== "CANCELLED");
    }
    return this.statusOptions;
  }

  // Forms
  createForm = this.fb.group({
    name: ["", [Validators.required, Validators.maxLength(200)]],
    projectCode: ["", [Validators.maxLength(50)]],
    clientName: ["", [Validators.maxLength(200)]],
    clientPhone: ["", [Validators.maxLength(20)]],
    clientEmail: ["", [Validators.email, Validators.maxLength(200)]],
    projectType: ["Commercial"],
    address: ["", [Validators.maxLength(500)]],
    city: ["", [Validators.maxLength(100)]],
    description: [""],
    budget: [0, [Validators.required, Validators.min(0)]],
    startDate: [""],
    expectedEndDate: [""],
  });

  editForm = this.fb.group({
    name: ["", [Validators.required, Validators.maxLength(200)]],
    clientName: [""],
    clientPhone: [""],
    clientEmail: ["", [Validators.email]],
    projectType: ["Commercial"],
    address: [""],
    city: [""],
    description: [""],
    budget: [0, [Validators.required, Validators.min(0)]],
    progress: [0, [Validators.required, Validators.min(0), Validators.max(100)]],
    status: ["ACTIVE", [Validators.required]],
    startDate: [""],
    expectedEndDate: [""],
    actualEndDate: [""],
  });

  generatingCode = signal(false);

  ngOnInit() {
    this.loadProjects();
  }

  loadProjects() {
    this.loading.set(true);
    this.error.set("");

    this.projectSvc
      .getAll({
        status: this.selectedStatus() || undefined,
        search: this.searchTerm() || undefined,
        pageSize: 50,
      })
      .subscribe({
        next: (res) => {
          this.projects.set(res.data || []);
          this.totalCount.set(res.totalCount || 0);
          this.loading.set(false);
        },
        error: (err) => {
          this.error.set(err?.error?.message || "Failed to load projects.");
          this.loading.set(false);
        },
      });
  }

  generateRandomProjectCode(): string {
    const year = new Date().getFullYear();
    const chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    let rand = "";
    for (let i = 0; i < 4; i++) {
      rand += chars.charAt(Math.floor(Math.random() * chars.length));
    }
    return `PRJ-${year}-${rand}`;
  }

  loadNextProjectCode() {
    this.generatingCode.set(true);
    this.projectSvc.getNextCode().subscribe({
      next: (code: any) => {
        const finalCode =
          typeof code === "string" && code.trim()
            ? code.trim()
            : code && code.data
            ? code.data
            : this.generateRandomProjectCode();

        this.createForm.controls.projectCode.setValue(finalCode);
        this.createForm.controls.projectCode.markAsDirty();
        this.generatingCode.set(false);
      },
      error: () => {
        const fallbackCode = this.generateRandomProjectCode();
        this.createForm.controls.projectCode.setValue(fallbackCode);
        this.createForm.controls.projectCode.markAsDirty();
        this.generatingCode.set(false);
      },
    });
  }

  onFilterStatus(status: string) {
    this.selectedStatus.set(status);
    this.loadProjects();
  }

  private searchTimer?: any;

  onSearch(term: string) {
    this.searchTerm.set(term);
    clearTimeout(this.searchTimer);
    if (!term) {
      this.loadProjects();
      return;
    }
    this.searchTimer = setTimeout(() => {
      this.loadProjects();
    }, 280);
  }

  openCreateModal() {
    this.createForm.reset({
      projectType: "Commercial",
      budget: 0,
      startDate: toIsoDateString(),
    });
    this.loadNextProjectCode();
    this.createModalOpen.set(true);
  }

  submitCreate() {
    if (this.createForm.invalid) return;
    this.actionLoading.set(true);

    const v = this.createForm.value;
    const dto: CreateProjectDto = {
      name: v.name!,
      projectCode: v.projectCode?.trim() || undefined,
      clientName: v.clientName || undefined,
      clientPhone: v.clientPhone || undefined,
      clientEmail: v.clientEmail || undefined,
      projectType: v.projectType || undefined,
      address: v.address || undefined,
      city: v.city || undefined,
      description: v.description || undefined,
      budget: Number(v.budget) || 0,
      startDate: v.startDate || undefined,
      expectedEndDate: v.expectedEndDate || undefined,
    };

    this.projectSvc.create(dto).subscribe({
      next: (created) => {
        this.actionLoading.set(false);
        this.createModalOpen.set(false);
        this.toast.success(`Project "${created.name}" (${created.projectCode || "Created"}) created successfully.`);
        this.loadProjects();
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to create project.");
      },
    });
  }

  openEditModal(p: ProjectResponseDto, e?: Event) {
    if (e) e.stopPropagation();
    this.selectedProject.set(p);

    this.editForm.patchValue({
      name: p.name,
      clientName: p.clientName || "",
      clientPhone: p.clientPhone || "",
      clientEmail: p.clientEmail || "",
      projectType: p.projectType || "Commercial",
      address: p.address || "",
      city: p.city || "",
      description: p.description || "",
      budget: p.budget,
      progress: p.progress,
      status: p.status,
      startDate: p.startDate ? p.startDate.split("T")[0] : "",
      expectedEndDate: p.expectedEndDate ? p.expectedEndDate.split("T")[0] : "",
      actualEndDate: p.actualEndDate ? p.actualEndDate.split("T")[0] : "",
    });

    if (this.auth.isSupervisor()) {
      // Supervisor has limited update rights: only status, progress, remarks, and actual completion date
      this.editForm.controls.name.disable();
      this.editForm.controls.clientName.disable();
      this.editForm.controls.clientPhone.disable();
      this.editForm.controls.clientEmail.disable();
      this.editForm.controls.projectType.disable();
      this.editForm.controls.address.disable();
      this.editForm.controls.city.disable();
      this.editForm.controls.budget.disable();
      this.editForm.controls.startDate.disable();
      this.editForm.controls.expectedEndDate.disable();

      this.editForm.controls.status.enable();
      this.editForm.controls.progress.enable();
      this.editForm.controls.description.enable();
      this.editForm.controls.actualEndDate.enable();
    } else {
      this.editForm.enable();
    }

    this.editModalOpen.set(true);
  }

  submitEdit() {
    if (this.editForm.invalid || !this.selectedProject()) return;
    this.actionLoading.set(true);

    const p = this.selectedProject()!;
    const v = this.editForm.getRawValue();
    const dto: UpdateProjectDto = {
      name: v.name || p.name,
      clientName: v.clientName || undefined,
      clientPhone: v.clientPhone || undefined,
      clientEmail: v.clientEmail || undefined,
      projectType: v.projectType || undefined,
      address: v.address || undefined,
      city: v.city || undefined,
      description: v.description || undefined,
      budget: Number(v.budget) || 0,
      progress: Number(v.progress) || 0,
      status: v.status || "ACTIVE",
      startDate: v.startDate || undefined,
      expectedEndDate: v.expectedEndDate || undefined,
      actualEndDate: v.actualEndDate || undefined,
    };

    this.projectSvc.update(p.id, dto).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.editModalOpen.set(false);
        const msg = this.auth.isSupervisor()
          ? `Site "${p.name}" progress and status updated.`
          : `Project "${p.name}" updated successfully.`;
        this.toast.success(msg);
        this.loadProjects();
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to update project.");
      },
    });
  }

  async deleteProject(p: ProjectResponseDto, e?: Event) {
    if (e) e.stopPropagation();
    if (!this.auth.isAdmin() && !this.auth.isSuperAdmin()) {
      this.toast.error("Only Organization Administrators can delete projects.");
      return;
    }
    const confirmed = await this.confirm.open({
      title: `Delete Project "${p.name}"?`,
      message: `Are you sure you want to delete "${p.name}" (${p.projectCode || 'PRJ-' + p.id})? Note: Projects with active tasks, expenses, or workforce logs cannot be deleted and should be set to CANCELLED instead.`,
      confirmLabel: "Delete Project",
      danger: true,
    });

    if (confirmed) {
      this.projectSvc.delete(p.id).subscribe({
        next: () => {
          this.toast.success(`Project "${p.name}" deleted successfully.`);
          this.loadProjects();
        },
        error: (err) => {
          this.toast.error(err?.error?.message || "Failed to delete project.");
        },
      });
    }
  }

  // ── Team Assignments ─────────────────────────────────
  openTeamModal(p: ProjectResponseDto, e?: Event) {
    if (e) e.stopPropagation();
    this.selectedProject.set(p);
    this.selectedUserIdToAssign.set(null);
    this.teamModalOpen.set(true);
    this.loadTeamData(p.id);
  }

  loadTeamData(projectId: number) {
    this.loadingTeam.set(true);

    this.projectSvc.getTeam(projectId).subscribe({
      next: (team) => {
        this.projectTeam.set(team || []);
        this.loadingTeam.set(false);
      },
      error: () => this.loadingTeam.set(false),
    });

    // Fetch org users to assign
    this.userSvc.getAll({ pageSize: 100, isActive: true }).subscribe({
      next: (res) => {
        this.availableUsers.set(res.data || []);
      },
    });
  }

  assignUserToProject() {
    const userId = this.selectedUserIdToAssign();
    const project = this.selectedProject();
    if (!userId || !project) return;

    this.projectSvc.assignUser(project.id, userId).subscribe({
      next: () => {
        this.toast.success("Team member assigned to project.");
        this.selectedUserIdToAssign.set(null);
        this.loadTeamData(project.id);
        this.loadProjects();
      },
      error: (err) => {
        this.toast.error(err?.error?.message || "User is already assigned.");
      },
    });
  }

  unassignUser(assignment: ProjectAssignment) {
    const project = this.selectedProject();
    if (!project) return;

    this.projectSvc.unassignUser(project.id, assignment.userId).subscribe({
      next: () => {
        this.toast.success("User unassigned from project");
        this.loadTeamData(project.id);
        this.loadProjects();
      },
      error: (err) => {
        this.toast.error(err?.error?.message || "Failed to unassign user.");
      },
    });
  }
}
