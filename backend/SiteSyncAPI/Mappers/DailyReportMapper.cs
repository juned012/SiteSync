using SiteSync.API.DTOs.Reports;
using SiteSync.API.Models;

namespace SiteSync.API.Mappers;

public static class DailyReportMapper
{
    public static DailyReportResponseDto ToResponse(DailyReport r) => new()
    {
        Id = r.Id,
        OrgId = r.OrgId,
        ProjectId = r.ProjectId,
        ProjectName = r.ProjectName,
        ReportDate = r.ReportDate,
        WorkCompleted = r.WorkCompleted,
        WorkInProgress = r.WorkInProgress,
        LabourCount = r.LabourCount,
        AttendanceSummary = r.AttendanceSummary,
        MaterialsUsed = r.MaterialsUsed,
        Issues = r.Issues,
        Delays = r.Delays,
        Weather = r.Weather,
        PlannedWork = r.PlannedWork,
        SubmittedBy = r.SubmittedBy,
        SubmittedByName = r.SubmittedByName,
        CreatedAt = r.CreatedAt
    };

    public static DailyReport ToEntity(CreateDailyReportDto dto, int orgId, int submittedBy) => new()
    {
        OrgId = orgId,
        ProjectId = dto.ProjectId,
        ReportDate = dto.ReportDate,
        WorkCompleted = dto.WorkCompleted,
        WorkInProgress = dto.WorkInProgress,
        LabourCount = dto.LabourCount,
        AttendanceSummary = dto.AttendanceSummary,
        MaterialsUsed = dto.MaterialsUsed,
        Issues = dto.Issues,
        Delays = dto.Delays,
        Weather = dto.Weather,
        PlannedWork = dto.PlannedWork,
        SubmittedBy = submittedBy
    };
}
