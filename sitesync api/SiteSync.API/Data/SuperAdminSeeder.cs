using Dapper;
using SiteSync.API.Data;
using SiteSync.API.Common;

namespace SiteSync.API.Data;

/// <summary>
/// Seeds the first Super Admin account automatically during initial system setup.
/// Only runs if no SUPER_ADMIN user exists in the database.
/// </summary>
public static class SuperAdminSeeder
{
    public static void SeedIfEmpty(IDbConnectionFactory db)
    {
        using var conn = db.Create();

        // Check if Users table exists (schema may not have been applied yet)
        try
        {
            var hasSuperAdmin = conn.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM Users WHERE Role = @Role",
                new { Role = AppConstants.Roles.SuperAdmin });

            if (hasSuperAdmin > 0) return; // Already seeded
        }
        catch
        {
            return; // Table doesn't exist yet — skip seeding
        }

        var hash = BCrypt.Net.BCrypt.HashPassword("SuperAdmin@123", 12);
        conn.Execute(@"
            INSERT INTO Users (OrgId, Username, Email, PasswordHash, FullName, Role, IsActive, MustChangePassword)
            VALUES (NULL, @Username, @Email, @Hash, @FullName, @Role, TRUE, TRUE)",
            new
            {
                Username = "superadmin",
                Email = "superadmin@sitesync.com",
                Hash = hash,
                FullName = "Super Administrator",
                Role = AppConstants.Roles.SuperAdmin
            });

        Console.WriteLine("✅ Super Admin seeded: superadmin / SuperAdmin@123");
    }
}
