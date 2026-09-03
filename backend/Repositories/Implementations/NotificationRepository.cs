using Dapper;
using SiteSync.API.Data;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Repositories.Implementations;

public class NotificationRepository : INotificationRepository
{
    private readonly IDbConnectionFactory _db;
    public NotificationRepository(IDbConnectionFactory db) => _db = db;

    public async Task<IEnumerable<Notification>> GetByUserIdAsync(int userId, int limit = 50)
    {
        using var conn = _db.Create();
        return await conn.QueryAsync<Notification>($@"
            SELECT * FROM Notifications WHERE UserId = @UserId ORDER BY CreatedAt DESC LIMIT {limit}",
            new { UserId = userId });
    }

    public async Task<int> GetUnreadCountAsync(int userId)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM Notifications WHERE UserId = @UserId AND IsRead = FALSE",
            new { UserId = userId });
    }

    public async Task<int> CreateAsync(Notification notification)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO Notifications (OrgId, UserId, Title, Message, Type, ReferenceEntity, ReferenceId)
            VALUES (@OrgId, @UserId, @Title, @Message, @Type, @ReferenceEntity, @ReferenceId)
            RETURNING Id", notification);
    }

    public async Task<int> CreateBatchAsync(IEnumerable<Notification> notifications)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync(@"
            INSERT INTO Notifications (OrgId, UserId, Title, Message, Type, ReferenceEntity, ReferenceId, IsRead, CreatedAt)
            VALUES (@OrgId, @UserId, @Title, @Message, @Type, @ReferenceEntity, @ReferenceId, @IsRead, CURRENT_TIMESTAMP)", notifications);
    }

    public async Task<bool> MarkAsReadAsync(int id, int userId)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync(
            "UPDATE Notifications SET IsRead = TRUE WHERE Id = @Id AND UserId = @UserId",
            new { Id = id, UserId = userId }) > 0;
    }

    public async Task<bool> MarkAllAsReadAsync(int userId)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync(
            "UPDATE Notifications SET IsRead = TRUE WHERE UserId = @UserId AND IsRead = FALSE",
            new { UserId = userId }) > 0;
    }

    public async Task<bool> DeleteAsync(int id, int userId)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync(
            "DELETE FROM Notifications WHERE Id = @Id AND UserId = @UserId",
            new { Id = id, UserId = userId }) > 0;
    }

    public async Task<bool> ClearAllAsync(int userId)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync(
            "DELETE FROM Notifications WHERE UserId = @UserId",
            new { UserId = userId }) > 0;
    }

    public async Task<IEnumerable<Announcement>> GetAnnouncementsAsync(int orgId, string? role = null, int? projectId = null)
    {
        using var conn = _db.Create();
        var sql = @"SELECT a.*, u.FullName AS CreatedByName, p.Name AS ProjectName
                    FROM Announcements a
                    INNER JOIN Users u ON u.Id = a.CreatedBy
                    LEFT JOIN Projects p ON p.Id = a.ProjectId";
        if (orgId > 0)
        {
            sql += " WHERE a.OrgId = @OrgId";
            if (!string.IsNullOrEmpty(role)) sql += " AND (a.TargetRole IS NULL OR a.TargetRole = @Role)";
            if (projectId.HasValue) sql += " AND (a.ProjectId IS NULL OR a.ProjectId = @ProjectId)";
        }
        else
        {
            if (!string.IsNullOrEmpty(role)) sql += " WHERE (a.TargetRole IS NULL OR a.TargetRole = @Role)";
        }
        sql += " ORDER BY a.CreatedAt DESC";
        return await conn.QueryAsync<Announcement>(sql, new { OrgId = orgId, Role = role, ProjectId = projectId });
    }

    public async Task<Announcement?> GetAnnouncementByIdAsync(int id)
    {
        using var conn = _db.Create();
        return await conn.QueryFirstOrDefaultAsync<Announcement>(@"
            SELECT a.*, u.FullName AS CreatedByName, p.Name AS ProjectName
            FROM Announcements a
            INNER JOIN Users u ON u.Id = a.CreatedBy
            LEFT JOIN Projects p ON p.Id = a.ProjectId
            WHERE a.Id = @Id", new { Id = id });
    }

    public async Task<int> CreateAnnouncementAsync(Announcement announcement)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO Announcements (OrgId, Title, Message, TargetRole, ProjectId, CreatedBy)
            VALUES (@OrgId, @Title, @Message, @TargetRole, @ProjectId, @CreatedBy)
            RETURNING Id", announcement);
    }

    public async Task<bool> DeleteAnnouncementAsync(int id, int orgId)
    {
        using var conn = _db.Create();
        await conn.ExecuteAsync(
            "DELETE FROM Notifications WHERE ReferenceEntity = 'Announcement' AND ReferenceId = @Id",
            new { Id = id });
        var sql = "DELETE FROM Announcements WHERE Id = @Id" + (orgId > 0 ? " AND OrgId = @OrgId" : "");
        return await conn.ExecuteAsync(sql, new { Id = id, OrgId = orgId }) > 0;
    }
}
