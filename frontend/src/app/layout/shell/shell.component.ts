// src/app/layout/shell/shell.component.ts
import {
  Component,
  OnInit,
  OnDestroy,
  ChangeDetectionStrategy,
  signal,
  inject,
  computed,
  HostListener,
} from "@angular/core";
import { RouterOutlet, RouterLink, RouterLinkActive, Router, NavigationEnd } from "@angular/router";
import { CommonModule } from "@angular/common";
import { ReactiveFormsModule, FormBuilder, Validators } from "@angular/forms";
import { Subscription, filter } from "rxjs";

import { ToastService, Toast, AvatarComponent, BadgeComponent, ModalComponent, LogoComponent } from "../../shared/components/ui.components";
import { ConfirmModalComponent } from "../../shared/components/confirm-modal.component";
import { AuthService } from "../../core/services/auth.service";
import { ThemeService } from "../../core/services/theme.service";
import { NotificationService } from "../../core/services/api.services";
import { NotificationResponseDto } from "../../core/models/domain.models";
import { UserRole } from "../../core/models/auth.models";
import { strongPasswordValidator, PASSWORD_REQUIREMENTS_MSG } from "../../core/utils/password.validator";

export interface NavGroup {
  title: string;
  items: NavItem[];
}

export interface NavItem {
  path: string;
  label: string;
  icon: string;
  badge?: number | string;
  roles?: UserRole[];
}

@Component({
  selector: "ss-shell",
  standalone: true,
  imports: [
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    CommonModule,
    ReactiveFormsModule,
    ConfirmModalComponent,
    AvatarComponent,
    ModalComponent,
    LogoComponent,
  ],
  templateUrl: "./shell.component.html",
  styleUrl: "./shell.component.scss",
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ShellComponent implements OnInit, OnDestroy {
  auth = inject(AuthService);
  theme = inject(ThemeService);
  private toastSvc = inject(ToastService);
  private notifSvc = inject(NotificationService);
  private router = inject(Router);
  private fb = inject(FormBuilder);
  private subs: Subscription[] = [];

  // ── Layout Signals ──────────────────────────────────
  sidebarCollapsed = signal(false);
  mobileDrawerOpen = signal(false);
  notifDropdownOpen = signal(false);
  profileDropdownOpen = signal(false);
  searchModalOpen = signal(false);
  changePasswordModalOpen = signal(false);

  // ── Notification State ──────────────────────────────
  unreadCount = signal(0);
  notifications = signal<NotificationResponseDto[]>([]);
  loadingNotifs = signal(false);

  // ── Toast Signal ────────────────────────────────────
  toast = signal<Toast | null>(null);

  // ── Breadcrumb / Page Title ─────────────────────────
  pageTitle = signal("Dashboard");
  pageSubtitle = signal("Overview and daily operations");

  // ── Change Password Form ────────────────────────────
  changePasswordLoading = signal(false);
  changePasswordError = signal("");
  changePasswordForm = this.fb.group({
    currentPassword: ["", [Validators.required]],
    newPassword: ["", [Validators.required, Validators.minLength(8), strongPasswordValidator()]],
    confirmPassword: ["", [Validators.required]],
  });

  // ── Search Term ─────────────────────────────────────
  searchQuery = signal("");

  // ── Role & User Computations ────────────────────────
  currentUser = this.auth.user;
  userRole = this.auth.role;
  userFullName = this.auth.fullName;
  userInitials = computed(() => {
    const name = this.userFullName() || "User";
    return name
      .split(" ")
      .filter(Boolean)
      .map((w) => w[0])
      .join("")
      .toUpperCase()
      .slice(0, 2);
  });

  // ── Nav Definitions for All Roles ───────────────────
  private readonly superAdminNav: NavGroup[] = [
    {
      title: "Platform Administration",
      items: [
        { path: "/super-admin", label: "Super Admin Dashboard", icon: "dashboard" },
        { path: "/super-admin/organizations", label: "Organizations", icon: "domain" },
        { path: "/super-admin/users", label: "Platform Users", icon: "group" },
        { path: "/super-admin/subscriptions", label: "Subscriptions & Plans", icon: "card_membership" },
        { path: "/super-admin/system-health", label: "System Diagnostics", icon: "monitor_heart" },
        { path: "/super-admin/audit-logs", label: "Audit Trail", icon: "history" },
      ],
    },
    {
      title: "Operations Command",
      items: [
        { path: "/projects", label: "All Projects & Sites", icon: "construction" },
        { path: "/employees", label: "Workforce Directory", icon: "badge" },
        { path: "/tasks", label: "Tasks & Work Orders", icon: "task_alt" },
        { path: "/attendance", label: "Attendance & Roll", icon: "fact_check" },
        { path: "/daily-reports", label: "Daily Progress", icon: "history_edu" },
        { path: "/materials", label: "Materials & Inventory", icon: "inventory_2" },
        { path: "/expenses", label: "Expenses & Budgets", icon: "receipt_long" },
        { path: "/site-issues", label: "Issues & Safety", icon: "report_problem" },
        { path: "/documents", label: "Documents & Drawings", icon: "folder" },
        { path: "/reports", label: "Reports & Analytics", icon: "analytics" },
        { path: "/notifications", label: "Notification Center", icon: "notifications" },
      ],
    },
  ];

  private readonly adminNav: NavGroup[] = [
    {
      title: "Business Overview",
      items: [
        { path: "/", label: "Dashboard", icon: "dashboard" },
        { path: "/projects", label: "Projects & Sites", icon: "construction" },
        { path: "/employees", label: "Workforce Directory", icon: "badge" },
        { path: "/attendance", label: "Attendance & Roll", icon: "fact_check" },
        { path: "/tasks", label: "Tasks & Work Orders", icon: "task_alt" },
      ],
    },
    {
      title: "Site Operations",
      items: [
        { path: "/daily-reports", label: "Daily Progress", icon: "history_edu" },
        { path: "/materials", label: "Materials & Inventory", icon: "inventory_2" },
        { path: "/material-requests", label: "Material Requests", icon: "move_to_inbox" },
        { path: "/site-issues", label: "Issues & Incidents", icon: "report_problem" },
        { path: "/documents", label: "Documents & Drawings", icon: "folder" },
      ],
    },
    {
      title: "Finance & Reports",
      items: [
        { path: "/expenses", label: "Expenses & Budgets", icon: "receipt_long" },
        { path: "/payments", label: "Wages & Payments", icon: "payments" },
        { path: "/reports", label: "Reports & Analytics", icon: "analytics" },
        { path: "/audit", label: "Audit Trail & Logs", icon: "history" },
        { path: "/notifications", label: "Notification Center", icon: "notifications" },
        { path: "/settings", label: "Company Settings", icon: "settings" },
      ],
    },
  ];

  private readonly managerNav: NavGroup[] = [
    {
      title: "Management Workspace",
      items: [
        { path: "/", label: "Dashboard", icon: "dashboard" },
        { path: "/projects", label: "Assigned Projects", icon: "construction" },
        { path: "/employees", label: "Team Workforce", icon: "group" },
        { path: "/attendance", label: "Attendance Review", icon: "fact_check" },
        { path: "/tasks", label: "Tasks & Orders", icon: "task_alt" },
      ],
    },
    {
      title: "Site Progress & Ops",
      items: [
        { path: "/daily-reports", label: "Daily Progress", icon: "history_edu" },
        { path: "/material-requests", label: "Material Requests", icon: "move_to_inbox" },
        { path: "/materials", label: "Inventory Stock", icon: "inventory_2" },
        { path: "/expenses", label: "Site Expenses", icon: "receipt_long" },
        { path: "/site-issues", label: "Site Issues", icon: "report_problem" },
        { path: "/documents", label: "Documents", icon: "folder" },
        { path: "/reports", label: "Progress Reports", icon: "analytics" },
        { path: "/audit", label: "Audit Trail", icon: "history" },
        { path: "/notifications", label: "Notifications", icon: "notifications" },
      ],
    },
  ];

  private readonly supervisorNav: NavGroup[] = [
    {
      title: "Site Supervisor Portal",
      items: [
        { path: "/", label: "Site Dashboard", icon: "dashboard" },
        { path: "/projects", label: "My Sites", icon: "construction" },
        { path: "/attendance", label: "Mark Attendance", icon: "fact_check" },
        { path: "/tasks", label: "Site Daily Tasks", icon: "task_alt" },
        { path: "/daily-reports", label: "Submit Progress", icon: "history_edu" },
        { path: "/material-requests", label: "Request Materials", icon: "move_to_inbox" },
        { path: "/site-issues", label: "Report Incident", icon: "report_problem" },
        { path: "/documents", label: "Site Drawings", icon: "folder" },
        { path: "/notifications", label: "Notifications", icon: "notifications" },
      ],
    },
  ];

  private readonly labourNav: NavGroup[] = [
    {
      title: "My Work Portal",
      items: [
        { path: "/", label: "My Dashboard", icon: "dashboard" },
        { path: "/tasks", label: "My Tasks", icon: "task_alt" },
        { path: "/attendance", label: "My Attendance", icon: "fact_check" },
        { path: "/payments", label: "My Wage & Payments", icon: "payments" },
        { path: "/notifications", label: "Announcements", icon: "notifications" },
        { path: "/settings", label: "My Profile", icon: "person" },
      ],
    },
  ];

  // Dynamically compute nav groups based on user role
  navGroups = computed<NavGroup[]>(() => {
    const role = this.userRole();
    switch (role) {
      case "SUPER_ADMIN":
        return this.superAdminNav;
      case "ADMIN":
        return this.adminNav;
      case "MANAGER":
        return this.managerNav;
      case "SUPERVISOR":
        return this.supervisorNav;
      case "LABOUR":
        return this.labourNav;
      default:
        return [];
    }
  });

  // Global search quick links
  searchFilteredNav = computed(() => {
    const q = this.searchQuery().toLowerCase().trim();
    if (!q) return [];
    const allItems: NavItem[] = [];
    this.navGroups().forEach((g) => {
      g.items.forEach((item) => {
        if (item.label.toLowerCase().includes(q)) {
          allItems.push(item);
        }
      });
    });
    return allItems;
  });

  ngOnInit() {
    // Check if user must change password
    if (this.auth.mustChangePassword()) {
      this.changePasswordModalOpen.set(true);
    }

    // Subscribe to toasts
    this.subs.push(
      this.toastSvc.toast$.subscribe((t) => {
        this.toast.set(t);
        setTimeout(() => this.toast.set(null), 3500);
      })
    );

    // Update page title on route change
    this.subs.push(
      this.router.events
        .pipe(filter((e) => e instanceof NavigationEnd))
        .subscribe(() => {
          this.updatePageMeta();
          this.mobileDrawerOpen.set(false);
          this.notifDropdownOpen.set(false);
          this.profileDropdownOpen.set(false);
        })
    );

    this.updatePageMeta();
    this.fetchUnreadNotifications();
  }

  ngOnDestroy() {
    this.subs.forEach((s) => s.unsubscribe());
  }

  // ── Page Titles Map ─────────────────────────────────
  private updatePageMeta() {
    const url = this.router.url.split("?")[0];
    const metaMap: Record<string, { title: string; subtitle: string }> = {
      "/": { title: "Dashboard", subtitle: "Operational metrics & daily activity" },
      "/super-admin": { title: "Super Admin Platform", subtitle: "Global platform statistics & oversight" },
      "/super-admin/organizations": { title: "Organizations", subtitle: "Manage all contractor companies & subscriptions" },
      "/super-admin/users": { title: "Platform Users", subtitle: "Platform-wide user directory & access control" },
      "/super-admin/subscriptions": { title: "Subscription Plans", subtitle: "Pricing plans, limits & assignments" },
      "/super-admin/audit-logs": { title: "Audit Trail", subtitle: "Global security & administrative audit log" },
      "/projects": { title: "Projects & Sites", subtitle: "Manage construction sites, progress & team assignments" },
      "/employees": { title: "Workforce Directory", subtitle: "Managers, supervisors, and labourers" },
      "/attendance": { title: "Attendance Management", subtitle: "Daily roll-call, bulk marking & monthly analytics" },
      "/tasks": { title: "Tasks & Work Orders", subtitle: "Track progress, deadlines, priorities & team comments" },
      "/daily-reports": { title: "Daily Site Progress Reports", subtitle: "Work completed, workforce count & site conditions" },
      "/expenses": { title: "Expenses & Budgets", subtitle: "Track expenditures, categories & project budgets" },
      "/payments": { title: "Labour Wages & Payments", subtitle: "Record payments, track advances & wage summaries" },
      "/materials": { title: "Materials & Inventory", subtitle: "Stock levels, inward/outward movements & low-stock alerts" },
      "/material-requests": { title: "Material Requests Workflow", subtitle: "Requisitions, approvals & material issuances" },
      "/site-issues": { title: "Issues & Incidents", subtitle: "Site hazards, bottlenecks, resolution notes & tracking" },
      "/documents": { title: "Documents & Drawings", subtitle: "Blueprints, contracts, bills & project attachments" },
      "/notifications": { title: "Notification Center", subtitle: "System alerts, assignments & broadcast announcements" },
      "/reports": { title: "Reports & Analytics Center", subtitle: "Generate, inspect & download PDF / CSV summaries" },
      "/audit": { title: "Audit Trail & Activity Log", subtitle: "Immutable record of operational changes, financial records & security events" },
      "/audit-logs": { title: "Audit Trail & Activity Log", subtitle: "Immutable record of operational changes, financial records & security events" },
      "/settings": { title: "Company & Account Settings", subtitle: "Organization profile, subscription status & credentials" },
    };

    const meta = metaMap[url] || {
      title: "SiteSync Platform",
      subtitle: "Construction SaaS Management",
    };
    this.pageTitle.set(meta.title);
    this.pageSubtitle.set(meta.subtitle);
  }

  // ── Layout Handlers ─────────────────────────────────
  toggleSidebar() {
    this.sidebarCollapsed.update((v) => !v);
  }

  toggleMobileDrawer() {
    this.mobileDrawerOpen.update((v) => !v);
  }

  closeMobileDrawer() {
    this.mobileDrawerOpen.set(false);
  }

  toggleTheme() {
    this.theme.toggleTheme();
  }

  toggleNotifDropdown(e: Event) {
    e.stopPropagation();
    this.profileDropdownOpen.set(false);
    const willOpen = !this.notifDropdownOpen();
    this.notifDropdownOpen.set(willOpen);
    if (willOpen) {
      this.fetchNotificationsFeed();
    }
  }

  toggleProfileDropdown(e: Event) {
    e.stopPropagation();
    this.notifDropdownOpen.set(false);
    this.profileDropdownOpen.update((v) => !v);
  }

  @HostListener("document:click")
  onDocumentClick() {
    this.notifDropdownOpen.set(false);
    this.profileDropdownOpen.set(false);
  }

  openSearch() {
    this.searchModalOpen.set(true);
    this.searchQuery.set("");
  }

  closeSearch() {
    this.searchModalOpen.set(false);
  }

  navigateSearch(path: string) {
    this.closeSearch();
    this.router.navigate([path]);
  }

  // ── Notification Actions ────────────────────────────
  fetchUnreadNotifications() {
    if (!this.auth.isLoggedIn()) return;
    this.notifSvc.getUnreadCount().subscribe({
      next: (count) => this.unreadCount.set(count),
      error: () => {},
    });
  }

  fetchNotificationsFeed() {
    this.loadingNotifs.set(true);
    this.notifSvc.getMyNotifications(15).subscribe({
      next: (list) => {
        this.notifications.set(list);
        this.loadingNotifs.set(false);
      },
      error: () => this.loadingNotifs.set(false),
    });
  }

  markNotifRead(item: NotificationResponseDto) {
    if (item.isRead) return;
    this.notifSvc.markAsRead(item.id).subscribe({
      next: () => {
        this.notifications.update((list) =>
          list.map((n) => (n.id === item.id ? { ...n, isRead: true } : n))
        );
        this.unreadCount.update((c) => Math.max(0, c - 1));
      },
    });
  }

  markAllNotifsRead() {
    this.notifSvc.markAllAsRead().subscribe({
      next: () => {
        this.notifications.update((list) =>
          list.map((n) => ({ ...n, isRead: true }))
        );
        this.unreadCount.set(0);
        this.toastSvc.success("All notifications marked as read");
      },
    });
  }

  // ── Password Change ─────────────────────────────────
  openChangePasswordModal() {
    this.changePasswordForm.reset();
    this.changePasswordError.set("");
    this.changePasswordModalOpen.set(true);
  }

  submitChangePassword() {
    if (this.changePasswordForm.invalid) return;
    const { currentPassword, newPassword, confirmPassword } = this.changePasswordForm.value;
    if (newPassword !== confirmPassword) {
      this.changePasswordError.set("New passwords do not match.");
      return;
    }

    this.changePasswordLoading.set(true);
    this.changePasswordError.set("");

    this.auth
      .changePassword({
        currentPassword: currentPassword!,
        newPassword: newPassword!,
      })
      .subscribe({
        next: () => {
          this.changePasswordLoading.set(false);
          this.changePasswordModalOpen.set(false);
          this.toastSvc.success("Password changed successfully ✓");
        },
        error: (err) => {
          this.changePasswordLoading.set(false);
          this.changePasswordError.set(
            err?.error?.message ?? "Failed to change password. Check your current password."
          );
        },
      });
  }

  logout() {
    this.auth.logout();
  }
}
