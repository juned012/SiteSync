namespace SiteSync.API.DTOs.AuditLogs;

public class AuditLogResponseDto
{
    public int Id { get; set; }
    public int? OrgId { get; set; }
    public string? OrgName { get; set; }
    public int? UserId { get; set; }
    public string? UserName { get; set; }
    public string? UserRole { get; set; }
    public string Action { get; set; } = string.Empty;
    public string Entity { get; set; } = string.Empty;
    public int? EntityId { get; set; }
    public string? Details { get; set; }
    public string? IpAddress { get; set; }
    public string Status { get; set; } = "SUCCESS";
    public DateTime CreatedAt { get; set; }
}

public class AuditLogFilterDto
{
    public int? OrgId { get; set; }
    public int? UserId { get; set; }
    public string? Role { get; set; }
    public string? Action { get; set; }
    public string? Entity { get; set; }
    public string? Status { get; set; }
    public string? Search { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? SortBy { get; set; } = "createdAt";
    public string? SortOrder { get; set; } = "desc";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;

    /// <summary>
    /// Set strictly server-side by AuditLogService based on authenticated claims.
    /// Protected against query string or body tampering.
    /// </summary>
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsSuperAdminCaller { get; set; } = false;
}

public class AuditLogAnalyticsDto
{
    public int TotalLogs { get; set; }
    public int TodayLogs { get; set; }
    public int SecurityEvents { get; set; }
    public int ActiveUsersCount { get; set; }
    public List<RoleCountDto> ActivitiesByRole { get; set; } = new();
    public List<ActionCountDto> ActivitiesByAction { get; set; } = new();
    public List<EntityCountDto> ActivitiesByEntity { get; set; } = new();
    public List<TimelineTrendDto> RecentTimeline { get; set; } = new();
    public List<TopActorDto> TopActors { get; set; } = new();
}

public class RoleCountDto
{
    public string Role { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class ActionCountDto
{
    public string Action { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class EntityCountDto
{
    public string Entity { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class TimelineTrendDto
{
    public string Date { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class TopActorDto
{
    public int? UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string? UserRole { get; set; }
    public string? OrgName { get; set; }
    public int Count { get; set; }
}
