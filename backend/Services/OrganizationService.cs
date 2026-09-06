using SiteSync.API.Auth;
using SiteSync.API.Common;
using SiteSync.API.Common.Caching;
using SiteSync.API.Common.Security;
using SiteSync.API.DTOs.Organizations;
using SiteSync.API.Mappers;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Services;

public interface IOrganizationService
{
    Task<(IEnumerable<OrganizationResponseDto> Items, int Total)> GetAllAsync(OrganizationFilterDto filter);
    Task<OrganizationResponseDto> GetByIdAsync(int id, ICurrentUserService currentUser);
    Task<OrganizationResponseDto> GetMyOrgAsync(ICurrentUserService currentUser);
    Task UpdateAsync(int id, UpdateOrganizationDto dto, ICurrentUserService currentUser);
    Task ChangeStatusAsync(int id, string status, ICurrentUserService currentUser);
    Task DeleteAsync(int id, ICurrentUserService? currentUser = null);
}

public class OrganizationService : IOrganizationService
{
    private readonly IOrganizationRepository _orgs;
    private readonly ISubscriptionRepository _subs;
    private readonly IAuditLogRepository _audit;
    private readonly ICacheService _cache;

    public OrganizationService(
        IOrganizationRepository orgs,
        ISubscriptionRepository subs,
        IAuditLogRepository audit,
        ICacheService cache)
    {
        _orgs = orgs;
        _subs = subs;
        _audit = audit;
        _cache = cache;
    }

    public async Task<(IEnumerable<OrganizationResponseDto> Items, int Total)> GetAllAsync(OrganizationFilterDto filter)
    {
        var items = await _orgs.GetAllAsync(filter);
        var total = await _orgs.GetCountAsync(filter);
        return (items.Select(OrganizationMapper.ToResponse), total);
    }

    public async Task<OrganizationResponseDto> GetByIdAsync(int id, ICurrentUserService currentUser)
    {
        ResourceGuard.EnsureOrgAccess(id, currentUser, "organization");

        var org = await _cache.GetOrCreateAsync(
            CacheKeys.Organizations.ById(id),
            async () => await _orgs.GetByIdAsync(id),
            CacheDurations.Organization);

        if (org == null) throw new NotFoundException("Organization", id);
        return OrganizationMapper.ToResponse(org);
    }

    public async Task<OrganizationResponseDto> GetMyOrgAsync(ICurrentUserService currentUser)
    {
        var orgId = ResourceGuard.RequireOrgId(currentUser);
        return await GetByIdAsync(orgId, currentUser);
    }

    public async Task UpdateAsync(int id, UpdateOrganizationDto dto, ICurrentUserService currentUser)
    {
        ResourceGuard.EnsureOrgAccess(id, currentUser, "organization");

        var org = await _orgs.GetByIdAsync(id) ?? throw new NotFoundException("Organization", id);

        org.Name = dto.Name;
        org.Phone = !string.IsNullOrWhiteSpace(dto.Phone)
            ? PhoneNumberValidator.NormalizeAndValidate(dto.Phone)
            : dto.Phone;
        org.City = dto.City;
        org.State = dto.State;
        org.GstNumber = dto.GstNumber;

        await _orgs.UpdateAsync(org);
        _cache.Remove(CacheKeys.Organizations.ById(id));

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = id,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Updated,
            Entity = "Organization",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Updated organization profile for '{org.Name}'",
                payload: dto
            )
        });
    }

    public async Task ChangeStatusAsync(int id, string status, ICurrentUserService currentUser)
    {
        await _orgs.UpdateStatusAsync(id, status);

        // Keep Subscription status in sync with Organization status
        if (status == AppConstants.OrgStatus.Suspended)
        {
            var activeSub = await _subs.GetActiveByOrgIdAsync(id);
            if (activeSub != null)
            {
                await _subs.UpdateSubscriptionStatusAsync(activeSub.Id, AppConstants.SubscriptionStatus.Suspended);
            }
        }
        else if (status == AppConstants.OrgStatus.Active)
        {
            var sub = await _subs.GetByOrgIdAsync(id);
            if (sub != null && sub.Status == AppConstants.SubscriptionStatus.Suspended)
            {
                await _subs.UpdateSubscriptionStatusAsync(sub.Id, AppConstants.SubscriptionStatus.Active);
            }
        }

        // Invalidate cached organization and subscription data so access guards and UI reflect the status immediately
        _cache.Remove(CacheKeys.Organizations.ById(id));
        _cache.RemoveByPrefix(CacheKeys.Subscriptions.OrgPrefix(id));
        _cache.Remove(CacheKeys.Dashboard.Admin(id));

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = id,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.StatusChanged,
            Entity = "Organization",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Changed organization status to {status}"
            )
        });
    }

    public async Task DeleteAsync(int id, ICurrentUserService? currentUser = null)
    {
        var org = await _orgs.GetByIdAsync(id);
        await _orgs.DeleteAsync(id);

        _cache.Remove(CacheKeys.Organizations.ById(id));
        _cache.RemoveByPrefix(CacheKeys.Subscriptions.OrgPrefix(id));
        _cache.Remove(CacheKeys.Dashboard.Admin(id));

        if (org != null)
        {
            await _audit.CreateAsync(new AuditLog
            {
                OrgId = id,
                UserId = currentUser?.UserId,
                Action = AppConstants.AuditAction.Deleted,
                Entity = "Organization",
                EntityId = id,
                Details = AuditPayloadBuilder.Build(
                    summary: $"Deleted organization '{org.Name}'",
                    previousState: org
                )
            });
        }
    }
}
