// src/app/features/employees/employees.component.ts
import {
  Component,
  OnInit,
  inject,
  signal,
  computed,
  ChangeDetectionStrategy,
} from "@angular/core";
import { CommonModule } from "@angular/common";
import { ReactiveFormsModule, FormBuilder, Validators } from "@angular/forms";
import { ActivatedRoute } from "@angular/router";
import { UserService, ProjectService } from "../../core/services/api.services";
import { AuthService } from "../../core/services/auth.service";
import { ToastService } from "../../shared/components/ui.components";
import { ConfirmService } from "../../shared/components/confirm-modal.component";
import {
  UserResponseDto,
  CreateUserDto,
  UpdateUserDto,
  ProjectResponseDto,
} from "../../core/models/domain.models";
import {
  AvatarComponent,
  ModalComponent,
  EmptyStateComponent,
  SkeletonComponent,
  SsPhoneInputComponent,
  CustomSelectComponent,
  CustomSelectOption,
} from "../../shared/components/ui.components";
import { strongPasswordValidator, generateSecurePassword as createSecurePwd, PASSWORD_REQUIREMENTS_MSG } from "../../core/utils/password.validator";
import { WorkforceConfigComponent, WorkforceDefaults, getWorkforceDefaults } from "../../shared/components/workforce-config.component";
import { FormsModule } from "@angular/forms";
import { InrFormatPipe, SsDatePipe } from "../../shared/pipes/format.pipe";
import { toIsoDateString } from "../../core/utils/date.utils";

@Component({
  selector: "ss-employees",
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    FormsModule,
    AvatarComponent,
    ModalComponent,
    EmptyStateComponent,
    SkeletonComponent,
    CustomSelectComponent,
    InrFormatPipe,
    SsPhoneInputComponent,
    WorkforceConfigComponent,
  ],
  templateUrl: "./employees.component.html",
  styleUrl: "./employees.component.scss",
})
export class EmployeesComponent implements OnInit {
  private userSvc = inject(UserService);
  private projectSvc = inject(ProjectService);
  auth = inject(AuthService);
  private toast = inject(ToastService);
  private confirm = inject(ConfirmService);
  private fb = inject(FormBuilder);
  private route = inject(ActivatedRoute);

  // ── Signals ─────────────────────────────────────────
  users = signal<UserResponseDto[]>([]);
  totalCount = signal(0);
  loading = signal(true);
  error = signal("");
  viewMode = signal<"grid" | "table">("grid");

  // Filters
  searchTerm = signal<string>("");
  selectedRole = signal<string>("");
  selectedStatus = signal<string>("");
  selectedProjectId = signal<number | null>(null);

  // ── Computed Statistics ─────────────────────────────
  totalWorkforce = computed(() => this.users().length);
  activeCount = computed(() => this.users().filter((u) => u.isActive).length);
  inactiveCount = computed(() => this.users().filter((u) => !u.isActive).length);
  managersCount = computed(() => this.users().filter((u) => u.role === "MANAGER").length);
  supervisorsCount = computed(() => this.users().filter((u) => u.role === "SUPERVISOR").length);
  labourersCount = computed(() => this.users().filter((u) => u.role === "LABOUR").length);
  totalDailyPayroll = computed(() =>
    this.users()
      .filter((u) => u.isActive)
      .reduce((sum, u) => sum + (u.dailyWage || 0), 0)
  );

  statusFilterOptions: CustomSelectOption[] = [
    { value: "", label: "All Statuses" },
    { value: "active", label: "Active Only" },
    { value: "inactive", label: "Inactive Only" },
  ];

  roleOptions: CustomSelectOption[] = [
    { value: "LABOUR", label: "Field Worker (Labor / Tradesperson)", icon: "engineering" },
    { value: "SUPERVISOR", label: "SUPERVISOR (Site In-charge)", icon: "badge" },
    { value: "MANAGER", label: "MANAGER (Project Manager)", icon: "manage_accounts" },
  ];

  getRoleOptions(): CustomSelectOption[] {
    if (this.auth.isCompanyOwnerOrAbove()) {
      return this.roleOptions;
    }
    return this.roleOptions.filter((r) => r.value !== "MANAGER");
  }

  // Projects list for assignment in create and edit forms
  projects = signal<ProjectResponseDto[]>([]);
  createSelectedProjectIds = signal<number[]>([]);
  editSelectedProjectIds = signal<number[]>([]);

  toggleCreateProject(id: number) {
    const current = this.createSelectedProjectIds();
    if (current.includes(id)) {
      this.createSelectedProjectIds.set(current.filter((x) => x !== id));
    } else {
      this.createSelectedProjectIds.set([...current, id]);
    }
  }

  toggleEditProject(id: number) {
    const current = this.editSelectedProjectIds();
    if (current.includes(id)) {
      this.editSelectedProjectIds.set(current.filter((x) => x !== id));
    } else {
      this.editSelectedProjectIds.set([...current, id]);
    }
  }

  isCreateProjectSelected(id: number): boolean {
    return this.createSelectedProjectIds().includes(id);
  }

  isEditProjectSelected(id: number): boolean {
    return this.editSelectedProjectIds().includes(id);
  }

  selectAllCreateProjects() {
    this.createSelectedProjectIds.set(this.projects().map((p) => p.id));
  }

  clearCreateProjects() {
    this.createSelectedProjectIds.set([]);
  }

  selectAllEditProjects() {
    this.editSelectedProjectIds.set(this.projects().map((p) => p.id));
  }

  clearEditProjects() {
    this.editSelectedProjectIds.set([]);
  }

  // Modals
  createModalOpen = signal(false);
  editModalOpen = signal(false);
  resetPwModalOpen = signal(false);
  actionLoading = signal(false);
  selectedUser = signal<UserResponseDto | null>(null);

  // Forms
  createForm = this.fb.group({
    fullName: ["", [Validators.required, Validators.maxLength(200)]],
    username: ["", [Validators.required, Validators.maxLength(100)]],
    email: ["", [Validators.email]],
    phone: ["", [Validators.maxLength(20)]],
    password: ["", [Validators.required, Validators.minLength(8), strongPasswordValidator()]],
    role: ["LABOUR", [Validators.required]],
    skill: ["Mason"],
    dailyWage: [500, [Validators.required, Validators.min(0)]],
    address: [""],
    city: [""],
    state: [""],
    emergencyContact: [""],
    joiningDate: [""],
  });

  editForm = this.fb.group({
    fullName: ['', [Validators.required, Validators.maxLength(200)]],
    role: ['LABOUR', [Validators.required]],
    email: ['', [Validators.email]],
    phone: [''],
    skill: [''],
    dailyWage: [0, [Validators.required, Validators.min(0)]],
    address: [''],
    city: [''],
    state: [''],
    emergencyContact: [''],
    joiningDate: [''],
    isActive: [true],
  });

  resetPwForm = this.fb.group({
    newPassword: ["", [Validators.required, Validators.minLength(8), strongPasswordValidator()]],
    forceChangeOnLogin: [true],
  });

  ngOnInit() {
    const qpProjectId = this.route.snapshot.queryParamMap.get("projectId");
    if (qpProjectId && !Number.isNaN(Number(qpProjectId))) {
      this.selectedProjectId.set(Number(qpProjectId));
    }
    this.loadUsers();
    this.loadProjects();
  }

  loadUsers() {
    this.loading.set(true);
    this.error.set("");

    this.userSvc
      .getAll({
        role: this.selectedRole() || undefined,
        projectId: this.selectedProjectId() || undefined,
        isActive: this.selectedStatus() === "" ? undefined : this.selectedStatus() === "active",
        search: this.searchTerm() || undefined,
        pageSize: 50,
      })
      .subscribe({
        next: (res) => {
          this.users.set(res.data || []);
          this.totalCount.set(res.totalCount || 0);
          this.loading.set(false);
        },
        error: (err) => {
          this.error.set(err?.error?.message || "Failed to load workforce.");
          this.loading.set(false);
        },
      });
  }

  loadProjects() {
    this.projectSvc.getAll({ pageSize: 100 }).subscribe({
      next: (res) => this.projects.set(res.data || []),
    });
  }

  onFilterRole(role: string) {
    this.selectedRole.set(role);
    this.loadUsers();
  }

  onFilterStatus(status: string) {
    this.selectedStatus.set(status);
    this.loadUsers();
  }

  private searchTimer?: any;

  onSearch(term: string) {
    this.searchTerm.set(term);
    clearTimeout(this.searchTimer);
    if (!term) {
      this.loadUsers();
      return;
    }
    this.searchTimer = setTimeout(() => {
      this.loadUsers();
    }, 280);
  }

  clearSearch() {
    clearTimeout(this.searchTimer);
    this.searchTerm.set("");
    this.loadUsers();
  }

  hasActiveFilters(): boolean {
    return !!this.searchTerm() || !!this.selectedRole() || !!this.selectedStatus() || this.selectedProjectId() !== null;
  }

  resetFilters() {
    this.searchTerm.set("");
    this.selectedRole.set("");
    this.selectedStatus.set("");
    this.selectedProjectId.set(null);
    this.loadUsers();
  }

  onProjectFilterChange(projectId: number | null) {
    this.selectedProjectId.set(projectId);
    this.loadUsers();
  }

  onWorkforceConfigSaved(cfg: WorkforceDefaults) {
    this.createForm.patchValue({ dailyWage: cfg.dailyWage });
  }

  private resolveDefaultDailyWage(): number {
    const pid = this.selectedProjectId();
    try {
      if (pid && localStorage.getItem(`sitesync_workforce_defaults_project_${pid}`)) {
        return getWorkforceDefaults(pid).dailyWage;
      }
      if (localStorage.getItem("sitesync_workforce_defaults")) {
        return getWorkforceDefaults(pid).dailyWage;
      }
    } catch {}
    return 500;
  }

  /** Returns true for COMPANY_OWNER / ADMIN / SUPER_ADMIN accounts — these are protected and must not be edited/deleted from the Workforce page */
  isProtectedAccount(u: UserResponseDto): boolean {
    return u.role === 'COMPANY_OWNER' || u.role === 'ADMIN' || u.role === 'SUPER_ADMIN';
  }

  // Password Generation & Visibility
  showCreatePassword = signal(true);
  showResetPassword = signal(true);

  generateSecurePassword(prefix = "Site"): string {
    return createSecurePwd(prefix);
  }

  generateCreatePassword() {
    const pwd = this.generateSecurePassword("Site");
    this.createForm.patchValue({ password: pwd });
    this.showCreatePassword.set(true);
    this.toast.info(`Generated password: ${pwd}`);
  }

  generateResetPassword() {
    const pwd = this.generateSecurePassword("Pass");
    this.resetPwForm.patchValue({ newPassword: pwd });
    this.showResetPassword.set(true);
    this.toast.info(`Generated password: ${pwd}`);
  }

  copyToClipboard(text?: string | null, label = "Password") {
    if (!text) return;
    navigator.clipboard?.writeText(text);
    this.toast.success(`${label} copied to clipboard.`);
  }

  openCreateModal() {
    const initialPw = this.generateSecurePassword("Site");
    const activePid = this.selectedProjectId();
    this.createForm.reset({
      role: "LABOUR",
      skill: "Mason",
      dailyWage: this.resolveDefaultDailyWage(),
      password: initialPw,
      joiningDate: toIsoDateString(),
    });
    this.createSelectedProjectIds.set(activePid ? [activePid] : []);
    this.showCreatePassword.set(true);
    this.createModalOpen.set(true);
  }

  submitCreate() {
    if (this.createForm.invalid) return;
    this.actionLoading.set(true);

    const v = this.createForm.value;
    const selectedPids = this.createSelectedProjectIds();

    const dto: CreateUserDto = {
      fullName: v.fullName!,
      username: v.username!,
      email: v.email || undefined,
      phone: v.phone || undefined,
      password: v.password!,
      role: v.role || "LABOUR",
      skill: v.skill || undefined,
      dailyWage: Number(v.dailyWage) || 0,
      address: v.address || undefined,
      city: v.city || undefined,
      state: v.state || undefined,
      emergencyContact: v.emergencyContact || undefined,
      joiningDate: v.joiningDate || undefined,
      assignedProjectIds: selectedPids.length > 0 ? selectedPids : undefined,
    };

    this.userSvc.create(dto).subscribe({
      next: (created) => {
        this.actionLoading.set(false);
        this.createModalOpen.set(false);
        this.toast.success(`Employee "${created.fullName}" created with assigned projects.`);
        this.loadUsers();
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to create user.");
      },
    });
  }

  openEditModal(u: UserResponseDto) {
    this.selectedUser.set(u);
    this.editForm.patchValue({
      fullName: u.fullName,
      role: (u.role || 'LABOUR').toUpperCase(),
      email: u.email || '',
      phone: u.phone || '',
      skill: u.skill || '',
      dailyWage: u.dailyWage,
      address: u.address || '',
      city: u.city || '',
      state: u.state || '',
      emergencyContact: u.emergencyContact || '',
      joiningDate: u.joiningDate ? u.joiningDate.split('T')[0] : '',
      isActive: u.isActive,
    });

    // Resolve assigned project IDs
    let currentIds: number[] = [];
    if (u.assignedProjectIds && u.assignedProjectIds.length > 0) {
      currentIds = [...u.assignedProjectIds];
    } else if (u.assignedProjects && u.assignedProjects.length > 0) {
      currentIds = this.projects()
        .filter(p => u.assignedProjects!.includes(p.name))
        .map(p => p.id);
    }
    this.editSelectedProjectIds.set(currentIds);

    this.editModalOpen.set(true);
  }

  submitEdit() {
    if (this.editForm.invalid || !this.selectedUser()) return;
    this.actionLoading.set(true);

    const u = this.selectedUser()!;
    const v = this.editForm.value;
    const selectedPids = this.editSelectedProjectIds();

    const dto: UpdateUserDto = {
      fullName: v.fullName!,
      role: v.role ? v.role.toString().trim().toUpperCase() : undefined,
      email: v.email || undefined,
      phone: v.phone || undefined,
      skill: v.skill || undefined,
      dailyWage: Number(v.dailyWage) || 0,
      address: v.address || undefined,
      city: v.city || undefined,
      state: v.state || undefined,
      emergencyContact: v.emergencyContact || undefined,
      isActive: v.isActive ?? true,
      assignedProjectIds: selectedPids,
    };

    this.userSvc.update(u.id, dto).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.editModalOpen.set(false);
        this.toast.success(`Team member "${u.fullName}" updated successfully.`);
        this.loadUsers();
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to update user.");
      },
    });
  }

  toggleUserStatus(u: UserResponseDto) {
    const newStatus = !u.isActive;
    this.userSvc.toggleStatus(u.id, newStatus).subscribe({
      next: () => {
        this.toast.success(`User ${newStatus ? "activated" : "deactivated"}.`);
        this.loadUsers();
      },
      error: (err) => {
        this.toast.error(err?.error?.message || "Failed to toggle status.");
      },
    });
  }

  openResetPwModal(u: UserResponseDto) {
    this.selectedUser.set(u);
    const initialPw = this.generateSecurePassword("Pass");
    this.resetPwForm.reset({
      newPassword: initialPw,
      forceChangeOnLogin: true,
    });
    this.showResetPassword.set(true);
    this.resetPwModalOpen.set(true);
  }

  async submitResetPw() {
    if (this.resetPwForm.invalid || !this.selectedUser()) return;

    const u = this.selectedUser()!;
    const v = this.resetPwForm.value;

    const confirmed = await this.confirm.open({
      title: "Reset User Password",
      message: `Set a temporary password for ${u.fullName} (${u.role}) to "${v.newPassword}". They will be prompted to choose a new password on their next login.`,
      confirmLabel: "Reset Password",
      cancelLabel: "Cancel",
      danger: false,
    });

    if (!confirmed) return;

    this.actionLoading.set(true);

    this.auth
      .adminResetPassword(u.id, {
        newPassword: v.newPassword!,
        forceChangeOnLogin: v.forceChangeOnLogin ?? true,
      })
      .subscribe({
        next: () => {
          this.actionLoading.set(false);
          this.resetPwModalOpen.set(false);
          this.toast.success(`Password for "${u.fullName}" has been reset.`);
        },
        error: (err) => {
          this.actionLoading.set(false);
          this.toast.error(err?.error?.message || "Failed to reset password.");
        },
      });
  }

  async deleteUser(u: UserResponseDto) {
    const confirmed = await this.confirm.open({
      title: "Remove Team Member",
      message: `Remove ${u.fullName} (${u.role}) from your organization? They will be unassigned from all active projects.`,
      confirmLabel: "Remove Member",
      danger: true,
    });

    if (confirmed) {
      this.userSvc.delete(u.id).subscribe({
        next: () => {
          this.toast.success(`${u.fullName} removed.`);
          this.loadUsers();
        },
        error: (err) => {
          this.toast.error(err?.error?.message || "Failed to delete user.");
        },
      });
    }
  }
}
