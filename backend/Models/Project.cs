namespace SiteSync.API.Models;

public class Project
{
    public int Id { get; set; }
    public int OrgId { get; set; }
    public string? ProjectCode { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ClientName { get; set; }
    public string? ClientPhone { get; set; }
    public string? ClientEmail { get; set; }
    public string? ProjectType { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? Description { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? ExpectedEndDate { get; set; }
    public DateTime? ActualEndDate { get; set; }
    public decimal Budget { get; set; }
    public int Progress { get; set; }
    public string Status { get; set; } = "PLANNED";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Computed
    public decimal TotalExpenses { get; set; }
    public int TeamCount { get; set; }
    public int TaskCount { get; set; }
}

public class ProjectAssignment
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public int UserId { get; set; }
    public DateTime AssignedAt { get; set; }

    // Joined
    public string? UserName { get; set; }
    public string? UserRole { get; set; }
    public string? ProjectName { get; set; }
}
