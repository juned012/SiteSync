namespace SiteSync.API.Models;

public class TaskItem
{
    public int Id { get; set; }
    public int OrgId { get; set; }
    public int ProjectId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? AssignedTo { get; set; }
    public int? AssignedBy { get; set; }
    public string Priority { get; set; } = "MEDIUM";
    public string Status { get; set; } = "TODO";
    public int Progress { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime? CompletionDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Joined
    public string? AssignedToName { get; set; }
    public string? AssignedByName { get; set; }
    public string? ProjectName { get; set; }
}

public class TaskComment
{
    public int Id { get; set; }
    public int TaskId { get; set; }
    public int UserId { get; set; }
    public string Comment { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    // Joined
    public string? UserName { get; set; }
}
