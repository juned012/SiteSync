using Dapper;
using SiteSync.API.Data;
using SiteSync.API.DTOs.Reports;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Repositories.Implementations;

public class DailyReportRepository : IDailyReportRepository
{
    private readonly IDbConnectionFactory _db;
    public DailyReportRepository(IDbConnectionFactory db) => _db = db;

    private const string BaseSelect = @"
        SELECT dr.*, p.Name AS ProjectName, u.FullName AS SubmittedByName
        FROM DailyReports dr
        INNER JOIN Projects p ON p.Id = dr.ProjectId
        INNER JOIN Users u ON u.Id = dr.SubmittedBy";

    public async Task<DailyReport?> GetByIdAsync(int id)
    {
        using var conn = _db.Create();
        return await conn.QueryFirstOrDefaultAsync<DailyReport>(BaseSelect + " WHERE dr.Id = @Id", new { Id = id });
    }

    public async Task<IEnumerable<DailyReport>> GetByFilterAsync(int orgId, DailyReportFilterDto filter)
    {
        using var conn = _db.Create();
        var sql = BaseSelect + " WHERE dr.OrgId = @OrgId" + BuildWhere(filter) + " ORDER BY dr.ReportDate DESC, dr.Id DESC";
        var offset = Math.Max(0, (filter.Page - 1) * filter.PageSize);
        sql += " LIMIT @PageSize OFFSET @Offset";
        return await conn.QueryAsync<DailyReport>(sql, new { 
            OrgId = orgId, 
            filter.ProjectId, 
            filter.StartDate, 
            filter.EndDate, 
            filter.SubmittedBy,
            Search = filter.Search?.Trim(),
            PageSize = filter.PageSize,
            Offset = offset
        });
    }

    public async Task<int> GetCountAsync(int orgId, DailyReportFilterDto filter)
    {
        using var conn = _db.Create();
        var sql = @"
            SELECT COUNT(*)
            FROM DailyReports dr
            INNER JOIN Projects p ON p.Id = dr.ProjectId
            INNER JOIN Users u ON u.Id = dr.SubmittedBy
            WHERE dr.OrgId = @OrgId" + BuildWhere(filter);
        return await conn.ExecuteScalarAsync<int>(sql, new {
            OrgId = orgId,
            filter.ProjectId,
            filter.StartDate,
            filter.EndDate,
            filter.SubmittedBy,
            Search = filter.Search?.Trim()
        });
    }

    public async Task<int> CreateAsync(DailyReport report)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO DailyReports (OrgId, ProjectId, ReportDate, WorkCompleted, WorkInProgress,
                LabourCount, AttendanceSummary, MaterialsUsed, Issues, Delays, Weather, PlannedWork, SubmittedBy)
            VALUES (@OrgId, @ProjectId, @ReportDate, @WorkCompleted, @WorkInProgress,
                @LabourCount, @AttendanceSummary, @MaterialsUsed, @Issues, @Delays, @Weather, @PlannedWork, @SubmittedBy)
            RETURNING Id", report);
    }

    public async Task<bool> UpdateAsync(DailyReport report)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync(@"
            UPDATE DailyReports SET ProjectId = @ProjectId, ReportDate = @ReportDate,
                WorkCompleted = @WorkCompleted, WorkInProgress = @WorkInProgress,
                LabourCount = @LabourCount, AttendanceSummary = @AttendanceSummary,
                MaterialsUsed = @MaterialsUsed, Issues = @Issues, Delays = @Delays,
                Weather = @Weather, PlannedWork = @PlannedWork, UpdatedAt = CURRENT_TIMESTAMP
            WHERE Id = @Id", report) > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync("DELETE FROM DailyReports WHERE Id = @Id", new { Id = id }) > 0;
    }

    private static string BuildWhere(DailyReportFilterDto f)
    {
        var w = "";
        if (f.ProjectId.HasValue) w += " AND dr.ProjectId = @ProjectId";
        if (f.StartDate.HasValue) w += " AND dr.ReportDate >= @StartDate";
        if (f.EndDate.HasValue) w += " AND dr.ReportDate <= @EndDate";
        if (f.SubmittedBy.HasValue) w += " AND dr.SubmittedBy = @SubmittedBy";
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            w += @" AND (
                p.Name ILIKE '%' || @Search || '%'
                OR u.FullName ILIKE '%' || @Search || '%'
                OR COALESCE(dr.WorkCompleted, '') ILIKE '%' || @Search || '%'
                OR COALESCE(dr.WorkInProgress, '') ILIKE '%' || @Search || '%'
                OR COALESCE(dr.MaterialsUsed, '') ILIKE '%' || @Search || '%'
                OR COALESCE(dr.Issues, '') ILIKE '%' || @Search || '%'
                OR COALESCE(dr.Delays, '') ILIKE '%' || @Search || '%'
                OR COALESCE(dr.PlannedWork, '') ILIKE '%' || @Search || '%'
                OR COALESCE(dr.Weather, '') ILIKE '%' || @Search || '%'
            )";
        }
        return w;
    }
}
