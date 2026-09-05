using SiteSync.API.DTOs.AuditLogs;
using SiteSync.API.Models;

namespace SiteSync.API.Repositories.Interfaces;

public interface IAuditLogRepository
{
    Task<IEnumerable<AuditLog>> GetByFilterAsync(AuditLogFilterDto filter);
    Task<int> GetCountAsync(AuditLogFilterDto filter);
    Task<int> CreateAsync(AuditLog log);
    Task<AuditLogAnalyticsDto> GetAnalyticsAsync(int? orgId, bool isSuperAdmin = false);
    Task<AuditLog?> GetByIdAsync(int id);
}
