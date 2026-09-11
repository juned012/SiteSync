using Dapper;
using SiteSync.API.Data;
using SiteSync.API.DTOs.Issues;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Repositories.Implementations;

public class SiteIssueRepository : ISiteIssueRepository
{
    private readonly IDbConnectionFactory _db;
    public SiteIssueRepository(IDbConnectionFactory db) => _db = db;

    private const string BaseSelect = @"
        SELECT si.*, p.Name AS ProjectName, rb.FullName AS ReportedByName, at.FullName AS AssignedToName
        FROM SiteIssues si
        INNER JOIN Projects p ON p.Id = si.ProjectId
        INNER JOIN Users rb ON rb.Id = si.ReportedBy
        LEFT JOIN Users at ON at.Id = si.AssignedTo";

    public async Task<SiteIssue?> GetByIdAsync(int id)
    {
        using var conn = _db.Create();
        return await conn.QueryFirstOrDefaultAsync<SiteIssue>(BaseSelect + " WHERE si.Id = @Id", new { Id = id });
    }

    public async Task<IEnumerable<SiteIssue>> GetByFilterAsync(int orgId, IssueFilterDto filter)
    {
        using var conn = _db.Create();
        var sql = BaseSelect + " WHERE si.OrgId = @OrgId" + BuildWhere(filter) + " ORDER BY si.CreatedAt DESC";
        var offset = Math.Max(0, (filter.Page - 1) * filter.PageSize);
        sql += " LIMIT @PageSize OFFSET @Offset";
        return await conn.QueryAsync<SiteIssue>(sql, new { 
            OrgId = orgId, 
            filter.ProjectId, 
            filter.Status, 
            filter.Priority,
            PageSize = filter.PageSize,
            Offset = offset
        });
    }

    public async Task<int> GetCountAsync(int orgId, IssueFilterDto filter)
    {
        using var conn = _db.Create();
        var sql = "SELECT COUNT(*) FROM SiteIssues si WHERE si.OrgId = @OrgId" + BuildWhere(filter);
        return await conn.ExecuteScalarAsync<int>(sql, new { OrgId = orgId, filter.ProjectId, filter.Status, filter.Priority });
    }

    public async Task<int> CreateAsync(SiteIssue issue)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO SiteIssues (OrgId, ProjectId, Title, Description, Priority, Status, ReportedBy, AssignedTo)
            VALUES (@OrgId, @ProjectId, @Title, @Description, @Priority, @Status, @ReportedBy, @AssignedTo)
            RETURNING Id", issue);
    }

    public async Task<bool> UpdateAsync(SiteIssue issue)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync(@"
            UPDATE SiteIssues SET Title = @Title, Description = @Description, Priority = @Priority,
                Status = @Status, AssignedTo = @AssignedTo, ResolutionNotes = @ResolutionNotes,
                UpdatedAt = CURRENT_TIMESTAMP
            WHERE Id = @Id", issue) > 0;
    }

    public async Task<bool> UpdateStatusAsync(int id, string status, string? resolutionNotes)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync(@"
            UPDATE SiteIssues SET Status = @Status, ResolutionNotes = @Notes, UpdatedAt = CURRENT_TIMESTAMP
            WHERE Id = @Id", new { Id = id, Status = status, Notes = resolutionNotes }) > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync("DELETE FROM SiteIssues WHERE Id = @Id", new { Id = id }) > 0;
    }

    public async Task<int> GetCriticalCountAsync(int orgId)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM SiteIssues WHERE OrgId = @OrgId AND Priority = 'CRITICAL' AND Status IN ('OPEN','IN_PROGRESS')",
            new { OrgId = orgId });
    }

    private static string BuildWhere(IssueFilterDto f)
    {
        var w = "";
        if (f.ProjectId.HasValue) w += " AND si.ProjectId = @ProjectId";
        if (!string.IsNullOrEmpty(f.Status)) w += " AND si.Status = @Status";
        if (!string.IsNullOrEmpty(f.Priority)) w += " AND si.Priority = @Priority";
        return w;
    }
}
