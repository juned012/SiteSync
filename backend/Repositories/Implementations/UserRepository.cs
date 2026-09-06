using Dapper;
using Npgsql;
using SiteSync.API.Common;
using SiteSync.API.Data;
using SiteSync.API.DTOs.Users;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Repositories.Implementations;

public class UserRepository : IUserRepository
{
    private readonly IDbConnectionFactory _db;
    public UserRepository(IDbConnectionFactory db) => _db = db;

    public async Task<User?> FindByUsernameOrEmailAsync(string identifier)
    {
        using var conn = _db.Create();
        return await conn.QueryFirstOrDefaultAsync<User>(@"
            SELECT u.*, o.Name AS OrgName
            FROM Users u
            LEFT JOIN Organizations o ON o.Id = u.OrgId
            WHERE (LOWER(TRIM(u.Username)) = LOWER(@Id) OR LOWER(TRIM(u.Email)) = LOWER(@Id) OR u.EmployeeId = @Id)
              AND u.IsActive = TRUE",
            new { Id = identifier?.Trim() ?? "" });
    }

    public async Task<User?> GetByIdAsync(int id)
    {
        using var conn = _db.Create();
        return await conn.QueryFirstOrDefaultAsync<User>(@"
            SELECT u.*, o.Name AS OrgName
            FROM Users u
            LEFT JOIN Organizations o ON o.Id = u.OrgId
            WHERE u.Id = @Id", new { Id = id });
    }

    public async Task<IEnumerable<User>> GetAllAsync(UserFilterDto filter)
    {
        using var conn = _db.Create();
        var sql = BuildUserQuery(filter, paginated: true);
        return await conn.QueryAsync<User>(sql, filter);
    }

    public async Task<int> GetCountAsync(UserFilterDto filter)
    {
        using var conn = _db.Create();
        var sql = BuildUserCountQuery(filter);
        return await conn.ExecuteScalarAsync<int>(sql, filter);
    }

    public async Task<IEnumerable<User>> GetByOrgIdAsync(int orgId, UserFilterDto? filter = null)
    {
        filter ??= new UserFilterDto();
        filter.OrgId = orgId;
        return await GetAllAsync(filter);
    }

    public async Task<int> CreateAsync(User user)
    {
        using var conn = _db.Create();
        try
        {
            return await conn.ExecuteScalarAsync<int>(@"
                INSERT INTO Users (OrgId, Username, Email, Phone, PasswordHash, FullName, Role,
                                   EmployeeId, Address, City, State, Skill, DailyWage,
                                   JoiningDate, EmergencyContact, IsActive, MustChangePassword)
                VALUES (@OrgId, @Username, @Email, @Phone, @PasswordHash, @FullName, @Role,
                        @EmployeeId, @Address, @City, @State, @Skill, @DailyWage,
                        @JoiningDate, @EmergencyContact, @IsActive, @MustChangePassword)
                RETURNING Id", user);
        }
        catch (PostgresException ex) when (ex.SqlState == "23505")
        {
            HandleUniqueViolation(ex);
            throw;
        }
    }

    public async Task<bool> UpdateAsync(User user)
    {
        using var conn = _db.Create();
        try
        {
            var rows = await conn.ExecuteAsync(@"
                UPDATE Users SET
                    Username = @Username, FullName = @FullName, Role = @Role, Email = @Email, Phone = @Phone,
                    Skill = @Skill, DailyWage = @DailyWage, Address = @Address,
                    City = @City, State = @State, EmergencyContact = @EmergencyContact,
                    IsActive = @IsActive, UpdatedAt = CURRENT_TIMESTAMP
                WHERE Id = @Id", user);
            return rows > 0;
        }
        catch (PostgresException ex) when (ex.SqlState == "23505")
        {
            HandleUniqueViolation(ex);
            throw;
        }
    }

    public async Task<bool> UpdatePasswordAsync(int userId, string passwordHash, bool mustChange = false)
    {
        using var conn = _db.Create();
        var rows = await conn.ExecuteAsync(@"
            UPDATE Users SET PasswordHash = @Hash, MustChangePassword = @MustChange,
                             UpdatedAt = CURRENT_TIMESTAMP
            WHERE Id = @Id",
            new { Id = userId, Hash = passwordHash, MustChange = mustChange });
        return rows > 0;
    }

    public async Task<bool> UpdateStatusAsync(int userId, bool isActive)
    {
        using var conn = _db.Create();
        var rows = await conn.ExecuteAsync(
            "UPDATE Users SET IsActive = @IsActive, UpdatedAt = CURRENT_TIMESTAMP WHERE Id = @Id",
            new { Id = userId, IsActive = isActive });
        return rows > 0;
    }

    public async Task<bool> UpdateLastLoginAsync(int userId)
    {
        using var conn = _db.Create();
        var rows = await conn.ExecuteAsync(
            "UPDATE Users SET LastLoginAt = CURRENT_TIMESTAMP WHERE Id = @Id",
            new { Id = userId });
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
            // 1. Delete notifications for this user
            await conn.ExecuteAsync("DELETE FROM Notifications WHERE UserId = @Id", new { Id = id }, tx);

            // 2. Delete task comments by this user
            await conn.ExecuteAsync("DELETE FROM TaskComments WHERE UserId = @Id", new { Id = id }, tx);

            // 3. Delete attendance for this user and unlink MarkedBy
            await conn.ExecuteAsync("DELETE FROM Attendance WHERE UserId = @Id", new { Id = id }, tx);
            await conn.ExecuteAsync("UPDATE Attendance SET MarkedBy = NULL WHERE MarkedBy = @Id", new { Id = id }, tx);

            // 4. Delete wage payments for this user and unlink PaidBy
            await conn.ExecuteAsync("DELETE FROM Payments WHERE UserId = @Id", new { Id = id }, tx);
            await conn.ExecuteAsync("UPDATE Payments SET PaidBy = NULL WHERE PaidBy = @Id", new { Id = id }, tx);

            // 5. Unassign user from tasks
            await conn.ExecuteAsync("UPDATE Tasks SET AssignedTo = NULL WHERE AssignedTo = @Id", new { Id = id }, tx);
            await conn.ExecuteAsync("UPDATE Tasks SET AssignedBy = NULL WHERE AssignedBy = @Id", new { Id = id }, tx);

            // 6. Unlink site issues
            await conn.ExecuteAsync("UPDATE SiteIssues SET AssignedTo = NULL WHERE AssignedTo = @Id", new { Id = id }, tx);
            await conn.ExecuteAsync(@"
                UPDATE SiteIssues 
                SET ReportedBy = (SELECT Id FROM Users WHERE OrgId = (SELECT OrgId FROM Users WHERE Id = @Id) AND Id != @Id ORDER BY Id ASC LIMIT 1) 
                WHERE ReportedBy = @Id", new { Id = id }, tx);

            // 7. Unlink daily reports submitted by this user
            await conn.ExecuteAsync(@"
                UPDATE DailyReports 
                SET SubmittedBy = (SELECT Id FROM Users WHERE OrgId = (SELECT OrgId FROM Users WHERE Id = @Id) AND Id != @Id ORDER BY Id ASC LIMIT 1) 
                WHERE SubmittedBy = @Id", new { Id = id }, tx);

            // 8. Unlink material requests
            await conn.ExecuteAsync("UPDATE MaterialRequests SET ReviewedBy = NULL WHERE ReviewedBy = @Id", new { Id = id }, tx);
            await conn.ExecuteAsync(@"
                UPDATE MaterialRequests 
                SET RequestedBy = (SELECT Id FROM Users WHERE OrgId = (SELECT OrgId FROM Users WHERE Id = @Id) AND Id != @Id ORDER BY Id ASC LIMIT 1) 
                WHERE RequestedBy = @Id", new { Id = id }, tx);

            // 9. Unlink stock movements
            await conn.ExecuteAsync("UPDATE StockMovements SET MovedBy = NULL WHERE MovedBy = @Id", new { Id = id }, tx);

            // 10. Unlink documents
            await conn.ExecuteAsync(@"
                UPDATE Documents 
                SET UploadedBy = (SELECT Id FROM Users WHERE OrgId = (SELECT OrgId FROM Users WHERE Id = @Id) AND Id != @Id ORDER BY Id ASC LIMIT 1) 
                WHERE UploadedBy = @Id", new { Id = id }, tx);

            // 11. Unlink expenses
            await conn.ExecuteAsync("UPDATE Expenses SET AddedBy = NULL WHERE AddedBy = @Id", new { Id = id }, tx);

            // 12. Unlink announcements
            await conn.ExecuteAsync(@"
                UPDATE Announcements 
                SET CreatedBy = (SELECT Id FROM Users WHERE OrgId = (SELECT OrgId FROM Users WHERE Id = @Id) AND Id != @Id ORDER BY Id ASC LIMIT 1) 
                WHERE CreatedBy = @Id", new { Id = id }, tx);

            // 13. Unlink audit logs
            await conn.ExecuteAsync("UPDATE AuditLogs SET UserId = NULL WHERE UserId = @Id", new { Id = id }, tx);

            // 14. Delete project assignments
            await conn.ExecuteAsync("DELETE FROM ProjectAssignments WHERE UserId = @Id", new { Id = id }, tx);

            // 15. Finally, delete the User record
            var rows = await conn.ExecuteAsync("DELETE FROM Users WHERE Id = @Id", new { Id = id }, tx);

            tx.Commit();
            return rows > 0;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public async Task<bool> UsernameExistsAsync(string username, int? excludeUserId = null)
    {
        if (string.IsNullOrWhiteSpace(username)) return false;
        using var conn = _db.Create();
        var sql = excludeUserId.HasValue
            ? "SELECT EXISTS(SELECT 1 FROM Users WHERE LOWER(Username) = LOWER(@U) AND Id != @ExcludeId)"
            : "SELECT EXISTS(SELECT 1 FROM Users WHERE LOWER(Username) = LOWER(@U))";
        return await conn.ExecuteScalarAsync<bool>(sql, new { U = username.Trim(), ExcludeId = excludeUserId });
    }

    public async Task<bool> EmailExistsAsync(string email, int? excludeUserId = null)
    {
        if (string.IsNullOrWhiteSpace(email)) return false;
        using var conn = _db.Create();
        var sql = excludeUserId.HasValue
            ? "SELECT EXISTS(SELECT 1 FROM Users WHERE LOWER(TRIM(Email)) = LOWER(@E) AND Id != @ExcludeId)"
            : "SELECT EXISTS(SELECT 1 FROM Users WHERE LOWER(TRIM(Email)) = LOWER(@E))";
        return await conn.ExecuteScalarAsync<bool>(sql, new { E = email.Trim(), ExcludeId = excludeUserId });
    }

    public async Task<bool> PhoneExistsAsync(string phone, int? excludeUserId = null)
    {
        if (string.IsNullOrWhiteSpace(phone)) return false;
        using var conn = _db.Create();
        var digitsOnly = System.Text.RegularExpressions.Regex.Replace(phone, @"[^\d]", "");
        var national10 = digitsOnly.Length >= 10 ? digitsOnly.Substring(digitsOnly.Length - 10) : digitsOnly;

        var sql = excludeUserId.HasValue
            ? @"SELECT EXISTS(
                    SELECT 1 FROM Users 
                    WHERE Phone IS NOT NULL AND Phone != '' 
                      AND Id != @ExcludeId
                      AND (Phone = @P 
                           OR regexp_replace(Phone, '[^\d]', '', 'g') = @Digits
                           OR (LENGTH(@National10) = 10 AND RIGHT(regexp_replace(Phone, '[^\d]', '', 'g'), 10) = @National10)))"
            : @"SELECT EXISTS(
                    SELECT 1 FROM Users 
                    WHERE Phone IS NOT NULL AND Phone != '' 
                      AND (Phone = @P 
                           OR regexp_replace(Phone, '[^\d]', '', 'g') = @Digits
                           OR (LENGTH(@National10) = 10 AND RIGHT(regexp_replace(Phone, '[^\d]', '', 'g'), 10) = @National10)))";
        return await conn.ExecuteScalarAsync<bool>(sql, new { P = phone.Trim(), Digits = digitsOnly, National10 = national10, ExcludeId = excludeUserId });
    }

    public async Task<string> GenerateEmployeeIdAsync(int orgId)
    {
        using var conn = _db.Create();
        var count = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM Users WHERE OrgId = @OrgId", new { OrgId = orgId });
        return $"EMP-{orgId:D3}-{(count + 1):D4}";
    }

    public async Task<IEnumerable<User>> GetByProjectIdAsync(int projectId)
    {
        using var conn = _db.Create();
        return await conn.QueryAsync<User>(@"
            SELECT u.*, o.Name AS OrgName
            FROM Users u
            INNER JOIN ProjectAssignments pa ON pa.UserId = u.Id
            LEFT JOIN Organizations o ON o.Id = u.OrgId
            WHERE pa.ProjectId = @ProjectId
            ORDER BY u.Role, u.FullName", new { ProjectId = projectId });
    }

    // ── Query Builders ────────────────────────────────────────
    private static string BuildUserQuery(UserFilterDto f, bool paginated)
    {
        var sql = @"SELECT u.*, o.Name AS OrgName
                    FROM Users u
                    LEFT JOIN Organizations o ON o.Id = u.OrgId
                    WHERE 1=1";

        sql += BuildWhereClause(f);
        sql += " ORDER BY u.CreatedAt DESC";

        if (paginated)
        {
            var offset = (f.Page - 1) * f.PageSize;
            sql += $" LIMIT {f.PageSize} OFFSET {offset}";
        }

        return sql;
    }

    private static string BuildUserCountQuery(UserFilterDto f)
    {
        return "SELECT COUNT(*) FROM Users u WHERE 1=1" + BuildWhereClause(f);
    }

    private static string BuildWhereClause(UserFilterDto f)
    {
        var where = "";
        if (f.OrgId.HasValue) where += " AND u.OrgId = @OrgId";
        if (!string.IsNullOrEmpty(f.Role)) where += " AND u.Role = @Role";
        if (f.IsActive.HasValue) where += " AND u.IsActive = @IsActive";
        if (f.ProjectId.HasValue)
            where += " AND u.Id IN (SELECT UserId FROM ProjectAssignments WHERE ProjectId = @ProjectId)";
        if (!string.IsNullOrEmpty(f.Search))
            where += " AND (u.FullName ILIKE '%' || @Search || '%' OR u.Username ILIKE '%' || @Search || '%' OR u.Email ILIKE '%' || @Search || '%' OR u.EmployeeId ILIKE '%' || @Search || '%')";
        return where;
    }

    private static void HandleUniqueViolation(PostgresException ex)
    {
        var constraint = ex.ConstraintName?.ToLowerInvariant() ?? "";
        var message = ex.MessageText?.ToLowerInvariant() ?? "";
        var detail = ex.Detail?.ToLowerInvariant() ?? "";

        if (constraint.Contains("email") || message.Contains("email") || detail.Contains("email"))
            throw new ConflictException("An account with this email address already exists.");

        if (constraint.Contains("username") || message.Contains("username") || detail.Contains("username"))
            throw new ConflictException("Username is already taken. Please choose a different username.");

        if (constraint.Contains("phone") || message.Contains("phone") || detail.Contains("phone"))
            throw new ConflictException("Phone number is already registered to another user.");

        throw new ConflictException("A duplicate data conflict occurred. An account with these details already exists.");
    }
}
