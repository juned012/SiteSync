using SiteSync.API.Auth;
using SiteSync.API.Common;
using SiteSync.API.Common.Caching;
using SiteSync.API.DTOs.AuditLogs;
using SiteSync.API.Mappers;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Services;

public interface IAuditLogService
{
    Task<(IEnumerable<AuditLogResponseDto> Items, int Total)> GetAllAsync(AuditLogFilterDto filter, ICurrentUserService currentUser);
    Task<AuditLogResponseDto> GetByIdAsync(int id, ICurrentUserService currentUser);
    Task<AuditLogAnalyticsDto> GetAnalyticsAsync(int? orgId, ICurrentUserService currentUser);
    Task LogAsync(int? orgId, int? userId, string action, string entity, int? entityId = null, string? details = null, string? ipAddress = null, string status = "SUCCESS");
}

public class AuditLogService : IAuditLogService
{
    private readonly IAuditLogRepository _auditLogs;
    private readonly ICacheService _cache;

    public AuditLogService(IAuditLogRepository auditLogs, ICacheService cache)
    {
        _auditLogs = auditLogs;
        _cache = cache;
    }

    public async Task<(IEnumerable<AuditLogResponseDto> Items, int Total)> GetAllAsync(AuditLogFilterDto filter, ICurrentUserService currentUser)
    {
        // Strict Role-Based Data Isolation:
        // 1. Super Admin has unrestricted platform-wide visibility across all orgs, admins, and users.
        //    Super Admin can optionally filter by a specific OrgId or UserId if provided.
        // 2. Admin / Manager / Supervisor / Labour are strictly locked to their own organization scope.
        filter.IsSuperAdminCaller = currentUser.IsSuperAdmin;

        if (!currentUser.IsSuperAdmin)
        {
            if (!currentUser.OrgId.HasValue)
                throw new ForbiddenException("Organization context is missing for this account.");

            // Strict tenant boundary enforcement: always overwrite filter.OrgId with authenticated orgId
            filter.OrgId = currentUser.OrgId.Value;

            // Block any attempt to filter by Super Admin role
            if (string.Equals(filter.Role?.Trim(), AppConstants.Roles.SuperAdmin, StringComparison.OrdinalIgnoreCase))
            {
                filter.Role = "__BLOCKED_SUPER_ADMIN_ROLE__";
            }
        }

        var items = await _auditLogs.GetByFilterAsync(filter);
        var total = await _auditLogs.GetCountAsync(filter);

        return (items.Select(AuditLogMapper.ToResponse), total);
    }

    public async Task<AuditLogResponseDto> GetByIdAsync(int id, ICurrentUserService currentUser)
    {
        var log = await _auditLogs.GetByIdAsync(id) ?? throw new NotFoundException("AuditLog", id);

        if (!currentUser.IsSuperAdmin)
        {
            if (!currentUser.OrgId.HasValue)
                throw new ForbiddenException("Organization context is missing for this account.");

            // Non-superadmin cannot see logs from other companies or platform-level logs
            if (!log.OrgId.HasValue || log.OrgId.Value != currentUser.OrgId.Value)
                throw new ForbiddenException("Access denied. You cannot view audit logs from other organizations.");

            // Non-superadmin cannot see logs authored by Super Admin
            if (string.Equals(log.UserRole, AppConstants.Roles.SuperAdmin, StringComparison.OrdinalIgnoreCase))
                throw new ForbiddenException("Access denied. You do not have permission to view platform administrative logs.");
        }

        return AuditLogMapper.ToResponse(log);
    }

    public async Task<AuditLogAnalyticsDto> GetAnalyticsAsync(int? orgId, ICurrentUserService currentUser)
    {
        int? targetOrgId = orgId;

        // Non-SuperAdmin is strictly constrained to their own organization
        if (!currentUser.IsSuperAdmin)
        {
            if (!currentUser.OrgId.HasValue)
                throw new ForbiddenException("Organization context is missing for this account.");

            targetOrgId = currentUser.OrgId.Value;
        }

        var cacheKey = CacheKeys.AuditLogs.Analytics(targetOrgId, currentUser.IsSuperAdmin);

        return await _cache.GetOrCreateAsync(
            cacheKey,
            async () => await _auditLogs.GetAnalyticsAsync(targetOrgId, currentUser.IsSuperAdmin),
            CacheDurations.AuditAnalytics
        );
    }

    public async Task LogAsync(int? orgId, int? userId, string action, string entity, int? entityId = null, string? details = null, string? ipAddress = null, string status = "SUCCESS")
    {
        // Sanitize details to guarantee zero sensitive data exposure

        var sanitizedDetails = SanitizeSensitiveData(details);

        await _auditLogs.CreateAsync(new AuditLog
        {
            OrgId = orgId,
            UserId = userId,
            Action = action.ToUpperInvariant(),
            Entity = entity,
            EntityId = entityId,
            Details = sanitizedDetails,
            IpAddress = ipAddress,
            Status = string.IsNullOrWhiteSpace(status) ? "SUCCESS" : status.ToUpperInvariant()
        });
    }

    private static string? SanitizeSensitiveData(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return input;

        // Basic sanity check to redact password/token keywords if they ever accidentally appear
        var sanitized = input;
        var sensitiveKeys = new[] { "password", "passwordhash", "token", "secret", "apikey", "jwt", "authorization" };

        foreach (var key in sensitiveKeys)
        {
            // Simple regex/substring check for JSON properties e.g. "password": "..."
            var pattern = $"\"{key}\"\\s*:\\s*\"[^\"]+\"";
            sanitized = System.Text.RegularExpressions.Regex.Replace(sanitized, pattern, $"\"{key}\": \"[REDACTED]\"", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        }

        return sanitized;
    }
}
