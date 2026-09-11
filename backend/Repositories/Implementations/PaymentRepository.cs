using Dapper;
using SiteSync.API.Data;
using SiteSync.API.DTOs.Payments;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Repositories.Implementations;

public class PaymentRepository : IPaymentRepository
{
    private readonly IDbConnectionFactory _db;
    public PaymentRepository(IDbConnectionFactory db) => _db = db;

    private const string BaseSelect = @"
        SELECT py.*, u.FullName AS UserName, p.Name AS ProjectName, pb.FullName AS PaidByName
        FROM Payments py
        INNER JOIN Users u ON u.Id = py.UserId
        LEFT JOIN Projects p ON p.Id = py.ProjectId
        LEFT JOIN Users pb ON pb.Id = py.PaidBy";

    public async Task<Payment?> GetByIdAsync(int id)
    {
        using var conn = _db.Create();
        return await conn.QueryFirstOrDefaultAsync<Payment>(BaseSelect + " WHERE py.Id = @Id", new { Id = id });
    }

    public async Task<IEnumerable<Payment>> GetByFilterAsync(int orgId, PaymentFilterDto filter)
    {
        using var conn = _db.Create();
        var sql = BaseSelect + " WHERE py.OrgId = @OrgId" + BuildWhere(filter) + " ORDER BY py.PaymentDate DESC";
        var offset = Math.Max(0, (filter.Page - 1) * filter.PageSize);
        sql += " LIMIT @PageSize OFFSET @Offset";
        return await conn.QueryAsync<Payment>(sql, new { 
            OrgId = orgId, 
            filter.UserId, 
            filter.ProjectId, 
            filter.PaymentType, 
            filter.StartDate, 
            filter.EndDate,
            PageSize = filter.PageSize,
            Offset = offset
        });
    }

    public async Task<int> GetCountAsync(int orgId, PaymentFilterDto filter)
    {
        using var conn = _db.Create();
        var sql = "SELECT COUNT(*) FROM Payments py WHERE py.OrgId = @OrgId" + BuildWhere(filter);
        return await conn.ExecuteScalarAsync<int>(sql, new { OrgId = orgId, filter.UserId, filter.ProjectId, filter.PaymentType, filter.StartDate, filter.EndDate });
    }

    public async Task<int> CreateAsync(Payment payment)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO Payments (OrgId, UserId, ProjectId, Amount, PaymentDate, PaymentType, PaymentMethod, ReferenceNumber, Notes, PaidBy)
            VALUES (@OrgId, @UserId, @ProjectId, @Amount, @PaymentDate, @PaymentType, @PaymentMethod, @ReferenceNumber, @Notes, @PaidBy)
            RETURNING Id", payment);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync("DELETE FROM Payments WHERE Id = @Id", new { Id = id }) > 0;
    }

    public async Task<decimal> GetTotalPaidToUserAsync(int userId, DateTime startDate, DateTime endDate)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<decimal>(
            "SELECT COALESCE(SUM(Amount),0) FROM Payments WHERE UserId = @UserId AND PaymentDate >= @S AND PaymentDate <= @E AND PaymentType != 'DEDUCTION'",
            new { UserId = userId, S = startDate, E = endDate });
    }

    public async Task<decimal> GetAdvancePaidToUserAsync(int userId, DateTime startDate, DateTime endDate)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<decimal>(
            "SELECT COALESCE(SUM(Amount),0) FROM Payments WHERE UserId = @UserId AND PaymentDate >= @S AND PaymentDate <= @E AND PaymentType = 'ADVANCE'",
            new { UserId = userId, S = startDate, E = endDate });
    }

    public async Task<IEnumerable<WageSummaryDto>> GetWageSummaryAsync(int orgId, DateTime startDate, DateTime endDate, int? projectId = null)
    {
        using var conn = _db.Create();
        var projectFilter = projectId.HasValue ? " AND u.Id IN (SELECT UserId FROM ProjectAssignments WHERE ProjectId = @ProjectId)" : "";
        return await conn.QueryAsync<WageSummaryDto>($@"
            SELECT u.Id AS UserId, u.FullName AS UserName, u.DailyWage,
                   CAST(COALESCE((SELECT COUNT(*) FROM Attendance WHERE UserId = u.Id AND Date >= @S AND Date <= @E AND Status IN ('PRESENT','LATE')), 0) AS INT) AS DaysWorked,
                   CAST(COALESCE((SELECT COUNT(*) FROM Attendance WHERE UserId = u.Id AND Date >= @S AND Date <= @E AND Status = 'HALF_DAY'), 0) AS INT) AS HalfDays,
                   0 AS TotalEarned,
                   COALESCE((SELECT SUM(Amount) FROM Payments WHERE UserId = u.Id AND PaymentDate >= @S AND PaymentDate <= @E AND PaymentType != 'DEDUCTION'), 0) AS TotalPaid,
                   COALESCE((SELECT SUM(Amount) FROM Payments WHERE UserId = u.Id AND PaymentDate >= @S AND PaymentDate <= @E AND PaymentType = 'ADVANCE'), 0) AS AdvancePaid,
                   0 AS PendingAmount
            FROM Users u
            WHERE u.OrgId = @OrgId AND u.Role IN ('LABOUR','SUPERVISOR') AND u.IsActive = TRUE{projectFilter}
            ORDER BY u.FullName",
            new { OrgId = orgId, S = startDate, E = endDate, ProjectId = projectId });
    }

    private static string BuildWhere(PaymentFilterDto f)
    {
        var w = "";
        if (f.UserId.HasValue) w += " AND py.UserId = @UserId";
        if (f.ProjectId.HasValue) w += " AND py.ProjectId = @ProjectId";
        if (!string.IsNullOrEmpty(f.PaymentType)) w += " AND py.PaymentType = @PaymentType";
        if (f.StartDate.HasValue) w += " AND py.PaymentDate >= @StartDate";
        if (f.EndDate.HasValue) w += " AND py.PaymentDate <= @EndDate";
        return w;
    }
}
