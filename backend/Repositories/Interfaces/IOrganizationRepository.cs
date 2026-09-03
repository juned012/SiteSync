using SiteSync.API.DTOs.Organizations;
using SiteSync.API.Models;

namespace SiteSync.API.Repositories.Interfaces;

public interface IOrganizationRepository
{
    Task<Organization?> GetByIdAsync(int id);
    Task<IEnumerable<Organization>> GetAllAsync(OrganizationFilterDto filter);
    Task<int> GetCountAsync(OrganizationFilterDto filter);
    Task<int> CreateAsync(Organization org);
    Task<bool> UpdateAsync(Organization org);
    Task<bool> UpdateStatusAsync(int id, string status);
    Task<bool> DeleteAsync(int id);
}
