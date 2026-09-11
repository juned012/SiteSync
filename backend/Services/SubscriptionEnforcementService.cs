using System.Text.Json;
using SiteSync.API.Common;
using SiteSync.API.Common.Caching;
using SiteSync.API.Common.Formatters;
using SiteSync.API.DTOs.Subscriptions;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Services;

/// <summary>
/// Centralized subscription quota and feature access enforcement service.
/// Inject into any service that needs to enforce plan limits before creating resources.
/// All tenant-facing operations that consume quota or use gated features must go through this service.
/// </summary>
public interface ISubscriptionEnforcementService
{
    /// <summary>Enforces that the org has a valid active/trial subscription. Throws SubscriptionInactiveException if not.</summary>
    Task<Subscription> EnforceActiveSubscriptionAsync(int orgId);

    /// <summary>Enforces that the org has not reached its project limit. Throws QuotaExceededException if exceeded.</summary>
    Task EnforceProjectQuotaAsync(int orgId);

    /// <summary>Enforces that the org has not reached its workforce user limit. Throws QuotaExceededException if exceeded.</summary>
    Task EnforceUserQuotaAsync(int orgId);

    /// <summary>Enforces that the organization's plan includes access to the specified feature.</summary>
    Task EnforceFeatureAccessAsync(int orgId, string featureKey);

    /// <summary>Enforces that the organization does not exceed its storage quota.</summary>
    Task EnforceStorageQuotaAsync(int orgId, long additionalBytes);

    /// <summary>Enforces storage quota atomically with an ephemeral reservation for concurrent safety.</summary>
    Task<Guid?> EnforceAndReserveStorageQuotaAsync(int orgId, long additionalBytes, TimeSpan? duration = null);

    /// <summary>Releases an active storage reservation.</summary>
    Task ReleaseStorageReservationAsync(Guid reservationId);

    /// <summary>Checks whether a subscription includes a given feature key without throwing.</summary>
    bool PlanHasFeature(Subscription sub, string featureKey);

    /// <summary>Retrieves either the active subscription or the most recent one.</summary>
    Task<Subscription?> GetActiveOrLatestSubscriptionAsync(int orgId);

    /// <summary>Returns full usage metrics vs plan limits for the organization.</summary>
    Task<SubscriptionUsageDto> GetUsageWithLimitsAsync(int orgId);

    /// <summary>Returns whether the organization has an active (ACTIVE or TRIAL) subscription.</summary>
    Task<bool> HasActiveSubscriptionAsync(int orgId);
}

public class SubscriptionEnforcementService : ISubscriptionEnforcementService
{
    private readonly ISubscriptionRepository _subs;
    private readonly ICacheService _cache;

    public SubscriptionEnforcementService(ISubscriptionRepository subs, ICacheService cache)
    {
        _subs = subs;
        _cache = cache;
    }

    public async Task<Subscription> EnforceActiveSubscriptionAsync(int orgId)
    {
        var sub = await _cache.GetOrCreateAsync<Subscription?>(
            CacheKeys.Subscriptions.ActiveByOrg(orgId),
            async () => await _subs.GetActiveByOrgIdAsync(orgId),
            CacheDurations.ActiveSubscription,
            CacheDurations.ActiveSubscriptionSliding);

        if (sub == null)
        {
            var latest = await _subs.GetByOrgIdAsync(orgId);
            var status = latest?.EffectiveStatus ?? "NONE";
            throw new SubscriptionInactiveException(orgId, status);
        }

        return sub;
    }

    public async Task<Subscription?> GetActiveOrLatestSubscriptionAsync(int orgId)
    {
        var active = await _cache.GetOrCreateAsync<Subscription?>(
            CacheKeys.Subscriptions.ActiveByOrg(orgId),
            async () => await _subs.GetActiveByOrgIdAsync(orgId),
            CacheDurations.ActiveSubscription,
            CacheDurations.ActiveSubscriptionSliding);

        return active ?? await _subs.GetByOrgIdAsync(orgId);
    }

    public async Task<bool> HasActiveSubscriptionAsync(int orgId)
    {
        var sub = await _cache.GetOrCreateAsync<Subscription?>(
            CacheKeys.Subscriptions.ActiveByOrg(orgId),
            async () => await _subs.GetActiveByOrgIdAsync(orgId),
            CacheDurations.ActiveSubscription,
            CacheDurations.ActiveSubscriptionSliding);

        return sub != null;
    }

    public bool PlanHasFeature(Subscription sub, string featureKey)
    {
        if (sub == null) return false;

        // Enterprise plans or plans without explicit feature restrictions have all features
        if (string.Equals(sub.PlanName, AppConstants.PlanNames.Enterprise, StringComparison.OrdinalIgnoreCase))
            return true;

        if (string.IsNullOrWhiteSpace(sub.PlanFeatures))
            return false;

        try
        {
            var features = JsonSerializer.Deserialize<List<string>>(sub.PlanFeatures, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (features != null && features.Count > 0)
            {
                return features.Any(f => string.Equals(f, featureKey, StringComparison.OrdinalIgnoreCase));
            }
        }
        catch (JsonException)
        {
            // If feature format is non-JSON or comma-separated string, check substring
            return sub.PlanFeatures.Contains(featureKey, StringComparison.OrdinalIgnoreCase);
        }

        return false;
    }

    public async Task EnforceProjectQuotaAsync(int orgId)
    {
        var sub = await EnforceActiveSubscriptionAsync(orgId);

        var maxProjects = sub.PlanMaxProjects ?? int.MaxValue;
        if (maxProjects <= 0) return; // Unlimited

        var current = await _subs.GetProjectCountByOrgAsync(orgId);
        if (current >= maxProjects)
            throw new QuotaExceededException("Projects", current, maxProjects);
    }

    public async Task EnforceUserQuotaAsync(int orgId)
    {
        var sub = await EnforceActiveSubscriptionAsync(orgId);

        var maxEmployees = sub.PlanMaxEmployees ?? int.MaxValue;
        if (maxEmployees <= 0) return; // Unlimited

        var current = await _subs.GetActiveUserCountByOrgAsync(orgId);
        if (current >= maxEmployees)
            throw new QuotaExceededException("Workforce Users", current, maxEmployees);
    }

    public async Task EnforceFeatureAccessAsync(int orgId, string featureKey)
    {
        var sub = await EnforceActiveSubscriptionAsync(orgId);

        if (!PlanHasFeature(sub, featureKey))
        {
            throw new FeatureNotIncludedException(featureKey, sub.PlanDisplayName ?? sub.PlanName ?? "current plan");
        }
    }

    public async Task EnforceStorageQuotaAsync(int orgId, long additionalBytes)
    {
        var sub = await EnforceActiveSubscriptionAsync(orgId);

        var maxStorageMB = sub.PlanMaxStorageMB ?? 0;
        if (maxStorageMB <= 0) return; // Unlimited

        var currentBytes = await _subs.GetTotalStorageBytesByOrgAsync(orgId);
        long maxBytes = (long)maxStorageMB * 1024 * 1024;

        if (currentBytes + additionalBytes > maxBytes)
        {
            int currentMB = (int)(currentBytes / (1024 * 1024));
            throw new QuotaExceededException("Storage", currentMB, maxStorageMB,
                $"Storage quota exceeded. Using {StorageFormatter.FormatBytes(currentBytes)} of {StorageFormatter.FormatStorage(maxStorageMB)} limit.");
        }
    }

    public async Task<Guid?> EnforceAndReserveStorageQuotaAsync(int orgId, long additionalBytes, TimeSpan? duration = null)
    {
        var sub = await EnforceActiveSubscriptionAsync(orgId);

        var maxStorageMB = sub.PlanMaxStorageMB ?? 0;
        if (maxStorageMB <= 0) return null; // Unlimited

        var (allowed, resId, inUse, limit, error) = await _subs.EnforceAndReserveStorageQuotaAsync(orgId, additionalBytes, duration);
        if (!allowed)
        {
            int currentMB = (int)(inUse / (1024 * 1024));
            throw new QuotaExceededException("Storage", currentMB, maxStorageMB, error);
        }

        return resId;
    }

    public async Task ReleaseStorageReservationAsync(Guid reservationId)
    {
        await _subs.ReleaseStorageReservationAsync(reservationId);
    }

    public async Task<SubscriptionUsageDto> GetUsageWithLimitsAsync(int orgId)
    {
        return await _cache.GetOrCreateAsync(
            CacheKeys.Subscriptions.UsageByOrg(orgId),
            async () =>
            {
                var sub = await _subs.GetActiveByOrgIdAsync(orgId)
                    ?? await _subs.GetByOrgIdAsync(orgId); // fall back to most recent for display

                var currentProjects = await _subs.GetProjectCountByOrgAsync(orgId);
                var currentEmployees = await _subs.GetActiveUserCountByOrgAsync(orgId);
                var currentStorageBytes = await _subs.GetTotalStorageBytesByOrgAsync(orgId);

                if (sub == null)
                {
                    return new SubscriptionUsageDto
                    {
                        OrgId = orgId,
                        Status = "NONE",
                        CurrentProjects = currentProjects,
                        CurrentEmployees = currentEmployees,
                        CurrentStorageBytes = currentStorageBytes,
                        MaxProjects = 0,
                        MaxEmployees = 0,
                        MaxStorageMB = 0
                    };
                }

                // Calculate effective status and real-time days remaining
                var effectiveStatus = sub.EffectiveStatus;
                int daysRemaining = -1;
                var today = DateTime.UtcNow.Date;
                if (effectiveStatus == AppConstants.SubscriptionStatus.Trial && sub.TrialEndsAt.HasValue)
                    daysRemaining = Math.Max(0, (int)(sub.TrialEndsAt.Value.Date - today).TotalDays);
                else if (effectiveStatus == AppConstants.SubscriptionStatus.Active && sub.EndDate.HasValue)
                    daysRemaining = Math.Max(0, (int)(sub.EndDate.Value.Date - today).TotalDays);
                else
                    daysRemaining = 0;

                var hasUsedTrial = await _subs.HasOrgEverUsedTrialAsync(orgId);

                return new SubscriptionUsageDto
                {
                    OrgId = orgId,
                    PlanId = sub.PlanId,
                    PlanName = sub.PlanName,
                    PlanDisplayName = sub.PlanDisplayName,
                    Status = effectiveStatus,
                    StartDate = sub.StartDate,
                    EndDate = sub.EndDate,
                    TrialEndsAt = sub.TrialEndsAt,
                    ScheduledDowngradePlanId = sub.ScheduledDowngradePlanId,
                    ScheduledDowngradePlanName = sub.ScheduledDowngradePlanName,
                    ScheduledDowngradePlanDisplayName = sub.ScheduledDowngradePlanDisplayName,
                    ScheduledDowngradeAt = sub.ScheduledDowngradeAt,
                    HasUsedTrial = hasUsedTrial,
                    IsTrialEligible = !hasUsedTrial,
                    MaxProjects = sub.PlanMaxProjects ?? 0,
                    MaxEmployees = sub.PlanMaxEmployees ?? 0,
                    MaxStorageMB = sub.PlanMaxStorageMB ?? 0,
                    Features = sub.PlanFeatures,
                    PriceMonthly = sub.PlanPriceMonthly ?? 0,
                    PriceYearly = sub.PlanPriceYearly ?? 0,
                    BillingCycle = "MONTHLY",
                    CurrentProjects = currentProjects,
                    CurrentEmployees = currentEmployees,
                    CurrentStorageBytes = currentStorageBytes,
                    DaysRemaining = daysRemaining
                };
            },
            CacheDurations.SubscriptionUsage,
            CacheDurations.SubscriptionUsageSliding);
    }
}
