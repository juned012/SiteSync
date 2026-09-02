using SiteSync.API.DTOs.Reports;
using SiteSync.API.Models;

namespace SiteSync.API.Repositories.Interfaces;

public interface IDailyReportRepository
{
    Task<DailyReport?> GetByIdAsync(int id);
    Task<IEnumerable<DailyReport>> GetByFilterAsync(int orgId, DailyReportFilterDto filter);
    Task<int> GetCountAsync(int orgId, DailyReportFilterDto filter);
    Task<int> CreateAsync(DailyReport report);
    Task<bool> UpdateAsync(DailyReport report);
    Task<bool> DeleteAsync(int id);
}
