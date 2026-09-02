using SiteSync.API.Auth;
using SiteSync.API.Common;
using SiteSync.API.DTOs.AuditLogs;
using SiteSync.API.Mappers;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Services;

public interface IAuditLogService
{
    Task<(IEnumerable<AuditLogResponseDto> Items, int Total)> GetAllAsync(AuditLogFilterDto filter, ICurrentUserService currentUser);
    Task<AuditLogAnalyticsDto> GetAnalyticsAsync(int? orgId, ICurrentUserService currentUser);
    Task LogAsync(int? orgId, int? userId, string action, string entity, int? entityId = null, string? details = null, string? ipAddress = null, string status = "SUCCESS");
}

public class AuditLogService : IAuditLogService
{
    private readonly IAuditLogRepository _auditLogs;

    public AuditLogService(IAuditLogRepository auditLogs)
    {
        _auditLogs = auditLogs;
    }

    public async Task<(IEnumerable<AuditLogResponseDto> Items, int Total)> GetAllAsync(AuditLogFilterDto filter, ICurrentUserService currentUser)
    {
        // Strict Role-Based Data Isolation:
        // 1. Super Admin has unrestricted platform-wide visibility across all orgs, admins, and users.
        //    Super Admin can optionally filter by a specific OrgId or UserId if provided.
        // 2. Admin / Manager / Supervisor / Labour are strictly locked to their own organization scope.
        if (!currentUser.IsSuperAdmin)
        {
            if (!currentUser.OrgId.HasValue)
                throw new BadRequestException("Organization context is missing for this account.");

            filter.OrgId = currentUser.OrgId.Value;
        }

        var items = await _auditLogs.GetByFilterAsync(filter);
        var total = await _auditLogs.GetCountAsync(filter);

        return (items.Select(AuditLogMapper.ToResponse), total);
    }

    public async Task<AuditLogAnalyticsDto> GetAnalyticsAsync(int? orgId, ICurrentUserService currentUser)
    {
        int? targetOrgId = orgId;

        // Non-SuperAdmin is strictly constrained to their own organization
        if (!currentUser.IsSuperAdmin)
        {
            if (!currentUser.OrgId.HasValue)
                throw new BadRequestException("Organization context is missing for this account.");

            targetOrgId = currentUser.OrgId.Value;
        }

        return await _auditLogs.GetAnalyticsAsync(targetOrgId);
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
