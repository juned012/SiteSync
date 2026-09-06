namespace SiteSync.API.Common.Caching;

/// <summary>
/// Policy-driven expiration durations tailored to the volatility and update frequency of each data type.
/// </summary>
public static class CacheDurations
{
    /// <summary>
    /// Subscription plans are relatively static; cached for 1 hour.
    /// Explicitly invalidated on SuperAdmin plan create, update, publish/unpublish, and deletion.
    /// </summary>
    public static readonly TimeSpan Plans = TimeSpan.FromHours(1);

    /// <summary>
    /// Platform features change rarely; cached for 1 hour.
    /// Explicitly invalidated on SuperAdmin feature create, update, and deletion.
    /// </summary>
    public static readonly TimeSpan Features = TimeSpan.FromHours(1);

    /// <summary>
    /// Active subscription details for an organization.
    /// Absolute: 15 minutes, Sliding: 5 minutes.
    /// Explicitly invalidated whenever the tenant or SuperAdmin updates, upgrades, downgrades, cancels, suspends, or reactivates the subscription.
    /// </summary>
    public static readonly TimeSpan ActiveSubscription = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan ActiveSubscriptionSliding = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Aggregated subscription usage metrics vs plan limits.
    /// Absolute: 2 minutes, Sliding: 30 seconds.
    /// Refreshed frequently to reflect resource usage; invalidated on project, user, and subscription changes.
    /// </summary>
    public static readonly TimeSpan SubscriptionUsage = TimeSpan.FromMinutes(2);
    public static readonly TimeSpan SubscriptionUsageSliding = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Organization profile details; cached for 30 minutes.
    /// Explicitly invalidated when company profile or operational status is updated.
    /// </summary>
    public static readonly TimeSpan Organization = TimeSpan.FromMinutes(30);

    /// <summary>
    /// Projects, project details, and team assignments.
    /// Absolute: 10 minutes, Sliding: 3 minutes.
    /// </summary>
    public static readonly TimeSpan Projects = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan ProjectsSliding = TimeSpan.FromMinutes(3);

    /// <summary>
    /// Workforce profiles and user rosters.
    /// Absolute: 10 minutes, Sliding: 3 minutes.
    /// </summary>
    public static readonly TimeSpan Users = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan UsersSliding = TimeSpan.FromMinutes(3);

    /// <summary>
    /// Day-to-day operational entities: Tasks, Attendance, Daily Reports, Materials, Expenses, Issues, Payments.
    /// Absolute: 5 minutes, Sliding: 2 minutes.
    /// </summary>
    public static readonly TimeSpan Operational = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan OperationalSliding = TimeSpan.FromMinutes(2);

    /// <summary>
    /// Document metadata catalog.
    /// Absolute: 10 minutes, Sliding: 3 minutes.
    /// </summary>
    public static readonly TimeSpan Documents = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan DocumentsSliding = TimeSpan.FromMinutes(3);

    /// <summary>
    /// User notifications and unread counters.
    /// Absolute: 15 seconds. Relieves aggressive frontend polling without delaying alerts.
    /// </summary>
    public static readonly TimeSpan Notifications = TimeSpan.FromSeconds(15);

    /// <summary>
    /// Broadcast announcements.
    /// Absolute: 15 minutes, Sliding: 5 minutes.
    /// </summary>
    public static readonly TimeSpan Announcements = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan AnnouncementsSliding = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Dashboard and audit analytics metrics.
    /// Absolute: 30 seconds. Absorbs rapid page navigation, multi-user loads, and high concurrency.
    /// </summary>
    public static readonly TimeSpan Dashboard = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan AuditAnalytics = TimeSpan.FromSeconds(30);
}
