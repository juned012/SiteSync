// src/app/features/notifications/notifications.component.ts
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
import { NotificationService, ProjectService } from "../../core/services/api.services";
import { AuthService } from "../../core/services/auth.service";
import { ToastService } from "../../shared/components/ui.components";
import { ConfirmService, ConfirmModalComponent } from "../../shared/components/confirm-modal.component";
import {
  NotificationResponseDto,
  AnnouncementResponseDto,
  CreateAnnouncementDto,
  ProjectResponseDto,
} from "../../core/models/domain.models";
import {
  BadgeComponent,
  ModalComponent,
  EmptyStateComponent,
  SkeletonComponent,
  CustomSelectComponent,
  CustomSelectOption,
} from "../../shared/components/ui.components";
import { SsDatePipe } from "../../shared/pipes/format.pipe";

@Component({
  selector: "ss-notifications",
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
    ConfirmModalComponent,
    SsDatePipe,
  ],
  templateUrl: "./notifications.component.html",
  styleUrl: "./notifications.component.scss",
})
export class NotificationsComponent implements OnInit {
  private notifSvc = inject(NotificationService);
  private projectSvc = inject(ProjectService);
  auth = inject(AuthService);
  private toast = inject(ToastService);
  private confirm = inject(ConfirmService);
  private fb = inject(FormBuilder);

  // ── State Signals ───────────────────────────────────
  notifications = signal<NotificationResponseDto[]>([]);
  announcements = signal<AnnouncementResponseDto[]>([]);
  projects = signal<ProjectResponseDto[]>([]);
  loading = signal(true);
  error = signal("");
  
  // Navigation & Filter
  activeTab = signal<"all" | "announcements">("all");
  selectedCategory = signal<"ALL" | "UNREAD" | "ANNOUNCEMENT" | "SITE_ISSUE" | "TASK" | "PAYMENT">("ALL");

  canBroadcast = computed(() => {
    const r = this.auth.role();
    return r === "SUPER_ADMIN" || r === "COMPANY_OWNER" || r === "ADMIN" || r === "MANAGER";
  });

  targetRoleOptions = computed<CustomSelectOption[]>(() => {
    const r = this.auth.role();
    if (r === "SUPER_ADMIN") {
      return [
        { value: "ALL", label: "All Platform Roles (Global Broadcast)", icon: "public" },
        { value: "COMPANY_OWNER", label: "Company Owners Only", icon: "admin_panel_settings" },
        { value: "MANAGER", label: "Project Managers Only", icon: "manage_accounts" },
        { value: "SUPERVISOR", label: "Site Supervisors Only", icon: "badge" },
        { value: "LABOUR", label: "Field Workers Only", icon: "engineering" },
      ];
    }
    return [
      { value: "ALL", label: "All Organization Workforce (Everyone)", icon: "apartment" },
      { value: "MANAGER", label: "Project Managers Only", icon: "manage_accounts" },
      { value: "SUPERVISOR", label: "Site Supervisors Only", icon: "badge" },
      { value: "LABOUR", label: "Field Workers Only", icon: "engineering" },
    ];
  });

  unreadCount = computed(() => {
    return this.notifications().filter((n) => !n.isRead).length;
  });

  filteredNotifications = computed(() => {
    const cat = this.selectedCategory();
    const list = this.notifications();

    if (cat === "UNREAD") return list.filter((n) => !n.isRead);
    if (cat === "ANNOUNCEMENT") return list.filter((n) => n.type === "ANNOUNCEMENT");
    if (cat === "SITE_ISSUE") return list.filter((n) => n.type === "SITE_ISSUE");
    if (cat === "TASK") return list.filter((n) => n.type.startsWith("TASK"));
    if (cat === "PAYMENT") return list.filter((n) => n.type === "PAYMENT_UPDATE");

    return list;
  });

  // Announcement Modal
  announcementModalOpen = signal(false);
  actionLoading = signal(false);

  announcementForm = this.fb.group({
    title: ["", [Validators.required, Validators.maxLength(200)]],
    message: ["", [Validators.required, Validators.maxLength(1000)]],
    targetRole: ["ALL", [Validators.required]],
    projectId: [null as number | null],
  });

  ngOnInit() {
    if (!this.auth.isSuperAdmin()) {
      this.loadProjects();
    }
    this.loadAllData();
  }

  loadProjects() {
    if (this.auth.isSuperAdmin()) {
      this.projects.set([]);
      return;
    }
    this.projectSvc.getAll({ pageSize: 100 }).subscribe({
      next: (res) => this.projects.set(res.data || []),
      error: () => this.projects.set([]),
    });
  }

  loadAllData() {
    this.loading.set(true);
    this.error.set("");

    this.notifSvc.getMyNotifications(100).subscribe({
      next: (list) => {
        this.notifications.set(list || []);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(err?.error?.message || "Failed to load notifications.");
        this.loading.set(false);
      },
    });

    this.notifSvc.getAnnouncements().subscribe({
      next: (annList) => {
        this.announcements.set(annList || []);
      },
    });
  }

  markRead(n: NotificationResponseDto) {
    if (n.isRead) return;
    this.notifSvc.markAsRead(n.id).subscribe({
      next: () => {
        this.notifications.update((list) =>
          list.map((item) => (item.id === n.id ? { ...item, isRead: true } : item))
        );
      },
    });
  }

  markAllRead() {
    if (this.unreadCount() === 0) return;
    this.notifSvc.markAllAsRead().subscribe({
      next: () => {
        this.notifications.update((list) =>
          list.map((item) => ({ ...item, isRead: true }))
        );
        this.toast.success("All notifications marked as read.");
      },
    });
  }

  async deleteNotification(n: NotificationResponseDto, e?: Event) {
    if (e) e.stopPropagation();
    
    this.notifSvc.deleteNotification(n.id).subscribe({
      next: () => {
        this.notifications.update((list) => list.filter((item) => item.id !== n.id));
        this.toast.success("Notification deleted.");
      },
      error: (err) => {
        this.toast.error(err?.error?.message || "Failed to delete notification.");
      },
    });
  }

  async clearAllNotifications() {
    if (this.notifications().length === 0) return;

    const confirmed = await this.confirm.open({
      title: "Clear All Notifications",
      message: "Are you sure you want to clear all notifications from your inbox? This action cannot be undone.",
      confirmLabel: "Clear All",
      danger: true,
    });

    if (confirmed) {
      this.notifSvc.clearAllNotifications().subscribe({
        next: () => {
          this.notifications.set([]);
          this.toast.success("All notifications cleared.");
        },
        error: (err) => {
          this.toast.error(err?.error?.message || "Failed to clear notifications.");
        },
      });
    }
  }

  openAnnouncementModal() {
    if (!this.canBroadcast()) {
      this.toast.error("Only Company Owners and Managers are authorized to broadcast announcements.");
      return;
    }
    this.announcementForm.reset({
      title: "",
      message: "",
      targetRole: "ALL",
      projectId: null,
    });
    this.announcementModalOpen.set(true);
  }

  submitAnnouncement() {
    if (!this.canBroadcast()) {
      this.toast.error("Only Company Owners and Managers are authorized to broadcast announcements.");
      return;
    }
    if (this.announcementForm.invalid) return;
    this.actionLoading.set(true);

    const v = this.announcementForm.value;
    const dto: CreateAnnouncementDto = {
      title: v.title!,
      message: v.message!,
      targetRole: v.targetRole === "ALL" ? undefined : v.targetRole || undefined,
      projectId: v.projectId ? Number(v.projectId) : undefined,
    };

    this.notifSvc.sendAnnouncement(dto).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.announcementModalOpen.set(false);
        this.toast.success("Announcement broadcast successfully.");
        this.loadAllData();
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to broadcast announcement.");
      },
    });
  }

  async deleteAnnouncement(a: AnnouncementResponseDto, e?: Event) {
    if (e) e.stopPropagation();

    const confirmed = await this.confirm.open({
      title: "Delete Announcement",
      message: `Are you sure you want to remove the broadcast announcement "${a.title}"? Team members will no longer see it.`,
      confirmLabel: "Delete Announcement",
      danger: true,
    });

    if (confirmed) {
      this.notifSvc.deleteAnnouncement(a.id).subscribe({
        next: () => {
          this.announcements.update((list) => list.filter((item) => item.id !== a.id));
          this.toast.success("Announcement deleted successfully.");
          this.loadAllData();
        },
        error: (err) => {
          this.toast.error(err?.error?.message || "Failed to delete announcement.");
        },
      });
    }
  }
}
