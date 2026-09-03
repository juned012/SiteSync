using SiteSync.API.Auth;
using SiteSync.API.Common;
using SiteSync.API.DTOs.Dashboard;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Services;

public interface IDashboardService
{
    Task<object> GetDashboardAsync(ICurrentUserService currentUser);
    Task<SuperAdminDashboardDto> GetSuperAdminDashboardAsync();
    Task<AdminDashboardDto> GetAdminDashboardAsync(ICurrentUserService currentUser);
    Task<ManagerDashboardDto> GetManagerDashboardAsync(ICurrentUserService currentUser);
    Task<SupervisorDashboardDto> GetSupervisorDashboardAsync(ICurrentUserService currentUser);
    Task<LabourDashboardDto> GetLabourDashboardAsync(ICurrentUserService currentUser);
}

public class DashboardService : IDashboardService
{
    private readonly IDashboardRepository _dashboardRepo;

    public DashboardService(IDashboardRepository dashboardRepo)
    {
        _dashboardRepo = dashboardRepo;
    }

    public async Task<object> GetDashboardAsync(ICurrentUserService currentUser)
    {
        return currentUser.Role switch
        {
            AppConstants.Roles.SuperAdmin => await GetSuperAdminDashboardAsync(),
            AppConstants.Roles.Admin => await GetAdminDashboardAsync(currentUser),
            AppConstants.Roles.Manager => await GetManagerDashboardAsync(currentUser),
            AppConstants.Roles.Supervisor => await GetSupervisorDashboardAsync(currentUser),
            AppConstants.Roles.Labour => await GetLabourDashboardAsync(currentUser),
            _ => throw new BadRequestException($"Unsupported role '{currentUser.Role}' for dashboard.")
        };
    }

    public async Task<SuperAdminDashboardDto> GetSuperAdminDashboardAsync()
    {
        return await _dashboardRepo.GetSuperAdminMetricsAsync();
    }

    public async Task<AdminDashboardDto> GetAdminDashboardAsync(ICurrentUserService currentUser)
    {
        if (!currentUser.OrgId.HasValue)
            throw new BadRequestException("No organization context");

        return await _dashboardRepo.GetAdminMetricsAsync(currentUser.OrgId.Value);
    }

    public async Task<ManagerDashboardDto> GetManagerDashboardAsync(ICurrentUserService currentUser)
    {
        if (!currentUser.OrgId.HasValue)
            throw new BadRequestException("No organization context");

        return await _dashboardRepo.GetManagerMetricsAsync(currentUser.OrgId.Value, currentUser.UserId);
    }

    public async Task<SupervisorDashboardDto> GetSupervisorDashboardAsync(ICurrentUserService currentUser)
    {
        if (!currentUser.OrgId.HasValue)
            throw new BadRequestException("No organization context");

        return await _dashboardRepo.GetSupervisorMetricsAsync(currentUser.OrgId.Value, currentUser.UserId);
    }

    public async Task<LabourDashboardDto> GetLabourDashboardAsync(ICurrentUserService currentUser)
    {
        return await _dashboardRepo.GetLabourMetricsAsync(currentUser.UserId);
    }
}
