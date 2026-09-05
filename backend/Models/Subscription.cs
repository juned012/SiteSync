namespace SiteSync.API.Models;

public class SubscriptionPlan
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public int MaxProjects { get; set; }
    public int MaxEmployees { get; set; }
    public int MaxStorageMB { get; set; }
    public string? Features { get; set; }
    public decimal PriceMonthly { get; set; }
    public decimal PriceYearly { get; set; }
    public string BillingCycle { get; set; } = "MONTHLY";
    public bool IsActive { get; set; } = true;
    public int TrialDays { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Computed
    public int SubscriberCount { get; set; }
}

public class Subscription
{
    public int Id { get; set; }
    public int OrgId { get; set; }
    public int PlanId { get; set; }
    public string Status { get; set; } = "ACTIVE";
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public DateTime? TrialEndsAt { get; set; }
    public int? ScheduledDowngradePlanId { get; set; }
    public DateTime? ScheduledDowngradeAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Joined
    public string? OrgName { get; set; }
    public string? AdminName { get; set; }
    public string? PlanName { get; set; }
    public string? PlanDisplayName { get; set; }
    public string? ScheduledDowngradePlanName { get; set; }
    public string? ScheduledDowngradePlanDisplayName { get; set; }
    public decimal? PlanPriceMonthly { get; set; }
    public decimal? PlanPriceYearly { get; set; }
    public int? PlanMaxProjects { get; set; }
    public int? PlanMaxEmployees { get; set; }
    public int? PlanMaxStorageMB { get; set; }
    public string? PlanFeatures { get; set; }

    // Computed usage (joined from project/user counts)
    public int CurrentProjects { get; set; }
    public int CurrentEmployees { get; set; }

    /// <summary>
    /// Evaluates the real-time lifecycle status of the subscription,
    /// dynamically identifying expiration even before the background expiration job runs.
    /// </summary>
    public string EffectiveStatus
    {
        get
        {
            if (string.Equals(Status, "SUSPENDED", StringComparison.OrdinalIgnoreCase)) return "SUSPENDED";
            if (string.Equals(Status, "CANCELLED", StringComparison.OrdinalIgnoreCase)) return "CANCELLED";
            if (string.Equals(Status, "EXPIRED", StringComparison.OrdinalIgnoreCase)) return "EXPIRED";

            if (string.Equals(Status, "TRIAL", StringComparison.OrdinalIgnoreCase))
            {
                if (TrialEndsAt.HasValue && TrialEndsAt.Value.Date < DateTime.UtcNow.Date)
                    return "EXPIRED";
                return "TRIAL";
            }

            if (string.Equals(Status, "ACTIVE", StringComparison.OrdinalIgnoreCase))
            {
                if (EndDate.HasValue && EndDate.Value < DateTime.UtcNow)
                    return "EXPIRED";
                return "ACTIVE";
            }

            return Status;
        }
    }

    public bool IsExpired => string.Equals(EffectiveStatus, "EXPIRED", StringComparison.OrdinalIgnoreCase);
}

public class BillingInvoice
{
    public int Id { get; set; }
    public int OrgId { get; set; }
    public int? SubscriptionId { get; set; }
    public string? InvoiceNumber { get; set; }
    public int PlanId { get; set; }
    public string PlanName { get; set; } = string.Empty;
    public string BillingCycle { get; set; } = "MONTHLY";
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "INR";
    public string Status { get; set; } = "PAID";
    public string? PaymentReference { get; set; }
    public string? PaymentMethod { get; set; }
    public DateTime PeriodStart { get; set; }
    public DateTime? PeriodEnd { get; set; }
    public string? Notes { get; set; }
    public int? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }

    // Joined
    public string? OrgName { get; set; }
    public string? CreatedByName { get; set; }
}

public class SubscriptionFeature
{
    public int Id { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Category { get; set; } = "operations";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

