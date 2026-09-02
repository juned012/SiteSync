namespace SiteSync.API.Models;

public class DailyReport
{
    public int Id { get; set; }
    public int OrgId { get; set; }
    public int ProjectId { get; set; }
    public DateTime ReportDate { get; set; }
    public string? WorkCompleted { get; set; }
    public string? WorkInProgress { get; set; }
    public int LabourCount { get; set; }
    public string? AttendanceSummary { get; set; }
    public string? MaterialsUsed { get; set; }
    public string? Issues { get; set; }
    public string? Delays { get; set; }
    public string? Weather { get; set; }
    public string? PlannedWork { get; set; }
    public int SubmittedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Joined
    public string? ProjectName { get; set; }
    public string? SubmittedByName { get; set; }
}
