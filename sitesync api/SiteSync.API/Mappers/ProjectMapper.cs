using SiteSync.API.Common;
using SiteSync.API.DTOs.Projects;
using SiteSync.API.Models;

namespace SiteSync.API.Mappers;

public static class ProjectMapper
{
    public static ProjectResponseDto ToResponse(Project p) => new()
    {
        Id = p.Id,
        OrgId = p.OrgId,
        ProjectCode = p.ProjectCode,
        Name = p.Name,
        ClientName = p.ClientName,
        ClientPhone = p.ClientPhone,
        ClientEmail = p.ClientEmail,
        ProjectType = p.ProjectType,
        Address = p.Address,
        City = p.City,
        Description = p.Description,
        StartDate = p.StartDate,
        ExpectedEndDate = p.ExpectedEndDate,
        ActualEndDate = p.ActualEndDate,
        Budget = p.Budget,
        TotalExpenses = p.TotalExpenses,
        Progress = p.Progress,
        Status = p.Status,
        TeamCount = p.TeamCount,
        TaskCount = p.TaskCount,
        CreatedAt = p.CreatedAt,
        UpdatedAt = p.UpdatedAt
    };

    public static Project ToEntity(CreateProjectDto dto, int orgId, string projectCode) => new()
    {
        OrgId = orgId,
        ProjectCode = projectCode,
        Name = dto.Name,
        ClientName = dto.ClientName,
        ClientPhone = dto.ClientPhone,
        ClientEmail = dto.ClientEmail,
        ProjectType = dto.ProjectType,
        Address = dto.Address,
        City = dto.City,
        Description = dto.Description,
        StartDate = dto.StartDate,
        ExpectedEndDate = dto.ExpectedEndDate,
        Budget = dto.Budget,
        Status = AppConstants.ProjectStatus.Planned
    };
}
