using SiteSync.API.Auth;
using SiteSync.API.Common;
using SiteSync.API.Common.Caching;
using SiteSync.API.Common.Formatters;
using SiteSync.API.DTOs.Subscriptions;
using SiteSync.API.Mappers;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Services;

public interface ISubscriptionService
{
    // Plan management (Super Admin)
    Task<IEnumerable<SubscriptionPlanResponseDto>> GetAllPlansAsync(bool includeInactive = false);
    Task<SubscriptionPlanResponseDto> GetPlanByIdAsync(int id);
    Task<SubscriptionPlanResponseDto> CreatePlanAsync(CreateSubscriptionPlanDto dto, ICurrentUserService actor);
    Task UpdatePlanAsync(int id, UpdateSubscriptionPlanDto dto, ICurrentUserService actor);
    Task DeletePlanAsync(int id, ICurrentUserService actor);
    Task<bool> TogglePlanPublishAsync(int id, ICurrentUserService actor);

    // Platform Feature management (Super Admin)
    Task<IEnumerable<SubscriptionFeatureDto>> GetAllFeaturesAsync(bool includeInactive = false);
    Task<SubscriptionFeatureDto> GetFeatureByIdAsync(int id);
    Task<SubscriptionFeatureDto> CreateFeatureAsync(CreateSubscriptionFeatureDto dto, ICurrentUserService actor);
    Task UpdateFeatureAsync(int id, UpdateSubscriptionFeatureDto dto, ICurrentUserService actor);
    Task DeleteFeatureAsync(int id, ICurrentUserService actor);

    // Subscription queries
    Task<IEnumerable<SubscriptionResponseDto>> GetAllSubscriptionsAsync();
    Task<SubscriptionResponseDto> GetMySubscriptionAsync(int orgId);
    Task<SubscriptionResponseDto?> GetActiveSubscriptionAsync(int orgId);

    // Admin's own subscription details
    Task<SubscriptionUsageDto> GetOrgUsageWithLimitsAsync(int orgId);
    Task<SubscriptionUsageDto> RecalculateStorageUsageAsync(int orgId, ICurrentUserService actor);
    Task<IEnumerable<BillingInvoiceDto>> GetBillingHistoryAsync(int orgId);
    Task<IEnumerable<SubscriptionResponseDto>> GetSubscriptionHistoryAsync(int orgId);
    Task<SubscriptionResponseDto> SubscribeToPlanAsync(SubscribePlanDto dto, ICurrentUserService actor);
    Task<SubscriptionResponseDto> ScheduleDowngradeAsync(ScheduleDowngradeDto dto, ICurrentUserService actor);
    Task<SubscriptionResponseDto> CancelScheduledDowngradeAsync(ICurrentUserService actor);

    // Super Admin: platform-wide operations
    Task<PlatformAnalyticsDto> GetPlatformAnalyticsAsync();
    Task<IEnumerable<SubscriptionDetailDto>> GetAllSubscriptionsWithDetailsAsync(string? search, string? statusFilter);
    Task<int> AssignSubscriptionAsync(AssignSubscriptionDto dto);
    Task AdminChangeSubscriptionAsync(AdminChangeSubscriptionDto dto, ICurrentUserService actor);
    Task AdminSuspendSubscriptionAsync(AdminSuspendDto dto, ICurrentUserService actor);
    Task AdminReactivateSubscriptionAsync(AdminReactivateDto dto, ICurrentUserService actor);
}

public class SubscriptionService : ISubscriptionService
{
    private readonly ISubscriptionRepository _subs;
    private readonly IOrganizationRepository _orgs;
    private readonly IAuditLogRepository _audit;
    private readonly ICacheService _cache;

    public SubscriptionService(
        ISubscriptionRepository subs,
        IOrganizationRepository orgs,
        IAuditLogRepository audit,
        ICacheService cache)
    {
        _subs = subs;
        _orgs = orgs;
        _audit = audit;
        _cache = cache;
    }

    // ── Plan Management ────────────────────────────────────

    public async Task<IEnumerable<SubscriptionPlanResponseDto>> GetAllPlansAsync(bool includeInactive = false)
    {
        return await _cache.GetOrCreateAsync(
            CacheKeys.Plans.All(includeInactive),
            async () =>
            {
                var plans = await _subs.GetAllPlansAsync(includeInactive);
                return plans.Select(SubscriptionMapper.ToPlanResponse).ToList();
            },
            CacheDurations.Plans);
    }

    public async Task<SubscriptionPlanResponseDto> GetPlanByIdAsync(int id)
    {
        return await _cache.GetOrCreateAsync(
            CacheKeys.Plans.ById(id),
            async () =>
            {
                var plan = await _subs.GetPlanByIdAsync(id) ?? throw new NotFoundException("SubscriptionPlan", id);
                return SubscriptionMapper.ToPlanResponse(plan);
            },
            CacheDurations.Plans);
    }

    public async Task<SubscriptionPlanResponseDto> CreatePlanAsync(CreateSubscriptionPlanDto dto, ICurrentUserService actor)
    {
        if (dto.Name.StartsWith("MICRO_TEST", StringComparison.OrdinalIgnoreCase) ||
            dto.DisplayName.Contains("Micro Test Plan", StringComparison.OrdinalIgnoreCase))
        {
            throw new BadRequestException("Creating temporary or micro test plans is prohibited in the subscription system.");
        }

        var plan = new SubscriptionPlan
        {
            Name = dto.Name,
            DisplayName = dto.DisplayName,
            MaxProjects = dto.MaxProjects,
            MaxEmployees = dto.MaxEmployees,
            MaxStorageMB = dto.MaxStorageMB,
            Features = dto.Features,
            PriceMonthly = dto.PriceMonthly,
            PriceYearly = dto.PriceYearly,
            BillingCycle = dto.BillingCycle,
            TrialDays = dto.TrialDays,
            IsActive = dto.IsActive
        };
        var id = await _subs.CreatePlanAsync(plan);

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = actor.OrgId,
            UserId = actor.UserId,
            Action = AppConstants.AuditAction.Created,
            Entity = "SubscriptionPlans",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Created subscription plan '{dto.DisplayName}' ({dto.Name})",
                payload: dto
            )
        });

        // Invalidate cached plan listings
        _cache.RemoveByPrefix(CacheKeys.Plans.Prefix);

        var created = await _subs.GetPlanByIdAsync(id);
        return SubscriptionMapper.ToPlanResponse(created!);
    }

    public async Task UpdatePlanAsync(int id, UpdateSubscriptionPlanDto dto, ICurrentUserService actor)
    {
        var plan = await _subs.GetPlanByIdAsync(id) ?? throw new NotFoundException("SubscriptionPlan", id);

        var diffs = new Dictionary<string, object>();
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "DisplayName", plan.DisplayName, dto.DisplayName);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "PriceMonthly", plan.PriceMonthly, dto.PriceMonthly);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "PriceYearly", plan.PriceYearly, dto.PriceYearly);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "MaxProjects", plan.MaxProjects, dto.MaxProjects);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "MaxEmployees", plan.MaxEmployees, dto.MaxEmployees);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "MaxStorageMB", plan.MaxStorageMB, dto.MaxStorageMB);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Features", plan.Features, dto.Features);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "IsActive", plan.IsActive, dto.IsActive);

        plan.Name = dto.Name;
        plan.DisplayName = dto.DisplayName;
        plan.MaxProjects = dto.MaxProjects;
        plan.MaxEmployees = dto.MaxEmployees;
        plan.MaxStorageMB = dto.MaxStorageMB;
        plan.Features = dto.Features;
        plan.PriceMonthly = dto.PriceMonthly;
        plan.PriceYearly = dto.PriceYearly;
        plan.BillingCycle = dto.BillingCycle;
        plan.TrialDays = dto.TrialDays;
        plan.IsActive = dto.IsActive;

        await _subs.UpdatePlanAsync(plan);

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = actor.OrgId,
            UserId = actor.UserId,
            Action = AppConstants.AuditAction.Updated,
            Entity = "SubscriptionPlans",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Updated subscription plan '{plan.DisplayName}' (ID #{id})",
                payload: dto,
                diffs: diffs
            )
        });

        // Invalidate cached plans and all active subscriptions inheriting this plan's limits/features
        _cache.RemoveByPrefix(CacheKeys.Plans.Prefix);
        _cache.RemoveByPrefix(CacheKeys.Subscriptions.GlobalPrefix);
    }

    // ── Platform Features Management ───────────────────────

    public async Task<IEnumerable<SubscriptionFeatureDto>> GetAllFeaturesAsync(bool includeInactive = false)
    {
        return await _cache.GetOrCreateAsync(
            CacheKeys.Features.All(includeInactive),
            async () =>
            {
                var features = await _subs.GetAllFeaturesAsync(includeInactive);
                return features.Select(SubscriptionMapper.ToFeatureResponse).ToList();
            },
            CacheDurations.Features);
    }

    public async Task<SubscriptionFeatureDto> GetFeatureByIdAsync(int id)
    {
        return await _cache.GetOrCreateAsync(
            CacheKeys.Features.ById(id),
            async () =>
            {
                var feature = await _subs.GetFeatureByIdAsync(id) ?? throw new NotFoundException("SubscriptionFeature", id);
                return SubscriptionMapper.ToFeatureResponse(feature);
            },
            CacheDurations.Features);
    }

    public async Task<SubscriptionFeatureDto> CreateFeatureAsync(CreateSubscriptionFeatureDto dto, ICurrentUserService actor)
    {
        var cleanKey = dto.Key.Trim().ToLowerInvariant();
        var existing = await _subs.GetFeatureByKeyAsync(cleanKey);
        if (existing != null)
            throw new ConflictException($"Feature key '{cleanKey}' already exists.");

        var feature = new SubscriptionFeature
        {
            Key = cleanKey,
            Name = dto.Name.Trim(),
            Description = dto.Description?.Trim(),
            Category = string.IsNullOrWhiteSpace(dto.Category) ? "operations" : dto.Category.Trim().ToLowerInvariant(),
            IsActive = dto.IsActive
        };

        var id = await _subs.CreateFeatureAsync(feature);

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = actor.OrgId,
            UserId = actor.UserId,
            Action = AppConstants.AuditAction.Created,
            Entity = "SubscriptionFeatures",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Registered platform feature '{dto.Name}' (key: '{cleanKey}')",
                payload: dto
            )
        });

        // Invalidate cached feature lists and plans
        _cache.RemoveByPrefix(CacheKeys.Features.Prefix);
        _cache.RemoveByPrefix(CacheKeys.Plans.Prefix);

        var created = await _subs.GetFeatureByIdAsync(id);
        return SubscriptionMapper.ToFeatureResponse(created!);
    }

    public async Task UpdateFeatureAsync(int id, UpdateSubscriptionFeatureDto dto, ICurrentUserService actor)
    {
        var feature = await _subs.GetFeatureByIdAsync(id) ?? throw new NotFoundException("SubscriptionFeature", id);

        var diffs = new Dictionary<string, object>();
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Name", feature.Name, dto.Name);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Description", feature.Description, dto.Description);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Category", feature.Category, dto.Category);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "IsActive", feature.IsActive, dto.IsActive);

        feature.Name = dto.Name.Trim();
        feature.Description = dto.Description?.Trim();
        feature.Category = string.IsNullOrWhiteSpace(dto.Category) ? "operations" : dto.Category.Trim().ToLowerInvariant();
        feature.IsActive = dto.IsActive;

        await _subs.UpdateFeatureAsync(feature);

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = actor.OrgId,
            UserId = actor.UserId,
            Action = AppConstants.AuditAction.Updated,
            Entity = "SubscriptionFeatures",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Updated platform feature '{feature.Name}' (ID #{id})",
                payload: dto,
                diffs: diffs
            )
        });

        // Invalidate cached features, plans, and tenant subscriptions
        _cache.RemoveByPrefix(CacheKeys.Features.Prefix);
        _cache.RemoveByPrefix(CacheKeys.Plans.Prefix);
        _cache.RemoveByPrefix(CacheKeys.Subscriptions.GlobalPrefix);
    }

    public async Task DeleteFeatureAsync(int id, ICurrentUserService actor)
    {
        var feature = await _subs.GetFeatureByIdAsync(id) ?? throw new NotFoundException("SubscriptionFeature", id);

        // Check if any plan currently includes this feature
        var usageCount = await _subs.CountPlansUsingFeatureKeyAsync(feature.Key);
        if (usageCount > 0)
        {
            throw new ConflictException(
                $"Cannot delete feature '{feature.Key}' because it is assigned to {usageCount} subscription plan(s). " +
                "Remove this feature from the plans first, or deactivate it instead.");
        }

        await _subs.DeleteFeatureAsync(id);

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = actor.OrgId,
            UserId = actor.UserId,
            Action = AppConstants.AuditAction.Deleted,
            Entity = "SubscriptionFeatures",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Deleted platform feature '{feature.Name}' (key: '{feature.Key}')"
            )
        });

        // Invalidate cached features, plans, and tenant subscriptions
        _cache.RemoveByPrefix(CacheKeys.Features.Prefix);
        _cache.RemoveByPrefix(CacheKeys.Plans.Prefix);
        _cache.RemoveByPrefix(CacheKeys.Subscriptions.GlobalPrefix);
    }

    public async Task DeletePlanAsync(int id, ICurrentUserService actor)
    {
        if (!actor.IsSuperAdmin)
            throw new ForbiddenException("Only Super Admin can delete subscription plans.");

        var plan = await _subs.GetPlanByIdAsync(id) 
            ?? throw new NotFoundException("SubscriptionPlan", id);

        // 1. Guard against deleting plans currently assigned to active tenant subscriptions
        var activeSubscribers = await _subs.CountSubscriptionsByPlanIdAsync(id, activeOnly: true);
        if (activeSubscribers > 0)
        {
            throw new BadRequestException(
                $"Cannot delete plan '{plan.DisplayName}' because {activeSubscribers} active tenant(s) are currently subscribed to it. Please reassign those tenants to another subscription tier before deleting this plan.");
        }

        // 2. Guard against deleting plans referenced in pending scheduled downgrades
        var scheduledCount = await _subs.CountScheduledDowngradesByPlanIdAsync(id);
        if (scheduledCount > 0)
        {
            throw new BadRequestException(
                $"Cannot delete plan '{plan.DisplayName}' because {scheduledCount} tenant(s) have a pending scheduled change to this plan.");
        }

        // 3. Check for historical subscriptions or billing invoices
        var totalSubs = await _subs.CountSubscriptionsByPlanIdAsync(id, activeOnly: false);
        var totalInvoices = await _subs.CountInvoicesByPlanIdAsync(id);

        if (totalSubs > 0 || totalInvoices > 0)
        {
            // Plan has legitimate historical records (invoices or past subscriptions).
            // It MUST NOT be destroyed from the database.
            // If it is active, archive (unpublish) it to prevent future subscriptions.
            if (plan.IsActive)
            {
                plan.IsActive = false;
                await _subs.UpdatePlanAsync(plan);

                _cache.RemoveByPrefix(CacheKeys.Plans.Prefix);
                _cache.RemoveByPrefix(CacheKeys.Subscriptions.GlobalPrefix);

                await _audit.CreateAsync(new AuditLog
                {
                    UserId = actor.UserId,
                    Action = AppConstants.AuditAction.Updated,
                    Entity = "SubscriptionPlans",
                    EntityId = id,
                    Details = AuditPayloadBuilder.Build(
                        summary: $"Super Admin archived plan '{plan.DisplayName}' (ID #{id}) instead of deleting due to historical records ({totalSubs} past subscriptions, {totalInvoices} invoices).",
                        payload: new { PlanId = id, plan.Name, plan.DisplayName, ArchivedBy = actor.UserId, TotalSubscriptions = totalSubs, TotalInvoices = totalInvoices }
                    )
                });

                throw new BadRequestException(
                    $"Plan '{plan.DisplayName}' has historical records ({totalInvoices} invoice(s), {totalSubs} past subscription(s)) and cannot be permanently deleted. It has been archived and unpublished instead.");
            }
            else
            {
                throw new BadRequestException(
                    $"Plan '{plan.DisplayName}' is archived and cannot be permanently deleted because it is preserved for past financial and subscription records ({totalInvoices} invoice(s), {totalSubs} past subscription(s)).");
            }
        }

        // 4. Safe hard-delete for genuine unused plans
        await _subs.DeletePlanAsync(id);

        await _audit.CreateAsync(new AuditLog
        {
            UserId = actor.UserId,
            Action = AppConstants.AuditAction.Deleted,
            Entity = "SubscriptionPlans",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Super Admin permanently deleted subscription plan '{plan.DisplayName}' (ID #{id}, Code: {plan.Name})",
                payload: new { PlanId = id, plan.Name, plan.DisplayName, DeletedBy = actor.UserId }
            )
        });

        // Invalidate cached plans and active subscriptions
        _cache.RemoveByPrefix(CacheKeys.Plans.Prefix);
        _cache.RemoveByPrefix(CacheKeys.Subscriptions.GlobalPrefix);
    }

    public async Task<bool> TogglePlanPublishAsync(int id, ICurrentUserService actor)
    {
        var plan = await _subs.GetPlanByIdAsync(id) ?? throw new NotFoundException("SubscriptionPlan", id);
        plan.IsActive = !plan.IsActive;
        await _subs.UpdatePlanAsync(plan);

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = actor.OrgId,
            UserId = actor.UserId,
            Action = AppConstants.AuditAction.Updated,
            Entity = "SubscriptionPlans",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Super Admin {(plan.IsActive ? "published" : "unpublished")} subscription plan '{plan.DisplayName}' (ID #{id}). Customers can {(plan.IsActive ? "now" : "no longer")} select this plan.",
                payload: new { PlanId = id, plan.Name, plan.DisplayName, IsActive = plan.IsActive }
            )
        });

        // Invalidate cached plans
        _cache.RemoveByPrefix(CacheKeys.Plans.Prefix);

        return plan.IsActive;
    }

    // ── Subscription Queries ───────────────────────────────

    public async Task<IEnumerable<SubscriptionResponseDto>> GetAllSubscriptionsAsync()
    {
        var subs = await _subs.GetAllSubscriptionsAsync();
        return subs.Select(SubscriptionMapper.ToSubscriptionResponse);
    }

    public async Task<SubscriptionResponseDto> GetMySubscriptionAsync(int orgId)
    {
        // Prefer active/trial; fall back to most recent (could be expired)
        var sub = await _subs.GetActiveByOrgIdAsync(orgId)
            ?? await _subs.GetByOrgIdAsync(orgId)
            ?? throw new NotFoundException("Subscription for organization", orgId);
        return SubscriptionMapper.ToSubscriptionResponse(sub);
    }

    public async Task<SubscriptionResponseDto?> GetActiveSubscriptionAsync(int orgId)
    {
        var sub = await _subs.GetActiveByOrgIdAsync(orgId);
        return sub != null ? SubscriptionMapper.ToSubscriptionResponse(sub) : null;
    }

    public async Task<SubscriptionUsageDto> GetOrgUsageWithLimitsAsync(int orgId)
    {
        return await _cache.GetOrCreateAsync(
            CacheKeys.Subscriptions.UsageByOrg(orgId),
            async () =>
            {
                var sub = await _subs.GetActiveByOrgIdAsync(orgId)
                    ?? await _subs.GetByOrgIdAsync(orgId);

                var currentProjects = await _subs.GetProjectCountByOrgAsync(orgId);
                var currentEmployees = await _subs.GetActiveUserCountByOrgAsync(orgId);

                if (sub == null)
                {
                    return new SubscriptionUsageDto
                    {
                        OrgId = orgId,
                        Status = "NONE",
                        CurrentProjects = currentProjects,
                        CurrentEmployees = currentEmployees,
                        MaxProjects = 0,
                        MaxEmployees = 0
                    };
                }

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
                var currentStorageBytes = await _subs.GetTotalStorageBytesByOrgAsync(orgId);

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
                    BillingCycle = (sub.EndDate.HasValue && (sub.EndDate.Value - sub.StartDate).TotalDays > 60) ? "YEARLY" : "MONTHLY",
                    CurrentProjects = currentProjects,
                    CurrentEmployees = currentEmployees,
                    CurrentStorageBytes = currentStorageBytes,
                    DaysRemaining = daysRemaining
                };
            },
            CacheDurations.SubscriptionUsage,
            CacheDurations.SubscriptionUsageSliding);
    }

    public async Task<IEnumerable<BillingInvoiceDto>> GetBillingHistoryAsync(int orgId)
    {
        var invoices = await _subs.GetBillingHistoryByOrgAsync(orgId);
        return invoices.Select(SubscriptionMapper.ToBillingInvoiceResponse);
    }

    public async Task<IEnumerable<SubscriptionResponseDto>> GetSubscriptionHistoryAsync(int orgId)
    {
        var subs = await _subs.GetSubscriptionHistoryByOrgIdAsync(orgId);
        return subs.Select(SubscriptionMapper.ToSubscriptionResponse);
    }

    public async Task<SubscriptionResponseDto> SubscribeToPlanAsync(SubscribePlanDto dto, ICurrentUserService actor)
    {
        if (actor.IsSuperAdmin)
            throw new ForbiddenException("Super Admins manage tenant subscriptions via platform management endpoints.");

        var orgId = actor.OrgId ?? throw new BadRequestException("User has no active organization context.");

        var plan = await _subs.GetPlanByIdAsync(dto.PlanId)
            ?? throw new NotFoundException("SubscriptionPlan", dto.PlanId);

        if (!plan.IsActive)
            throw new BadRequestException($"Plan '{plan.DisplayName}' is currently inactive and cannot be selected.");

        // Check if tenant is downgrading and current usage exceeds target limits
        var currentProjects = await _subs.GetProjectCountByOrgAsync(orgId);
        var currentEmployees = await _subs.GetActiveUserCountByOrgAsync(orgId);
        var currentStorageBytes = await _subs.GetTotalStorageBytesByOrgAsync(orgId);
        long planMaxStorageBytes = (long)plan.MaxStorageMB * 1024 * 1024;

        bool isExcessUsage = (plan.MaxProjects > 0 && currentProjects > plan.MaxProjects) ||
                             (plan.MaxEmployees > 0 && currentEmployees > plan.MaxEmployees) ||
                             (plan.MaxStorageMB > 0 && currentStorageBytes > planMaxStorageBytes);

        if (isExcessUsage && !dto.ConfirmDowngrade)
        {
            throw new BadRequestException(
                $"Target plan limits ({plan.MaxProjects} projects, {plan.MaxEmployees} workforce seats, {StorageFormatter.FormatStorage(plan.MaxStorageMB)} storage) " +
                $"are lower than your company's current usage ({currentProjects} projects, {currentEmployees} workforce seats, {StorageFormatter.FormatBytes(currentStorageBytes)} storage). " +
                $"All existing projects, workers, and documents will remain safe in read-only mode, but adding new resources/uploads will be locked until usage aligns. Please confirm downgrade to proceed.");
        }

        var existing = await _subs.GetActiveByOrgIdAsync(orgId);
        string? previousPlanName = existing?.PlanDisplayName;

        var isFreeTrial = plan.Name.Equals(AppConstants.PlanNames.FreeTrial, StringComparison.OrdinalIgnoreCase) || (plan.PriceMonthly == 0 && plan.PriceYearly == 0);
        if (isFreeTrial)
        {
            var hasUsedTrial = await _subs.HasOrgEverUsedTrialAsync(orgId);
            if (hasUsedTrial)
            {
                throw new BadRequestException("Your organization has already used its one-time Free Trial. Please select an eligible paid plan to continue.");
            }
        }
        var subStatus = isFreeTrial ? AppConstants.SubscriptionStatus.Trial : AppConstants.SubscriptionStatus.Active;

        // Calculate period end
        DateTime? periodEnd;
        DateTime? trialEndsAt = null;

        var billingCycle = dto.BillingCycle?.ToUpper() == "YEARLY" ? "YEARLY" : "MONTHLY";

        if (isFreeTrial)
        {
            var trialDays = plan.TrialDays > 0 ? plan.TrialDays : 14;
            periodEnd = DateTime.UtcNow.AddDays(trialDays).Date;
            trialEndsAt = periodEnd;
        }
        else
        {
            periodEnd = billingCycle == "YEARLY"
                ? DateTime.UtcNow.AddYears(1).Date
                : DateTime.UtcNow.AddMonths(1).Date;
        }

        // Create new subscription (repository will cancel any previous active/trial in atomic transaction)
        var newSub = new Subscription
        {
            OrgId = orgId,
            PlanId = dto.PlanId,
            Status = subStatus,
            StartDate = DateTime.UtcNow.Date,
            EndDate = periodEnd,
            TrialEndsAt = trialEndsAt
        };
        var subId = await _subs.CreateSubscriptionAsync(newSub);

        // Ensure organization status is ACTIVE
        await _orgs.UpdateStatusAsync(orgId, AppConstants.OrgStatus.Active);

        // Record billing invoice
        var invoiceAmount = isFreeTrial ? 0 : (billingCycle == "YEARLY" ? plan.PriceYearly : plan.PriceMonthly);
        var invoiceNumber = $"INV-{DateTime.UtcNow:yyyyMM}-{orgId:D3}-{subId:D3}";

        await _subs.CreateBillingInvoiceAsync(new BillingInvoice
        {
            OrgId = orgId,
            SubscriptionId = subId,
            InvoiceNumber = invoiceNumber,
            PlanId = dto.PlanId,
            PlanName = plan.DisplayName,
            BillingCycle = billingCycle,
            Amount = invoiceAmount,
            Currency = "INR",
            Status = AppConstants.BillingStatus.Paid,
            PaymentReference = dto.PaymentReference ?? $"PAY-{DateTime.UtcNow:yyyyMMddHHmmss}-{new Random().Next(100, 999)}",
            PaymentMethod = dto.PaymentMethod ?? (isFreeTrial ? "FREE_ALLOCATION" : "ONLINE_CHECKOUT"),
            PeriodStart = DateTime.UtcNow.Date,
            PeriodEnd = periodEnd,
            Notes = $"Self-service subscription by Company Owner ({actor.Username})",
            CreatedBy = actor.UserId
        });

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = orgId,
            UserId = actor.UserId,
            Action = AppConstants.AuditAction.PlanChanged,
            Entity = "Subscriptions",
            EntityId = subId,
            Details = AuditPayloadBuilder.Build(
                summary: $"Company Owner subscribed company to '{plan.DisplayName}' ({billingCycle})",
                payload: new
                {
                    OrgId = orgId,
                    PreviousPlan = previousPlanName,
                    NewPlan = plan.DisplayName,
                    BillingCycle = billingCycle,
                    Amount = invoiceAmount,
                    InvoiceNumber = invoiceNumber,
                    dto.PaymentMethod,
                    dto.PaymentReference
                }
            )
        });

        // Invalidate cached subscription, usage, and dashboard for this organization
        _cache.RemoveByPrefix(CacheKeys.Subscriptions.OrgPrefix(orgId));
        _cache.Remove(CacheKeys.Dashboard.Admin(orgId));

        var updatedSub = await _subs.GetActiveByOrgIdAsync(orgId)
            ?? await _subs.GetByOrgIdAsync(orgId);

        var resp = SubscriptionMapper.ToSubscriptionResponse(updatedSub!);
        resp.BillingCycle = billingCycle;
        resp.CurrentProjects = currentProjects;
        resp.CurrentEmployees = currentEmployees;
        resp.HasUsedTrial = await _subs.HasOrgEverUsedTrialAsync(orgId);
        resp.IsTrialEligible = !resp.HasUsedTrial;
        return resp;
    }

    public async Task<SubscriptionResponseDto> ScheduleDowngradeAsync(ScheduleDowngradeDto dto, ICurrentUserService actor)
    {
        if (actor.IsSuperAdmin)
            throw new ForbiddenException("Super Admins manage tenant subscriptions via platform management endpoints.");

        var orgId = actor.OrgId ?? throw new BadRequestException("User has no active organization context.");

        var activeSub = await _subs.GetActiveByOrgIdAsync(orgId)
            ?? throw new BadRequestException("Your company does not currently have an active subscription to downgrade.");

        if (activeSub.Status != AppConstants.SubscriptionStatus.Active || !activeSub.EndDate.HasValue)
        {
            throw new BadRequestException("Only an active paid subscription can be scheduled for downgrade. Free trials or expired subscriptions cannot be scheduled.");
        }

        if (activeSub.EndDate.Value <= DateTime.UtcNow.Date)
        {
            throw new BadRequestException("Your current subscription has already reached its end date. Please subscribe to your chosen plan.");
        }

        var targetPlan = await _subs.GetPlanByIdAsync(dto.PlanId)
            ?? throw new NotFoundException("SubscriptionPlan", dto.PlanId);

        if (!targetPlan.IsActive)
            throw new BadRequestException($"Plan '{targetPlan.DisplayName}' is currently inactive and cannot be selected.");

        var isFreeTrial = targetPlan.Name.Equals(AppConstants.PlanNames.FreeTrial, StringComparison.OrdinalIgnoreCase) || (targetPlan.PriceMonthly == 0 && targetPlan.PriceYearly == 0);
        if (isFreeTrial)
        {
            throw new BadRequestException("Cannot downgrade to the Free Trial tier. Free Trial is a one-time evaluation sandbox.");
        }

        if (targetPlan.Id == activeSub.PlanId)
        {
            throw new BadRequestException("Target plan is already your company's active plan.");
        }

        var currentProjects = await _subs.GetProjectCountByOrgAsync(orgId);
        var currentEmployees = await _subs.GetActiveUserCountByOrgAsync(orgId);
        var currentStorageBytes = await _subs.GetTotalStorageBytesByOrgAsync(orgId);
        long planMaxStorageBytes = (long)targetPlan.MaxStorageMB * 1024 * 1024;

        bool isExcessUsage = (targetPlan.MaxProjects > 0 && currentProjects > targetPlan.MaxProjects) ||
                             (targetPlan.MaxEmployees > 0 && currentEmployees > targetPlan.MaxEmployees) ||
                             (targetPlan.MaxStorageMB > 0 && currentStorageBytes > planMaxStorageBytes);

        if (isExcessUsage && !dto.ConfirmQuotaExcess)
        {
            throw new BadRequestException(
                $"Target plan limits ({targetPlan.MaxProjects} projects, {targetPlan.MaxEmployees} workforce seats, {StorageFormatter.FormatStorage(targetPlan.MaxStorageMB)} storage) " +
                $"are lower than your company's current usage ({currentProjects} projects, {currentEmployees} workforce seats, {StorageFormatter.FormatBytes(currentStorageBytes)} storage). " +
                $"All existing data will remain safe in read-only mode, but adding new resources/uploads will be locked until usage aligns. Please confirm to schedule downgrade.");
        }

        await _subs.ScheduleDowngradeAsync(activeSub.Id, targetPlan.Id, activeSub.EndDate.Value);

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = orgId,
            UserId = actor.UserId,
            Action = AppConstants.AuditAction.PlanChanged,
            Entity = "Subscriptions",
            EntityId = activeSub.Id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Company Owner scheduled subscription downgrade to '{targetPlan.DisplayName}' effective on {activeSub.EndDate:yyyy-MM-dd}",
                payload: new
                {
                    OrgId = orgId,
                    CurrentPlan = activeSub.PlanDisplayName,
                    TargetPlan = targetPlan.DisplayName,
                    EffectiveDate = activeSub.EndDate,
                    dto.Reason
                }
            )
        });

        // Invalidate cached subscription & usage for this organization
        _cache.RemoveByPrefix(CacheKeys.Subscriptions.OrgPrefix(orgId));

        var updated = await _subs.GetActiveByOrgIdAsync(orgId);
        var resp = SubscriptionMapper.ToSubscriptionResponse(updated!);
        resp.CurrentProjects = currentProjects;
        resp.CurrentEmployees = currentEmployees;
        resp.HasUsedTrial = true;
        resp.IsTrialEligible = false;
        return resp;
    }

    public async Task<SubscriptionResponseDto> CancelScheduledDowngradeAsync(ICurrentUserService actor)
    {
        if (actor.IsSuperAdmin)
            throw new ForbiddenException("Super Admins manage tenant subscriptions via platform management endpoints.");

        var orgId = actor.OrgId ?? throw new BadRequestException("User has no active organization context.");

        var activeSub = await _subs.GetActiveByOrgIdAsync(orgId)
            ?? throw new BadRequestException("No active subscription found.");

        if (!activeSub.ScheduledDowngradePlanId.HasValue)
        {
            throw new BadRequestException("No scheduled downgrade is currently pending for this subscription.");
        }

        var cancelledPlanName = activeSub.ScheduledDowngradePlanDisplayName ?? "Unknown";
        await _subs.CancelScheduledDowngradeAsync(activeSub.Id);

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = orgId,
            UserId = actor.UserId,
            Action = AppConstants.AuditAction.Updated,
            Entity = "Subscriptions",
            EntityId = activeSub.Id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Company Owner cancelled scheduled downgrade to '{cancelledPlanName}'. Retaining '{activeSub.PlanDisplayName}'.",
                payload: new { OrgId = orgId, SubscriptionId = activeSub.Id }
            )
        });

        // Invalidate cached subscription & usage for this organization
        _cache.RemoveByPrefix(CacheKeys.Subscriptions.OrgPrefix(orgId));

        var updated = await _subs.GetActiveByOrgIdAsync(orgId);
        var resp = SubscriptionMapper.ToSubscriptionResponse(updated!);
        resp.HasUsedTrial = await _subs.HasOrgEverUsedTrialAsync(orgId);
        resp.IsTrialEligible = !resp.HasUsedTrial;
        return resp;
    }

    // ── Super Admin Platform Operations ────────────────────

    public async Task<PlatformAnalyticsDto> GetPlatformAnalyticsAsync()
    {
        return await _subs.GetPlatformAnalyticsAsync();
    }

    public async Task<IEnumerable<SubscriptionDetailDto>> GetAllSubscriptionsWithDetailsAsync(string? search, string? statusFilter)
    {
        return await _subs.GetAllSubscriptionsWithDetailsAsync(search, statusFilter);
    }

    public async Task<int> AssignSubscriptionAsync(AssignSubscriptionDto dto)
    {
        // Cancel any existing active/trial subscription
        var existing = await _subs.GetActiveByOrgIdAsync(dto.OrgId);
        if (existing != null)
        {
            await _subs.UpdateSubscriptionStatusAsync(existing.Id, AppConstants.SubscriptionStatus.Cancelled);
        }

        var subId = await _subs.CreateSubscriptionAsync(new Subscription
        {
            OrgId = dto.OrgId,
            PlanId = dto.PlanId,
            Status = AppConstants.SubscriptionStatus.Active,
            StartDate = DateTime.UtcNow,
            EndDate = dto.EndDate
        });

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = dto.OrgId,
            Action = AppConstants.AuditAction.PlanChanged,
            Entity = "Subscriptions",
            EntityId = subId,
            Details = AuditPayloadBuilder.Build(
                summary: $"Assigned subscription plan #{dto.PlanId} to organization #{dto.OrgId}",
                payload: dto
            )
        });

        // Invalidate cached subscription & usage for this organization and its admin dashboard
        _cache.RemoveByPrefix(CacheKeys.Subscriptions.OrgPrefix(dto.OrgId));
        _cache.Remove(CacheKeys.Dashboard.Admin(dto.OrgId));

        return subId;
    }

    public async Task AdminChangeSubscriptionAsync(AdminChangeSubscriptionDto dto, ICurrentUserService actor)
    {
        if (!actor.IsSuperAdmin)
            throw new ForbiddenException("Only Super Admin can change organization subscriptions.");

        var plan = await _subs.GetPlanByIdAsync(dto.PlanId)
            ?? throw new NotFoundException("SubscriptionPlan", dto.PlanId);

        // Downgrade safety check: verify current usage against new plan limits
        var currentProjects = await _subs.GetProjectCountByOrgAsync(dto.OrgId);
        var currentEmployees = await _subs.GetActiveUserCountByOrgAsync(dto.OrgId);
        var currentStorageBytes = await _subs.GetTotalStorageBytesByOrgAsync(dto.OrgId);
        long planMaxStorageBytes = (long)plan.MaxStorageMB * 1024 * 1024;

        bool isExcessUsage = (plan.MaxProjects > 0 && currentProjects > plan.MaxProjects) ||
                             (plan.MaxEmployees > 0 && currentEmployees > plan.MaxEmployees) ||
                             (plan.MaxStorageMB > 0 && currentStorageBytes > planMaxStorageBytes);

        if (isExcessUsage && !dto.ConfirmDowngrade)
        {
            throw new BadRequestException(
                $"Target plan limits ({plan.MaxProjects} projects, {plan.MaxEmployees} workforce seats, {StorageFormatter.FormatStorage(plan.MaxStorageMB)} storage) " +
                $"are lower than organization's current usage ({currentProjects} projects, {currentEmployees} workforce seats, {StorageFormatter.FormatBytes(currentStorageBytes)} storage). " +
                $"All existing data will be preserved, but adding new resources/uploads will be locked. Set confirmDowngrade to true to apply.");
        }

        var existing = await _subs.GetActiveByOrgIdAsync(dto.OrgId);
        string? previousPlanName = existing?.PlanDisplayName;

        // Create new subscription (repository will cancel any previous active/trial in atomic transaction)
        var newSub = new Subscription
        {
            OrgId = dto.OrgId,
            PlanId = dto.PlanId,
            Status = AppConstants.SubscriptionStatus.Active,
            StartDate = DateTime.UtcNow.Date,
            EndDate = dto.EndDate
        };
        var subId = await _subs.CreateSubscriptionAsync(newSub);

        // Synchronize organization status to ACTIVE
        await _orgs.UpdateStatusAsync(dto.OrgId, AppConstants.OrgStatus.Active);

        // Record billing invoice
        var periodEnd = dto.EndDate;
        if (periodEnd == null)
        {
            periodEnd = dto.BillingCycle == "YEARLY"
                ? DateTime.UtcNow.AddYears(1).Date
                : DateTime.UtcNow.AddMonths(1).Date;
        }

        var invoiceAmount = dto.CustomAmount ?? (dto.BillingCycle == "YEARLY" ? plan.PriceYearly : plan.PriceMonthly);
        var invoiceNumber = $"INV-{DateTime.UtcNow:yyyyMM}-{dto.OrgId:D3}-{subId:D3}";

        if (invoiceAmount > 0)
        {
            await _subs.CreateBillingInvoiceAsync(new BillingInvoice
            {
                OrgId = dto.OrgId,
                SubscriptionId = subId,
                InvoiceNumber = invoiceNumber,
                PlanId = dto.PlanId,
                PlanName = plan.DisplayName,
                BillingCycle = dto.BillingCycle,
                Amount = invoiceAmount,
                Currency = "INR",
                Status = AppConstants.BillingStatus.Paid,
                PaymentReference = dto.PaymentReference,
                PaymentMethod = "MANUAL_SUPERADMIN",
                PeriodStart = DateTime.UtcNow.Date,
                PeriodEnd = periodEnd,
                Notes = dto.Notes,
                CreatedBy = actor.UserId
            });
        }

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = dto.OrgId,
            UserId = actor.UserId,
            Action = AppConstants.AuditAction.PlanChanged,
            Entity = "Subscriptions",
            EntityId = subId,
            Details = AuditPayloadBuilder.Build(
                summary: $"Super Admin changed subscription for Org #{dto.OrgId}: '{previousPlanName}' → '{plan.DisplayName}'",
                payload: new
                {
                    dto.OrgId,
                    PreviousPlan = previousPlanName,
                    NewPlan = plan.DisplayName,
                    dto.EndDate,
                    dto.BillingCycle,
                    Amount = invoiceAmount,
                    InvoiceNumber = invoiceNumber,
                    dto.PaymentReference,
                    dto.Notes,
                    ChangedBy = actor.UserId
                }
            )
        });

        // Invalidate cached subscription, organization, and admin dashboard
        _cache.RemoveByPrefix(CacheKeys.Subscriptions.OrgPrefix(dto.OrgId));
        _cache.Remove(CacheKeys.Organizations.ById(dto.OrgId));
        _cache.Remove(CacheKeys.Dashboard.Admin(dto.OrgId));
    }

    public async Task AdminSuspendSubscriptionAsync(AdminSuspendDto dto, ICurrentUserService actor)
    {
        if (!actor.IsSuperAdmin)
            throw new ForbiddenException("Only Super Admin can suspend organization subscriptions.");

        var existing = await _subs.GetActiveByOrgIdAsync(dto.OrgId)
            ?? await _subs.GetByOrgIdAsync(dto.OrgId)
            ?? throw new NotFoundException("Active subscription for organization", dto.OrgId);

        await _subs.UpdateSubscriptionStatusAsync(existing.Id, AppConstants.SubscriptionStatus.Suspended);
        await _orgs.UpdateStatusAsync(dto.OrgId, AppConstants.OrgStatus.Suspended);

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = dto.OrgId,
            UserId = actor.UserId,
            Action = AppConstants.AuditAction.SubscriptionSuspended,
            Entity = "Subscriptions",
            EntityId = existing.Id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Super Admin suspended subscription and organization #{dto.OrgId}",
                payload: new { dto.OrgId, dto.Reason, SuspendedBy = actor.UserId }
            )
        });

        // Invalidate cached subscription, organization, and admin dashboard
        _cache.RemoveByPrefix(CacheKeys.Subscriptions.OrgPrefix(dto.OrgId));
        _cache.Remove(CacheKeys.Organizations.ById(dto.OrgId));
        _cache.Remove(CacheKeys.Dashboard.Admin(dto.OrgId));
    }

    public async Task AdminReactivateSubscriptionAsync(AdminReactivateDto dto, ICurrentUserService actor)
    {
        if (!actor.IsSuperAdmin)
            throw new ForbiddenException("Only Super Admin can reactivate organization subscriptions.");

        var existing = await _subs.GetByOrgIdAsync(dto.OrgId)
            ?? throw new NotFoundException("Subscription for organization", dto.OrgId);

        if (existing.EffectiveStatus == AppConstants.SubscriptionStatus.Active
            || existing.EffectiveStatus == AppConstants.SubscriptionStatus.Trial)
            throw new BadRequestException("Subscription is already active.");

        // Enforce valid future end date
        var effectiveEndDate = dto.NewEndDate ?? (existing.EndDate.HasValue && existing.EndDate.Value > DateTime.UtcNow.Date
            ? existing.EndDate
            : DateTime.UtcNow.AddMonths(1).Date);

        var plan = await _subs.GetPlanByIdAsync(existing.PlanId);
        await _subs.UpdateSubscriptionStatusAsync(existing.Id, AppConstants.SubscriptionStatus.Cancelled);

        var newSubId = await _subs.CreateSubscriptionAsync(new Subscription
        {
            OrgId = dto.OrgId,
            PlanId = existing.PlanId,
            Status = AppConstants.SubscriptionStatus.Active,
            StartDate = DateTime.UtcNow.Date,
            EndDate = effectiveEndDate
        });

        // Synchronize organization status to ACTIVE
        await _orgs.UpdateStatusAsync(dto.OrgId, AppConstants.OrgStatus.Active);

        var invoiceNumber = $"INV-{DateTime.UtcNow:yyyyMM}-{dto.OrgId:D3}-{newSubId:D3}";
        if (plan != null)
        {
            await _subs.CreateBillingInvoiceAsync(new BillingInvoice
            {
                OrgId = dto.OrgId,
                SubscriptionId = newSubId,
                InvoiceNumber = invoiceNumber,
                PlanId = existing.PlanId,
                PlanName = plan.DisplayName,
                BillingCycle = "MONTHLY",
                Amount = 0,
                Currency = "INR",
                Status = AppConstants.BillingStatus.Waived,
                PeriodStart = DateTime.UtcNow.Date,
                PeriodEnd = effectiveEndDate,
                Notes = dto.Notes ?? "Reactivated by Super Admin",
                CreatedBy = actor.UserId
            });
        }

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = dto.OrgId,
            UserId = actor.UserId,
            Action = AppConstants.AuditAction.SubscriptionActivated,
            Entity = "Subscriptions",
            EntityId = newSubId,
            Details = AuditPayloadBuilder.Build(
                summary: $"Super Admin reactivated subscription for Org #{dto.OrgId} until {effectiveEndDate:yyyy-MM-dd}",
                payload: new { dto.OrgId, NewEndDate = effectiveEndDate, dto.Notes, ReactivatedBy = actor.UserId }
            )
        });

        // Invalidate cached subscription, organization, and admin dashboard
        _cache.RemoveByPrefix(CacheKeys.Subscriptions.OrgPrefix(dto.OrgId));
        _cache.Remove(CacheKeys.Organizations.ById(dto.OrgId));
        _cache.Remove(CacheKeys.Dashboard.Admin(dto.OrgId));
    }

    public async Task<SubscriptionUsageDto> RecalculateStorageUsageAsync(int orgId, ICurrentUserService actor)
    {
        if (!actor.IsSuperAdmin && (actor.OrgId == null || actor.OrgId.Value != orgId))
            throw new ForbiddenException("Cannot recalculate storage quota for another organization.");

        // 1. Purge expired storage reservations
        await _subs.PurgeExpiredReservationsAsync(orgId);

        // 2. Invalidate cached subscription usage & dashboard metrics
        _cache.Remove(CacheKeys.Subscriptions.UsageByOrg(orgId));
        _cache.Remove(CacheKeys.Dashboard.Admin(orgId));

        // 3. Return fresh recalculation from database source of truth
        return await GetOrgUsageWithLimitsAsync(orgId);
    }
}
