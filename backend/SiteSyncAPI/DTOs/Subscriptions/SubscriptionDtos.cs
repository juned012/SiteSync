using System.ComponentModel.DataAnnotations;

namespace SiteSync.API.DTOs.Subscriptions;

public class CreateSubscriptionPlanDto
{
    [Required, MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string DisplayName { get; set; } = string.Empty;

    public int MaxProjects { get; set; } = 5;
    public int MaxEmployees { get; set; } = 20;
    public int MaxStorageMB { get; set; } = 500;
    public string? Features { get; set; }

    [Range(0, double.MaxValue)]
    public decimal PriceMonthly { get; set; }

    [Range(0, double.MaxValue)]
    public decimal PriceYearly { get; set; }

    public string BillingCycle { get; set; } = "MONTHLY";
    public int TrialDays { get; set; }
}

public class UpdateSubscriptionPlanDto : CreateSubscriptionPlanDto
{
    public bool IsActive { get; set; } = true;
}

public class SubscriptionPlanResponseDto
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
    public string BillingCycle { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public int TrialDays { get; set; }
    public int SubscriberCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AssignSubscriptionDto
{
    [Required]
    public int OrgId { get; set; }

    [Required]
    public int PlanId { get; set; }

    public DateTime? EndDate { get; set; }
}

public class SubscriptionResponseDto
{
    public int Id { get; set; }
    public int OrgId { get; set; }
    public string? OrgName { get; set; }
    public int PlanId { get; set; }
    public string? PlanName { get; set; }
    public string? PlanDisplayName { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public DateTime? TrialEndsAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
