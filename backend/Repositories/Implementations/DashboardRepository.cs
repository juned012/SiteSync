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

        var counts = await conn.QuerySingleAsync<dynamic>(@"
            SELECT 
                (SELECT COUNT(*) FROM Organizations) AS TotalOrganizations,
                (SELECT COUNT(*) FROM Organizations WHERE Status = 'ACTIVE') AS ActiveOrganizations,
                (SELECT COUNT(*) FROM Organizations WHERE Status = 'SUSPENDED') AS SuspendedOrganizations,
                (SELECT COUNT(*) FROM Users WHERE Role IN ('COMPANY_OWNER', 'ADMIN')) AS TotalAdmins,
                (SELECT COUNT(*) FROM Users WHERE Role != 'SUPER_ADMIN') AS TotalUsers,
                (SELECT COUNT(*) FROM Users WHERE IsActive = TRUE AND Role != 'SUPER_ADMIN') AS ActiveUsers,
                (SELECT COUNT(*) FROM Projects WHERE Status = 'ACTIVE') AS ActiveProjects,
                (SELECT COUNT(*) FROM Subscriptions WHERE Status = 'ACTIVE') AS ActiveSubscriptions,
                (SELECT COUNT(*) FROM Subscriptions WHERE Status = 'TRIAL') AS TrialSubscriptions");

        d.TotalOrganizations = (int)(counts.totalorganizations ?? 0);
        d.ActiveOrganizations = (int)(counts.activeorganizations ?? 0);
        d.SuspendedOrganizations = (int)(counts.suspendedorganizations ?? 0);
        d.TotalAdmins = (int)(counts.totaladmins ?? 0);
        d.TotalUsers = (int)(counts.totalusers ?? 0);
        d.ActiveUsers = (int)(counts.activeusers ?? 0);
        d.ActiveProjects = (int)(counts.activeprojects ?? 0);
        d.ActiveSubscriptions = (int)(counts.activesubscriptions ?? 0);
        d.TrialSubscriptions = (int)(counts.trialsubscriptions ?? 0);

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

        var counts = await conn.QuerySingleAsync<dynamic>(@"
            SELECT
                (SELECT COUNT(*) FROM Projects WHERE OrgId = @O) AS TotalProjects,
                (SELECT COUNT(*) FROM Projects WHERE OrgId = @O AND Status = 'ACTIVE') AS ActiveProjects,
                (SELECT COUNT(*) FROM Projects WHERE OrgId = @O AND Status = 'COMPLETED') AS CompletedProjects,
                (SELECT COUNT(*) FROM Users WHERE OrgId = @O AND Role != 'SUPER_ADMIN') AS TotalEmployees,
                (SELECT COUNT(*) FROM Users WHERE OrgId = @O AND Role = 'LABOUR') AS TotalLabourers,
                (SELECT COUNT(*) FROM Attendance WHERE OrgId = @O AND Date = @D AND Status IN ('PRESENT','LATE','HALF_DAY')) AS PresentToday,
                (SELECT COUNT(*) FROM Attendance WHERE OrgId = @O AND Date = @D AND Status = 'ABSENT') AS AbsentToday,
                (SELECT COALESCE(SUM(Amount),0) FROM Expenses WHERE OrgId = @O) AS TotalExpenses,
                (SELECT COALESCE(SUM(Amount),0) FROM Expenses WHERE OrgId = @O AND Date >= @M) AS MonthlyExpenses,
                (SELECT COALESCE(SUM(Budget),0) FROM Projects WHERE OrgId = @O) AS TotalBudget,
                (SELECT COUNT(*) FROM MaterialRequests WHERE OrgId = @O AND Status = 'PENDING') AS PendingMaterialRequests,
                (SELECT COUNT(*) FROM SiteIssues WHERE OrgId = @O AND Priority = 'CRITICAL' AND Status IN ('OPEN','IN_PROGRESS')) AS CriticalIssues,
                (SELECT COUNT(*) FROM Materials WHERE OrgId = @O AND IsActive = TRUE AND AvailableQty <= MinStockLevel AND MinStockLevel > 0) AS LowStockMaterials,
                (SELECT COALESCE(SUM(u.DailyWage * CASE WHEN a.Status IN ('PRESENT','LATE') THEN 1.0 WHEN a.Status = 'HALF_DAY' THEN 0.5 ELSE 0.0 END), 0)
                 FROM Attendance a INNER JOIN Users u ON u.Id = a.UserId WHERE a.OrgId = @O AND a.Date >= @M) AS TotalEarnedWages,
                (SELECT COALESCE(SUM(Amount), 0) FROM Payments WHERE OrgId = @O AND PaymentDate >= @M AND PaymentType != 'DEDUCTION') AS TotalPaidWages",
            new { O = orgId, D = today, M = monthStart });

        d.TotalProjects = (int)(counts.totalprojects ?? 0);
        d.ActiveProjects = (int)(counts.activeprojects ?? 0);
        d.CompletedProjects = (int)(counts.completedprojects ?? 0);
        d.TotalEmployees = (int)(counts.totalemployees ?? 0);
        d.TotalLabourers = (int)(counts.totallabourers ?? 0);
        d.PresentToday = (int)(counts.presenttoday ?? 0);
        d.AbsentToday = (int)(counts.absenttoday ?? 0);
        d.TotalExpenses = (decimal)(counts.totalexpenses ?? 0m);
        d.MonthlyExpenses = (decimal)(counts.monthlyexpenses ?? 0m);
        d.TotalBudget = (decimal)(counts.totalbudget ?? 0m);
        d.ActualExpenses = d.TotalExpenses;
        d.PendingMaterialRequests = (int)(counts.pendingmaterialrequests ?? 0);
        d.CriticalIssues = (int)(counts.criticalissues ?? 0);
        d.LowStockMaterials = (int)(counts.lowstockmaterials ?? 0);

        decimal totalEarnedWages = (decimal)(counts.totalearnedwages ?? 0m);
        decimal totalPaidWages = (decimal)(counts.totalpaidwages ?? 0m);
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

        var counts = await conn.QuerySingleAsync<dynamic>(@"
            SELECT
                (SELECT COUNT(*) FROM Tasks WHERE OrgId = @O AND Status IN ('TODO','IN_PROGRESS')) AS PendingTasks,
                (SELECT COUNT(*) FROM Tasks WHERE OrgId = @O AND Status != 'COMPLETED' AND DueDate < @D) AS OverdueTasks,
                (SELECT COUNT(*) FROM Attendance WHERE OrgId = @O AND Date = @D AND Status IN ('PRESENT','LATE','HALF_DAY')) AS TeamPresent,
                (SELECT COUNT(*) FROM Attendance WHERE OrgId = @O AND Date = @D AND Status = 'ABSENT') AS TeamAbsent,
                (SELECT COUNT(*) FROM MaterialRequests WHERE OrgId = @O AND Status = 'PENDING') AS PendingMaterialRequests,
                (SELECT COUNT(*) FROM SiteIssues WHERE OrgId = @O AND Status IN ('OPEN','IN_PROGRESS')) AS OpenIssues",
            new { O = orgId, D = today });

        d.TodayTasks = (int)(counts.pendingtasks ?? 0);
        d.PendingTasks = (int)(counts.pendingtasks ?? 0);
        d.OverdueTasks = (int)(counts.overduetasks ?? 0);
        d.TeamPresent = (int)(counts.teampresent ?? 0);
        d.TeamAbsent = (int)(counts.teamabsent ?? 0);
        d.PendingMaterialRequests = (int)(counts.pendingmaterialrequests ?? 0);
        d.OpenIssues = (int)(counts.openissues ?? 0);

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

        var counts = await conn.QuerySingleAsync<dynamic>(@"
            SELECT
                (SELECT COUNT(*) FROM Tasks WHERE OrgId = @O AND Status IN ('TODO','IN_PROGRESS')) AS PendingTasks,
                (SELECT COUNT(*) FROM Tasks WHERE OrgId = @O AND Status = 'COMPLETED' AND CAST(UpdatedAt AS DATE) = @D) AS CompletedTasksToday,
                (SELECT COUNT(*) FROM SiteIssues WHERE OrgId = @O AND Status IN ('OPEN','IN_PROGRESS')) AS OpenIssues,
                (SELECT COUNT(*) FROM MaterialRequests WHERE OrgId = @O AND Status = 'PENDING') AS PendingMaterialRequests",
            new { O = orgId, D = today });

        d.PendingTasks = (int)(counts.pendingtasks ?? 0);
        d.CompletedTasksToday = (int)(counts.completedtaskstoday ?? 0);
        d.OpenIssues = (int)(counts.openissues ?? 0);
        d.PendingMaterialRequests = (int)(counts.pendingmaterialrequests ?? 0);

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
