using System.ComponentModel.DataAnnotations;

namespace SiteSync.API.DTOs.Issues;

public class CreateIssueDto
{
    [Required]
    public int ProjectId { get; set; }

    [Required, MaxLength(300)]
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string Priority { get; set; } = "MEDIUM";

    public int? AssignedTo { get; set; }
}

public class UpdateIssueDto
{
    [Required, MaxLength(300)]
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string Priority { get; set; } = "MEDIUM";
    public string Status { get; set; } = "OPEN";

    public int? AssignedTo { get; set; }
    public string? ResolutionNotes { get; set; }
}

public class UpdateIssueStatusDto
{
    [Required]
    public string Status { get; set; } = string.Empty;

    public string? ResolutionNotes { get; set; }
}

public class IssueResponseDto
{
    public int Id { get; set; }
    public int OrgId { get; set; }
    public int ProjectId { get; set; }
    public string? ProjectName { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Priority { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int ReportedBy { get; set; }
    public string? ReportedByName { get; set; }
    public int? AssignedTo { get; set; }
    public string? AssignedToName { get; set; }
    public string? ResolutionNotes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class IssueFilterDto
{
    public int? ProjectId { get; set; }
    public string? Status { get; set; }
    public string? Priority { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}
