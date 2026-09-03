using SiteSync.API.DTOs.Subscriptions;
using SiteSync.API.Models;

namespace SiteSync.API.Mappers;

public static class SubscriptionMapper
{
    public static SubscriptionPlanResponseDto ToPlanResponse(SubscriptionPlan p) => new()
    {
        Id = p.Id,
        Name = p.Name,
        DisplayName = p.DisplayName,
        MaxProjects = p.MaxProjects,
        MaxEmployees = p.MaxEmployees,
        MaxStorageMB = p.MaxStorageMB,
        Features = p.Features,
        PriceMonthly = p.PriceMonthly,
        PriceYearly = p.PriceYearly,
        BillingCycle = p.BillingCycle,
        IsActive = p.IsActive,
        TrialDays = p.TrialDays,
        SubscriberCount = p.SubscriberCount,
        CreatedAt = p.CreatedAt
    };

    public static SubscriptionResponseDto ToSubscriptionResponse(Subscription s) => new()
    {
        Id = s.Id,
        OrgId = s.OrgId,
        OrgName = s.OrgName,
        PlanId = s.PlanId,
        PlanName = s.PlanName,
        PlanDisplayName = s.PlanDisplayName,
        Status = s.Status,
        StartDate = s.StartDate,
        EndDate = s.EndDate,
        TrialEndsAt = s.TrialEndsAt,
        CreatedAt = s.CreatedAt
    };
}
