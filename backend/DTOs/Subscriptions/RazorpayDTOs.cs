using System.ComponentModel.DataAnnotations;

namespace SiteSync.API.DTOs.Subscriptions;

public class CreateCheckoutSessionDto
{
    [Required]
    public int PlanId { get; set; }

    public string BillingCycle { get; set; } = "MONTHLY"; // MONTHLY or YEARLY

    public bool ConfirmDowngrade { get; set; } = false;
}

public class RazorpayPrefillDto
{
    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? Contact { get; set; }
}

public class CheckoutSessionResponseDto
{
    public string KeyId { get; set; } = string.Empty;
    public string? SubscriptionId { get; set; } // Razorpay sub_... (for recurring billing)
    public string? OrderId { get; set; }        // Razorpay order_... (for one-time/custom orders)
    public int PlanId { get; set; }
    public string PlanName { get; set; } = string.Empty;
    public string PlanDisplayName { get; set; } = string.Empty;
    public decimal Amount { get; set; }         // In standard currency unit (e.g. INR 999.00)
    public long AmountSubunits { get; set; }    // In subunits (paise e.g. 99900)
    public string Currency { get; set; } = "INR";
    public string BillingCycle { get; set; } = "MONTHLY";
    public string CompanyName { get; set; } = string.Empty;
    public RazorpayPrefillDto Prefill { get; set; } = new();
    public Dictionary<string, string> Notes { get; set; } = new();
    public bool IsFreeTrial { get; set; } = false;
}

public class VerifyPaymentDto
{
    [Required]
    public string RazorpayPaymentId { get; set; } = string.Empty;

    public string? RazorpaySubscriptionId { get; set; }

    public string? RazorpayOrderId { get; set; }

    [Required]
    public string RazorpaySignature { get; set; } = string.Empty;

    [Required]
    public int PlanId { get; set; }

    public string BillingCycle { get; set; } = "MONTHLY";
}

public class SubscriptionPaymentResponseDto
{
    public int Id { get; set; }
    public int OrgId { get; set; }
    public string? OrgName { get; set; }
    public int? SubscriptionId { get; set; }
    public int PlanId { get; set; }
    public string? PlanName { get; set; }
    public string? PlanDisplayName { get; set; }
    public string BillingCycle { get; set; } = "MONTHLY";
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "INR";
    public string Status { get; set; } = "PENDING";
    public string? RazorpayOrderId { get; set; }
    public string? RazorpayPaymentId { get; set; }
    public string? RazorpaySubscriptionId { get; set; }
    public string? PaymentMethod { get; set; }
    public string? FailureReason { get; set; }
    public DateTime? PaidAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class SyncPlanRazorpayDto
{
    public int PlanId { get; set; }
    public string PlanName { get; set; } = string.Empty;
    public string? RazorpayPlanIdMonthly { get; set; }
    public string? RazorpayPlanIdYearly { get; set; }
    public string Message { get; set; } = string.Empty;
}
