using System.ComponentModel.DataAnnotations;

namespace SiteSync.API.DTOs.Notifications;

public class NotificationResponseDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Message { get; set; }
    public string Type { get; set; } = string.Empty;
    public string? ReferenceEntity { get; set; }
    public int? ReferenceId { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
    public string TimeAgo { get; set; } = string.Empty;
}

public class CreateAnnouncementDto
{
    [Required, MaxLength(300)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Message { get; set; } = string.Empty;

    public string? TargetRole { get; set; }

    public int? ProjectId { get; set; }
}

public class AnnouncementResponseDto
{
    public int Id { get; set; }
    public int OrgId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? TargetRole { get; set; }
    public int? ProjectId { get; set; }
    public string? ProjectName { get; set; }
    public int CreatedBy { get; set; }
    public string? CreatedByName { get; set; }
    public DateTime CreatedAt { get; set; }
}
