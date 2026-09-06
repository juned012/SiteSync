using SiteSync.API.Common.Caching;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Services;

/// <summary>
/// Background hosted service that automatically expires overdue subscriptions.
/// Runs every 6 hours and checks:
///   - TRIAL subscriptions where TrialEndsAt has passed → marks EXPIRED
///   - ACTIVE subscriptions where EndDate has passed → marks EXPIRED
/// This ensures subscription expiration is enforced even without any client requests.
/// </summary>
public class SubscriptionExpirationService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ICacheService _cache;
    private readonly ILogger<SubscriptionExpirationService> _logger;
    private readonly TimeSpan _interval = TimeSpan.FromHours(6);

    public SubscriptionExpirationService(
        IServiceProvider serviceProvider,
        ICacheService cache,
        ILogger<SubscriptionExpirationService> logger)
    {
        _serviceProvider = serviceProvider;
        _cache = cache;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("[SubscriptionExpiry] Background service started. Checking every {Interval}h.", _interval.TotalHours);

        // Run once on startup after a short delay to avoid blocking app init
        await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessExpirations();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[SubscriptionExpiry] Error during expiration processing.");
            }

            await Task.Delay(_interval, stoppingToken);
        }
    }

    private async Task ProcessExpirations()
    {
        using var scope = _serviceProvider.CreateScope();
        var subsRepo = scope.ServiceProvider.GetRequiredService<ISubscriptionRepository>();
        var auditRepo = scope.ServiceProvider.GetRequiredService<IAuditLogRepository>();

        var expiredCount = await subsRepo.ExpireOverdueSubscriptionsAsync();

        if (expiredCount > 0)
        {
            _logger.LogInformation("[SubscriptionExpiry] Automatically expired {Count} overdue subscription(s).", expiredCount);

            // Invalidate all cached subscription data and dashboard metrics so UI and enforcement reflect the expired status immediately
            _cache.RemoveByPrefix(CacheKeys.Subscriptions.GlobalPrefix);
            _cache.RemoveByPrefix(CacheKeys.Dashboard.Prefix);

            try
            {
                await auditRepo.CreateAsync(new Models.AuditLog
                {
                    Action = Common.AppConstants.AuditAction.SubscriptionExpired,
                    Entity = "Subscriptions",
                    Details = Common.AuditPayloadBuilder.Build(
                        summary: $"Background service automatically expired {expiredCount} overdue subscription(s)",
                        payload: new { ExpiredCount = expiredCount, ProcessedAt = DateTime.UtcNow }
                    )
                });
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "[SubscriptionExpiry] Could not write audit log for expiration batch.");
            }
        }
        else
        {
            _logger.LogDebug("[SubscriptionExpiry] No overdue subscriptions found.");
        }
    }
}
