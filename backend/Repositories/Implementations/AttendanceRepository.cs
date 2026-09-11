using Dapper;
using SiteSync.API.Data;
using SiteSync.API.DTOs.Attendance;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Repositories.Implementations;

public class AttendanceRepository : IAttendanceRepository
{
    private readonly IDbConnectionFactory _db;
    public AttendanceRepository(IDbConnectionFactory db) => _db = db;

    public async Task<IEnumerable<AttendanceRecord>> GetByFilterAsync(int orgId, AttendanceFilterDto filter)
    {
        using var conn = _db.Create();
        var sql = @"SELECT a.*, u.FullName AS UserName, p.Name AS ProjectName,
                           m.FullName AS MarkedByName
                    FROM Attendance a
                    INNER JOIN Users u ON u.Id = a.UserId
                    LEFT JOIN Projects p ON p.Id = a.ProjectId
                    LEFT JOIN Users m ON m.Id = a.MarkedBy
                    WHERE a.OrgId = @OrgId" + BuildWhere(filter) + @"
                    ORDER BY a.Date DESC, u.FullName";
        var offset = Math.Max(0, (filter.Page - 1) * filter.PageSize);
        sql += " LIMIT @PageSize OFFSET @Offset";
        return await conn.QueryAsync<AttendanceRecord>(sql,
            new { 
                OrgId = orgId, 
                filter.UserId, 
                filter.ProjectId, 
                filter.StartDate, 
                filter.EndDate, 
                filter.Status,
                PageSize = filter.PageSize,
                Offset = offset
            });
    }

    public async Task<int> GetCountAsync(int orgId, AttendanceFilterDto filter)
    {
        using var conn = _db.Create();
        var sql = "SELECT COUNT(*) FROM Attendance a WHERE a.OrgId = @OrgId" + BuildWhere(filter);
        return await conn.ExecuteScalarAsync<int>(sql,
            new { OrgId = orgId, filter.UserId, filter.ProjectId, filter.StartDate, filter.EndDate, filter.Status });
    }

    public async Task<AttendanceRecord?> GetByIdAsync(int id)
    {
        using var conn = _db.Create();
        return await conn.QueryFirstOrDefaultAsync<AttendanceRecord>(@"
            SELECT a.*, u.FullName AS UserName, p.Name AS ProjectName
            FROM Attendance a
            INNER JOIN Users u ON u.Id = a.UserId
            LEFT JOIN Projects p ON p.Id = a.ProjectId
            WHERE a.Id = @Id", new { Id = id });
    }

    public async Task<bool> UpsertAsync(AttendanceRecord record)
    {
        using var conn = _db.Create();
        var rows = await conn.ExecuteAsync(@"
            INSERT INTO Attendance (OrgId, UserId, ProjectId, Date, Status, HoursWorked, MarkedBy, Notes)
            VALUES (@OrgId, @UserId, @ProjectId, @Date, @Status, @HoursWorked, @MarkedBy, @Notes)
            ON CONFLICT (UserId, Date) DO UPDATE SET
                Status = EXCLUDED.Status,
                HoursWorked = EXCLUDED.HoursWorked,
                ProjectId = EXCLUDED.ProjectId,
                MarkedBy = EXCLUDED.MarkedBy,
                Notes = EXCLUDED.Notes",
            record);
        return rows > 0;
    }

    public async Task<int> BulkUpsertAsync(IEnumerable<AttendanceRecord> records)
    {
        var list = records?.ToList();
        if (list == null || list.Count == 0) return 0;

        using var conn = _db.Create();
        if (conn.State != System.Data.ConnectionState.Open) conn.Open();
        using var tx = conn.BeginTransaction();
        try
        {
            const string sql = @"
                INSERT INTO Attendance (OrgId, UserId, ProjectId, Date, Status, HoursWorked, MarkedBy, Notes)
                VALUES (@OrgId, @UserId, @ProjectId, @Date, @Status, @HoursWorked, @MarkedBy, @Notes)
                ON CONFLICT (UserId, Date) DO UPDATE SET
                    Status = EXCLUDED.Status,
                    HoursWorked = EXCLUDED.HoursWorked,
                    ProjectId = EXCLUDED.ProjectId,
                    MarkedBy = EXCLUDED.MarkedBy,
                    Notes = EXCLUDED.Notes";

            var rows = await conn.ExecuteAsync(sql, list, tx);
            tx.Commit();
            return rows;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public async Task<AttendanceSummaryDto> GetSummaryAsync(int orgId, int userId, DateTime startDate, DateTime endDate)
    {
        using var conn = _db.Create();
        return await conn.QueryFirstAsync<AttendanceSummaryDto>(@"
            SELECT
                CAST(COUNT(*) AS INT) AS TotalDays,
                CAST(COALESCE(SUM(CASE WHEN Status = 'PRESENT' THEN 1 ELSE 0 END), 0) AS INT) AS PresentDays,
                CAST(COALESCE(SUM(CASE WHEN Status = 'ABSENT' THEN 1 ELSE 0 END), 0) AS INT) AS AbsentDays,
                CAST(COALESCE(SUM(CASE WHEN Status = 'HALF_DAY' THEN 1 ELSE 0 END), 0) AS INT) AS HalfDays,
                CAST(COALESCE(SUM(CASE WHEN Status = 'LEAVE' THEN 1 ELSE 0 END), 0) AS INT) AS LeaveDays,
                CAST(COALESCE(SUM(CASE WHEN Status = 'LATE' THEN 1 ELSE 0 END), 0) AS INT) AS LateDays,
                COALESCE(SUM(HoursWorked), 0) AS TotalHoursWorked
            FROM Attendance
            WHERE OrgId = @OrgId AND UserId = @UserId
              AND Date >= @StartDate AND Date <= @EndDate",
            new { OrgId = orgId, UserId = userId, StartDate = startDate.Date, EndDate = endDate.Date });
    }

    public async Task<int> GetPresentCountAsync(int orgId, DateTime date, int? projectId = null)
    {
        using var conn = _db.Create();
        var sql = "SELECT COUNT(*) FROM Attendance WHERE OrgId = @OrgId AND Date = @Date AND Status IN ('PRESENT','LATE')";
        if (projectId.HasValue) sql += " AND ProjectId = @ProjectId";
        return await conn.ExecuteScalarAsync<int>(sql, new { OrgId = orgId, Date = date.Date, ProjectId = projectId });
    }

    public async Task<int> GetAbsentCountAsync(int orgId, DateTime date, int? projectId = null)
    {
        using var conn = _db.Create();
        var sql = "SELECT COUNT(*) FROM Attendance WHERE OrgId = @OrgId AND Date = @Date AND Status = 'ABSENT'";
        if (projectId.HasValue) sql += " AND ProjectId = @ProjectId";
        return await conn.ExecuteScalarAsync<int>(sql, new { OrgId = orgId, Date = date.Date, ProjectId = projectId });
    }

    private static string BuildWhere(AttendanceFilterDto f)
    {
        var w = "";
        if (f.UserId.HasValue) w += " AND a.UserId = @UserId";
        if (f.ProjectId.HasValue) w += " AND a.ProjectId = @ProjectId";
        if (f.StartDate.HasValue) w += " AND a.Date >= @StartDate::date";
        if (f.EndDate.HasValue) w += " AND a.Date <= @EndDate::date";
        if (!string.IsNullOrEmpty(f.Status)) w += " AND a.Status = @Status";
        return w;
    }
}
