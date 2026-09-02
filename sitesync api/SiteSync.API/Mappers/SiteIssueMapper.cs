using SiteSync.API.DTOs.Issues;
using SiteSync.API.Models;

namespace SiteSync.API.Mappers;

public static class SiteIssueMapper
{
    public static IssueResponseDto ToResponse(SiteIssue i) => new()
    {
        Id = i.Id,
        OrgId = i.OrgId,
        ProjectId = i.ProjectId,
        ProjectName = i.ProjectName,
        Title = i.Title,
        Description = i.Description,
        Priority = i.Priority,
        Status = i.Status,
        ReportedBy = i.ReportedBy,
        ReportedByName = i.ReportedByName,
        AssignedTo = i.AssignedTo,
        AssignedToName = i.AssignedToName,
        ResolutionNotes = i.ResolutionNotes,
        CreatedAt = i.CreatedAt,
        UpdatedAt = i.UpdatedAt
    };

    public static SiteIssue ToEntity(CreateIssueDto dto, int orgId, int reportedBy) => new()
    {
        OrgId = orgId,
        ProjectId = dto.ProjectId,
        Title = dto.Title,
        Description = dto.Description,
        Priority = dto.Priority,
        Status = "OPEN",
        ReportedBy = reportedBy,
        AssignedTo = dto.AssignedTo
    };
}
