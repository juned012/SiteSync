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
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Joined
    public string? OrgName { get; set; }
    public string? PlanName { get; set; }
    public string? PlanDisplayName { get; set; }
}
