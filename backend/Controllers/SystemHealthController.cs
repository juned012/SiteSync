using System.Diagnostics;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteSync.API.Authorization;
using SiteSync.API.Common;
using SiteSync.API.Data;

namespace SiteSync.API.Controllers;

[ApiController]
[Route("api/system/health")]
[Authorize(Policy = Policies.SuperAdminOnly)]
public class SystemHealthController : ControllerBase
{
    private readonly IDbConnectionFactory _db;

    public SystemHealthController(IDbConnectionFactory db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetHealth()
    {
        var sw = Stopwatch.StartNew();
        using var conn = _db.Create();
        await conn.ExecuteScalarAsync<int>("SELECT 1");
        sw.Stop();

        var tableCounts = await conn.QueryFirstOrDefaultAsync<dynamic>(@"
            SELECT 
                (SELECT COUNT(*) FROM Organizations) AS OrgCount,
                (SELECT COUNT(*) FROM Users) AS UserCount,
                (SELECT COUNT(*) FROM Projects) AS ProjectCount,
                (SELECT COUNT(*) FROM Tasks) AS TaskCount,
                (SELECT COUNT(*) FROM Materials) AS MaterialCount,
                (SELECT COUNT(*) FROM Expenses) AS ExpenseCount,
                (SELECT COUNT(*) FROM DailyReports) AS DailyReportCount,
                (SELECT COUNT(*) FROM AuditLogs) AS AuditLogCount,
                (SELECT COUNT(*) FROM SubscriptionPlans) AS PlanCount,
                (SELECT COUNT(*) FROM Subscriptions WHERE Status = 'ACTIVE') AS ActiveSubCount
        ");

        var process = Process.GetCurrentProcess();
        var memoryMb = Math.Round(process.WorkingSet64 / (1024.0 * 1024.0), 2);
        var uptime = DateTime.UtcNow - process.StartTime.ToUniversalTime();

        var data = new
        {
            Status = "Healthy",
            Database = new
            {
                Status = "Connected",
                LatencyMs = sw.ElapsedMilliseconds,
                Engine = "PostgreSQL (Supabase)",
                TableCounts = new
                {
                    Organizations = (int)(tableCounts?.orgcount ?? 0),
                    Users = (int)(tableCounts?.usercount ?? 0),
                    Projects = (int)(tableCounts?.projectcount ?? 0),
                    Tasks = (int)(tableCounts?.taskcount ?? 0),
                    Materials = (int)(tableCounts?.materialcount ?? 0),
                    Expenses = (int)(tableCounts?.expensecount ?? 0),
                    DailyReports = (int)(tableCounts?.dailyreportcount ?? 0),
                    AuditLogs = (int)(tableCounts?.auditlogcount ?? 0),
                    SubscriptionPlans = (int)(tableCounts?.plancount ?? 0),
                    ActiveSubscriptions = (int)(tableCounts?.activesubcount ?? 0)
                }
            },
            Server = new
            {
                DotNetVersion = Environment.Version.ToString(),
                OsVersion = Environment.OSVersion.ToString(),
                ProcessMemoryMb = memoryMb,
                UptimeFormatted = $"{(int)uptime.TotalHours}h {uptime.Minutes}m {uptime.Seconds}s",
                ServerTimeUtc = DateTime.UtcNow
            }
        };

        return Ok(ApiResponse<object>.Ok(data, "System diagnostics retrieved successfully"));
    }
}
