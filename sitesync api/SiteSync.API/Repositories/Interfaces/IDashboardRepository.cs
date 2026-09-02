using SiteSync.API.DTOs.Dashboard;

namespace SiteSync.API.Repositories.Interfaces;

public interface IDashboardRepository
{
    Task<SuperAdminDashboardDto> GetSuperAdminMetricsAsync();
    Task<AdminDashboardDto> GetAdminMetricsAsync(int orgId);
    Task<ManagerDashboardDto> GetManagerMetricsAsync(int orgId, int userId);
    Task<SupervisorDashboardDto> GetSupervisorMetricsAsync(int orgId, int userId);
    Task<LabourDashboardDto> GetLabourMetricsAsync(int userId);
}
