using Dapper;
using SiteSync.API.Data;
using SiteSync.API.DTOs.Tasks;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Repositories.Implementations;

public class TaskRepository : ITaskRepository
{
    private readonly IDbConnectionFactory _db;
    public TaskRepository(IDbConnectionFactory db) => _db = db;

    private const string BaseSelect = @"
        SELECT t.*, p.Name AS ProjectName,
               ato.FullName AS AssignedToName, aby.FullName AS AssignedByName
        FROM Tasks t
        INNER JOIN Projects p ON p.Id = t.ProjectId
        LEFT JOIN Users ato ON ato.Id = t.AssignedTo
        LEFT JOIN Users aby ON aby.Id = t.AssignedBy";

    public async Task<TaskItem?> GetByIdAsync(int id)
    {
        using var conn = _db.Create();
        return await conn.QueryFirstOrDefaultAsync<TaskItem>(BaseSelect + " WHERE t.Id = @Id", new { Id = id });
    }

    public async Task<IEnumerable<TaskItem>> GetByFilterAsync(int orgId, TaskFilterDto filter)
    {
        using var conn = _db.Create();
        var sql = BaseSelect + " WHERE t.OrgId = @OrgId" + BuildWhere(filter) + " ORDER BY t.CreatedAt DESC";
        var offset = Math.Max(0, (filter.Page - 1) * filter.PageSize);
        sql += " LIMIT @PageSize OFFSET @Offset";
        return await conn.QueryAsync<TaskItem>(sql, new { 
            OrgId = orgId, 
            filter.ProjectId, 
            filter.AssignedTo, 
            filter.Status, 
            filter.Priority, 
            filter.Search,
            PageSize = filter.PageSize,
            Offset = offset
        });
    }

    public async Task<int> GetCountAsync(int orgId, TaskFilterDto filter)
    {
        using var conn = _db.Create();
        var sql = "SELECT COUNT(*) FROM Tasks t WHERE t.OrgId = @OrgId" + BuildWhere(filter);
        return await conn.ExecuteScalarAsync<int>(sql, new { OrgId = orgId, filter.ProjectId, filter.AssignedTo, filter.Status, filter.Priority, filter.Search });
    }

    public async Task<int> CreateAsync(TaskItem task)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO Tasks (OrgId, ProjectId, Title, Description, AssignedTo, AssignedBy,
                               Priority, Status, Progress, StartDate, DueDate)
            VALUES (@OrgId, @ProjectId, @Title, @Description, @AssignedTo, @AssignedBy,
                    @Priority, @Status, @Progress, @StartDate, @DueDate)
            RETURNING Id", task);
    }

    public async Task<bool> UpdateAsync(TaskItem task)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync(@"
            UPDATE Tasks SET Title = @Title, Description = @Description,
                AssignedTo = @AssignedTo, Priority = @Priority, Status = @Status,
                Progress = @Progress, StartDate = @StartDate, DueDate = @DueDate,
                CompletionDate = @CompletionDate, UpdatedAt = CURRENT_TIMESTAMP
            WHERE Id = @Id", task) > 0;
    }

    public async Task<bool> UpdateStatusAsync(int id, string status, int? progress)
    {
        using var conn = _db.Create();
        var sql = "UPDATE Tasks SET Status = @Status";
        if (progress.HasValue) sql += ", Progress = @Progress";
        if (status == "COMPLETED") sql += ", CompletionDate = CURRENT_DATE";
        sql += ", UpdatedAt = CURRENT_TIMESTAMP WHERE Id = @Id";
        return await conn.ExecuteAsync(sql, new { Id = id, Status = status, Progress = progress }) > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync("DELETE FROM Tasks WHERE Id = @Id", new { Id = id }) > 0;
    }

    public async Task<IEnumerable<TaskComment>> GetCommentsAsync(int taskId)
    {
        using var conn = _db.Create();
        return await conn.QueryAsync<TaskComment>(@"
            SELECT tc.*, u.FullName AS UserName
            FROM TaskComments tc
            INNER JOIN Users u ON u.Id = tc.UserId
            WHERE tc.TaskId = @TaskId ORDER BY tc.CreatedAt DESC",
            new { TaskId = taskId });
    }

    public async Task<int> AddCommentAsync(TaskComment comment)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO TaskComments (TaskId, UserId, Comment)
            VALUES (@TaskId, @UserId, @Comment)
            RETURNING Id", comment);
    }

    public async Task<int> GetOverdueCountAsync(int orgId, int? userId = null)
    {
        using var conn = _db.Create();
        var sql = @"SELECT COUNT(*) FROM Tasks
                    WHERE OrgId = @OrgId AND Status != 'COMPLETED'
                      AND DueDate < CURRENT_DATE";
        if (userId.HasValue) sql += " AND AssignedTo = @UserId";
        return await conn.ExecuteScalarAsync<int>(sql, new { OrgId = orgId, UserId = userId });
    }

    private static string BuildWhere(TaskFilterDto f)
    {
        var w = "";
        if (f.ProjectId.HasValue) w += " AND t.ProjectId = @ProjectId";
        if (f.AssignedTo.HasValue) w += " AND t.AssignedTo = @AssignedTo";
        if (!string.IsNullOrEmpty(f.Status)) w += " AND t.Status = @Status";
        if (!string.IsNullOrEmpty(f.Priority)) w += " AND t.Priority = @Priority";
        if (f.Overdue == true) w += " AND t.DueDate < CURRENT_DATE AND t.Status != 'COMPLETED'";
        if (!string.IsNullOrEmpty(f.Search)) w += " AND (t.Title ILIKE '%' || @Search || '%')";
        return w;
    }
}
