namespace SiteSync.API.Models;

public class AttendanceRecord
{
    public int Id { get; set; }
    public int OrgId { get; set; }
    public int UserId { get; set; }
    public int? ProjectId { get; set; }
    public DateTime Date { get; set; }
    public string Status { get; set; } = "PRESENT";
    public decimal HoursWorked { get; set; } = 8;
    public int? MarkedBy { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }

    // Joined
    public string? UserName { get; set; }
    public string? ProjectName { get; set; }
    public string? MarkedByName { get; set; }
}
