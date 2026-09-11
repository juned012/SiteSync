using SiteSync.API.Auth;
using SiteSync.API.Common;
using SiteSync.API.Common.Caching;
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
    private readonly ICacheService _cache;

    public DashboardService(
        IDashboardRepository dashboardRepo,
        ICacheService cache)
    {
        _dashboardRepo = dashboardRepo;
        _cache = cache;
    }

    public async Task<object> GetDashboardAsync(ICurrentUserService currentUser)
    {
        return currentUser.Role switch
        {
            AppConstants.Roles.SuperAdmin => await GetSuperAdminDashboardAsync(),
            AppConstants.Roles.CompanyOwner => await GetAdminDashboardAsync(currentUser),
            AppConstants.Roles.Admin => await GetAdminDashboardAsync(currentUser),
            AppConstants.Roles.Manager => await GetManagerDashboardAsync(currentUser),
            AppConstants.Roles.Supervisor => await GetSupervisorDashboardAsync(currentUser),
            AppConstants.Roles.Labour => await GetLabourDashboardAsync(currentUser),
            _ => throw new BadRequestException($"Unsupported role '{currentUser.Role}' for dashboard.")
        };
    }

    public async Task<SuperAdminDashboardDto> GetSuperAdminDashboardAsync()
    {
        return await _cache.GetOrCreateAsync(
            CacheKeys.Dashboard.SuperAdmin,
            async () => await _dashboardRepo.GetSuperAdminMetricsAsync(),
            CacheDurations.Dashboard);
    }

    public async Task<AdminDashboardDto> GetAdminDashboardAsync(ICurrentUserService currentUser)
    {
        if (!currentUser.OrgId.HasValue)
            throw new BadRequestException("No organization context");

        var orgId = currentUser.OrgId.Value;
        return await _cache.GetOrCreateAsync(
            CacheKeys.Dashboard.Admin(orgId),
            async () => await _dashboardRepo.GetAdminMetricsAsync(orgId),
            CacheDurations.Dashboard);
    }

    public async Task<ManagerDashboardDto> GetManagerDashboardAsync(ICurrentUserService currentUser)
    {
        if (!currentUser.OrgId.HasValue)
            throw new BadRequestException("No organization context");

        var orgId = currentUser.OrgId.Value;
        var userId = currentUser.UserId;
        return await _cache.GetOrCreateAsync(
            CacheKeys.Dashboard.Manager(orgId, userId),
            async () => await _dashboardRepo.GetManagerMetricsAsync(orgId, userId),
            CacheDurations.Dashboard);
    }

    public async Task<SupervisorDashboardDto> GetSupervisorDashboardAsync(ICurrentUserService currentUser)
    {
        if (!currentUser.OrgId.HasValue)
            throw new BadRequestException("No organization context");

        var orgId = currentUser.OrgId.Value;
        var userId = currentUser.UserId;
        return await _cache.GetOrCreateAsync(
            CacheKeys.Dashboard.Supervisor(orgId, userId),
            async () => await _dashboardRepo.GetSupervisorMetricsAsync(orgId, userId),
            CacheDurations.Dashboard);
    }

    public async Task<LabourDashboardDto> GetLabourDashboardAsync(ICurrentUserService currentUser)
    {
        var userId = currentUser.UserId;
        return await _cache.GetOrCreateAsync(
            CacheKeys.Dashboard.Labour(userId),
            async () => await _dashboardRepo.GetLabourMetricsAsync(userId),
            CacheDurations.Dashboard);
    }
}
