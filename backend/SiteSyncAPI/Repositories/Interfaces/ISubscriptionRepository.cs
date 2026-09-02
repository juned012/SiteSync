using SiteSync.API.DTOs.Subscriptions;
using SiteSync.API.Models;

namespace SiteSync.API.Repositories.Interfaces;

public interface ISubscriptionRepository
{
    // Plans
    Task<SubscriptionPlan?> GetPlanByIdAsync(int id);
    Task<IEnumerable<SubscriptionPlan>> GetAllPlansAsync(bool includeInactive = false);
    Task<int> CreatePlanAsync(SubscriptionPlan plan);
    Task<bool> UpdatePlanAsync(SubscriptionPlan plan);

    // Subscriptions
    Task<Subscription?> GetByOrgIdAsync(int orgId);
    Task<IEnumerable<Subscription>> GetAllSubscriptionsAsync();
    Task<int> CreateSubscriptionAsync(Subscription subscription);
    Task<bool> UpdateSubscriptionStatusAsync(int id, string status);
}
