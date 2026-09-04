namespace SiteSync.API.Common;

/// <summary>
/// Custom application exceptions for consistent error handling.
/// </summary>
public class NotFoundException : Exception
{
    public NotFoundException(string entity, object id)
        : base($"{entity} with ID '{id}' was not found.") { }
}

public class ForbiddenException : Exception
{
    public ForbiddenException(string message = "You do not have permission to perform this action.")
        : base(message) { }
}

public class ConflictException : Exception
{
    public ConflictException(string message)
        : base(message) { }
}

public class BadRequestException : Exception
{
    public BadRequestException(string message)
        : base(message) { }
}

public class UnauthorizedException : Exception
{
    public UnauthorizedException(string message = "Authentication is required.")
        : base(message) { }
}

/// <summary>
/// Thrown when an organization has reached its subscription plan quota limit.
/// Results in HTTP 402 Payment Required.
/// </summary>
public class QuotaExceededException : Exception
{
    public string QuotaType { get; }
    public int CurrentUsage { get; }
    public int MaxAllowed { get; }

    public QuotaExceededException(string quotaType, int currentUsage, int maxAllowed, string? customMessage = null)
        : base(customMessage ?? $"Subscription quota exceeded for '{quotaType}'. Current: {currentUsage}, Maximum: {maxAllowed}. Please upgrade your plan.")
    {
        QuotaType = quotaType;
        CurrentUsage = currentUsage;
        MaxAllowed = maxAllowed;
    }
}

/// <summary>
/// Thrown when an organization tries to access a feature not included in its plan tier.
/// Results in HTTP 402 Payment Required.
/// </summary>
public class FeatureNotIncludedException : Exception
{
    public string FeatureKey { get; }
    public string PlanName { get; }

    public FeatureNotIncludedException(string featureKey, string planName)
        : base($"The '{featureKey}' feature is not included in your organization's {planName} plan. Upgrade your subscription to access this feature.")
    {
        FeatureKey = featureKey;
        PlanName = planName;
    }
}

/// <summary>
/// Thrown when an organization's subscription is expired, suspended, cancelled, or missing.
/// Results in HTTP 402 Payment Required.
/// </summary>
public class SubscriptionInactiveException : Exception
{
    public int OrgId { get; }
    public string Status { get; }

    public SubscriptionInactiveException(int orgId, string status, string? message = null)
        : base(message ?? (status == "SUSPENDED"
            ? "Your company's subscription is suspended. Operational resource creation is locked. Please contact support."
            : status == "EXPIRED"
                ? "Your company's subscription has expired. Please renew your plan to continue creating resources."
                : "Your organization does not have an active subscription. Please subscribe to a plan."))
    {
        OrgId = orgId;
        Status = status;
    }
}

