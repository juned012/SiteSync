using System.ComponentModel.DataAnnotations;
using SiteSync.API.Common.Formatters;

namespace SiteSync.API.DTOs.Subscriptions;

// ── Plan DTOs ──────────────────────────────────────────────────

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
    public bool IsActive { get; set; } = true;
}

public class UpdateSubscriptionPlanDto : CreateSubscriptionPlanDto
{
}

public class SubscriptionPlanResponseDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public int MaxProjects { get; set; }
    public int MaxEmployees { get; set; }
    public int MaxStorageMB { get; set; }
    public string StorageFormatted => StorageFormatter.FormatStorage(MaxStorageMB);
    public string? Features { get; set; }
    public decimal PriceMonthly { get; set; }
    public decimal PriceYearly { get; set; }
    public string BillingCycle { get; set; } = string.Empty;
    public string Currency { get; set; } = "INR";
    public string? RazorpayPlanIdMonthly { get; set; }
    public string? RazorpayPlanIdYearly { get; set; }
    public bool IsActive { get; set; }
    public int TrialDays { get; set; }
    public int SubscriberCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

// ── Feature DTOs ───────────────────────────────────────────────

public class SubscriptionFeatureDto
{
    public int Id { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Category { get; set; } = "operations";
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateSubscriptionFeatureDto
{
    [Required, MaxLength(50)]
    public string Key { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(255)]
    public string? Description { get; set; }

    [MaxLength(50)]
    public string Category { get; set; } = "operations";

    public bool IsActive { get; set; } = true;
}

public class UpdateSubscriptionFeatureDto
{
    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(255)]
    public string? Description { get; set; }

    [MaxLength(50)]
    public string Category { get; set; } = "operations";

    public bool IsActive { get; set; } = true;
}

// ── Subscription DTOs ──────────────────────────────────────────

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
    public string? AdminName { get; set; }
    public int PlanId { get; set; }
    public string? PlanName { get; set; }
    public string? PlanDisplayName { get; set; }
    public decimal? PlanPriceMonthly { get; set; }
    public decimal? PlanPriceYearly { get; set; }
    public int? PlanMaxProjects { get; set; }
    public int? PlanMaxEmployees { get; set; }
    public int? PlanMaxStorageMB { get; set; }
    public string? PlanMaxStorageFormatted => PlanMaxStorageMB.HasValue ? StorageFormatter.FormatStorage(PlanMaxStorageMB.Value) : null;
    public string? PlanFeatures { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public DateTime? TrialEndsAt { get; set; }
    public int? ScheduledDowngradePlanId { get; set; }
    public string? ScheduledDowngradePlanName { get; set; }
    public string? ScheduledDowngradePlanDisplayName { get; set; }
    public DateTime? ScheduledDowngradeAt { get; set; }
    public bool HasUsedTrial { get; set; }
    public bool IsTrialEligible { get; set; }
    public string BillingCycle { get; set; } = "MONTHLY";
    public string? RazorpaySubscriptionId { get; set; }
    public string? RazorpayCustomerId { get; set; }
    public DateTime? NextBillingDate { get; set; }
    public DateTime CreatedAt { get; set; }

    // Current usage (for Admin view)
    public int CurrentProjects { get; set; }
    public int CurrentEmployees { get; set; }
}

// ── Contractor Self-Service Subscription ───────────────────────

public class SubscribePlanDto
{
    [Required]
    public int PlanId { get; set; }

    public string BillingCycle { get; set; } = "MONTHLY";
    public string? PaymentMethod { get; set; } = "CARD";
    public string? PaymentReference { get; set; }
    public bool ConfirmDowngrade { get; set; } = false;
}

public class ScheduleDowngradeDto
{
    [Required]
    public int PlanId { get; set; }

    public bool ConfirmQuotaExcess { get; set; } = false;
    public string? Reason { get; set; }
}

// ── Admin Change Subscription ──────────────────────────────────

public class AdminChangeSubscriptionDto
{
    [Required]
    public int OrgId { get; set; }

    [Required]
    public int PlanId { get; set; }

    public DateTime? EndDate { get; set; }
    public string BillingCycle { get; set; } = "MONTHLY";
    public decimal? CustomAmount { get; set; }
    public string? PaymentReference { get; set; }
    public string? Notes { get; set; }
    public bool ConfirmDowngrade { get; set; } = false;
}

public class AdminSuspendDto
{
    [Required]
    public int OrgId { get; set; }

    [MaxLength(500)]
    public string? Reason { get; set; }
}

public class AdminReactivateDto
{
    [Required]
    public int OrgId { get; set; }

    public DateTime? NewEndDate { get; set; }
    public string? Notes { get; set; }
}

// ── Usage & Limits ─────────────────────────────────────────────

public class SubscriptionUsageDto
{
    public int OrgId { get; set; }
    public int PlanId { get; set; }
    public string? PlanName { get; set; }
    public string? PlanDisplayName { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public DateTime? TrialEndsAt { get; set; }

    // Plan Limits
    public int MaxProjects { get; set; }
    public int MaxEmployees { get; set; }
    public int MaxStorageMB { get; set; }
    public string? Features { get; set; }
    public decimal PriceMonthly { get; set; }
    public decimal PriceYearly { get; set; }
    public string BillingCycle { get; set; } = string.Empty;
    public int TrialDays { get; set; }

    // Current Usage
    public int CurrentProjects { get; set; }
    public int CurrentEmployees { get; set; }
    public long CurrentStorageBytes { get; set; }

    // Computed
    public int DaysRemaining { get; set; }
    public bool IsExpiringSoon => DaysRemaining >= 0 && DaysRemaining <= 14;
    public double ProjectsUsagePercent => MaxProjects > 0 ? Math.Round((double)CurrentProjects / MaxProjects * 100, 1) : 0;
    public double EmployeesUsagePercent => MaxEmployees > 0 ? Math.Round((double)CurrentEmployees / MaxEmployees * 100, 1) : 0;
    public long MaxStorageBytes => (long)MaxStorageMB * 1024 * 1024;
    public long RemainingStorageBytes => Math.Max(0, MaxStorageBytes - CurrentStorageBytes);
    public double StorageUsagePercent => MaxStorageMB > 0 ? Math.Round((double)CurrentStorageBytes / ((long)MaxStorageMB * 1024 * 1024) * 100, 2) : 0;
    public string MaxStorageFormatted => StorageFormatter.FormatStorage(MaxStorageMB);
    public string CurrentStorageFormatted => StorageFormatter.FormatBytes(CurrentStorageBytes);
    public string RemainingStorageFormatted => StorageFormatter.FormatBytes(RemainingStorageBytes);

    // Scheduled Downgrade & Trial Status
    public int? ScheduledDowngradePlanId { get; set; }
    public string? ScheduledDowngradePlanName { get; set; }
    public string? ScheduledDowngradePlanDisplayName { get; set; }
    public DateTime? ScheduledDowngradeAt { get; set; }
    public bool HasUsedTrial { get; set; }
    public bool IsTrialEligible { get; set; }
}

// ── Billing Invoice DTOs ───────────────────────────────────────

public class BillingInvoiceDto
{
    public int Id { get; set; }
    public int OrgId { get; set; }
    public string? OrgName { get; set; }
    public int? SubscriptionId { get; set; }
    public string? InvoiceNumber { get; set; }
    public int PlanId { get; set; }
    public string PlanName { get; set; } = string.Empty;
    public string BillingCycle { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "INR";
    public string Status { get; set; } = string.Empty;
    public string? PaymentReference { get; set; }
    public string? PaymentMethod { get; set; }
    public DateTime PeriodStart { get; set; }
    public DateTime? PeriodEnd { get; set; }
    public string? Notes { get; set; }
    public string? CreatedByName { get; set; }
    public DateTime CreatedAt { get; set; }
}

// ── Platform Analytics (Super Admin) ──────────────────────────

public class PlatformAnalyticsDto
{
    public int TotalOrganizations { get; set; }
    public int ActiveSubscriptions { get; set; }
    public int TrialSubscriptions { get; set; }
    public int ExpiredSubscriptions { get; set; }
    public int SuspendedSubscriptions { get; set; }
    public int CancelledSubscriptions { get; set; }
    public int UpcomingExpirations { get; set; }  // expiring in next 30 days
    public decimal EstimatedMrrInr { get; set; }  // monthly revenue estimate from active plans
    public IEnumerable<PlanDistributionDto> PlanDistribution { get; set; } = [];
}

public class PlanDistributionDto
{
    public string PlanName { get; set; } = string.Empty;
    public string PlanDisplayName { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal Revenue { get; set; }
}

// ── Super Admin Subscriber List ────────────────────────────────

public class SubscriptionDetailDto
{
    public int OrgId { get; set; }
    public string OrgName { get; set; } = string.Empty;
    public string? OrgEmail { get; set; }
    public string? OrgCity { get; set; }
    public string OrgStatus { get; set; } = string.Empty;
    public string? AdminName { get; set; }
    public string? AdminEmail { get; set; }

    public int SubscriptionId { get; set; }
    public int PlanId { get; set; }
    public string PlanName { get; set; } = string.Empty;
    public string PlanDisplayName { get; set; } = string.Empty;
    public string SubscriptionStatus { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public DateTime? TrialEndsAt { get; set; }
    public int DaysRemaining { get; set; }

    public int MaxProjects { get; set; }
    public int MaxEmployees { get; set; }
    public int CurrentProjects { get; set; }
    public int CurrentEmployees { get; set; }

    public decimal PlanPriceMonthly { get; set; }
    public string BillingCycle { get; set; } = "MONTHLY";
    public DateTime SubscriptionCreatedAt { get; set; }
}
