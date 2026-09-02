using System.ComponentModel.DataAnnotations;

namespace SiteSync.API.DTOs.Attendance;

public class MarkAttendanceDto
{
    [Required]
    public int UserId { get; set; }

    public int? ProjectId { get; set; }

    [Required]
    public DateTime Date { get; set; }

    [Required]
    public string Status { get; set; } = "PRESENT";

    [Range(0, 24)]
    public decimal HoursWorked { get; set; } = 8;

    public string? Notes { get; set; }
}

public class BulkAttendanceDto
{
    [Required]
    public DateTime Date { get; set; }

    public int? ProjectId { get; set; }

    [Required, MinLength(1)]
    public List<BulkAttendanceItemDto> Entries { get; set; } = new();
}

public class BulkAttendanceItemDto
{
    [Required]
    public int UserId { get; set; }

    [Required]
    public string Status { get; set; } = "PRESENT";

    [Range(0, 24)]
    public decimal HoursWorked { get; set; } = 8;

    public string? Notes { get; set; }
}

public class AttendanceResponseDto
{
    public int Id { get; set; }
    public int OrgId { get; set; }
    public int UserId { get; set; }
    public string? UserName { get; set; }
    public int? ProjectId { get; set; }
    public string? ProjectName { get; set; }
    public DateTime Date { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal HoursWorked { get; set; }
    public int? MarkedBy { get; set; }
    public string? MarkedByName { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AttendanceFilterDto
{
    public int? UserId { get; set; }
    public int? ProjectId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? Status { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public class AttendanceSummaryDto
{
    public int TotalDays { get; set; }
    public int PresentDays { get; set; }
    public int AbsentDays { get; set; }
    public int HalfDays { get; set; }
    public int LeaveDays { get; set; }
    public int LateDays { get; set; }
    public decimal TotalHoursWorked { get; set; }
}
