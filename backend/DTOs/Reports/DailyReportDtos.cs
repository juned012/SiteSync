using System.ComponentModel.DataAnnotations;

namespace SiteSync.API.DTOs.Reports;

public class CreateDailyReportDto
{
    [Required]
    public int ProjectId { get; set; }

    [Required]
    public DateTime ReportDate { get; set; }

    public string? WorkCompleted { get; set; }
    public string? WorkInProgress { get; set; }

    [Range(0, int.MaxValue)]
    public int LabourCount { get; set; }

    public string? AttendanceSummary { get; set; }
    public string? MaterialsUsed { get; set; }
    public string? Issues { get; set; }
    public string? Delays { get; set; }

    [MaxLength(50)]
    public string? Weather { get; set; }

    public string? PlannedWork { get; set; }
}

public class UpdateDailyReportDto : CreateDailyReportDto { }

public class DailyReportResponseDto
{
    public int Id { get; set; }
    public int OrgId { get; set; }
    public int ProjectId { get; set; }
    public string? ProjectName { get; set; }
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
    public string? SubmittedByName { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class DailyReportFilterDto
{
    public int? ProjectId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public int? SubmittedBy { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public class ReportSummaryFilterDto
{
    [Required]
    public string Type { get; set; } = "projects"; // projects | wages | expenses | attendance | materials
    public int? ProjectId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? Search { get; set; }
}

public class ReportSummaryResponseDto
{
    public string Type { get; set; } = "projects";
    public object Data { get; set; } = Array.Empty<object>();
    public int TotalCount { get; set; }
}
