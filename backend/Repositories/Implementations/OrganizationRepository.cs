using Dapper;
using SiteSync.API.Data;
using SiteSync.API.DTOs.Organizations;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Repositories.Implementations;

public class OrganizationRepository : IOrganizationRepository
{
    private readonly IDbConnectionFactory _db;
    public OrganizationRepository(IDbConnectionFactory db) => _db = db;

    private const string BaseSelect = @"
        SELECT o.*,
               (SELECT COUNT(*) FROM Users WHERE OrgId = o.Id) AS UserCount,
               (SELECT COUNT(*) FROM Projects WHERE OrgId = o.Id) AS ProjectCount,
               (SELECT FullName FROM Users WHERE OrgId = o.Id AND Role IN ('COMPANY_OWNER', 'ADMIN') LIMIT 1) AS AdminName,
               sp.DisplayName AS PlanName,
               s.Status AS SubscriptionStatus
        FROM Organizations o
        LEFT JOIN LATERAL (
            SELECT PlanId, Status
            FROM Subscriptions
            WHERE OrgId = o.Id
            ORDER BY Id DESC
            LIMIT 1
        ) s ON true
        LEFT JOIN SubscriptionPlans sp ON sp.Id = s.PlanId";

    public async Task<Organization?> GetByIdAsync(int id)
    {
        using var conn = _db.Create();
        return await conn.QueryFirstOrDefaultAsync<Organization>(
            BaseSelect + " WHERE o.Id = @Id", new { Id = id });
    }

    public async Task<IEnumerable<Organization>> GetAllAsync(OrganizationFilterDto filter)
    {
        using var conn = _db.Create();
        var sql = BaseSelect + BuildWhere(filter) + " ORDER BY o.CreatedAt DESC";
        var offset = (filter.Page - 1) * filter.PageSize;
        sql += $" LIMIT {filter.PageSize} OFFSET {offset}";
        return await conn.QueryAsync<Organization>(sql, filter);
    }

    public async Task<int> GetCountAsync(OrganizationFilterDto filter)
    {
        using var conn = _db.Create();
        var sql = "SELECT COUNT(*) FROM Organizations o" + BuildWhere(filter);
        return await conn.ExecuteScalarAsync<int>(sql, filter);
    }

    public async Task<int> CreateAsync(Organization org)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO Organizations (Name, Email, Phone, Address, City, State, GstNumber, Status)
            VALUES (@Name, @Email, @Phone, @Address, @City, @State, @GstNumber, @Status)
            RETURNING Id", org);
    }

    public async Task<bool> UpdateAsync(Organization org)
    {
        using var conn = _db.Create();
        var rows = await conn.ExecuteAsync(@"
            UPDATE Organizations SET
                Name = @Name, Email = @Email, Phone = @Phone,
                Address = @Address, City = @City, State = @State,
                GstNumber = @GstNumber, UpdatedAt = CURRENT_TIMESTAMP
            WHERE Id = @Id", org);
        return rows > 0;
    }

    public async Task<bool> UpdateStatusAsync(int id, string status)
    {
        using var conn = _db.Create();
        var rows = await conn.ExecuteAsync(
            "UPDATE Organizations SET Status = @Status, UpdatedAt = CURRENT_TIMESTAMP WHERE Id = @Id",
            new { Id = id, Status = status });
        return rows > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var conn = _db.Create();
        var rows = await conn.ExecuteAsync("DELETE FROM Organizations WHERE Id = @Id", new { Id = id });
        return rows > 0;
    }

    private static string BuildWhere(OrganizationFilterDto f)
    {
        var w = " WHERE 1=1";
        if (!string.IsNullOrEmpty(f.Status)) w += " AND o.Status = @Status";
        if (!string.IsNullOrEmpty(f.Search))
            w += " AND (o.Name ILIKE '%' || @Search || '%' OR o.City ILIKE '%' || @Search || '%')";
        return w;
    }
}
