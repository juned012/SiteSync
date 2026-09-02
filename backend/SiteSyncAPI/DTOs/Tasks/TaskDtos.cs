using System.ComponentModel.DataAnnotations;

namespace SiteSync.API.DTOs.Tasks;

public class CreateTaskDto
{
    [Required]
    public int ProjectId { get; set; }

    [Required, MaxLength(300)]
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int? AssignedTo { get; set; }

    public string Priority { get; set; } = "MEDIUM";

    public DateTime? StartDate { get; set; }
    public DateTime? DueDate { get; set; }
}

public class UpdateTaskDto
{
    [Required, MaxLength(300)]
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int? AssignedTo { get; set; }

    public string Priority { get; set; } = "MEDIUM";

    public string Status { get; set; } = "TODO";

    [Range(0, 100)]
    public int Progress { get; set; }

    public DateTime? StartDate { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime? CompletionDate { get; set; }
}

public class UpdateTaskStatusDto
{
    [Required]
    public string Status { get; set; } = string.Empty;

    [Range(0, 100)]
    public int? Progress { get; set; }
}

public class AddTaskCommentDto
{
    [Required]
    public string Comment { get; set; } = string.Empty;
}

public class TaskResponseDto
{
    public int Id { get; set; }
    public int OrgId { get; set; }
    public int ProjectId { get; set; }
    public string? ProjectName { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? AssignedTo { get; set; }
    public string? AssignedToName { get; set; }
    public int? AssignedBy { get; set; }
    public string? AssignedByName { get; set; }
    public string Priority { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int Progress { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime? CompletionDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public bool IsOverdue => DueDate.HasValue && DueDate.Value.Date < DateTime.UtcNow.Date && Status != "COMPLETED";
}

public class TaskCommentResponseDto
{
    public int Id { get; set; }
    public int TaskId { get; set; }
    public int UserId { get; set; }
    public string? UserName { get; set; }
    public string Comment { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class TaskFilterDto
{
    public int? ProjectId { get; set; }
    public int? AssignedTo { get; set; }
    public string? Status { get; set; }
    public string? Priority { get; set; }
    public string? Search { get; set; }
    public bool? Overdue { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}
