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
        AdminName = s.AdminName,
        PlanId = s.PlanId,
        PlanName = s.PlanName,
        PlanDisplayName = s.PlanDisplayName,
        PlanPriceMonthly = s.PlanPriceMonthly,
        PlanPriceYearly = s.PlanPriceYearly,
        PlanMaxProjects = s.PlanMaxProjects,
        PlanMaxEmployees = s.PlanMaxEmployees,
        PlanMaxStorageMB = s.PlanMaxStorageMB,
        PlanFeatures = s.PlanFeatures,
        Status = s.EffectiveStatus,
        StartDate = s.StartDate,
        EndDate = s.EndDate,
        TrialEndsAt = s.TrialEndsAt,
        ScheduledDowngradePlanId = s.ScheduledDowngradePlanId,
        ScheduledDowngradePlanName = s.ScheduledDowngradePlanName,
        ScheduledDowngradePlanDisplayName = s.ScheduledDowngradePlanDisplayName,
        ScheduledDowngradeAt = s.ScheduledDowngradeAt,
        CreatedAt = s.CreatedAt,
        CurrentProjects = s.CurrentProjects,
        CurrentEmployees = s.CurrentEmployees,
        BillingCycle = (s.EndDate.HasValue && (s.EndDate.Value - s.StartDate).TotalDays > 60) ? "YEARLY" : "MONTHLY"
    };

    public static BillingInvoiceDto ToBillingInvoiceResponse(BillingInvoice b) => new()
    {
        Id = b.Id,
        OrgId = b.OrgId,
        OrgName = b.OrgName,
        SubscriptionId = b.SubscriptionId,
        InvoiceNumber = b.InvoiceNumber,
        PlanId = b.PlanId,
        PlanName = b.PlanName,
        BillingCycle = b.BillingCycle,
        Amount = b.Amount,
        Currency = b.Currency,
        Status = b.Status,
        PaymentReference = b.PaymentReference,
        PaymentMethod = b.PaymentMethod,
        PeriodStart = b.PeriodStart,
        PeriodEnd = b.PeriodEnd,
        Notes = b.Notes,
        CreatedByName = b.CreatedByName,
        CreatedAt = b.CreatedAt
    };

    public static SubscriptionFeatureDto ToFeatureResponse(SubscriptionFeature f) => new()
    {
        Id = f.Id,
        Key = f.Key,
        Name = f.Name,
        Description = f.Description,
        Category = f.Category,
        IsActive = f.IsActive,
        CreatedAt = f.CreatedAt
    };
}
