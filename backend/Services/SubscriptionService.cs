using SiteSync.API.Common;
using SiteSync.API.DTOs.Subscriptions;
using SiteSync.API.Mappers;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Services;

public interface ISubscriptionService
{
    Task<IEnumerable<SubscriptionPlanResponseDto>> GetAllPlansAsync(bool includeInactive = false);
    Task<SubscriptionPlanResponseDto> GetPlanByIdAsync(int id);
    Task<SubscriptionPlanResponseDto> CreatePlanAsync(CreateSubscriptionPlanDto dto);
    Task UpdatePlanAsync(int id, UpdateSubscriptionPlanDto dto);
    Task<IEnumerable<SubscriptionResponseDto>> GetAllSubscriptionsAsync();
    Task<SubscriptionResponseDto> GetMySubscriptionAsync(int orgId);
    Task<int> AssignSubscriptionAsync(AssignSubscriptionDto dto);
}

public class SubscriptionService : ISubscriptionService
{
    private readonly ISubscriptionRepository _subs;
    private readonly IAuditLogRepository _audit;

    public SubscriptionService(ISubscriptionRepository subs, IAuditLogRepository audit)
    {
        _subs = subs;
        _audit = audit;
    }

    public async Task<IEnumerable<SubscriptionPlanResponseDto>> GetAllPlansAsync(bool includeInactive = false)
    {
        var plans = await _subs.GetAllPlansAsync(includeInactive);
        return plans.Select(SubscriptionMapper.ToPlanResponse);
    }

    public async Task<SubscriptionPlanResponseDto> GetPlanByIdAsync(int id)
    {
        var plan = await _subs.GetPlanByIdAsync(id) ?? throw new NotFoundException("SubscriptionPlan", id);
        return SubscriptionMapper.ToPlanResponse(plan);
    }

    public async Task<SubscriptionPlanResponseDto> CreatePlanAsync(CreateSubscriptionPlanDto dto)
    {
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
            TrialDays = dto.TrialDays
        };
        var id = await _subs.CreatePlanAsync(plan);

        await _audit.CreateAsync(new AuditLog
        {
            Action = AppConstants.AuditAction.Created,
            Entity = "SubscriptionPlans",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Created subscription plan '{dto.DisplayName}' ({dto.Name})",
                payload: dto
            )
        });

        var created = await _subs.GetPlanByIdAsync(id);
        return SubscriptionMapper.ToPlanResponse(created!);
    }

    public async Task UpdatePlanAsync(int id, UpdateSubscriptionPlanDto dto)
    {
        var plan = await _subs.GetPlanByIdAsync(id) ?? throw new NotFoundException("SubscriptionPlan", id);

        var diffs = new Dictionary<string, object>();
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "DisplayName", plan.DisplayName, dto.DisplayName);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "PriceMonthly", plan.PriceMonthly, dto.PriceMonthly);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "PriceYearly", plan.PriceYearly, dto.PriceYearly);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "MaxProjects", plan.MaxProjects, dto.MaxProjects);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "MaxEmployees", plan.MaxEmployees, dto.MaxEmployees);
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
            Action = AppConstants.AuditAction.Updated,
            Entity = "SubscriptionPlans",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Updated subscription plan '{plan.DisplayName}' (ID #{id})",
                payload: dto,
                diffs: diffs
            )
        });
    }

    public async Task<IEnumerable<SubscriptionResponseDto>> GetAllSubscriptionsAsync()
    {
        var subs = await _subs.GetAllSubscriptionsAsync();
        return subs.Select(SubscriptionMapper.ToSubscriptionResponse);
    }

    public async Task<SubscriptionResponseDto> GetMySubscriptionAsync(int orgId)
    {
        var sub = await _subs.GetByOrgIdAsync(orgId) ?? throw new NotFoundException("Subscription for organization", orgId);
        return SubscriptionMapper.ToSubscriptionResponse(sub);
    }

    public async Task<int> AssignSubscriptionAsync(AssignSubscriptionDto dto)
    {
        var existing = await _subs.GetByOrgIdAsync(dto.OrgId);
        if (existing != null && existing.Status == AppConstants.SubscriptionStatus.Active)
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

        return subId;
    }
}
