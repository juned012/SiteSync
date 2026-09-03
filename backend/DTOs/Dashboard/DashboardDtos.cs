namespace SiteSync.API.DTOs.Dashboard;

// ── Super Admin Dashboard ──────────────────────────────────
public class SuperAdminDashboardDto
{
    public int TotalOrganizations { get; set; }
    public int ActiveOrganizations { get; set; }
    public int SuspendedOrganizations { get; set; }
    public int TotalAdmins { get; set; }
    public int TotalUsers { get; set; }
    public int ActiveUsers { get; set; }
    public int ActiveProjects { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal MonthlyRevenue { get; set; }
    public int ActiveSubscriptions { get; set; }
    public int TrialSubscriptions { get; set; }
    public List<RecentActivityDto> RecentActivities { get; set; } = new();
    public List<OrgGrowthDto> OrgGrowth { get; set; } = new();
}

// ── Admin Dashboard ────────────────────────────────────────
public class AdminDashboardDto
{
    public int TotalProjects { get; set; }
    public int ActiveProjects { get; set; }
    public int CompletedProjects { get; set; }
    public int TotalEmployees { get; set; }
    public int TotalLabourers { get; set; }
    public int PresentToday { get; set; }
    public int AbsentToday { get; set; }
    public decimal TotalExpenses { get; set; }
    public decimal MonthlyExpenses { get; set; }
    public decimal PendingPayments { get; set; }
    public decimal TotalBudget { get; set; }
    public decimal ActualExpenses { get; set; }
    public int PendingMaterialRequests { get; set; }
    public int CriticalIssues { get; set; }
    public int LowStockMaterials { get; set; }
    public List<ProjectProgressDto> ProjectProgress { get; set; } = new();
    public List<RecentActivityDto> RecentActivities { get; set; } = new();
    public List<UpcomingDeadlineDto> UpcomingDeadlines { get; set; } = new();
    public List<MonthlyExpenseDto> MonthlyExpensesTrend { get; set; } = new();
}

// ── Manager Dashboard ──────────────────────────────────────
public class ManagerDashboardDto
{
    public int AssignedProjects { get; set; }
    public int TodayTasks { get; set; }
    public int PendingTasks { get; set; }
    public int OverdueTasks { get; set; }
    public int TeamPresent { get; set; }
    public int TeamAbsent { get; set; }
    public int PendingMaterialRequests { get; set; }
    public int OpenIssues { get; set; }
    public List<ProjectProgressDto> ProjectProgress { get; set; } = new();
    public List<RecentActivityDto> RecentActivities { get; set; } = new();
}

// ── Supervisor Dashboard ───────────────────────────────────
public class SupervisorDashboardDto
{
    public int AssignedSites { get; set; }
    public int LabourPresent { get; set; }
    public int LabourAbsent { get; set; }
    public int PendingTasks { get; set; }
    public int CompletedTasksToday { get; set; }
    public int PendingMaterialRequests { get; set; }
    public int OpenIssues { get; set; }
    public List<LabourAttendanceDto> TodayAttendance { get; set; } = new();
}

// ── Labour Dashboard ───────────────────────────────────────
public class LabourDashboardDto
{
    public string? AssignedProject { get; set; }
    public string? TodayTask { get; set; }
    public string? AttendanceStatus { get; set; }
    public decimal TodayWage { get; set; }
    public decimal TotalPaidThisMonth { get; set; }
    public decimal PendingWages { get; set; }
    public int DaysWorkedThisMonth { get; set; }
    public List<RecentPaymentDto> RecentPayments { get; set; } = new();
}

// ── Shared Sub-DTOs ────────────────────────────────────────
public class RecentActivityDto
{
    public int Id { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? Entity { get; set; }
    public int? EntityId { get; set; }
    public string? UserName { get; set; }
    public string? UserRole { get; set; }
    public string? OrgName { get; set; }
    public string? Details { get; set; }
    public string? Summary { get; set; }
    public string Status { get; set; } = "SUCCESS";
    public DateTime CreatedAt { get; set; }
    public string TimeAgo { get; set; } = string.Empty;
}

public class ProjectProgressDto
{
    public int ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public int Progress { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal Budget { get; set; }
    public decimal Spent { get; set; }
}

public class UpcomingDeadlineDto
{
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public DateTime DueDate { get; set; }
    public int DaysRemaining { get; set; }
}

public class MonthlyExpenseDto
{
    public string Month { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}

public class OrgGrowthDto
{
    public string Month { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class LabourAttendanceDto
{
    public int UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}

public class RecentPaymentDto
{
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public string PaymentType { get; set; } = string.Empty;
    public string? PaymentMethod { get; set; }
}
