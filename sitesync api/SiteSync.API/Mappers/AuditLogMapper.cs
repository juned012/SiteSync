using SiteSync.API.DTOs.AuditLogs;
using SiteSync.API.Models;

namespace SiteSync.API.Mappers;

public static class AuditLogMapper
{
    public static AuditLogResponseDto ToResponse(AuditLog a) => new()
    {
        Id = a.Id,
        OrgId = a.OrgId,
        OrgName = a.OrgName,
        UserId = a.UserId,
        UserName = a.UserName,
        UserRole = a.UserRole,
        Action = a.Action,
        Entity = a.Entity,
        EntityId = a.EntityId,
        Details = a.Details,
        IpAddress = a.IpAddress,
        Status = !string.IsNullOrWhiteSpace(a.Status) ? a.Status : "SUCCESS",
        CreatedAt = a.CreatedAt
    };
}
