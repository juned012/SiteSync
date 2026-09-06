namespace SiteSync.API.Common.Caching;

/// <summary>
/// Centralized cache key builders and constants across all application domains.
/// Prevents magic strings and ensures deterministic prefix patterns for precise invalidation.
/// </summary>
public static class CacheKeys
{
    public static class Plans
    {
        public const string Prefix = "plans:";
        public static string All(bool includeInactive) => $"{Prefix}all:{includeInactive.ToString().ToLowerInvariant()}";
        public static string ById(int id) => $"{Prefix}id:{id}";
        public static string ByName(string name) => $"{Prefix}name:{name.Trim().ToLowerInvariant()}";
    }

    public static class Features
    {
        public const string Prefix = "features:";
        public static string All(bool includeInactive) => $"{Prefix}all:{includeInactive.ToString().ToLowerInvariant()}";
        public static string ById(int id) => $"{Prefix}id:{id}";
        public static string ByKey(string key) => $"{Prefix}key:{key.Trim().ToLowerInvariant()}";
    }

    public static class Subscriptions
    {
        public const string GlobalPrefix = "sub:";
        public static string OrgPrefix(int orgId) => $"{GlobalPrefix}org:{orgId}:";
        public static string ActiveByOrg(int orgId) => $"{OrgPrefix(orgId)}active";
        public static string UsageByOrg(int orgId) => $"{OrgPrefix(orgId)}usage";
    }

    public static class Organizations
    {
        public const string Prefix = "org:";
        public static string ById(int id) => $"{Prefix}id:{id}";
    }

    public static class Dashboard
    {
        public const string Prefix = "dash:";
        public static string SuperAdmin => $"{Prefix}superadmin";
        public static string Admin(int orgId) => $"{Prefix}admin:{orgId}";
        public static string Manager(int orgId, int userId) => $"{Prefix}manager:{orgId}:{userId}";
        public static string Supervisor(int orgId, int userId) => $"{Prefix}supervisor:{orgId}:{userId}";
        public static string Labour(int userId) => $"{Prefix}labour:{userId}";
        public static string OrgPrefix(int orgId) => $"{Prefix}org:{orgId}:";
    }

    public static class Projects
    {
        public const string GlobalPrefix = "projects:";
        public static string OrgPrefix(int orgId) => $"{GlobalPrefix}org:{orgId}:";
        public static string ById(int id) => $"{GlobalPrefix}id:{id}";
        public static string Team(int projectId) => $"{GlobalPrefix}team:{projectId}";
        public static string List(int orgId, string role, int userId, string filterHash)
            => $"{OrgPrefix(orgId)}role:{role}:u:{userId}:list:{filterHash}";
    }

    public static class Users
    {
        public const string GlobalPrefix = "users:";
        public static string OrgPrefix(int orgId) => $"{GlobalPrefix}org:{orgId}:";
        public static string ById(int id) => $"{GlobalPrefix}id:{id}";
        public static string List(int orgId, string filterHash)
            => $"{OrgPrefix(orgId)}list:{filterHash}";
    }

    public static class Tasks
    {
        public const string GlobalPrefix = "tasks:";
        public static string OrgPrefix(int orgId) => $"{GlobalPrefix}org:{orgId}:";
        public static string ById(int id) => $"{GlobalPrefix}id:{id}";
        public static string Comments(int taskId) => $"{GlobalPrefix}comments:{taskId}";
        public static string List(int orgId, int? assignedTo, string filterHash)
            => $"{OrgPrefix(orgId)}u:{assignedTo?.ToString() ?? "all"}:list:{filterHash}";
    }

    public static class Attendance
    {
        public const string GlobalPrefix = "attendance:";
        public static string OrgPrefix(int orgId) => $"{GlobalPrefix}org:{orgId}:";
        public static string List(int orgId, int? userId, string filterHash)
            => $"{OrgPrefix(orgId)}u:{userId?.ToString() ?? "all"}:list:{filterHash}";
        public static string Summary(int orgId, int userId, DateTime start, DateTime end)
            => $"{OrgPrefix(orgId)}summary:u:{userId}:{start:yyyyMMdd}:{end:yyyyMMdd}";
    }

    public static class DailyReports
    {
        public const string GlobalPrefix = "dpr:";
        public static string OrgPrefix(int orgId) => $"{GlobalPrefix}org:{orgId}:";
        public static string ById(int id) => $"{GlobalPrefix}id:{id}";
        public static string List(int orgId, string filterHash)
            => $"{OrgPrefix(orgId)}list:{filterHash}";
    }

    public static class Materials
    {
        public const string GlobalPrefix = "mat:";
        public static string OrgPrefix(int orgId) => $"{GlobalPrefix}org:{orgId}:";
        public static string ById(int id) => $"{GlobalPrefix}id:{id}";
        public static string List(int orgId, string filterHash)
            => $"{OrgPrefix(orgId)}list:{filterHash}";
        public static string LowStock(int orgId) => $"{OrgPrefix(orgId)}lowstock";
        public static string Movements(int materialId) => $"{GlobalPrefix}movements:{materialId}";
        public static string AllMovements(int orgId) => $"{OrgPrefix(orgId)}movements";
        public static string Requests(int orgId, string filterHash)
            => $"{OrgPrefix(orgId)}requests:{filterHash}";
    }

    public static class Expenses
    {
        public const string GlobalPrefix = "expenses:";
        public static string OrgPrefix(int orgId) => $"{GlobalPrefix}org:{orgId}:";
        public static string ById(int id) => $"{GlobalPrefix}id:{id}";
        public static string List(int orgId, string filterHash)
            => $"{OrgPrefix(orgId)}list:{filterHash}";
        public static string Summary(int orgId, int? projectId)
            => $"{OrgPrefix(orgId)}summary:p:{projectId?.ToString() ?? "all"}";
    }

    public static class Documents
    {
        public const string GlobalPrefix = "docs:";
        public static string OrgPrefix(int orgId) => $"{GlobalPrefix}org:{orgId}:";
        public static string ById(int id) => $"{GlobalPrefix}id:{id}";
        public static string List(int orgId, string filterHash)
            => $"{OrgPrefix(orgId)}list:{filterHash}";
    }

    public static class SiteIssues
    {
        public const string GlobalPrefix = "issues:";
        public static string OrgPrefix(int orgId) => $"{GlobalPrefix}org:{orgId}:";
        public static string ById(int id) => $"{GlobalPrefix}id:{id}";
        public static string List(int orgId, string filterHash)
            => $"{OrgPrefix(orgId)}list:{filterHash}";
    }

    public static class Payments
    {
        public const string GlobalPrefix = "payments:";
        public static string OrgPrefix(int orgId) => $"{GlobalPrefix}org:{orgId}:";
        public static string List(int orgId, int userId, string filterHash)
            => $"{OrgPrefix(orgId)}u:{userId}:list:{filterHash}";
        public static string WageSummary(int orgId, int? projId, DateTime start, DateTime end)
            => $"{OrgPrefix(orgId)}wage:p:{projId?.ToString() ?? "all"}:{start:yyyyMMdd}:{end:yyyyMMdd}";
    }

    public static class Notifications
    {
        public const string GlobalPrefix = "notifications:";
        public static string UserPrefix(int userId) => $"{GlobalPrefix}u:{userId}:";
        public static string UserList(int userId, int limit) => $"{UserPrefix(userId)}list:{limit}";
        public static string UserUnread(int userId) => $"{UserPrefix(userId)}unread";
        public static string AnnouncementsPrefix = "announcements:";
        public static string Announcements(int orgId, string? role) => $"{AnnouncementsPrefix}org:{orgId}:role:{role ?? "ALL"}";
    }

    public static class AuditLogs
    {
        public const string GlobalPrefix = "audit:";
        public static string Analytics(int? orgId, bool isSuperAdmin)
            => $"{GlobalPrefix}analytics:org:{orgId?.ToString() ?? "all"}:sa:{isSuperAdmin.ToString().ToLowerInvariant()}";
    }
}
