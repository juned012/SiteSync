namespace SiteSync.API.Models;

public class AuditLog
{
    public int Id { get; set; }
    public int? OrgId { get; set; }
    public int? UserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string Entity { get; set; } = string.Empty;
    public int? EntityId { get; set; }
    public string? Details { get; set; }
    public string? IpAddress { get; set; }
    public string Status { get; set; } = "SUCCESS";
    public DateTime CreatedAt { get; set; }

    // Joined Fields
    public string? UserName { get; set; }
    public string? UserRole { get; set; }
    public string? OrgName { get; set; }
}
