// src/app/features/tasks/tasks.component.ts
import {
  Component,
  OnInit,
  inject,
  signal,
  computed,
  ChangeDetectionStrategy,
} from "@angular/core";
import { CommonModule } from "@angular/common";
import { ReactiveFormsModule, FormBuilder, Validators, FormsModule } from "@angular/forms";
import { TaskService, ProjectService, UserService } from "../../core/services/api.services";
import { AuthService } from "../../core/services/auth.service";
import { ToastService } from "../../shared/components/ui.components";
import { ConfirmService } from "../../shared/components/confirm-modal.component";
import {
  TaskResponseDto,
  TaskCommentDto,
  CreateTaskDto,
  UpdateTaskDto,
  ProjectResponseDto,
  UserResponseDto,
} from "../../core/models/domain.models";
import {
  AvatarComponent,
  BadgeComponent,
  ProgressBarComponent,
  ModalComponent,
  EmptyStateComponent,
  SkeletonComponent,
  CustomSelectComponent,
  CustomSelectOption,
} from "../../shared/components/ui.components";
import { SsDatePipe } from "../../shared/pipes/format.pipe";
import { toIsoDateString } from "../../core/utils/date.utils";

@Component({
  selector: "ss-tasks",
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    FormsModule,
    AvatarComponent,
    BadgeComponent,
    ProgressBarComponent,
    ModalComponent,
    EmptyStateComponent,
    SkeletonComponent,
    CustomSelectComponent,
    SsDatePipe,
  ],
  templateUrl: "./tasks.component.html",
  styleUrl: "./tasks.component.scss",
})
export class TasksComponent implements OnInit {
  private taskSvc = inject(TaskService);
  private projectSvc = inject(ProjectService);
  private userSvc = inject(UserService);
  auth = inject(AuthService);
  private toast = inject(ToastService);
  private confirm = inject(ConfirmService);
  private fb = inject(FormBuilder);

  // ── State Signals ───────────────────────────────────
  tasks = signal<TaskResponseDto[]>([]);
  totalCount = signal(0);
  projects = signal<ProjectResponseDto[]>([]);
  workforce = signal<UserResponseDto[]>([]);
  loading = signal(true);
  error = signal("");

  // Filters & View
  viewMode = signal<"kanban" | "table">("kanban");
  selectedProjectId = signal<number | null>(null);
  selectedPriority = signal<string>("");
  selectedStatus = signal<string>("");
  searchTerm = signal<string>("");

  // Modals State
  createModalOpen = signal(false);
  editModalOpen = signal(false);
  commentsModalOpen = signal(false);
  actionLoading = signal(false);

  selectedTask = signal<TaskResponseDto | null>(null);
  taskComments = signal<TaskCommentDto[]>([]);
  newCommentText = signal("");
  commentLoading = signal(false);

  // Kanban Columns Definition
  kanbanColumns = [
    { key: "TODO", title: "To Do / Backlog", icon: "pending_actions", color: "var(--warning)" },
    { key: "IN_PROGRESS", title: "In Progress", icon: "engineering", color: "var(--info)" },
    { key: "BLOCKED", title: "Blocked / On Hold", icon: "block", color: "var(--danger)" },
    { key: "COMPLETED", title: "Completed", icon: "task_alt", color: "var(--success)" },
  ];

  priorityOptions: CustomSelectOption[] = [
    { value: "LOW", label: "LOW", badge: "LOW", badgeStatus: "LOW" },
    { value: "MEDIUM", label: "MEDIUM", badge: "MEDIUM", badgeStatus: "MEDIUM" },
    { value: "HIGH", label: "HIGH", badge: "HIGH", badgeStatus: "HIGH" },
    { value: "URGENT", label: "URGENT", badge: "URGENT", badgeStatus: "URGENT" },
  ];

  taskStatusOptions: CustomSelectOption[] = [
    { value: "TODO", label: "TODO / Backlog", badge: "TODO", badgeStatus: "TODO" },
    { value: "IN_PROGRESS", label: "IN_PROGRESS", badge: "IN_PROGRESS", badgeStatus: "IN_PROGRESS" },
    { value: "BLOCKED", label: "BLOCKED", badge: "BLOCKED", badgeStatus: "BLOCKED" },
    { value: "COMPLETED", label: "COMPLETED", badge: "COMPLETED", badgeStatus: "COMPLETED" },
  ];

  // Forms
  createForm = this.fb.group({
    title: ["", [Validators.required, Validators.maxLength(200)]],
    projectId: [null as number | null, [Validators.required]],
    assignedTo: [null as number | null],
    priority: ["MEDIUM", [Validators.required]],
    startDate: [""],
    dueDate: [""],
    description: [""],
  });

  editForm = this.fb.group({
    title: ["", [Validators.required, Validators.maxLength(200)]],
    assignedTo: [null as number | null],
    priority: ["MEDIUM", [Validators.required]],
    status: ["TODO", [Validators.required]],
    progress: [0, [Validators.required, Validators.min(0), Validators.max(100)]],
    startDate: [""],
    dueDate: [""],
    description: [""],
  });

  ngOnInit() {
    this.loadProjects();
    this.loadWorkforce();
    this.loadTasks();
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

  loadTasks() {
    this.loading.set(true);
    this.error.set("");

    this.taskSvc
      .getAll({
        projectId: this.selectedProjectId() || undefined,
        status: this.selectedStatus() || undefined,
        priority: this.selectedPriority() || undefined,
        search: this.searchTerm() || undefined,
        pageSize: 100,
      })
      .subscribe({
        next: (res) => {
          this.tasks.set(res.data || []);
          this.totalCount.set(res.totalCount || 0);
          this.loading.set(false);
        },
        error: (err) => {
          this.error.set(err?.error?.message || "Failed to load tasks.");
          this.loading.set(false);
        },
      });
  }

  // Memoized tasks grouping by status column for high-efficiency O(1) template lookups
  tasksByStatus = computed(() => {
    const map: Record<string, TaskResponseDto[]> = {
      TODO: [],
      IN_PROGRESS: [],
      BLOCKED: [],
      COMPLETED: [],
    };
    for (const t of this.tasks()) {
      if (map[t.status]) {
        map[t.status].push(t);
      } else {
        map[t.status] = [t];
      }
    }
    return map;
  });

  // Filter Tasks by Kanban status column (delegates to memoized signal for 100% backward compatibility)
  getTasksByStatus(status: string): TaskResponseDto[] {
    return this.tasksByStatus()[status] || [];
  }

  onProjectFilter(val: string) {
    this.selectedProjectId.set(val ? Number(val) : null);
    this.loadTasks();
  }

  onPriorityFilter(priority: string) {
    this.selectedPriority.set(priority);
    this.loadTasks();
  }

  private searchTimer?: any;

  onSearch(term: string) {
    this.searchTerm.set(term);
    clearTimeout(this.searchTimer);
    if (!term) {
      this.loadTasks();
      return;
    }
    this.searchTimer = setTimeout(() => {
      this.loadTasks();
    }, 280);
  }

  openCreateModal() {
    const defaultProjId = this.selectedProjectId() || (this.projects().length > 0 ? this.projects()[0].id : null);
    this.createForm.reset({
      title: "",
      projectId: defaultProjId,
      assignedTo: null,
      priority: "MEDIUM",
      startDate: toIsoDateString(),
      dueDate: "",
      description: "",
    });
    this.createModalOpen.set(true);
  }

  submitCreate() {
    if (this.createForm.invalid) return;
    this.actionLoading.set(true);

    const v = this.createForm.value;
    const dto: CreateTaskDto = {
      title: v.title!,
      projectId: Number(v.projectId),
      assignedTo: v.assignedTo ? Number(v.assignedTo) : undefined,
      priority: v.priority || "MEDIUM",
      startDate: v.startDate || undefined,
      dueDate: v.dueDate || undefined,
      description: v.description || undefined,
    };

    this.taskSvc.create(dto).subscribe({
      next: (created) => {
        this.actionLoading.set(false);
        this.createModalOpen.set(false);
        this.toast.success(`Task "${created.title}" created.`);
        this.loadTasks();
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to create task.");
      },
    });
  }

  openEditModal(t: TaskResponseDto, e?: Event) {
    if (e) e.stopPropagation();
    this.selectedTask.set(t);

    this.editForm.patchValue({
      title: t.title,
      assignedTo: t.assignedTo || null,
      priority: t.priority,
      status: t.status,
      progress: t.progress,
      startDate: t.startDate ? t.startDate.split("T")[0] : "",
      dueDate: t.dueDate ? t.dueDate.split("T")[0] : "",
      description: t.description || "",
    });

    this.editModalOpen.set(true);
  }

  submitEdit() {
    if (this.editForm.invalid || !this.selectedTask()) return;
    this.actionLoading.set(true);

    const t = this.selectedTask()!;
    const v = this.editForm.value;
    const dto: UpdateTaskDto = {
      title: v.title!,
      assignedTo: v.assignedTo ? Number(v.assignedTo) : undefined,
      priority: v.priority || "MEDIUM",
      status: v.status || "TODO",
      progress: Number(v.progress) || 0,
      startDate: v.startDate || undefined,
      dueDate: v.dueDate || undefined,
      description: v.description || undefined,
    };

    this.taskSvc.update(t.id, dto).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.editModalOpen.set(false);
        this.toast.success("Task updated.");
        this.loadTasks();
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to update task.");
      },
    });
  }

  quickUpdateStatus(t: TaskResponseDto, newStatus: string, e: Event) {
    e.stopPropagation();
    this.taskSvc.updateStatus(t.id, { status: newStatus }).subscribe({
      next: () => {
        this.toast.success(`Moved to ${newStatus}`);
        this.loadTasks();
      },
    });
  }

  async deleteTask(t: TaskResponseDto, e?: Event) {
    if (e) e.stopPropagation();
    const confirmed = await this.confirm.open({
      title: "Delete Task",
      message: `Are you sure you want to delete "${t.title}"? This task will be permanently removed from the project.`,
      confirmLabel: "Delete Task",
      danger: true,
    });

    if (confirmed) {
      this.taskSvc.delete(t.id).subscribe({
        next: () => {
          this.toast.success("Task deleted.");
          this.loadTasks();
        },
        error: (err) => {
          this.toast.error(err?.error?.message || "Failed to delete task.");
        },
      });
    }
  }

  // ── Comments Thread ──────────────────────────────────
  openCommentsModal(t: TaskResponseDto, e?: Event) {
    if (e) e.stopPropagation();
    this.selectedTask.set(t);
    this.newCommentText.set("");
    this.commentsModalOpen.set(true);
    this.loadComments(t.id);
  }

  loadComments(taskId: number) {
    this.taskSvc.getComments(taskId).subscribe({
      next: (list) => this.taskComments.set(list || []),
    });
  }

  submitComment() {
    const text = this.newCommentText().trim();
    const task = this.selectedTask();
    if (!text || !task) return;

    this.commentLoading.set(true);
    this.taskSvc.addComment(task.id, text).subscribe({
      next: (comment) => {
        this.commentLoading.set(false);
        const resolvedName = comment?.userName || this.auth.fullName() || this.auth.user()?.username || "User";
        const populatedComment = {
          ...comment,
          userName: resolvedName,
          createdAt: comment?.createdAt || new Date().toISOString(),
        };
        this.taskComments.update((c) => [populatedComment, ...c.filter((x) => x.id !== comment?.id)]);
        this.newCommentText.set("");
        this.toast.success("Comment posted.");
        this.loadComments(task.id);
      },
      error: (err) => {
        this.commentLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to post comment.");
      },
    });
  }
}
