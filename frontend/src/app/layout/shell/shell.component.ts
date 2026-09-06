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
import { NotificationService, SubscriptionService } from "../../core/services/api.services";
import { NotificationResponseDto, SubscriptionUsageDto } from "../../core/models/domain.models";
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
  feature?: string;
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
  subSvc = inject(SubscriptionService);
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
  expiredModalOpen = signal(false);
  private expiredModalDismissed = false;

  // ── Subscription Usage & Alerts ─────────────────────
  subUsage = this.subSvc.subUsage;

  subscriptionAlert = computed(() => {
    const u = this.subUsage();
    if (!u) return null;
    if (u.status === 'EXPIRED') {
      return {
        type: 'danger',
        icon: 'error',
        message: this.auth.isAdmin()
          ? `Your company subscription (${u.planDisplayName || u.planName || 'Plan'}) has expired. Operational modifications are locked in read-only mode.`
          : `Your company's subscription has expired. All operational features are locked in read-only mode. Please contact your company Administrator to renew.`,
        actionLabel: this.auth.isAdmin() ? 'Renew Subscription' : undefined,
        actionLink: '/subscription',
      };
    }
    if (u.status === 'SUSPENDED') {
      return {
        type: 'danger',
        icon: 'lock',
        message: 'Your company subscription has been suspended. Resource modifications are disabled.',
        actionLabel: undefined,
        actionLink: undefined,
      };
    }
    if (u.scheduledDowngradePlanId) {
      return {
        type: 'warning',
        icon: 'schedule',
        message: `Downgrade scheduled: Your plan will switch to ${u.scheduledDowngradePlanDisplayName || 'a lower tier'} on ${u.endDate ? (new Date(u.endDate).toLocaleDateString()) : 'your next billing date'}. You retain full access to ${u.planDisplayName || 'current plan'} until then.`,
        actionLabel: this.auth.isAdmin() ? 'Review Plan' : undefined,
        actionLink: '/subscription',
      };
    }
    if (u.status === 'TRIAL' && u.daysRemaining <= 3) {
      return {
        type: 'warning',
        icon: 'timer',
        message: `Your free trial expires in ${u.daysRemaining} day${u.daysRemaining === 1 ? '' : 's'}. Choose a plan to prevent interruption.`,
        actionLabel: this.auth.isAdmin() ? 'Upgrade Now' : undefined,
        actionLink: '/subscription',
      };
    }
    if (u.isExpiringSoon && u.daysRemaining <= 5) {
      return {
        type: 'warning',
        icon: 'schedule',
        message: `Your subscription will expire in ${u.daysRemaining} day${u.daysRemaining === 1 ? '' : 's'}.`,
        actionLabel: this.auth.isAdmin() ? 'Renew Plan' : undefined,
        actionLink: '/subscription',
      };
    }
    return null;
  });

  // ── Notification State ──────────────────────────────
  unreadCount = this.notifSvc.unreadCount;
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
  homeRoute = computed(() => (this.auth.isSuperAdmin() ? "/super-admin" : "/"));
  userRoleFormatted = computed(() => {
    const r = this.userRole();
    if (r === "SUPER_ADMIN") return "Super Administrator";
    if (r === "ADMIN") return "Company Admin";
    if (r === "MANAGER") return "Project Manager";
    if (r === "SUPERVISOR") return "Site Supervisor";
    if (r === "LABOUR") return "Field Workforce";
    return r || "User";
  });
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
        { path: "/super-admin", label: "Dashboard", icon: "dashboard" },
        { path: "/super-admin/organizations", label: "Organizations", icon: "domain" },
        { path: "/super-admin/users", label: "Platform Users", icon: "group" },
        { path: "/super-admin/subscriptions", label: "Subscriptions & Plans", icon: "card_membership" },
        { path: "/super-admin/system-health", label: "System Diagnostics", icon: "monitor_heart" },
        { path: "/super-admin/audit-logs", label: "Audit Trail", icon: "history" },
      ],
    },
    {
      title: "Communications & Alerts",
      items: [
        { path: "/notifications", label: "Broadcast & Notifications", icon: "campaign" },
      ],
    },
    {
      title: "System & Settings",
      items: [
        { path: "/settings", label: "Account & Settings", icon: "settings" },
      ],
    },
  ];

  private readonly adminNav: NavGroup[] = [
    {
      title: "Business Overview",
      items: [
        { path: "/", label: "Dashboard", icon: "dashboard" },
        { path: "/projects", label: "Projects & Sites", icon: "construction", feature: "projects" },
        { path: "/employees", label: "Workforce Directory", icon: "badge" },
        { path: "/attendance", label: "Attendance & Roll", icon: "fact_check", feature: "attendance" },
        { path: "/tasks", label: "Tasks & Work Orders", icon: "task_alt", feature: "tasks" },
      ],
    },
    {
      title: "Site Operations",
      items: [
        { path: "/daily-reports", label: "Daily Progress", icon: "history_edu", feature: "reports" },
        { path: "/materials", label: "Materials & Inventory", icon: "inventory_2", feature: "materials" },
        { path: "/material-requests", label: "Material Requests", icon: "move_to_inbox", feature: "materials" },
        { path: "/site-issues", label: "Issues & Incidents", icon: "report_problem", feature: "issues" },
        { path: "/documents", label: "Documents & Drawings", icon: "folder", feature: "documents" },
      ],
    },
    {
      title: "Finance & Reports",
      items: [
        { path: "/expenses", label: "Expenses & Budgets", icon: "receipt_long", feature: "expenses" },
        { path: "/payments", label: "Wages & Payments", icon: "payments", feature: "payments" },
        { path: "/subscription", label: "Plans & Subscription", icon: "card_membership" },
        { path: "/reports", label: "Reports & Analytics", icon: "analytics", feature: "analytics" },
        { path: "/audit", label: "Audit Trail & Logs", icon: "history", feature: "audit" },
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
        { path: "/projects", label: "Assigned Projects", icon: "construction", feature: "projects" },
        { path: "/employees", label: "Team Workforce", icon: "group" },
        { path: "/attendance", label: "Attendance Review", icon: "fact_check", feature: "attendance" },
        { path: "/tasks", label: "Tasks & Orders", icon: "task_alt", feature: "tasks" },
      ],
    },
    {
      title: "Site Progress & Ops",
      items: [
        { path: "/daily-reports", label: "Daily Progress", icon: "history_edu", feature: "reports" },
        { path: "/material-requests", label: "Material Requests", icon: "move_to_inbox", feature: "materials" },
        { path: "/materials", label: "Inventory Stock", icon: "inventory_2", feature: "materials" },
        { path: "/expenses", label: "Site Expenses", icon: "receipt_long", feature: "expenses" },
        { path: "/site-issues", label: "Site Issues", icon: "report_problem", feature: "issues" },
        { path: "/documents", label: "Documents", icon: "folder", feature: "documents" },
        { path: "/reports", label: "Progress Reports", icon: "analytics", feature: "analytics" },
        { path: "/audit", label: "Audit Trail", icon: "history", feature: "audit" },
        { path: "/notifications", label: "Notifications", icon: "notifications" },
      ],
    },
  ];

  private readonly supervisorNav: NavGroup[] = [
    {
      title: "Site Supervisor Portal",
      items: [
        { path: "/", label: "Site Dashboard", icon: "dashboard" },
        { path: "/projects", label: "My Sites", icon: "construction", feature: "projects" },
        { path: "/attendance", label: "Mark Attendance", icon: "fact_check", feature: "attendance" },
        { path: "/tasks", label: "Site Daily Tasks", icon: "task_alt", feature: "tasks" },
        { path: "/daily-reports", label: "Submit Progress", icon: "history_edu", feature: "reports" },
        { path: "/material-requests", label: "Request Materials", icon: "move_to_inbox", feature: "materials" },
        { path: "/site-issues", label: "Report Incident", icon: "report_problem", feature: "issues" },
        { path: "/documents", label: "Site Drawings", icon: "folder", feature: "documents" },
        { path: "/notifications", label: "Notifications", icon: "notifications" },
      ],
    },
  ];

  isFeatureLocked(item: NavItem): boolean {
    if (!item.feature) return false;
    if (this.auth.isSuperAdmin()) return false;
    // Prevent premature locked-state evaluation while subscription is loading
    if (!this.subSvc.isSubscriptionLoaded()) {
      return false;
    }
    return !this.subSvc.hasFeature(item.feature);
  }

  private readonly labourNav: NavGroup[] = [
    {
      title: "My Work Portal",
      items: [
        { path: "/", label: "My Dashboard", icon: "dashboard" },
        { path: "/tasks", label: "My Tasks", icon: "task_alt", feature: "tasks" },
        { path: "/attendance", label: "My Attendance", icon: "fact_check", feature: "attendance" },
        { path: "/payments", label: "My Wage & Payments", icon: "payments", feature: "payments" },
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
    // If super admin visits '/', redirect to canonical '/super-admin'
    if (this.auth.isLoggedIn() && this.auth.isSuperAdmin() && (this.router.url === "/" || this.router.url === "")) {
      this.router.navigate(["/super-admin"], { replaceUrl: true });
    }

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

    // Update page title and refresh notifications on route change
    this.subs.push(
      this.router.events
        .pipe(filter((e) => e instanceof NavigationEnd))
        .subscribe(() => {
          this.updatePageMeta();
          this.mobileDrawerOpen.set(false);
          this.notifDropdownOpen.set(false);
          this.profileDropdownOpen.set(false);
          this.notifSvc.refreshUnreadCount();
        })
    );

    // Subscribe to notification mutations to refresh feed
    this.subs.push(
      this.notifSvc.changed$.subscribe(() => {
        if (this.auth.isLoggedIn()) {
          this.fetchNotificationsFeed();
        }
      })
    );

    this.updatePageMeta();
    this.fetchUnreadNotifications();
    this.refreshSubscriptionUsage();
  }

  refreshSubscriptionUsage() {
    if (this.auth.isLoggedIn() && !this.auth.isSuperAdmin()) {
      this.subSvc.getMyUsage().subscribe({
        next: (usage) => {
          if (usage?.status === 'EXPIRED' && this.auth.isAdmin() && !this.expiredModalDismissed) {
            this.expiredModalOpen.set(true);
          }
        },
        error: () => {},
      });
    }
  }

  closeExpiredModal() {
    this.expiredModalDismissed = true;
    this.expiredModalOpen.set(false);
  }

  goToRenew() {
    this.closeExpiredModal();
    this.router.navigate(['/subscription']);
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
      "/super-admin/system-health": { title: "System Health & Diagnostics", subtitle: "Live database connection, table row statistics & runtime telemetry" },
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
      "/subscription": { title: "Plans & Subscription", subtitle: "Compare plan tiers, manage quotas & billing" },
      "/plans": { title: "Plans & Subscription", subtitle: "Compare plan tiers, manage quotas & billing" },
      "/locked-feature": { title: "Feature Restricted", subtitle: "Subscription upgrade required to unlock module" },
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
      this.notifSvc.refreshUnreadCount();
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
    this.notifSvc.refreshUnreadCount();
  }

  fetchNotificationsFeed() {
    if (!this.auth.isLoggedIn()) return;
    this.loadingNotifs.set(true);
    this.notifSvc.getMyNotifications(15).subscribe({
      next: (list) => {
        this.notifications.set(list || []);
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
      },
    });
  }

  markAllNotifsRead() {
    this.notifSvc.markAllAsRead().subscribe({
      next: () => {
        this.notifications.update((list) =>
          list.map((n) => ({ ...n, isRead: true }))
        );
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
