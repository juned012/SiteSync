using Dapper;
using SiteSync.API.Data;
using SiteSync.API.DTOs.Expenses;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Repositories.Implementations;

public class ExpenseRepository : IExpenseRepository
{
    private readonly IDbConnectionFactory _db;
    public ExpenseRepository(IDbConnectionFactory db) => _db = db;

    private const string BaseSelect = @"
        SELECT e.*, p.Name AS ProjectName, u.FullName AS AddedByName
        FROM Expenses e
        LEFT JOIN Projects p ON p.Id = e.ProjectId
        LEFT JOIN Users u ON u.Id = e.AddedBy";

    public async Task<Expense?> GetByIdAsync(int id)
    {
        using var conn = _db.Create();
        return await conn.QueryFirstOrDefaultAsync<Expense>(BaseSelect + " WHERE e.Id = @Id", new { Id = id });
    }

    public async Task<IEnumerable<Expense>> GetByFilterAsync(int orgId, ExpenseFilterDto filter)
    {
        using var conn = _db.Create();
        var sql = BaseSelect + " WHERE e.OrgId = @OrgId" + BuildWhere(filter) + " ORDER BY e.Date DESC";
        var offset = Math.Max(0, (filter.Page - 1) * filter.PageSize);
        sql += " LIMIT @PageSize OFFSET @Offset";
        return await conn.QueryAsync<Expense>(sql, new { 
            OrgId = orgId, 
            filter.ProjectId, 
            filter.Category, 
            filter.StartDate, 
            filter.EndDate, 
            filter.Search,
            PageSize = filter.PageSize,
            Offset = offset
        });
    }

    public async Task<int> GetCountAsync(int orgId, ExpenseFilterDto filter)
    {
        using var conn = _db.Create();
        var sql = "SELECT COUNT(*) FROM Expenses e WHERE e.OrgId = @OrgId" + BuildWhere(filter);
        return await conn.ExecuteScalarAsync<int>(sql, new { OrgId = orgId, filter.ProjectId, filter.Category, filter.StartDate, filter.EndDate, filter.Search });
    }

    public async Task<int> CreateAsync(Expense expense)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO Expenses (OrgId, ProjectId, Category, Amount, Date, PaymentMethod, Description, ApprovalStatus, AddedBy)
            VALUES (@OrgId, @ProjectId, @Category, @Amount, @Date, @PaymentMethod, @Description, @ApprovalStatus, @AddedBy)
            RETURNING Id", expense);
    }

    public async Task<bool> UpdateAsync(Expense expense)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync(@"
            UPDATE Expenses SET ProjectId = @ProjectId, Category = @Category, Amount = @Amount,
                Date = @Date, PaymentMethod = @PaymentMethod, Description = @Description,
                ApprovalStatus = @ApprovalStatus, UpdatedAt = CURRENT_TIMESTAMP
            WHERE Id = @Id", expense) > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync("DELETE FROM Expenses WHERE Id = @Id", new { Id = id }) > 0;
    }

    public async Task<ExpenseSummaryDto> GetSummaryAsync(int orgId, int? projectId = null)
    {
        using var conn = _db.Create();
        var projectFilter = projectId.HasValue ? " AND ProjectId = @ProjectId" : "";
        var summary = new ExpenseSummaryDto
        {
            TotalExpenses = await conn.ExecuteScalarAsync<decimal>(
                $"SELECT COALESCE(SUM(Amount),0) FROM Expenses WHERE OrgId = @OrgId{projectFilter}",
                new { OrgId = orgId, ProjectId = projectId }),
            MonthlyExpenses = await conn.ExecuteScalarAsync<decimal>(
                $"SELECT COALESCE(SUM(Amount),0) FROM Expenses WHERE OrgId = @OrgId AND EXTRACT(MONTH FROM Date) = EXTRACT(MONTH FROM CURRENT_DATE) AND EXTRACT(YEAR FROM Date) = EXTRACT(YEAR FROM CURRENT_DATE){projectFilter}",
                new { OrgId = orgId, ProjectId = projectId }),
            ByCategory = (await conn.QueryAsync<CategoryExpenseDto>(
                $"SELECT Category, SUM(Amount) AS Amount, COUNT(*) AS Count FROM Expenses WHERE OrgId = @OrgId{projectFilter} GROUP BY Category ORDER BY Amount DESC",
                new { OrgId = orgId, ProjectId = projectId })).ToList()
        };
        return summary;
    }

    public async Task<decimal> GetTotalByProjectAsync(int projectId)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<decimal>(
            "SELECT COALESCE(SUM(Amount),0) FROM Expenses WHERE ProjectId = @ProjectId",
            new { ProjectId = projectId });
    }

    public async Task<decimal> GetMonthlyTotalAsync(int orgId, DateTime month)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<decimal>(
            "SELECT COALESCE(SUM(Amount),0) FROM Expenses WHERE OrgId = @OrgId AND EXTRACT(MONTH FROM Date) = @M AND EXTRACT(YEAR FROM Date) = @Y",
            new { OrgId = orgId, M = month.Month, Y = month.Year });
    }

    private static string BuildWhere(ExpenseFilterDto f)
    {
        var w = "";
        if (f.ProjectId.HasValue) w += " AND e.ProjectId = @ProjectId";
        if (!string.IsNullOrEmpty(f.Category)) w += " AND e.Category = @Category";
        if (f.StartDate.HasValue) w += " AND e.Date >= @StartDate";
        if (f.EndDate.HasValue) w += " AND e.Date <= @EndDate";
        if (!string.IsNullOrEmpty(f.Search)) w += " AND e.Description ILIKE '%' || @Search || '%'";
        return w;
    }
}
