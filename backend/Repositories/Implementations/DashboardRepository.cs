using Dapper;
using SiteSync.API.Data;
using SiteSync.API.DTOs.Dashboard;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Repositories.Implementations;

public class DashboardRepository : IDashboardRepository
{
    private readonly IDbConnectionFactory _db;

    public DashboardRepository(IDbConnectionFactory db)
    {
        _db = db;
    }

    public async Task<SuperAdminDashboardDto> GetSuperAdminMetricsAsync()
    {
        using var conn = _db.Create();
        var d = new SuperAdminDashboardDto();

        d.TotalOrganizations = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Organizations");
        d.ActiveOrganizations = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Organizations WHERE Status = 'ACTIVE'");
        d.SuspendedOrganizations = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Organizations WHERE Status = 'SUSPENDED'");
        d.TotalAdmins = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Users WHERE Role IN ('COMPANY_OWNER', 'ADMIN')");
        d.TotalUsers = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Users WHERE Role != 'SUPER_ADMIN'");
        d.ActiveUsers = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Users WHERE IsActive = TRUE AND Role != 'SUPER_ADMIN'");
        d.ActiveProjects = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Projects WHERE Status = 'ACTIVE'");
        d.ActiveSubscriptions = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Subscriptions WHERE Status = 'ACTIVE'");
        d.TrialSubscriptions = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Subscriptions WHERE Status = 'TRIAL'");

        d.RecentActivities = (await conn.QueryAsync<RecentActivityDto>(@"
            SELECT al.Id, al.Action, al.Entity, al.EntityId, al.Details, 
                   COALESCE(al.Status, 'SUCCESS') AS Status, al.CreatedAt,
                   COALESCE(u.FullName, 'Super Administrator') AS UserName,
                   COALESCE(u.Role, 'SUPER_ADMIN') AS UserRole,
                   o.Name AS OrgName
            FROM AuditLogs al 
            LEFT JOIN Users u ON u.Id = al.UserId
            LEFT JOIN Organizations o ON o.Id = al.OrgId
            ORDER BY al.CreatedAt DESC, al.Id DESC
            LIMIT 4")).ToList();

        foreach (var a in d.RecentActivities)
        {
            // TimeAgo is computed client-side from createdAt UTC timestamp
            // Summary is still extracted server-side from the Details JSON payload
            a.TimeAgo = string.Empty;
            a.Summary = ExtractSummary(a.Action, a.Entity, a.EntityId, a.Details, a.UserName);
        }

        d.OrgGrowth = (await conn.QueryAsync<OrgGrowthDto>(@"
            SELECT TO_CHAR(CreatedAt, 'Mon YY') AS Month, COUNT(*) AS Count
            FROM Organizations
            WHERE CreatedAt >= CURRENT_TIMESTAMP - INTERVAL '6 month'
            GROUP BY TO_CHAR(CreatedAt, 'Mon YY'), EXTRACT(YEAR FROM CreatedAt), EXTRACT(MONTH FROM CreatedAt)
            ORDER BY EXTRACT(YEAR FROM CreatedAt), EXTRACT(MONTH FROM CreatedAt)")).ToList();

        return d;
    }

    public async Task<AdminDashboardDto> GetAdminMetricsAsync(int orgId)
    {
        using var conn = _db.Create();
        var today = DateTime.UtcNow.Date;
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var d = new AdminDashboardDto();

        d.TotalProjects = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Projects WHERE OrgId = @O", new { O = orgId });
        d.ActiveProjects = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Projects WHERE OrgId = @O AND Status = 'ACTIVE'", new { O = orgId });
        d.CompletedProjects = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Projects WHERE OrgId = @O AND Status = 'COMPLETED'", new { O = orgId });
        d.TotalEmployees = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Users WHERE OrgId = @O AND Role != 'SUPER_ADMIN'", new { O = orgId });
        d.TotalLabourers = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Users WHERE OrgId = @O AND Role = 'LABOUR'", new { O = orgId });
        d.PresentToday = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Attendance WHERE OrgId = @O AND Date = @D AND Status IN ('PRESENT','LATE','HALF_DAY')", new { O = orgId, D = today });
        d.AbsentToday = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Attendance WHERE OrgId = @O AND Date = @D AND Status = 'ABSENT'", new { O = orgId, D = today });
        d.TotalExpenses = await conn.ExecuteScalarAsync<decimal>("SELECT COALESCE(SUM(Amount),0) FROM Expenses WHERE OrgId = @O", new { O = orgId });
        d.MonthlyExpenses = await conn.ExecuteScalarAsync<decimal>("SELECT COALESCE(SUM(Amount),0) FROM Expenses WHERE OrgId = @O AND Date >= @M", new { O = orgId, M = monthStart });
        d.TotalBudget = await conn.ExecuteScalarAsync<decimal>("SELECT COALESCE(SUM(Budget),0) FROM Projects WHERE OrgId = @O", new { O = orgId });
        d.ActualExpenses = d.TotalExpenses;
        d.PendingMaterialRequests = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM MaterialRequests WHERE OrgId = @O AND Status = 'PENDING'", new { O = orgId });
        d.CriticalIssues = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM SiteIssues WHERE OrgId = @O AND Priority = 'CRITICAL' AND Status IN ('OPEN','IN_PROGRESS')", new { O = orgId });
        d.LowStockMaterials = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Materials WHERE OrgId = @O AND IsActive = TRUE AND AvailableQty <= MinStockLevel AND MinStockLevel > 0", new { O = orgId });

        var totalEarnedWages = await conn.ExecuteScalarAsync<decimal>(@"
            SELECT COALESCE(SUM(u.DailyWage * CASE WHEN a.Status IN ('PRESENT','LATE') THEN 1.0 WHEN a.Status = 'HALF_DAY' THEN 0.5 ELSE 0.0 END), 0)
            FROM Attendance a
            INNER JOIN Users u ON u.Id = a.UserId
            WHERE a.OrgId = @O AND a.Date >= @M", new { O = orgId, M = monthStart });

        var totalPaidWages = await conn.ExecuteScalarAsync<decimal>(@"
            SELECT COALESCE(SUM(Amount), 0)
            FROM Payments
            WHERE OrgId = @O AND PaymentDate >= @M AND PaymentType != 'DEDUCTION'", new { O = orgId, M = monthStart });

        d.PendingPayments = Math.Max(0, totalEarnedWages - totalPaidWages);

        d.ProjectProgress = (await conn.QueryAsync<ProjectProgressDto>(@"
            SELECT p.Id AS ProjectId, p.Name AS ProjectName, p.Progress, p.Status, p.Budget,
                   COALESCE((SELECT SUM(Amount) FROM Expenses WHERE ProjectId = p.Id), 0) AS Spent
            FROM Projects p WHERE p.OrgId = @O ORDER BY p.UpdatedAt DESC, p.Id DESC LIMIT 6", new { O = orgId })).ToList();

        d.UpcomingDeadlines = (await conn.QueryAsync<UpcomingDeadlineDto>(@"
            SELECT Title AS Name, 'Task' AS Type, DueDate,
                   (DueDate - CURRENT_DATE) AS DaysRemaining
            FROM Tasks WHERE OrgId = @O AND Status != 'COMPLETED' AND DueDate IS NOT NULL
            ORDER BY DueDate ASC LIMIT 5", new { O = orgId })).ToList();

        d.MonthlyExpensesTrend = (await conn.QueryAsync<MonthlyExpenseDto>(@"
            SELECT TO_CHAR(Date, 'Mon YY') AS Month, SUM(Amount) AS Amount
            FROM Expenses WHERE OrgId = @O AND Date >= CURRENT_DATE - INTERVAL '6 month'
            GROUP BY TO_CHAR(Date, 'Mon YY'), EXTRACT(YEAR FROM Date), EXTRACT(MONTH FROM Date)
            ORDER BY EXTRACT(YEAR FROM Date), EXTRACT(MONTH FROM Date)", new { O = orgId })).ToList();

        d.RecentActivities = (await conn.QueryAsync<RecentActivityDto>(@"
            SELECT al.Id, al.Action, al.Entity, al.EntityId, al.Details, 
                   COALESCE(al.Status, 'SUCCESS') AS Status, al.CreatedAt,
                   COALESCE(u.FullName, 'System') AS UserName,
                   COALESCE(u.Role, 'SYSTEM') AS UserRole,
                   o.Name AS OrgName
            FROM AuditLogs al 
            LEFT JOIN Users u ON u.Id = al.UserId
            LEFT JOIN Organizations o ON o.Id = al.OrgId
            WHERE al.OrgId = @O AND (u.Role IS NULL OR u.Role != 'SUPER_ADMIN') AND (u.OrgId = @O OR al.UserId IS NULL)
            ORDER BY al.CreatedAt DESC, al.Id DESC
            LIMIT 4", new { O = orgId })).ToList();

        foreach (var a in d.RecentActivities)
        {
            a.TimeAgo = string.Empty;
            a.Summary = ExtractSummary(a.Action, a.Entity, a.EntityId, a.Details, a.UserName);
        }

        return d;
    }

    public async Task<ManagerDashboardDto> GetManagerMetricsAsync(int orgId, int userId)
    {
        using var conn = _db.Create();
        var today = DateTime.UtcNow.Date;
        var d = new ManagerDashboardDto();

        var assignedProjectIds = (await conn.QueryAsync<int>(
            "SELECT ProjectId FROM ProjectAssignments WHERE UserId = @U", new { U = userId })).ToList();

        if (assignedProjectIds.Count == 0)
        {
            assignedProjectIds = (await conn.QueryAsync<int>(
                "SELECT Id FROM Projects WHERE OrgId = @O", new { O = orgId })).ToList();
        }

        d.AssignedProjects = assignedProjectIds.Count;

        d.TodayTasks = await conn.ExecuteScalarAsync<int>(@"
            SELECT COUNT(*) FROM Tasks 
            WHERE OrgId = @O AND Status IN ('TODO','IN_PROGRESS')", new { O = orgId });

        d.PendingTasks = await conn.ExecuteScalarAsync<int>(@"
            SELECT COUNT(*) FROM Tasks 
            WHERE OrgId = @O AND Status IN ('TODO','IN_PROGRESS')", new { O = orgId });

        d.OverdueTasks = await conn.ExecuteScalarAsync<int>(@"
            SELECT COUNT(*) FROM Tasks 
            WHERE OrgId = @O AND Status != 'COMPLETED' AND DueDate < @D",
            new { O = orgId, D = today });

        d.TeamPresent = await conn.ExecuteScalarAsync<int>(@"
            SELECT COUNT(*) FROM Attendance 
            WHERE OrgId = @O AND Date = @D AND Status IN ('PRESENT','LATE','HALF_DAY')",
            new { O = orgId, D = today });

        d.TeamAbsent = await conn.ExecuteScalarAsync<int>(@"
            SELECT COUNT(*) FROM Attendance 
            WHERE OrgId = @O AND Date = @D AND Status = 'ABSENT'",
            new { O = orgId, D = today });

        d.PendingMaterialRequests = await conn.ExecuteScalarAsync<int>(@"
            SELECT COUNT(*) FROM MaterialRequests 
            WHERE OrgId = @O AND Status = 'PENDING'", new { O = orgId });

        d.OpenIssues = await conn.ExecuteScalarAsync<int>(@"
            SELECT COUNT(*) FROM SiteIssues 
            WHERE OrgId = @O AND Status IN ('OPEN','IN_PROGRESS')", new { O = orgId });

        d.ProjectProgress = (await conn.QueryAsync<ProjectProgressDto>(@"
            SELECT p.Id AS ProjectId, p.Name AS ProjectName, p.Progress, p.Status, p.Budget,
                   COALESCE((SELECT SUM(Amount) FROM Expenses WHERE ProjectId = p.Id), 0) AS Spent
            FROM Projects p
            WHERE p.OrgId = @O
            ORDER BY p.UpdatedAt DESC, p.Id DESC LIMIT 6", new { O = orgId })).ToList();

        d.RecentActivities = (await conn.QueryAsync<RecentActivityDto>(@"
            SELECT al.Id, al.Action, al.Entity, al.EntityId, al.Details, 
                   COALESCE(al.Status, 'SUCCESS') AS Status, al.CreatedAt,
                   COALESCE(u.FullName, 'Team Member') AS UserName,
                   COALESCE(u.Role, 'SYSTEM') AS UserRole,
                   o.Name AS OrgName
            FROM AuditLogs al 
            LEFT JOIN Users u ON u.Id = al.UserId
            LEFT JOIN Organizations o ON o.Id = al.OrgId
            WHERE al.OrgId = @O AND (u.Role IS NULL OR u.Role != 'SUPER_ADMIN') AND (u.OrgId = @O OR al.UserId IS NULL)
            ORDER BY al.CreatedAt DESC, al.Id DESC
            LIMIT 4", new { O = orgId })).ToList();

        foreach (var a in d.RecentActivities)
        {
            a.TimeAgo = string.Empty;
            a.Summary = ExtractSummary(a.Action, a.Entity, a.EntityId, a.Details, a.UserName);
        }

        return d;
    }

    public async Task<SupervisorDashboardDto> GetSupervisorMetricsAsync(int orgId, int userId)
    {
        using var conn = _db.Create();
        var today = DateTime.UtcNow.Date;
        var d = new SupervisorDashboardDto();

        var assignedCount = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM ProjectAssignments WHERE UserId = @U", new { U = userId });

        d.AssignedSites = assignedCount > 0 ? assignedCount : await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Projects WHERE OrgId = @O AND Status = 'ACTIVE'", new { O = orgId });

        d.PendingTasks = await conn.ExecuteScalarAsync<int>(@"
            SELECT COUNT(*) FROM Tasks 
            WHERE OrgId = @O AND Status IN ('TODO','IN_PROGRESS')", new { O = orgId });

        d.CompletedTasksToday = await conn.ExecuteScalarAsync<int>(@"
            SELECT COUNT(*) FROM Tasks 
            WHERE OrgId = @O AND Status = 'COMPLETED' AND CAST(UpdatedAt AS DATE) = @D",
            new { O = orgId, D = today });

        d.OpenIssues = await conn.ExecuteScalarAsync<int>(@"
            SELECT COUNT(*) FROM SiteIssues 
            WHERE OrgId = @O AND Status IN ('OPEN','IN_PROGRESS')", new { O = orgId });

        d.PendingMaterialRequests = await conn.ExecuteScalarAsync<int>(@"
            SELECT COUNT(*) FROM MaterialRequests 
            WHERE OrgId = @O AND Status = 'PENDING'", new { O = orgId });

        d.TodayAttendance = (await conn.QueryAsync<LabourAttendanceDto>(@"
            SELECT a.UserId, u.FullName AS UserName, a.Status
            FROM Attendance a INNER JOIN Users u ON u.Id = a.UserId
            WHERE a.OrgId = @O AND a.Date = @D
            ORDER BY u.FullName", new { O = orgId, D = today })).ToList();

        d.LabourPresent = d.TodayAttendance.Count(a => a.Status == "PRESENT" || a.Status == "LATE" || a.Status == "HALF_DAY");
        d.LabourAbsent = d.TodayAttendance.Count(a => a.Status == "ABSENT");

        return d;
    }

    public async Task<LabourDashboardDto> GetLabourMetricsAsync(int userId)
    {
        using var conn = _db.Create();
        var today = DateTime.UtcNow.Date;
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var d = new LabourDashboardDto();

        d.AssignedProject = await conn.ExecuteScalarAsync<string>(@"
            SELECT p.Name 
            FROM Projects p 
            INNER JOIN ProjectAssignments pa ON pa.ProjectId = p.Id 
            WHERE pa.UserId = @U LIMIT 1", new { U = userId });

        if (string.IsNullOrEmpty(d.AssignedProject))
        {
            d.AssignedProject = await conn.ExecuteScalarAsync<string>(@"
                SELECT p.Name 
                FROM Tasks t 
                INNER JOIN Projects p ON p.Id = t.ProjectId 
                WHERE t.AssignedTo = @U LIMIT 1", new { U = userId }) ?? "Main Construction Site";
        }

        d.TodayTask = await conn.ExecuteScalarAsync<string>(@"
            SELECT Title 
            FROM Tasks 
            WHERE AssignedTo = @U AND Status IN ('TODO','IN_PROGRESS') 
            ORDER BY Priority DESC, DueDate ASC LIMIT 1", new { U = userId }) ?? "Civil Construction & Site Support";

        d.AttendanceStatus = await conn.ExecuteScalarAsync<string>(@"
            SELECT Status 
            FROM Attendance 
            WHERE UserId = @U AND Date = @D LIMIT 1",
            new { U = userId, D = today }) ?? "NOT_MARKED";

        var dailyWage = await conn.ExecuteScalarAsync<decimal>(
            "SELECT COALESCE(DailyWage, 0) FROM Users WHERE Id = @U", new { U = userId });

        d.TodayWage = d.AttendanceStatus switch
        {
            "PRESENT" or "LATE" => dailyWage,
            "HALF_DAY" => dailyWage * 0.5m,
            _ => 0
        };

        d.DaysWorkedThisMonth = await conn.ExecuteScalarAsync<int>(@"
            SELECT COUNT(*) FROM Attendance 
            WHERE UserId = @U AND Date >= @M AND Status IN ('PRESENT','LATE')",
            new { U = userId, M = monthStart });

        var halfDays = await conn.ExecuteScalarAsync<int>(@"
            SELECT COUNT(*) FROM Attendance 
            WHERE UserId = @U AND Date >= @M AND Status = 'HALF_DAY'",
            new { U = userId, M = monthStart });

        var earned = (d.DaysWorkedThisMonth * dailyWage) + (halfDays * dailyWage * 0.5m);

        d.TotalPaidThisMonth = await conn.ExecuteScalarAsync<decimal>(@"
            SELECT COALESCE(SUM(Amount),0) FROM Payments 
            WHERE UserId = @U AND PaymentDate >= @M AND PaymentType != 'DEDUCTION'",
            new { U = userId, M = monthStart });

        d.PendingWages = Math.Max(0, earned - d.TotalPaidThisMonth);

        d.RecentPayments = (await conn.QueryAsync<RecentPaymentDto>(@"
            SELECT Amount, PaymentDate, PaymentType, PaymentMethod
            FROM Payments WHERE UserId = @U ORDER BY PaymentDate DESC LIMIT 5", new { U = userId })).ToList();

        return d;
    }

    // TimeAgo is now computed client-side from the UTC createdAt timestamp.
    // This eliminates the 5h30m bug where server compared IST wall-clock vs UtcNow.

    private static string ExtractSummary(string action, string? entity, int? entityId, string? details, string? userName)
    {
        if (!string.IsNullOrWhiteSpace(details))
        {
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(details);
                if (doc.RootElement.TryGetProperty("summary", out var sumElem))
                {
                    var sum = sumElem.GetString();
                    if (!string.IsNullOrWhiteSpace(sum))
                        return sum;
                }
            }
            catch { }
        }

        var actor = !string.IsNullOrWhiteSpace(userName) ? userName : "User";
        var entityDesc = !string.IsNullOrWhiteSpace(entity) ? entity : "record";
        if (entityId.HasValue) entityDesc += $" #{entityId.Value}";

        return action?.ToUpperInvariant() switch
        {
            "LOGIN" => $"{actor} signed into the platform",
            "FAILED_LOGIN" => $"Failed sign-in attempt",
            "LOGOUT" => $"{actor} signed out",
            "PASSWORD_RESET" => $"{actor} reset account password",
            "CREATED" => $"{actor} created new {entityDesc}",
            "UPDATED" => $"{actor} updated {entityDesc}",
            "DELETED" => $"{actor} deleted {entityDesc}",
            "STATUS_CHANGED" => $"{actor} changed status of {entityDesc}",
            "ASSIGNED" => $"{actor} assigned {entityDesc}",
            "UNASSIGNED" => $"{actor} unassigned {entityDesc}",
            "APPROVED" => $"{actor} approved {entityDesc}",
            "REJECTED" => $"{actor} rejected {entityDesc}",
            "RESOLVED" => $"{actor} resolved {entityDesc}",
            "PAYMENT" => $"{actor} recorded wage payment for {entityDesc}",
            "STOCK_MOVEMENT" => $"{actor} logged stock movement for {entityDesc}",
            "COMMENT_ADDED" => $"{actor} commented on {entityDesc}",
            "PLAN_CHANGED" => $"{actor} updated subscription plan for {entityDesc}",
            _ => !string.IsNullOrWhiteSpace(details) && details.Length < 90 && !details.StartsWith("{") ? details : $"{actor} performed {action} on {entityDesc}"
        };
    }

    // Removed GetTimeAgo — client-side computation via getRelativeTimeAgo() in date.utils.ts
    // is accurate because parseDateSafe() correctly interprets the UTC 'Z'-suffixed timestamp.
}
