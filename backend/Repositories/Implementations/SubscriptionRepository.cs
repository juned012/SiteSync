using Dapper;
using SiteSync.API.Data;
using SiteSync.API.DTOs.Subscriptions;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Repositories.Implementations;

public class SubscriptionRepository : ISubscriptionRepository
{
    private readonly IDbConnectionFactory _db;
    public SubscriptionRepository(IDbConnectionFactory db) => _db = db;

    // ── Plans ──────────────────────────────────────────────
    public async Task<SubscriptionPlan?> GetPlanByIdAsync(int id)
    {
        using var conn = _db.Create();
        return await conn.QueryFirstOrDefaultAsync<SubscriptionPlan>(@"
            SELECT sp.*, (SELECT COUNT(*) FROM Subscriptions WHERE PlanId = sp.Id) AS SubscriberCount
            FROM SubscriptionPlans sp WHERE sp.Id = @Id", new { Id = id });
    }

    public async Task<IEnumerable<SubscriptionPlan>> GetAllPlansAsync(bool includeInactive = false)
    {
        using var conn = _db.Create();
        var sql = @"SELECT sp.*, (SELECT COUNT(*) FROM Subscriptions WHERE PlanId = sp.Id) AS SubscriberCount
                    FROM SubscriptionPlans sp";
        if (!includeInactive) sql += " WHERE sp.IsActive = TRUE";
        sql += " ORDER BY sp.PriceMonthly";
        return await conn.QueryAsync<SubscriptionPlan>(sql);
    }

    public async Task<int> CreatePlanAsync(SubscriptionPlan plan)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO SubscriptionPlans (Name, DisplayName, MaxProjects, MaxEmployees, MaxStorageMB, Features, PriceMonthly, PriceYearly, BillingCycle, TrialDays, IsActive)
            VALUES (@Name, @DisplayName, @MaxProjects, @MaxEmployees, @MaxStorageMB, @Features, @PriceMonthly, @PriceYearly, @BillingCycle, @TrialDays, @IsActive)
            RETURNING Id", plan);
    }

    public async Task<bool> UpdatePlanAsync(SubscriptionPlan plan)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync(@"
            UPDATE SubscriptionPlans SET Name = @Name, DisplayName = @DisplayName,
                MaxProjects = @MaxProjects, MaxEmployees = @MaxEmployees, MaxStorageMB = @MaxStorageMB,
                Features = @Features, PriceMonthly = @PriceMonthly, PriceYearly = @PriceYearly,
                BillingCycle = @BillingCycle, TrialDays = @TrialDays, IsActive = @IsActive,
                UpdatedAt = CURRENT_TIMESTAMP
            WHERE Id = @Id", plan) > 0;
    }

    // ── Subscriptions ──────────────────────────────────────
    public async Task<Subscription?> GetByOrgIdAsync(int orgId)
    {
        using var conn = _db.Create();
        return await conn.QueryFirstOrDefaultAsync<Subscription>(@"
            SELECT s.*, o.Name AS OrgName, sp.Name AS PlanName, sp.DisplayName AS PlanDisplayName
            FROM Subscriptions s
            INNER JOIN Organizations o ON o.Id = s.OrgId
            INNER JOIN SubscriptionPlans sp ON sp.Id = s.PlanId
            WHERE s.OrgId = @OrgId ORDER BY s.CreatedAt DESC",
            new { OrgId = orgId });
    }

    public async Task<IEnumerable<Subscription>> GetAllSubscriptionsAsync()
    {
        using var conn = _db.Create();
        return await conn.QueryAsync<Subscription>(@"
            SELECT s.*, o.Name AS OrgName, sp.Name AS PlanName, sp.DisplayName AS PlanDisplayName
            FROM Subscriptions s
            INNER JOIN Organizations o ON o.Id = s.OrgId
            INNER JOIN SubscriptionPlans sp ON sp.Id = s.PlanId
            ORDER BY s.CreatedAt DESC");
    }

    public async Task<int> CreateSubscriptionAsync(Subscription subscription)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO Subscriptions (OrgId, PlanId, Status, StartDate, EndDate, TrialEndsAt)
            VALUES (@OrgId, @PlanId, @Status, @StartDate, @EndDate, @TrialEndsAt)
            RETURNING Id", subscription);
    }

    public async Task<bool> UpdateSubscriptionStatusAsync(int id, string status)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync(
            "UPDATE Subscriptions SET Status = @Status, UpdatedAt = CURRENT_TIMESTAMP WHERE Id = @Id",
            new { Id = id, Status = status }) > 0;
    }
}
