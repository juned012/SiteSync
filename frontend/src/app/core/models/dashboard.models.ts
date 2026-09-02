// src/app/core/models/dashboard.models.ts

export interface RecentActivityDto {
  id: number;
  action: string;
  entity?: string;
  entityId?: number;
  userName?: string;
  userRole?: string;
  orgName?: string;
  details?: string;
  summary?: string;
  status: string;
  createdAt: string;
  timeAgo: string;
}

export interface ProjectProgressDto {
  projectId: number;
  projectName: string;
  progress: number;
  status: string;
  budget: number;
  spent: number;
}

export interface UpcomingDeadlineDto {
  name: string;
  type: string;
  dueDate: string;
  daysRemaining: number;
}

export interface MonthlyExpenseDto {
  month: string;
  amount: number;
}

export interface OrgGrowthDto {
  month: string;
  count: number;
}

export interface LabourAttendanceSummaryDto {
  userId: number;
  userName: string;
  status: string;
}

export interface RecentPaymentDto {
  amount: number;
  paymentDate: string;
  paymentType: string;
  paymentMethod?: string;
}

export interface SuperAdminDashboardDto {
  totalOrganizations: number;
  activeOrganizations: number;
  suspendedOrganizations: number;
  totalAdmins: number;
  totalUsers: number;
  activeUsers: number;
  activeProjects: number;
  totalRevenue: number;
  monthlyRevenue: number;
  activeSubscriptions: number;
  trialSubscriptions: number;
  recentActivities: RecentActivityDto[];
  orgGrowth: OrgGrowthDto[];
}

export interface AdminDashboardDto {
  totalProjects: number;
  activeProjects: number;
  completedProjects: number;
  totalEmployees: number;
  totalLabourers: number;
  presentToday: number;
  absentToday: number;
  totalExpenses: number;
  monthlyExpenses: number;
  pendingPayments: number;
  totalBudget: number;
  actualExpenses: number;
  pendingMaterialRequests: number;
  criticalIssues: number;
  lowStockMaterials: number;
  projectProgress: ProjectProgressDto[];
  recentActivities: RecentActivityDto[];
  upcomingDeadlines: UpcomingDeadlineDto[];
  monthlyExpensesTrend: MonthlyExpenseDto[];
}

export interface ManagerDashboardDto {
  assignedProjects: number;
  todayTasks: number;
  pendingTasks: number;
  overdueTasks: number;
  teamPresent: number;
  teamAbsent: number;
  pendingMaterialRequests: number;
  openIssues: number;
  projectProgress: ProjectProgressDto[];
  recentActivities: RecentActivityDto[];
}

export interface SupervisorDashboardDto {
  assignedSites: number;
  labourPresent: number;
  labourAbsent: number;
  pendingTasks: number;
  completedTasksToday: number;
  pendingMaterialRequests: number;
  openIssues: number;
  todayAttendance: LabourAttendanceSummaryDto[];
}

export interface LabourDashboardDto {
  assignedProject?: string;
  todayTask?: string;
  attendanceStatus?: string;
  todayWage: number;
  totalPaidThisMonth: number;
  pendingWages: number;
  daysWorkedThisMonth: number;
  recentPayments: RecentPaymentDto[];
}
