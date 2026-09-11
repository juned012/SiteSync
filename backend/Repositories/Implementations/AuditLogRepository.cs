using Dapper;
using SiteSync.API.Data;
using SiteSync.API.DTOs.AuditLogs;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Repositories.Implementations;

public class AuditLogRepository : IAuditLogRepository
{
    private readonly IDbConnectionFactory _db;
    public AuditLogRepository(IDbConnectionFactory db) => _db = db;

    public async Task<IEnumerable<AuditLog>> GetByFilterAsync(AuditLogFilterDto filter)
    {
        using var conn = _db.Create();
        var (whereSql, parameters) = BuildWhere(filter);

        var orderBy = filter.SortBy?.ToLowerInvariant() switch
        {
            "action" => "al.Action",
            "entity" => "al.Entity",
            "user" or "username" => "u.FullName",
            "org" or "orgname" => "o.Name",
            "status" => "al.Status",
            _ => "al.CreatedAt"
        };
        var orderDir = filter.SortOrder?.ToLowerInvariant() == "asc" ? "ASC" : "DESC";

        var sql = $@"SELECT al.Id, al.OrgId, al.UserId, al.Action, al.Entity, al.EntityId, 
                            al.Details, al.IpAddress, COALESCE(al.Status, 'SUCCESS') AS Status, al.CreatedAt,
                            u.FullName AS UserName, u.Role AS UserRole, o.Name AS OrgName
                     FROM AuditLogs al
                     LEFT JOIN Users u ON u.Id = al.UserId
                     LEFT JOIN Organizations o ON o.Id = al.OrgId
                     WHERE 1=1{whereSql} 
                     ORDER BY {orderBy} {orderDir}, al.Id DESC";

        var offset = Math.Max(0, (filter.Page - 1) * filter.PageSize);
        parameters.Add("Limit", filter.PageSize);
        parameters.Add("Offset", offset);
        sql += " LIMIT @Limit OFFSET @Offset";

        return await conn.QueryAsync<AuditLog>(sql, parameters);
    }

    public async Task<int> GetCountAsync(AuditLogFilterDto filter)
    {
        using var conn = _db.Create();
        var (whereSql, parameters) = BuildWhere(filter);
        var sql = $@"SELECT COUNT(*) 
                     FROM AuditLogs al 
                     LEFT JOIN Users u ON u.Id = al.UserId
                     LEFT JOIN Organizations o ON o.Id = al.OrgId
                     WHERE 1=1{whereSql}";
        return await conn.ExecuteScalarAsync<int>(sql, parameters);
    }

    public async Task<int> CreateAsync(AuditLog log)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO AuditLogs (OrgId, UserId, Action, Entity, EntityId, Details, IpAddress, Status, CreatedAt)
            VALUES (@OrgId, @UserId, @Action, @Entity, @EntityId, @Details, @IpAddress, @Status, @CreatedAt)
            RETURNING Id", new
        {
            OrgId = (log.OrgId.HasValue && log.OrgId.Value > 0) ? log.OrgId.Value : (int?)null,
            UserId = (log.UserId.HasValue && log.UserId.Value > 0) ? log.UserId.Value : (int?)null,
            log.Action,
            log.Entity,
            log.EntityId,
            log.Details,
            log.IpAddress,
            Status = !string.IsNullOrWhiteSpace(log.Status) ? log.Status : "SUCCESS",
            CreatedAt = DateTime.UtcNow  // Always use application-side UTC — never rely on DB server timezone
        });
    }

    public async Task<AuditLogAnalyticsDto> GetAnalyticsAsync(int? orgId, bool isSuperAdmin = false)
    {
        using var conn = _db.Create();
        var p = new DynamicParameters();
        var orgScope = "";
        if (!isSuperAdmin)
        {
            // Strict company isolation and Super Admin redaction for non-superadmin users
            orgScope = " AND al.OrgId = @OrgId AND (u.Role IS NULL OR u.Role != 'SUPER_ADMIN') AND (u.OrgId = @OrgId OR al.UserId IS NULL)";
            p.Add("OrgId", orgId ?? -1);
        }
        else if (orgId.HasValue)
        {
            // Super Admin scoped to a specific organization
            orgScope = " AND (al.OrgId = @OrgId OR u.OrgId = @OrgId)";
            p.Add("OrgId", orgId.Value);
        }
        // else: Super Admin platform-wide overview (orgScope remains "")

        var result = new AuditLogAnalyticsDto();

        // 1. Overview counts
        result.TotalLogs = await conn.ExecuteScalarAsync<int>($@"
            SELECT COUNT(*) FROM AuditLogs al 
            LEFT JOIN Users u ON u.Id = al.UserId 
            WHERE 1=1{orgScope}", p);

        result.TodayLogs = await conn.ExecuteScalarAsync<int>($@"
            SELECT COUNT(*) FROM AuditLogs al 
            LEFT JOIN Users u ON u.Id = al.UserId 
            WHERE al.CreatedAt >= CURRENT_DATE{orgScope}", p);

        result.SecurityEvents = await conn.ExecuteScalarAsync<int>($@"
            SELECT COUNT(*) FROM AuditLogs al 
            LEFT JOIN Users u ON u.Id = al.UserId 
            WHERE (al.Action IN ('LOGIN', 'FAILED_LOGIN', 'LOGOUT', 'PASSWORD_RESET', 'DELETED') OR al.Entity = 'Auth'){orgScope}", p);

        result.ActiveUsersCount = await conn.ExecuteScalarAsync<int>($@"
            SELECT COUNT(DISTINCT al.UserId) FROM AuditLogs al 
            LEFT JOIN Users u ON u.Id = al.UserId 
            WHERE al.UserId IS NOT NULL{orgScope}", p);

        // 2. Activities by Role
        result.ActivitiesByRole = (await conn.QueryAsync<RoleCountDto>($@"
            SELECT COALESCE(u.Role, 'SYSTEM') AS Role, COUNT(*) AS Count 
            FROM AuditLogs al 
            LEFT JOIN Users u ON u.Id = al.UserId 
            WHERE 1=1{orgScope}
            GROUP BY COALESCE(u.Role, 'SYSTEM') 
            ORDER BY Count DESC", p)).AsList();

        // 3. Activities by Action
        result.ActivitiesByAction = (await conn.QueryAsync<ActionCountDto>($@"
            SELECT al.Action, COUNT(*) AS Count 
            FROM AuditLogs al 
            LEFT JOIN Users u ON u.Id = al.UserId 
            WHERE 1=1{orgScope}
            GROUP BY al.Action 
            ORDER BY Count DESC 
            LIMIT 8", p)).AsList();

        // 4. Activities by Entity / Module
        result.ActivitiesByEntity = (await conn.QueryAsync<EntityCountDto>($@"
            SELECT al.Entity, COUNT(*) AS Count 
            FROM AuditLogs al 
            LEFT JOIN Users u ON u.Id = al.UserId 
            WHERE 1=1{orgScope}
            GROUP BY al.Entity 
            ORDER BY Count DESC 
            LIMIT 8", p)).AsList();

        // 5. 7-Day Trend Timeline
        result.RecentTimeline = (await conn.QueryAsync<TimelineTrendDto>($@"
            SELECT TO_CHAR(al.CreatedAt, 'YYYY-MM-DD') AS Date, COUNT(*) AS Count 
            FROM AuditLogs al 
            LEFT JOIN Users u ON u.Id = al.UserId 
            WHERE al.CreatedAt >= CURRENT_TIMESTAMP - INTERVAL '7 days'{orgScope}
            GROUP BY TO_CHAR(al.CreatedAt, 'YYYY-MM-DD') 
            ORDER BY Date ASC", p)).AsList();

        // 6. Top Actors
        result.TopActors = (await conn.QueryAsync<TopActorDto>($@"
            SELECT al.UserId, 
                   COALESCE(u.FullName, 'System / Automated') AS UserName, 
                   COALESCE(u.Role, 'SYSTEM') AS UserRole, 
                   o.Name AS OrgName, 
                   COUNT(*) AS Count 
            FROM AuditLogs al 
            LEFT JOIN Users u ON u.Id = al.UserId 
            LEFT JOIN Organizations o ON o.Id = al.OrgId 
            WHERE 1=1{orgScope}
            GROUP BY al.UserId, u.FullName, u.Role, o.Name 
            ORDER BY Count DESC 
            LIMIT 6", p)).AsList();

        return result;
    }

    public async Task<AuditLog?> GetByIdAsync(int id)
    {
        using var conn = _db.Create();
        var sql = @"SELECT al.Id, al.OrgId, al.UserId, al.Action, al.Entity, al.EntityId, 
                           al.Details, al.IpAddress, COALESCE(al.Status, 'SUCCESS') AS Status, al.CreatedAt,
                           u.FullName AS UserName, u.Role AS UserRole, o.Name AS OrgName
                    FROM AuditLogs al
                    LEFT JOIN Users u ON u.Id = al.UserId
                    LEFT JOIN Organizations o ON o.Id = al.OrgId
                    WHERE al.Id = @Id";
        return await conn.QueryFirstOrDefaultAsync<AuditLog>(sql, new { Id = id });
    }

    private static (string Sql, DynamicParameters Parameters) BuildWhere(AuditLogFilterDto f)
    {
        var w = "";
        var p = new DynamicParameters();

        if (!f.IsSuperAdminCaller)
        {
            // Strict tenant isolation and SuperAdmin activity redaction:
            // 1. Audit log must belong strictly to the caller's organization.
            // 2. The actor user must NOT be a Super Admin.
            // 3. If an actor user is present, they must belong to the caller's organization.
            w += " AND al.OrgId = @CallerOrgId AND (u.Role IS NULL OR u.Role != 'SUPER_ADMIN') AND (u.OrgId = @CallerOrgId OR al.UserId IS NULL)";
            p.Add("CallerOrgId", f.OrgId);

            // Block any attempt to query for SUPER_ADMIN role
            if (!string.IsNullOrWhiteSpace(f.Role))
            {
                var roleFilter = f.Role.Trim().ToUpperInvariant();
                if (roleFilter.Equals("SUPER_ADMIN", StringComparison.OrdinalIgnoreCase))
                {
                    w += " AND 1=0"; // Block completely
                }
                else if (roleFilter == "COMPANY_OWNER" || roleFilter == "ADMIN")
                {
                    w += " AND u.Role IN ('COMPANY_OWNER', 'ADMIN')";
                }
                else
                {
                    w += " AND u.Role = @Role";
                    p.Add("Role", roleFilter);
                }
            }
        }
        else
        {
            // Super Admin platform-wide visibility
            if (f.OrgId.HasValue)
            {
                w += " AND (al.OrgId = @OrgId OR u.OrgId = @OrgId)";
                p.Add("OrgId", f.OrgId.Value);
            }

            if (!string.IsNullOrWhiteSpace(f.Role))
            {
                var roleFilter = f.Role.Trim().ToUpperInvariant();
                if (roleFilter == "COMPANY_OWNER" || roleFilter == "ADMIN")
                {
                    w += " AND u.Role IN ('COMPANY_OWNER', 'ADMIN')";
                }
                else
                {
                    w += " AND u.Role = @Role";
                    p.Add("Role", roleFilter);
                }
            }
        }

        if (f.UserId.HasValue)
        {
            w += " AND al.UserId = @UserId";
            p.Add("UserId", f.UserId.Value);
        }

        if (!string.IsNullOrWhiteSpace(f.Status))
        {
            w += " AND al.Status = @Status";
            p.Add("Status", f.Status.Trim().ToUpperInvariant());
        }

        if (!string.IsNullOrWhiteSpace(f.Action))
        {
            w += " AND (al.Action = @Action OR al.Action ILIKE @ActionPattern)";
            p.Add("Action", f.Action.Trim());
            p.Add("ActionPattern", $"%{f.Action.Trim()}%");
        }

        if (!string.IsNullOrWhiteSpace(f.Entity))
        {
            var entityTrim = f.Entity.Trim();
            var singular = entityTrim.EndsWith("s", StringComparison.OrdinalIgnoreCase) && entityTrim.Length > 3
                ? entityTrim.Substring(0, entityTrim.Length - 1)
                : entityTrim;
            var plural = singular + "s";

            w += " AND (al.Entity = @EntityExact OR al.Entity = @EntitySingular OR al.Entity = @EntityPlural OR al.Entity ILIKE @EntityPattern)";
            p.Add("EntityExact", entityTrim);
            p.Add("EntitySingular", singular);
            p.Add("EntityPlural", plural);
            p.Add("EntityPattern", $"%{singular}%");
        }

        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            w += " AND (al.Details ILIKE @SearchPattern OR al.Action ILIKE @SearchPattern OR al.Entity ILIKE @SearchPattern OR u.FullName ILIKE @SearchPattern OR o.Name ILIKE @SearchPattern OR al.IpAddress ILIKE @SearchPattern)";
            p.Add("SearchPattern", $"%{f.Search.Trim()}%");
        }

        if (f.StartDate.HasValue)
        {
            w += " AND al.CreatedAt >= @StartDate";
            p.Add("StartDate", f.StartDate.Value);
        }

        if (f.EndDate.HasValue)
        {
            w += " AND al.CreatedAt <= @EndDate";
            p.Add("EndDate", f.EndDate.Value);
        }

        return (w, p);
    }
}
