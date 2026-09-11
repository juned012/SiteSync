// src/app/app.routes.ts
import { Routes } from "@angular/router";
import { authGuard } from "./core/guard/auth.guard";
import { guestGuard } from "./core/guard/guest.guard";
import { roleGuard } from "./core/guard/role.guard";
import { featureGuard } from "./core/guard/feature.guard";

export const routes: Routes = [
  // ── Public Routes (Restricted to non-authenticated visitors) ─
  {
    path: "login",
    canActivate: [guestGuard],
    loadComponent: () =>
      import("./features/auth/login/login.component").then((m) => m.Login),
  },
  {
    path: "register",
    canActivate: [guestGuard],
    loadComponent: () =>
      import("./features/auth/register/register.component").then(
        (m) => m.RegisterComponent
      ),
  },
  {
    path: "onboarding",
    canActivate: [authGuard],
    loadComponent: () =>
      import("./features/onboarding/onboarding.component").then(
        (m) => m.OnboardingComponent
      ),
  },

  // ── Protected SaaS Workspace (Under Shell Layout) ──────
  {
    path: "",
    canActivate: [authGuard],
    loadComponent: () =>
      import("./layout/shell/shell.component").then((m) => m.ShellComponent),
    children: [
      // Universal Role Landing Dashboard
      {
        path: "",
        loadComponent: () =>
          import("./features/dashboard/dashboard.component").then(
            (m) => m.DashboardComponent
          ),
      },

      // Super Admin Platform Routes
      {
        path: "super-admin",
        canActivate: [roleGuard],
        data: { roles: ["SUPER_ADMIN"] },
        loadComponent: () =>
          import("./features/dashboard/dashboard.component").then(
            (m) => m.DashboardComponent
          ),
      },
      {
        path: "super-admin/organizations",
        canActivate: [roleGuard],
        data: { roles: ["SUPER_ADMIN"] },
        loadComponent: () =>
          import(
            "./features/super-admin/super-admin-orgs.component"
          ).then((m) => m.SuperAdminOrgsComponent),
      },
      {
        path: "super-admin/users",
        canActivate: [roleGuard],
        data: { roles: ["SUPER_ADMIN"] },
        loadComponent: () =>
          import(
            "./features/super-admin/super-admin-users.component"
          ).then((m) => m.SuperAdminUsersComponent),
      },
      {
        path: "super-admin/subscriptions",
        canActivate: [roleGuard],
        data: { roles: ["SUPER_ADMIN"] },
        loadComponent: () =>
          import(
            "./features/super-admin/super-admin-subs.component"
          ).then((m) => m.SuperAdminSubsComponent),
      },
      {
        path: "super-admin/audit-logs",
        canActivate: [roleGuard],
        data: { roles: ["SUPER_ADMIN"] },
        loadComponent: () =>
          import(
            "./features/super-admin/super-admin-audit.component"
          ).then((m) => m.SuperAdminAuditComponent),
      },
      {
        path: "super-admin/system-health",
        canActivate: [roleGuard],
        data: { roles: ["SUPER_ADMIN"] },
        loadComponent: () =>
          import(
            "./features/super-admin/super-admin-health.component"
          ).then((m) => m.SuperAdminHealthComponent),
      },

      // Core Feature Modules
      {
        path: "projects",
        canActivate: [roleGuard, featureGuard],
        data: { roles: ["COMPANY_OWNER", "ADMIN", "MANAGER", "SUPERVISOR"], feature: "projects" },
        loadComponent: () =>
          import("./features/projects/projects.component").then(
            (m) => m.ProjectsComponent
          ),
      },
      {
        path: "employees",
        canActivate: [roleGuard],
        data: { roles: ["COMPANY_OWNER", "ADMIN", "MANAGER"] },
        loadComponent: () =>
          import("./features/employees/employees.component").then(
            (m) => m.EmployeesComponent
          ),
      },
      {
        path: "attendance",
        canActivate: [roleGuard, featureGuard],
        data: { roles: ["COMPANY_OWNER", "ADMIN", "MANAGER", "SUPERVISOR", "LABOUR"], feature: "attendance" },
        loadComponent: () =>
          import("./features/attendance/attendance.component").then(
            (m) => m.AttendanceComponent
          ),
      },
      {
        path: "tasks",
        canActivate: [roleGuard, featureGuard],
        data: { roles: ["COMPANY_OWNER", "ADMIN", "MANAGER", "SUPERVISOR", "LABOUR"], feature: "tasks" },
        loadComponent: () =>
          import("./features/tasks/tasks.component").then(
            (m) => m.TasksComponent
          ),
      },
      {
        path: "daily-reports",
        canActivate: [roleGuard, featureGuard],
        data: { roles: ["COMPANY_OWNER", "ADMIN", "MANAGER", "SUPERVISOR"], feature: "reports" },
        loadComponent: () =>
          import("./features/daily-reports/daily-reports.component").then(
            (m) => m.DailyReportsComponent
          ),
      },
      {
        path: "expenses",
        canActivate: [roleGuard, featureGuard],
        data: { roles: ["COMPANY_OWNER", "ADMIN", "MANAGER"], feature: "expenses" },
        loadComponent: () =>
          import("./features/expenses/expenses.component").then(
            (m) => m.ExpensesComponent
          ),
      },
      {
        path: "payments",
        canActivate: [roleGuard, featureGuard],
        data: { roles: ["COMPANY_OWNER", "ADMIN", "MANAGER", "LABOUR"], feature: "payments" },
        loadComponent: () =>
          import("./features/payments/payments.component").then(
            (m) => m.PaymentsComponent
          ),
      },
      {
        path: "materials",
        canActivate: [roleGuard, featureGuard],
        data: { roles: ["COMPANY_OWNER", "ADMIN", "MANAGER"], feature: "materials" },
        loadComponent: () =>
          import("./features/materials/materials.component").then(
            (m) => m.MaterialsComponent
          ),
      },
      {
        path: "material-requests",
        canActivate: [roleGuard, featureGuard],
        data: { roles: ["COMPANY_OWNER", "ADMIN", "MANAGER", "SUPERVISOR"], feature: "materials" },
        loadComponent: () =>
          import(
            "./features/material-requests/material-requests.component"
          ).then((m) => m.MaterialRequestsComponent),
      },
      {
        path: "site-issues",
        canActivate: [roleGuard, featureGuard],
        data: { roles: ["COMPANY_OWNER", "ADMIN", "MANAGER", "SUPERVISOR"], feature: "issues" },
        loadComponent: () =>
          import("./features/site-issues/site-issues.component").then(
            (m) => m.SiteIssuesComponent
          ),
      },
      {
        path: "documents",
        canActivate: [roleGuard, featureGuard],
        data: { roles: ["COMPANY_OWNER", "ADMIN", "MANAGER", "SUPERVISOR"], feature: "documents" },
        loadComponent: () =>
          import("./features/documents/documents.component").then(
            (m) => m.DocumentsComponent
          ),
      },
      {
        path: "notifications",
        canActivate: [roleGuard],
        data: { roles: ["SUPER_ADMIN", "COMPANY_OWNER", "ADMIN", "MANAGER", "SUPERVISOR", "LABOUR"] },
        loadComponent: () =>
          import("./features/notifications/notifications.component").then(
            (m) => m.NotificationsComponent
          ),
      },
      {
        path: "reports",
        canActivate: [roleGuard, featureGuard],
        data: { roles: ["COMPANY_OWNER", "ADMIN", "MANAGER"], feature: "analytics" },
        loadComponent: () =>
          import("./features/reports/reports.component").then(
            (m) => m.ReportsComponent
          ),
      },
      {
        path: "audit",
        canActivate: [roleGuard, featureGuard],
        data: { roles: ["COMPANY_OWNER", "ADMIN", "MANAGER"], feature: "audit" },
        loadComponent: () =>
          import("./features/audit/audit.component").then(
            (m) => m.AuditComponent
          ),
      },
      {
        path: "audit-logs",
        canActivate: [roleGuard, featureGuard],
        data: { roles: ["COMPANY_OWNER", "ADMIN", "MANAGER"], feature: "audit" },
        loadComponent: () =>
          import("./features/audit/audit.component").then(
            (m) => m.AuditComponent
          ),
      },
      {
        path: "settings",
        canActivate: [roleGuard],
        data: { roles: ["SUPER_ADMIN", "COMPANY_OWNER", "ADMIN", "MANAGER", "SUPERVISOR", "LABOUR"] },
        loadComponent: () =>
          import("./features/settings/settings.component").then(
            (m) => m.SettingsComponent
          ),
      },
      {
        path: "subscription",
        canActivate: [roleGuard],
        data: { roles: ["COMPANY_OWNER", "ADMIN", "SUPER_ADMIN"] },
        loadComponent: () =>
          import(
            "./features/subscription/subscription-plans.component"
          ).then((m) => m.SubscriptionPlansComponent),
      },
      {
        path: "plans",
        redirectTo: "subscription",
        pathMatch: "full",
      },
      {
        path: "locked-feature",
        loadComponent: () =>
          import("./features/subscription/locked-feature.component").then(
            (m) => m.LockedFeatureComponent
          ),
      },
    ],
  },

  // Fallback Wildcard
  { path: "**", redirectTo: "" },
];
