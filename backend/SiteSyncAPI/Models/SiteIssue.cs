namespace SiteSync.API.Models;

public class SiteIssue
{
    public int Id { get; set; }
    public int OrgId { get; set; }
    public int ProjectId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Priority { get; set; } = "MEDIUM";
    public string Status { get; set; } = "OPEN";
    public int ReportedBy { get; set; }
    public int? AssignedTo { get; set; }
    public string? ResolutionNotes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Joined
    public string? ProjectName { get; set; }
    public string? ReportedByName { get; set; }
    public string? AssignedToName { get; set; }
}
