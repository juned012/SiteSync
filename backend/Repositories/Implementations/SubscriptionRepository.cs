using Dapper;
using SiteSync.API.Common.Formatters;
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
            SELECT sp.*, (SELECT COUNT(*) FROM Subscriptions WHERE PlanId = sp.Id AND Status IN ('ACTIVE','TRIAL')) AS SubscriberCount
            FROM SubscriptionPlans sp WHERE sp.Id = @Id", new { Id = id });
    }

    public async Task<SubscriptionPlan?> GetPlanByNameAsync(string name)
    {
        using var conn = _db.Create();
        return await conn.QueryFirstOrDefaultAsync<SubscriptionPlan>(@"
            SELECT sp.*, (SELECT COUNT(*) FROM Subscriptions WHERE PlanId = sp.Id AND Status IN ('ACTIVE','TRIAL')) AS SubscriberCount
            FROM SubscriptionPlans sp WHERE sp.Name = @Name", new { Name = name });
    }

    public async Task<IEnumerable<SubscriptionPlan>> GetAllPlansAsync(bool includeInactive = false)
    {
        using var conn = _db.Create();
        var sql = @"SELECT sp.*, (SELECT COUNT(*) FROM Subscriptions WHERE PlanId = sp.Id AND Status IN ('ACTIVE','TRIAL')) AS SubscriberCount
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

    public async Task<int> CountSubscriptionsByPlanIdAsync(int planId, bool activeOnly = false)
    {
        using var conn = _db.Create();
        var sql = "SELECT COUNT(*) FROM Subscriptions WHERE PlanId = @PlanId";
        if (activeOnly)
            sql += " AND Status IN ('ACTIVE', 'TRIAL')";
        return await conn.ExecuteScalarAsync<int>(sql, new { PlanId = planId });
    }

    public async Task<int> CountScheduledDowngradesByPlanIdAsync(int planId)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM Subscriptions WHERE ScheduledDowngradePlanId = @PlanId",
            new { PlanId = planId });
    }

    public async Task<int> CountInvoicesByPlanIdAsync(int planId)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM BillingInvoices WHERE PlanId = @PlanId",
            new { PlanId = planId });
    }

    public async Task<bool> DeletePlanAsync(int id)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync("DELETE FROM SubscriptionPlans WHERE Id = @Id", new { Id = id }) > 0;
    }

    // ── Platform Features ──────────────────────────────────
    public async Task<IEnumerable<SubscriptionFeature>> GetAllFeaturesAsync(bool includeInactive = false)
    {
        using var conn = _db.Create();
        var sql = "SELECT * FROM SubscriptionFeatures";
        if (!includeInactive) sql += " WHERE IsActive = TRUE";
        sql += " ORDER BY Category, Name";
        return await conn.QueryAsync<SubscriptionFeature>(sql);
    }

    public async Task<SubscriptionFeature?> GetFeatureByIdAsync(int id)
    {
        using var conn = _db.Create();
        return await conn.QueryFirstOrDefaultAsync<SubscriptionFeature>(
            "SELECT * FROM SubscriptionFeatures WHERE Id = @Id", new { Id = id });
    }

    public async Task<SubscriptionFeature?> GetFeatureByKeyAsync(string key)
    {
        using var conn = _db.Create();
        return await conn.QueryFirstOrDefaultAsync<SubscriptionFeature>(
            "SELECT * FROM SubscriptionFeatures WHERE LOWER(Key) = LOWER(@Key)", new { Key = key });
    }

    public async Task<int> CreateFeatureAsync(SubscriptionFeature feature)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO SubscriptionFeatures (Key, Name, Description, Category, IsActive)
            VALUES (@Key, @Name, @Description, @Category, @IsActive)
            RETURNING Id", feature);
    }

    public async Task<bool> UpdateFeatureAsync(SubscriptionFeature feature)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync(@"
            UPDATE SubscriptionFeatures
            SET Name = @Name, Description = @Description, Category = @Category, IsActive = @IsActive,
                UpdatedAt = CURRENT_TIMESTAMP
            WHERE Id = @Id", feature) > 0;
    }

    public async Task<bool> DeleteFeatureAsync(int id)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync("DELETE FROM SubscriptionFeatures WHERE Id = @Id", new { Id = id }) > 0;
    }

    public async Task<int> CountPlansUsingFeatureKeyAsync(string key)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(@"
            SELECT COUNT(*) FROM SubscriptionPlans
            WHERE Features ILIKE '%' || @Key || '%'", new { Key = key });
    }

    // ── Subscriptions ──────────────────────────────────────

    private const string SubJoinSql = @"
        SELECT s.*,
               o.Name AS OrgName,
               (SELECT FullName FROM Users WHERE OrgId = s.OrgId AND Role IN ('COMPANY_OWNER', 'ADMIN') LIMIT 1) AS AdminName,
               sp.Name AS PlanName, sp.DisplayName AS PlanDisplayName,
               sdp.Name AS ScheduledDowngradePlanName, sdp.DisplayName AS ScheduledDowngradePlanDisplayName,
               sp.PriceMonthly AS PlanPriceMonthly, sp.PriceYearly AS PlanPriceYearly,
               sp.MaxProjects AS PlanMaxProjects, sp.MaxEmployees AS PlanMaxEmployees,
               sp.MaxStorageMB AS PlanMaxStorageMB, sp.Features AS PlanFeatures,
               (SELECT COUNT(*) FROM Projects WHERE OrgId = s.OrgId) AS CurrentProjects,
               (SELECT COUNT(*) FROM Users WHERE OrgId = s.OrgId AND IsActive = TRUE AND Role NOT IN ('COMPANY_OWNER', 'ADMIN', 'SUPER_ADMIN')) AS CurrentEmployees
        FROM Subscriptions s
        INNER JOIN Organizations o ON o.Id = s.OrgId
        INNER JOIN SubscriptionPlans sp ON sp.Id = s.PlanId
        LEFT JOIN SubscriptionPlans sdp ON sdp.Id = s.ScheduledDowngradePlanId";

    public async Task<Subscription?> GetByOrgIdAsync(int orgId)
    {
        using var conn = _db.Create();
        return await conn.QueryFirstOrDefaultAsync<Subscription>(
            SubJoinSql + " WHERE s.OrgId = @OrgId ORDER BY s.CreatedAt DESC LIMIT 1",
            new { OrgId = orgId });
    }

    public async Task<Subscription?> GetActiveByOrgIdAsync(int orgId)
    {
        using var conn = _db.Create();
        var sub = await conn.QueryFirstOrDefaultAsync<Subscription>(
            SubJoinSql + @" WHERE s.OrgId = @OrgId 
                            AND s.Status IN ('ACTIVE','TRIAL')
                            AND (
                                (s.Status = 'TRIAL' AND (s.TrialEndsAt IS NULL OR s.TrialEndsAt >= CURRENT_DATE))
                                OR
                                (s.Status = 'ACTIVE' AND (s.EndDate IS NULL OR s.EndDate >= CURRENT_TIMESTAMP))
                            )
                            ORDER BY s.CreatedAt DESC LIMIT 1",
            new { OrgId = orgId });

        if (sub != null) return sub;

        // Check if there was a scheduled downgrade that reached its rollover date
        var pendingDowngrade = await conn.QueryFirstOrDefaultAsync<Subscription>(@"
            SELECT * FROM Subscriptions
            WHERE OrgId = @OrgId AND Status = 'ACTIVE'
              AND ScheduledDowngradePlanId IS NOT NULL
              AND EndDate IS NOT NULL AND EndDate <= CURRENT_TIMESTAMP
            ORDER BY CreatedAt DESC LIMIT 1", new { OrgId = orgId });

        if (pendingDowngrade != null)
        {
            await ExpireOverdueSubscriptionsAsync();
            return await conn.QueryFirstOrDefaultAsync<Subscription>(
                SubJoinSql + @" WHERE s.OrgId = @OrgId AND s.Status = 'ACTIVE' ORDER BY s.CreatedAt DESC LIMIT 1",
                new { OrgId = orgId });
        }

        return null;
    }

    public async Task<IEnumerable<Subscription>> GetSubscriptionHistoryByOrgIdAsync(int orgId)
    {
        using var conn = _db.Create();
        return await conn.QueryAsync<Subscription>(
            SubJoinSql + " WHERE s.OrgId = @OrgId ORDER BY s.CreatedAt DESC",
            new { OrgId = orgId });
    }

    public async Task<IEnumerable<Subscription>> GetAllSubscriptionsAsync()
    {
        using var conn = _db.Create();
        return await conn.QueryAsync<Subscription>(SubJoinSql + " ORDER BY s.CreatedAt DESC");
    }

    public async Task<IEnumerable<SubscriptionDetailDto>> GetAllSubscriptionsWithDetailsAsync(string? search, string? statusFilter)
    {
        using var conn = _db.Create();

        var sql = @"
            WITH LatestSubs AS (
                SELECT DISTINCT ON (OrgId) *
                FROM Subscriptions
                ORDER BY OrgId, CreatedAt DESC
            )
            SELECT
                o.Id AS OrgId,
                o.Name AS OrgName,
                o.Email AS OrgEmail,
                o.City AS OrgCity,
                o.Status AS OrgStatus,
                (SELECT FullName FROM Users WHERE OrgId = o.Id AND Role IN ('COMPANY_OWNER', 'ADMIN') LIMIT 1) AS AdminName,
                (SELECT Email FROM Users WHERE OrgId = o.Id AND Role IN ('COMPANY_OWNER', 'ADMIN') LIMIT 1) AS AdminEmail,
                COALESCE(s.Id, 0) AS SubscriptionId,
                COALESCE(s.PlanId, 0) AS PlanId,
                COALESCE(sp.Name, 'NONE') AS PlanName,
                COALESCE(sp.DisplayName, 'No Plan') AS PlanDisplayName,
                CASE
                    WHEN s.Status = 'SUSPENDED' THEN 'SUSPENDED'
                    WHEN s.Status = 'CANCELLED' THEN 'CANCELLED'
                    WHEN s.Status = 'EXPIRED' THEN 'EXPIRED'
                    WHEN s.Status = 'TRIAL' AND s.TrialEndsAt IS NOT NULL AND s.TrialEndsAt < CURRENT_DATE THEN 'EXPIRED'
                    WHEN s.Status = 'ACTIVE' AND s.EndDate IS NOT NULL AND s.EndDate < CURRENT_TIMESTAMP THEN 'EXPIRED'
                    ELSE COALESCE(s.Status, 'NONE')
                END AS SubscriptionStatus,
                COALESCE(s.StartDate, o.CreatedAt::date) AS StartDate,
                s.EndDate,
                s.TrialEndsAt,
                CASE
                    WHEN s.Status = 'TRIAL' AND s.TrialEndsAt IS NOT NULL
                        THEN GREATEST(0, (s.TrialEndsAt - CURRENT_DATE)::int)
                    WHEN s.Status = 'ACTIVE' AND s.EndDate IS NOT NULL
                        THEN GREATEST(0, (s.EndDate - CURRENT_DATE)::int)
                    ELSE -1
                END AS DaysRemaining,
                COALESCE(sp.MaxProjects, 0) AS MaxProjects,
                COALESCE(sp.MaxEmployees, 0) AS MaxEmployees,
                COALESCE(sp.PriceMonthly, 0) AS PlanPriceMonthly,
                CASE
                    WHEN s.EndDate IS NOT NULL AND s.StartDate IS NOT NULL AND (s.EndDate - s.StartDate) > 60 THEN 'YEARLY'
                    ELSE 'MONTHLY'
                END AS BillingCycle,
                (SELECT COUNT(*) FROM Projects WHERE OrgId = o.Id) AS CurrentProjects,
                (SELECT COUNT(*) FROM Users WHERE OrgId = o.Id AND IsActive = TRUE AND Role NOT IN ('COMPANY_OWNER', 'ADMIN', 'SUPER_ADMIN')) AS CurrentEmployees,
                COALESCE(s.CreatedAt, o.CreatedAt) AS SubscriptionCreatedAt
            FROM Organizations o
            LEFT JOIN LatestSubs s ON s.OrgId = o.Id
            LEFT JOIN SubscriptionPlans sp ON sp.Id = s.PlanId
            WHERE 1=1";

        if (!string.IsNullOrWhiteSpace(statusFilter) && statusFilter != "ALL")
        {
            sql += @" AND (
                CASE
                    WHEN s.Status = 'SUSPENDED' THEN 'SUSPENDED'
                    WHEN s.Status = 'CANCELLED' THEN 'CANCELLED'
                    WHEN s.Status = 'EXPIRED' THEN 'EXPIRED'
                    WHEN s.Status = 'TRIAL' AND s.TrialEndsAt IS NOT NULL AND s.TrialEndsAt < CURRENT_DATE THEN 'EXPIRED'
                    WHEN s.Status = 'ACTIVE' AND s.EndDate IS NOT NULL AND s.EndDate < CURRENT_TIMESTAMP THEN 'EXPIRED'
                    ELSE COALESCE(s.Status, 'NONE')
                END
            ) = @StatusFilter";
        }

        if (!string.IsNullOrWhiteSpace(search))
            sql += @" AND (LOWER(o.Name) LIKE @Search OR LOWER(COALESCE(o.Email, '')) LIKE @Search
                       OR LOWER(COALESCE(sp.Name, '')) LIKE @Search OR LOWER(COALESCE(sp.DisplayName, '')) LIKE @Search 
                       OR LOWER(COALESCE(o.City, '')) LIKE @Search
                       OR LOWER(COALESCE((SELECT FullName FROM Users WHERE OrgId = o.Id AND Role IN ('COMPANY_OWNER', 'ADMIN') LIMIT 1), '')) LIKE @Search)";

        sql += " ORDER BY o.Id DESC";

        return await conn.QueryAsync<SubscriptionDetailDto>(sql, new
        {
            StatusFilter = statusFilter,
            Search = $"%{search?.ToLower()}%"
        });
    }

    private sealed class AnalyticsMetrics
    {
        public long TotalOrganizations { get; set; }
        public long ActiveSubscriptions { get; set; }
        public long TrialSubscriptions { get; set; }
        public long ExpiredSubscriptions { get; set; }
        public long SuspendedSubscriptions { get; set; }
        public long CancelledSubscriptions { get; set; }
        public long UpcomingExpirations { get; set; }
        public decimal EstimatedMrrInr { get; set; }
    }

    public async Task<PlatformAnalyticsDto> GetPlatformAnalyticsAsync()
    {
        using var conn = _db.Create();

        var analytics = await conn.QueryFirstOrDefaultAsync<AnalyticsMetrics>(@"
            WITH LatestSubs AS (
                SELECT DISTINCT ON (OrgId) *
                FROM Subscriptions
                ORDER BY OrgId, CreatedAt DESC
            )
            SELECT
                (SELECT COUNT(*) FROM Organizations) AS TotalOrganizations,
                (SELECT COUNT(*) FROM LatestSubs WHERE Status = 'ACTIVE' AND (EndDate IS NULL OR EndDate >= CURRENT_DATE)) AS ActiveSubscriptions,
                (SELECT COUNT(*) FROM LatestSubs WHERE Status = 'TRIAL' AND (TrialEndsAt IS NULL OR TrialEndsAt >= CURRENT_DATE)) AS TrialSubscriptions,
                (SELECT COUNT(*) FROM LatestSubs WHERE Status = 'EXPIRED' OR (Status IN ('ACTIVE','TRIAL') AND ((Status = 'ACTIVE' AND EndDate < CURRENT_DATE) OR (Status = 'TRIAL' AND TrialEndsAt < CURRENT_DATE)))) AS ExpiredSubscriptions,
                (SELECT COUNT(*) FROM LatestSubs WHERE Status = 'SUSPENDED') AS SuspendedSubscriptions,
                (SELECT COUNT(*) FROM LatestSubs WHERE Status = 'CANCELLED') AS CancelledSubscriptions,
                (SELECT COUNT(*) FROM LatestSubs WHERE (Status = 'ACTIVE' AND EndDate BETWEEN CURRENT_DATE AND CURRENT_DATE + INTERVAL '30 days')
                    OR (Status = 'TRIAL' AND TrialEndsAt BETWEEN CURRENT_DATE AND CURRENT_DATE + INTERVAL '30 days')
                ) AS UpcomingExpirations,
                COALESCE((
                    SELECT SUM(sp.PriceMonthly) 
                    FROM LatestSubs ls
                    JOIN SubscriptionPlans sp ON sp.Id = ls.PlanId
                    WHERE ls.Status = 'ACTIVE' AND (ls.EndDate IS NULL OR ls.EndDate >= CURRENT_DATE)
                ), 0) AS EstimatedMrrInr
        ");

        var distribution = await conn.QueryAsync<PlanDistributionDto>(@"
            WITH LatestSubs AS (
                SELECT DISTINCT ON (OrgId) *
                FROM Subscriptions
                ORDER BY OrgId, CreatedAt DESC
            )
            SELECT sp.Name AS PlanName, sp.DisplayName AS PlanDisplayName,
                    COUNT(DISTINCT ls.OrgId) AS Count,
                    COALESCE(SUM(CASE WHEN ls.Status = 'ACTIVE' AND (ls.EndDate IS NULL OR ls.EndDate >= CURRENT_DATE) THEN sp.PriceMonthly ELSE 0 END), 0) AS Revenue
            FROM LatestSubs ls
            INNER JOIN SubscriptionPlans sp ON sp.Id = ls.PlanId
            GROUP BY sp.Name, sp.DisplayName, sp.PriceMonthly
            ORDER BY sp.PriceMonthly");

        return new PlatformAnalyticsDto
        {
            TotalOrganizations = (int)(analytics?.TotalOrganizations ?? 0),
            ActiveSubscriptions = (int)(analytics?.ActiveSubscriptions ?? 0),
            TrialSubscriptions = (int)(analytics?.TrialSubscriptions ?? 0),
            ExpiredSubscriptions = (int)(analytics?.ExpiredSubscriptions ?? 0),
            SuspendedSubscriptions = (int)(analytics?.SuspendedSubscriptions ?? 0),
            CancelledSubscriptions = (int)(analytics?.CancelledSubscriptions ?? 0),
            UpcomingExpirations = (int)(analytics?.UpcomingExpirations ?? 0),
            EstimatedMrrInr = analytics?.EstimatedMrrInr ?? 0m,
            PlanDistribution = distribution
        };
    }

    public async Task<int> CreateSubscriptionAsync(Subscription subscription)
    {
        using var conn = _db.Create();
        if (conn.State != System.Data.ConnectionState.Open)
            conn.Open();
        using var tx = conn.BeginTransaction();

        // Cancel any previous active or trial subscriptions for this organization to guarantee no duplicates
        if (subscription.Status == "ACTIVE" || subscription.Status == "TRIAL")
        {
            await conn.ExecuteAsync(@"
                UPDATE Subscriptions 
                SET Status = 'CANCELLED', UpdatedAt = CURRENT_TIMESTAMP 
                WHERE OrgId = @OrgId AND Status IN ('ACTIVE', 'TRIAL')",
                new { subscription.OrgId }, tx);
        }

        var id = await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO Subscriptions (OrgId, PlanId, Status, StartDate, EndDate, TrialEndsAt)
            VALUES (@OrgId, @PlanId, @Status, @StartDate, @EndDate, @TrialEndsAt)
            RETURNING Id", subscription, tx);

        tx.Commit();
        return id;
    }

    public async Task<bool> UpdateSubscriptionStatusAsync(int id, string status)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync(
            "UPDATE Subscriptions SET Status = @Status, UpdatedAt = CURRENT_TIMESTAMP WHERE Id = @Id",
            new { Id = id, Status = status }) > 0;
    }

    public async Task<bool> HasOrgEverUsedTrialAsync(int orgId)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<bool>(@"
            SELECT EXISTS (
                SELECT 1 FROM Subscriptions s
                INNER JOIN SubscriptionPlans sp ON sp.Id = s.PlanId
                WHERE s.OrgId = @OrgId
                  AND (s.Status = 'TRIAL' OR s.TrialEndsAt IS NOT NULL OR UPPER(sp.Name) = 'FREE_TRIAL')
            )", new { OrgId = orgId });
    }

    public async Task<bool> ScheduleDowngradeAsync(int subscriptionId, int targetPlanId, DateTime scheduledAt)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync(@"
            UPDATE Subscriptions
            SET ScheduledDowngradePlanId = @TargetPlanId,
                ScheduledDowngradeAt = @ScheduledAt,
                UpdatedAt = CURRENT_TIMESTAMP
            WHERE Id = @SubscriptionId AND Status = 'ACTIVE'",
            new { SubscriptionId = subscriptionId, TargetPlanId = targetPlanId, ScheduledAt = scheduledAt }) > 0;
    }

    public async Task<bool> CancelScheduledDowngradeAsync(int subscriptionId)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync(@"
            UPDATE Subscriptions
            SET ScheduledDowngradePlanId = NULL,
                ScheduledDowngradeAt = NULL,
                UpdatedAt = CURRENT_TIMESTAMP
            WHERE Id = @SubscriptionId",
            new { SubscriptionId = subscriptionId }) > 0;
    }

    public async Task<int> ExpireOverdueSubscriptionsAsync()
    {
        using var conn = _db.Create();
        if (conn.State != System.Data.ConnectionState.Open) conn.Open();

        // 1. Process scheduled downgrades that reached their rollover date
        var downgrades = (await conn.QueryAsync<Subscription>(@"
            SELECT * FROM Subscriptions
            WHERE Status = 'ACTIVE'
              AND ScheduledDowngradePlanId IS NOT NULL
              AND EndDate IS NOT NULL AND EndDate <= CURRENT_TIMESTAMP")).ToList();

        int rolloverCount = 0;
        foreach (var sub in downgrades)
        {
            using var tx = conn.BeginTransaction();
            await conn.ExecuteAsync(@"
                UPDATE Subscriptions
                SET Status = 'CANCELLED',
                    ScheduledDowngradePlanId = NULL,
                    UpdatedAt = CURRENT_TIMESTAMP
                WHERE Id = @Id", new { sub.Id }, tx);

            var startDate = sub.EndDate ?? DateTime.UtcNow.Date;
            var endDate = startDate.AddMonths(1);
            await conn.ExecuteScalarAsync<int>(@"
                INSERT INTO Subscriptions (OrgId, PlanId, Status, StartDate, EndDate)
                VALUES (@OrgId, @PlanId, 'ACTIVE', @StartDate, @EndDate)",
                new { sub.OrgId, PlanId = sub.ScheduledDowngradePlanId!.Value, StartDate = startDate, EndDate = endDate }, tx);

            tx.Commit();
            rolloverCount++;
        }

        // 2. Expire remaining overdue subscriptions
        var expiredCount = await conn.ExecuteAsync(@"
            UPDATE Subscriptions
            SET Status = 'EXPIRED', UpdatedAt = CURRENT_TIMESTAMP
            WHERE Status IN ('TRIAL', 'ACTIVE')
              AND ScheduledDowngradePlanId IS NULL
              AND (
                  (Status = 'TRIAL' AND TrialEndsAt IS NOT NULL AND TrialEndsAt < CURRENT_DATE)
                  OR
                  (Status = 'ACTIVE' AND EndDate IS NOT NULL AND EndDate < CURRENT_TIMESTAMP)
              )");

        return rolloverCount + expiredCount;
    }

    // ── Billing Invoices ───────────────────────────────────

    public async Task<int> CreateBillingInvoiceAsync(BillingInvoice invoice)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO BillingInvoices (OrgId, SubscriptionId, InvoiceNumber, PlanId, PlanName, BillingCycle, Amount, Currency, Status, PaymentReference, PaymentMethod, PeriodStart, PeriodEnd, Notes, CreatedBy)
            VALUES (@OrgId, @SubscriptionId, @InvoiceNumber, @PlanId, @PlanName, @BillingCycle, @Amount, @Currency, @Status, @PaymentReference, @PaymentMethod, @PeriodStart, @PeriodEnd, @Notes, @CreatedBy)
            RETURNING Id", invoice);
    }

    public async Task<IEnumerable<BillingInvoice>> GetBillingHistoryByOrgAsync(int orgId)
    {
        using var conn = _db.Create();
        return await conn.QueryAsync<BillingInvoice>(@"
            SELECT bi.*, o.Name AS OrgName, u.FullName AS CreatedByName
            FROM BillingInvoices bi
            INNER JOIN Organizations o ON o.Id = bi.OrgId
            LEFT JOIN Users u ON u.Id = bi.CreatedBy
            WHERE bi.OrgId = @OrgId
            ORDER BY bi.CreatedAt DESC", new { OrgId = orgId });
    }

    public async Task<IEnumerable<BillingInvoice>> GetAllBillingHistoryAsync(int? orgId = null)
    {
        using var conn = _db.Create();
        var sql = @"SELECT bi.*, o.Name AS OrgName, u.FullName AS CreatedByName
                    FROM BillingInvoices bi
                    INNER JOIN Organizations o ON o.Id = bi.OrgId
                    LEFT JOIN Users u ON u.Id = bi.CreatedBy";
        if (orgId.HasValue) sql += " WHERE bi.OrgId = @OrgId";
        sql += " ORDER BY bi.CreatedAt DESC LIMIT 200";
        return await conn.QueryAsync<BillingInvoice>(sql, new { OrgId = orgId });
    }

    // ── Usage Queries ──────────────────────────────────────

    public async Task<int> GetProjectCountByOrgAsync(int orgId)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM Projects WHERE OrgId = @OrgId",
            new { OrgId = orgId });
    }

    public async Task<int> GetActiveUserCountByOrgAsync(int orgId)
    {
        using var conn = _db.Create();
        // Count all active non-owner users (Manager, Supervisor, Labour) — these consume workforce quota
        return await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM Users WHERE OrgId = @OrgId AND IsActive = TRUE AND Role NOT IN ('COMPANY_OWNER', 'ADMIN', 'SUPER_ADMIN')",
            new { OrgId = orgId });
    }

    public async Task<long> GetTotalStorageBytesByOrgAsync(int orgId)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<long>(
            "SELECT COALESCE(SUM(FileSizeBytes), 0) FROM Documents WHERE OrgId = @OrgId",
            new { OrgId = orgId });
    }

    public async Task<(bool Allowed, Guid? ReservationId, long CurrentBytes, long MaxBytes, string Message)> EnforceAndReserveStorageQuotaAsync(int orgId, long additionalBytes, TimeSpan? duration = null)
    {
        using var conn = _db.Create();
        if (conn.State != System.Data.ConnectionState.Open)
            conn.Open();

        using var tx = conn.BeginTransaction();

        try
        {
            // 1. Transaction-scoped PostgreSQL advisory lock keyed to this specific org ID
            // Prevents concurrent uploads for the same org from racing
            long lockKey = 1492000000L + orgId;
            await conn.ExecuteAsync("SELECT pg_advisory_xact_lock(@LockKey);", new { LockKey = lockKey }, tx);

            // 2. Clear out any expired reservations for this org
            await conn.ExecuteAsync(@"
                DELETE FROM StorageReservations 
                WHERE OrgId = @OrgId AND ExpiresAt < CURRENT_TIMESTAMP;",
                new { OrgId = orgId }, tx);

            // 3. Fetch active subscription & storage limit
            var sub = await conn.QueryFirstOrDefaultAsync<Subscription>(
                SubJoinSql + @" WHERE s.OrgId = @OrgId 
                                AND s.Status IN ('ACTIVE','TRIAL')
                                AND (
                                    (s.Status = 'TRIAL' AND (s.TrialEndsAt IS NULL OR s.TrialEndsAt >= CURRENT_DATE))
                                    OR
                                    (s.Status = 'ACTIVE' AND (s.EndDate IS NULL OR s.EndDate >= CURRENT_TIMESTAMP))
                                )
                                ORDER BY s.CreatedAt DESC LIMIT 1",
                new { OrgId = orgId }, tx);

            int maxStorageMB = sub?.PlanMaxStorageMB ?? 0;
            long maxBytes = (long)maxStorageMB * 1024 * 1024;

            // 4. Committed bytes stored in Documents
            long committedBytes = await conn.ExecuteScalarAsync<long>(
                "SELECT COALESCE(SUM(FileSizeBytes), 0) FROM Documents WHERE OrgId = @OrgId;",
                new { OrgId = orgId }, tx);

            // 5. Active unexpired reserved bytes
            long reservedBytes = await conn.ExecuteScalarAsync<long>(
                "SELECT COALESCE(SUM(ReservedBytes), 0) FROM StorageReservations WHERE OrgId = @OrgId AND ExpiresAt >= CURRENT_TIMESTAMP;",
                new { OrgId = orgId }, tx);

            long totalInUse = committedBytes + reservedBytes;

            // Unlimited storage if maxStorageMB <= 0
            if (maxStorageMB > 0 && totalInUse + additionalBytes > maxBytes)
            {
                tx.Rollback();
                string err = $"Storage quota exceeded. Using {StorageFormatter.FormatBytes(totalInUse)} of {StorageFormatter.FormatStorage(maxStorageMB)} limit.";
                return (false, null, totalInUse, maxBytes, err);
            }

            // 6. Record reservation with TTL (default 10 minutes)
            var resId = Guid.NewGuid();
            var expiresAt = DateTime.UtcNow.Add(duration ?? TimeSpan.FromMinutes(10));

            await conn.ExecuteAsync(@"
                INSERT INTO StorageReservations (Id, OrgId, ReservedBytes, ExpiresAt, CreatedAt)
                VALUES (@Id, @OrgId, @ReservedBytes, @ExpiresAt, CURRENT_TIMESTAMP);",
                new { Id = resId, OrgId = orgId, ReservedBytes = additionalBytes, ExpiresAt = expiresAt }, tx);

            tx.Commit();
            return (true, resId, totalInUse, maxBytes, string.Empty);
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public async Task ReleaseStorageReservationAsync(Guid reservationId)
    {
        using var conn = _db.Create();
        await conn.ExecuteAsync(
            "DELETE FROM StorageReservations WHERE Id = @Id;",
            new { Id = reservationId });
    }

    public async Task PurgeExpiredReservationsAsync(int? orgId = null)
    {
        using var conn = _db.Create();
        if (orgId.HasValue)
        {
            await conn.ExecuteAsync(
                "DELETE FROM StorageReservations WHERE OrgId = @OrgId AND ExpiresAt < CURRENT_TIMESTAMP;",
                new { OrgId = orgId.Value });
        }
        else
        {
            await conn.ExecuteAsync("DELETE FROM StorageReservations WHERE ExpiresAt < CURRENT_TIMESTAMP;");
        }
    }

    // ── Razorpay Integration Mappings ──────────────────────

    public async Task<bool> UpdatePlanRazorpayIdsAsync(int planId, string? monthlyPlanId, string? yearlyPlanId)
    {
        using var conn = _db.Create();
        var rows = await conn.ExecuteAsync(@"
            UPDATE SubscriptionPlans
            SET RazorpayPlanIdMonthly = COALESCE(@Monthly, RazorpayPlanIdMonthly),
                RazorpayPlanIdYearly = COALESCE(@Yearly, RazorpayPlanIdYearly),
                UpdatedAt = CURRENT_TIMESTAMP
            WHERE Id = @PlanId;",
            new { PlanId = planId, Monthly = monthlyPlanId, Yearly = yearlyPlanId });
        return rows > 0;
    }

    public async Task<bool> UpdateSubscriptionRazorpayDetailsAsync(
        int subscriptionId,
        string razorpaySubscriptionId,
        string? customerId,
        string? billingCycle,
        DateTime? nextBillingDate)
    {
        using var conn = _db.Create();
        var rows = await conn.ExecuteAsync(@"
            UPDATE Subscriptions
            SET RazorpaySubscriptionId = @RazorpaySubscriptionId,
                RazorpayCustomerId = COALESCE(@CustomerId, RazorpayCustomerId),
                BillingCycle = COALESCE(@BillingCycle, BillingCycle),
                NextBillingDate = @NextBillingDate,
                UpdatedAt = CURRENT_TIMESTAMP
            WHERE Id = @SubscriptionId;",
            new
            {
                SubscriptionId = subscriptionId,
                RazorpaySubscriptionId = razorpaySubscriptionId,
                CustomerId = customerId,
                BillingCycle = billingCycle ?? "MONTHLY",
                NextBillingDate = nextBillingDate
            });
        return rows > 0;
    }

    public async Task<Subscription?> GetSubscriptionByRazorpayIdAsync(string razorpaySubscriptionId)
    {
        using var conn = _db.Create();
        return await conn.QueryFirstOrDefaultAsync<Subscription>(
            SubJoinSql + " WHERE s.RazorpaySubscriptionId = @SubId ORDER BY s.CreatedAt DESC LIMIT 1;",
            new { SubId = razorpaySubscriptionId });
    }

    // ── Razorpay Payment Transactions ──────────────────────

    public async Task<int> CreateSubscriptionPaymentAsync(SubscriptionPayment payment)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO SubscriptionPayments (
                OrgId, SubscriptionId, PlanId, BillingCycle, Amount, Currency,
                Status, RazorpayOrderId, RazorpayPaymentId, RazorpaySubscriptionId,
                RazorpaySignature, PaymentMethod, FailureReason, Metadata, PaidAt,
                CreatedAt, UpdatedAt
            ) VALUES (
                @OrgId, @SubscriptionId, @PlanId, @BillingCycle, @Amount, @Currency,
                @Status, @RazorpayOrderId, @RazorpayPaymentId, @RazorpaySubscriptionId,
                @RazorpaySignature, @PaymentMethod, @FailureReason, @Metadata, @PaidAt,
                CURRENT_TIMESTAMP, CURRENT_TIMESTAMP
            ) RETURNING Id;",
            payment);
    }

    public async Task<bool> UpdateSubscriptionPaymentStatusAsync(
        int id,
        string status,
        string? paymentId,
        string? method,
        string? failureReason,
        DateTime? paidAt)
    {
        using var conn = _db.Create();
        var rows = await conn.ExecuteAsync(@"
            UPDATE SubscriptionPayments
            SET Status = @Status,
                RazorpayPaymentId = COALESCE(@PaymentId, RazorpayPaymentId),
                PaymentMethod = COALESCE(@Method, PaymentMethod),
                FailureReason = COALESCE(@FailureReason, FailureReason),
                PaidAt = COALESCE(@PaidAt, PaidAt),
                UpdatedAt = CURRENT_TIMESTAMP
            WHERE Id = @Id;",
            new
            {
                Id = id,
                Status = status,
                PaymentId = paymentId,
                Method = method,
                FailureReason = failureReason,
                PaidAt = paidAt
            });
        return rows > 0;
    }

    public async Task<SubscriptionPayment?> GetSubscriptionPaymentByIdAsync(int id)
    {
        using var conn = _db.Create();
        return await conn.QueryFirstOrDefaultAsync<SubscriptionPayment>(@"
            SELECT sp.*, o.Name as OrgName, p.Name as PlanName, p.DisplayName as PlanDisplayName
            FROM SubscriptionPayments sp
            JOIN Organizations o ON o.Id = sp.OrgId
            JOIN SubscriptionPlans p ON p.Id = sp.PlanId
            WHERE sp.Id = @Id;",
            new { Id = id });
    }

    public async Task<SubscriptionPayment?> GetSubscriptionPaymentByRazorpayPaymentIdAsync(string razorpayPaymentId)
    {
        using var conn = _db.Create();
        return await conn.QueryFirstOrDefaultAsync<SubscriptionPayment>(@"
            SELECT sp.*, o.Name as OrgName, p.Name as PlanName, p.DisplayName as PlanDisplayName
            FROM SubscriptionPayments sp
            JOIN Organizations o ON o.Id = sp.OrgId
            JOIN SubscriptionPlans p ON p.Id = sp.PlanId
            WHERE sp.RazorpayPaymentId = @PaymentId;",
            new { PaymentId = razorpayPaymentId });
    }

    public async Task<SubscriptionPayment?> GetSubscriptionPaymentByRazorpayOrderIdAsync(string razorpayOrderId)
    {
        using var conn = _db.Create();
        return await conn.QueryFirstOrDefaultAsync<SubscriptionPayment>(@"
            SELECT sp.*, o.Name as OrgName, p.Name as PlanName, p.DisplayName as PlanDisplayName
            FROM SubscriptionPayments sp
            JOIN Organizations o ON o.Id = sp.OrgId
            JOIN SubscriptionPlans p ON p.Id = sp.PlanId
            WHERE sp.RazorpayOrderId = @OrderId
            ORDER BY sp.CreatedAt DESC
            LIMIT 1;",
            new { OrderId = razorpayOrderId });
    }

    public async Task<IEnumerable<SubscriptionPayment>> GetSubscriptionPaymentsByOrgAsync(int orgId)
    {
        using var conn = _db.Create();
        return await conn.QueryAsync<SubscriptionPayment>(@"
            SELECT sp.*, o.Name as OrgName, p.Name as PlanName, p.DisplayName as PlanDisplayName
            FROM SubscriptionPayments sp
            JOIN Organizations o ON o.Id = sp.OrgId
            JOIN SubscriptionPlans p ON p.Id = sp.PlanId
            WHERE sp.OrgId = @OrgId
            ORDER BY sp.CreatedAt DESC;",
            new { OrgId = orgId });
    }

    public async Task<IEnumerable<SubscriptionPayment>> GetAllSubscriptionPaymentsAsync()
    {
        using var conn = _db.Create();
        return await conn.QueryAsync<SubscriptionPayment>(@"
            SELECT sp.*, o.Name as OrgName, p.Name as PlanName, p.DisplayName as PlanDisplayName
            FROM SubscriptionPayments sp
            JOIN Organizations o ON o.Id = sp.OrgId
            JOIN SubscriptionPlans p ON p.Id = sp.PlanId
            ORDER BY sp.CreatedAt DESC;");
    }

    // ── Razorpay Webhook Idempotency Ledger ────────────────

    public async Task<RazorpayWebhookEvent?> GetWebhookEventByEventIdAsync(string eventId)
    {
        using var conn = _db.Create();
        return await conn.QueryFirstOrDefaultAsync<RazorpayWebhookEvent>(
            "SELECT * FROM RazorpayWebhookEvents WHERE EventId = @EventId;",
            new { EventId = eventId });
    }

    public async Task<int> CreateWebhookEventAsync(RazorpayWebhookEvent webhookEvent)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO RazorpayWebhookEvents (
                EventId, EventType, RazorpayEntityId, ProcessingStatus,
                ErrorMessage, Payload, ReceivedAt
            ) VALUES (
                @EventId, @EventType, @RazorpayEntityId, @ProcessingStatus,
                @ErrorMessage, @Payload, CURRENT_TIMESTAMP
            ) RETURNING Id;",
            webhookEvent);
    }

    public async Task<bool> UpdateWebhookEventStatusAsync(string eventId, string status, string? errorMessage)
    {
        using var conn = _db.Create();
        var rows = await conn.ExecuteAsync(@"
            UPDATE RazorpayWebhookEvents
            SET ProcessingStatus = @Status,
                ErrorMessage = @ErrorMessage,
                ProcessedAt = CURRENT_TIMESTAMP
            WHERE EventId = @EventId;",
            new { EventId = eventId, Status = status, ErrorMessage = errorMessage });
        return rows > 0;
    }
}

