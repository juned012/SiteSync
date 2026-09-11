using SiteSync.API.DTOs.Projects;
using SiteSync.API.Models;

namespace SiteSync.API.Repositories.Interfaces;

public class ProjectDependencySummary
{
    public int TaskCount { get; set; }
    public int ExpenseCount { get; set; }
    public int DailyReportCount { get; set; }
    public int SiteIssueCount { get; set; }
    public int AttendanceCount { get; set; }
    public int DocumentCount { get; set; }
    public int MaterialRequestCount { get; set; }
    public int StockMovementCount { get; set; }
    public int TeamAssignmentCount { get; set; }

    public int TotalDependencies =>
        TaskCount + ExpenseCount + DailyReportCount + SiteIssueCount +
        AttendanceCount + DocumentCount + MaterialRequestCount + StockMovementCount;
}

public interface IProjectRepository
{
    Task<Project?> GetByIdAsync(int id);
    Task<IEnumerable<Project>> GetByOrgIdAsync(int orgId, ProjectFilterDto? filter = null);
    Task<int> GetCountByOrgAsync(int orgId, ProjectFilterDto? filter = null);
    Task<IEnumerable<Project>> GetByUserAssignmentAsync(int userId);
    Task<int> CreateAsync(Project project);
    Task<bool> UpdateAsync(Project project);
    Task<bool> UpdateProgressAsync(int id, int progress, string status);
    Task<bool> DeleteAsync(int id);
    Task<bool> AssignUserAsync(int projectId, int userId);
    Task<bool> UnassignUserAsync(int projectId, int userId);
    Task<IEnumerable<ProjectAssignment>> GetAssignmentsAsync(int projectId);
    Task<bool> IsUserAssignedAsync(int projectId, int userId);
    Task<string> GenerateNextProjectCodeAsync(int orgId);
    Task<ProjectDependencySummary> GetDependencySummaryAsync(int projectId);
    Task<ILookup<int, (int ProjectId, string ProjectName)>> GetProjectsByUserIdsAsync(IEnumerable<int> userIds);
}
