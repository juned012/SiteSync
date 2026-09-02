namespace SiteSync.API.Models;

public class Notification
{
    public int Id { get; set; }
    public int? OrgId { get; set; }
    public int UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Message { get; set; }
    public string Type { get; set; } = "INFO";
    public string? ReferenceEntity { get; set; }
    public int? ReferenceId { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class Announcement
{
    public int Id { get; set; }
    public int OrgId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? TargetRole { get; set; }
    public int? ProjectId { get; set; }
    public int CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }

    // Joined
    public string? CreatedByName { get; set; }
    public string? ProjectName { get; set; }
}
