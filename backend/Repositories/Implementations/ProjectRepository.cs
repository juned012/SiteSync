using Dapper;
using SiteSync.API.Data;
using SiteSync.API.DTOs.Projects;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Repositories.Implementations;

public class ProjectRepository : IProjectRepository
{
    private readonly IDbConnectionFactory _db;
    public ProjectRepository(IDbConnectionFactory db) => _db = db;

    private const string BaseSelect = @"
        SELECT p.*,
               COALESCE((SELECT SUM(Amount) FROM Expenses WHERE ProjectId = p.Id), 0) AS TotalExpenses,
               (SELECT COUNT(*) FROM ProjectAssignments WHERE ProjectId = p.Id) AS TeamCount,
               (SELECT COUNT(*) FROM Tasks WHERE ProjectId = p.Id) AS TaskCount
        FROM Projects p";

    public async Task<Project?> GetByIdAsync(int id)
    {
        using var conn = _db.Create();
        return await conn.QueryFirstOrDefaultAsync<Project>(BaseSelect + " WHERE p.Id = @Id", new { Id = id });
    }

    public async Task<IEnumerable<Project>> GetByOrgIdAsync(int orgId, ProjectFilterDto? filter = null)
    {
        using var conn = _db.Create();
        filter ??= new ProjectFilterDto();
        var offset = (filter.Page - 1) * filter.PageSize;
        var sql = BaseSelect + " WHERE (@OrgId <= 0 OR p.OrgId = @OrgId)" + BuildWhere(filter) + " ORDER BY p.CreatedAt DESC LIMIT @PageSize OFFSET @Offset";
        return await conn.QueryAsync<Project>(sql, new { OrgId = orgId, filter.Status, filter.Search, PageSize = filter.PageSize, Offset = offset });
    }

    public async Task<int> GetCountByOrgAsync(int orgId, ProjectFilterDto? filter = null)
    {
        using var conn = _db.Create();
        filter ??= new ProjectFilterDto();
        var sql = "SELECT COUNT(*) FROM Projects p WHERE (@OrgId <= 0 OR p.OrgId = @OrgId)" + BuildWhere(filter);
        return await conn.ExecuteScalarAsync<int>(sql, new { OrgId = orgId, filter.Status, filter.Search });
    }

    public async Task<IEnumerable<Project>> GetByUserAssignmentAsync(int userId)
    {
        using var conn = _db.Create();
        return await conn.QueryAsync<Project>(BaseSelect + @"
            INNER JOIN ProjectAssignments pa ON pa.ProjectId = p.Id
            WHERE pa.UserId = @UserId ORDER BY p.CreatedAt DESC", new { UserId = userId });
    }

    public async Task<int> CreateAsync(Project project)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO Projects (OrgId, ProjectCode, Name, ClientName, ClientPhone, ClientEmail,
                                  ProjectType, Address, City, Description, StartDate,
                                  ExpectedEndDate, Budget, Status)
            VALUES (@OrgId, @ProjectCode, @Name, @ClientName, @ClientPhone, @ClientEmail,
                    @ProjectType, @Address, @City, @Description, @StartDate,
                    @ExpectedEndDate, @Budget, @Status)
            RETURNING Id", project);
    }

    public async Task<bool> UpdateAsync(Project project)
    {
        using var conn = _db.Create();
        var rows = await conn.ExecuteAsync(@"
            UPDATE Projects SET
                Name = @Name, ClientName = @ClientName,
                ClientPhone = @ClientPhone, ClientEmail = @ClientEmail, ProjectType = @ProjectType,
                Address = @Address, City = @City, Description = @Description,
                StartDate = @StartDate, ExpectedEndDate = @ExpectedEndDate,
                ActualEndDate = @ActualEndDate, Budget = @Budget,
                Progress = @Progress, Status = @Status, UpdatedAt = CURRENT_TIMESTAMP
            WHERE Id = @Id", project);
        return rows > 0;
    }

    public async Task<bool> UpdateProgressAsync(int id, int progress, string status)
    {
        using var conn = _db.Create();
        var rows = await conn.ExecuteAsync(@"
            UPDATE Projects SET Progress = @Progress, Status = @Status, UpdatedAt = CURRENT_TIMESTAMP
            WHERE Id = @Id", new { Id = id, Progress = progress, Status = status });
        return rows > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var conn = _db.Create();
        if (conn.State != System.Data.ConnectionState.Open)
            conn.Open();

        using var tx = conn.BeginTransaction();
        try
        {
            // 1. Delete task comments for tasks of this project
            await conn.ExecuteAsync(@"
                DELETE FROM TaskComments 
                WHERE TaskId IN (SELECT Id FROM Tasks WHERE ProjectId = @Id)", new { Id = id }, tx);

            // 2. Delete tasks belonging to this project
            await conn.ExecuteAsync("DELETE FROM Tasks WHERE ProjectId = @Id", new { Id = id }, tx);

            // 3. Delete site issues belonging to this project
            await conn.ExecuteAsync("DELETE FROM SiteIssues WHERE ProjectId = @Id", new { Id = id }, tx);

            // 4. Delete daily reports belonging to this project
            await conn.ExecuteAsync("DELETE FROM DailyReports WHERE ProjectId = @Id", new { Id = id }, tx);

            // 5. Delete material requests for this project
            await conn.ExecuteAsync("DELETE FROM MaterialRequests WHERE ProjectId = @Id", new { Id = id }, tx);

            // 6. Delete attendance logs linked to this project
            await conn.ExecuteAsync("DELETE FROM Attendance WHERE ProjectId = @Id", new { Id = id }, tx);

            // 7. Delete expenses linked to this project
            await conn.ExecuteAsync("DELETE FROM Expenses WHERE ProjectId = @Id", new { Id = id }, tx);

            // 8. Delete wage payments linked to this project
            await conn.ExecuteAsync("DELETE FROM Payments WHERE ProjectId = @Id", new { Id = id }, tx);

            // 9. Delete documents linked to this project
            await conn.ExecuteAsync("DELETE FROM Documents WHERE ProjectId = @Id", new { Id = id }, tx);

            // 10. Unlink stock movements
            await conn.ExecuteAsync("UPDATE StockMovements SET ProjectId = NULL WHERE ProjectId = @Id", new { Id = id }, tx);

            // 11. Unlink announcements
            await conn.ExecuteAsync("UPDATE Announcements SET ProjectId = NULL WHERE ProjectId = @Id", new { Id = id }, tx);

            // 12. Delete project assignments
            await conn.ExecuteAsync("DELETE FROM ProjectAssignments WHERE ProjectId = @Id", new { Id = id }, tx);

            // 13. Finally delete the project record
            var rows = await conn.ExecuteAsync("DELETE FROM Projects WHERE Id = @Id", new { Id = id }, tx);

            tx.Commit();
            return rows > 0;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public async Task<bool> AssignUserAsync(int projectId, int userId)
    {
        using var conn = _db.Create();
        try
        {
            await conn.ExecuteAsync(@"
                INSERT INTO ProjectAssignments (ProjectId, UserId) VALUES (@ProjectId, @UserId)
                ON CONFLICT (ProjectId, UserId) DO NOTHING",
                new { ProjectId = projectId, UserId = userId });
            return true;
        }
        catch { return false; }
    }

    public async Task<bool> UnassignUserAsync(int projectId, int userId)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync(
            "DELETE FROM ProjectAssignments WHERE ProjectId = @ProjectId AND UserId = @UserId",
            new { ProjectId = projectId, UserId = userId }) > 0;
    }

    public async Task<IEnumerable<ProjectAssignment>> GetAssignmentsAsync(int projectId)
    {
        using var conn = _db.Create();
        return await conn.QueryAsync<ProjectAssignment>(@"
            SELECT pa.*, u.FullName AS UserName, u.Role AS UserRole
            FROM ProjectAssignments pa
            INNER JOIN Users u ON u.Id = pa.UserId
            WHERE pa.ProjectId = @ProjectId
            ORDER BY u.Role, u.FullName", new { ProjectId = projectId });
    }

    public async Task<bool> IsUserAssignedAsync(int projectId, int userId)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<bool>(
            "SELECT EXISTS(SELECT 1 FROM ProjectAssignments WHERE ProjectId = @P AND UserId = @U)",
            new { P = projectId, U = userId });
    }

    public async Task<string> GenerateNextProjectCodeAsync(int orgId)
    {
        using var conn = _db.Create();
        var year = DateTime.UtcNow.Year;
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        var rng = new Random();
        string code;
        int exists;

        do
        {
            var randPart = new string(Enumerable.Range(0, 4).Select(_ => chars[rng.Next(chars.Length)]).ToArray());
            code = $"PRJ-{year}-{randPart}";
            exists = await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM Projects WHERE OrgId = @OrgId AND ProjectCode = @Code",
                new { OrgId = orgId, Code = code });
        } while (exists > 0);

        return code;
    }

    public async Task<ProjectDependencySummary> GetDependencySummaryAsync(int projectId)
    {
        using var conn = _db.Create();
        var sql = @"
            SELECT 
                (SELECT COUNT(*) FROM Tasks WHERE ProjectId = @Id) AS TaskCount,
                (SELECT COUNT(*) FROM Expenses WHERE ProjectId = @Id) AS ExpenseCount,
                (SELECT COUNT(*) FROM DailyReports WHERE ProjectId = @Id) AS DailyReportCount,
                (SELECT COUNT(*) FROM SiteIssues WHERE ProjectId = @Id) AS SiteIssueCount,
                (SELECT COUNT(*) FROM Attendance WHERE ProjectId = @Id) AS AttendanceCount,
                (SELECT COUNT(*) FROM Documents WHERE ProjectId = @Id) AS DocumentCount,
                (SELECT COUNT(*) FROM MaterialRequests WHERE ProjectId = @Id) AS MaterialRequestCount,
                (SELECT COUNT(*) FROM StockMovements WHERE ProjectId = @Id) AS StockMovementCount,
                (SELECT COUNT(*) FROM ProjectAssignments WHERE ProjectId = @Id) AS TeamAssignmentCount";

        return await conn.QuerySingleAsync<ProjectDependencySummary>(sql, new { Id = projectId });
    }

    public async Task<ILookup<int, (int ProjectId, string ProjectName)>> GetProjectsByUserIdsAsync(IEnumerable<int> userIds)
    {
        var idList = userIds?.Distinct().ToList();
        if (idList == null || idList.Count == 0)
            return Enumerable.Empty<(int, (int, string))>().ToLookup(x => x.Item1, x => x.Item2);

        using var conn = _db.Create();
        var rows = await conn.QueryAsync<(int UserId, int ProjectId, string ProjectName)>(@"
            SELECT pa.UserId, p.Id AS ProjectId, p.Name AS ProjectName
            FROM ProjectAssignments pa
            INNER JOIN Projects p ON p.Id = pa.ProjectId
            WHERE pa.UserId = ANY(@UserIds)", new { UserIds = idList.ToArray() });

        return rows.ToLookup(r => r.UserId, r => (r.ProjectId, r.ProjectName));
    }

    private static string BuildWhere(ProjectFilterDto f)
    {
        var w = "";
        if (!string.IsNullOrEmpty(f.Status)) w += " AND p.Status = @Status";
        if (!string.IsNullOrEmpty(f.Search))
            w += " AND (p.Name ILIKE '%' || @Search || '%' OR p.ClientName ILIKE '%' || @Search || '%' OR p.ProjectCode ILIKE '%' || @Search || '%')";
        return w;
    }
}
