using SiteSync.API.DTOs.Issues;
using SiteSync.API.Models;

namespace SiteSync.API.Repositories.Interfaces;

public interface ISiteIssueRepository
{
    Task<SiteIssue?> GetByIdAsync(int id);
    Task<IEnumerable<SiteIssue>> GetByFilterAsync(int orgId, IssueFilterDto filter);
    Task<int> GetCountAsync(int orgId, IssueFilterDto filter);
    Task<int> CreateAsync(SiteIssue issue);
    Task<bool> UpdateAsync(SiteIssue issue);
    Task<bool> UpdateStatusAsync(int id, string status, string? resolutionNotes);
    Task<bool> DeleteAsync(int id);
    Task<int> GetCriticalCountAsync(int orgId);
}
