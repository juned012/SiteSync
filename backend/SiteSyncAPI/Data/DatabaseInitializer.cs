using System.Data;
using Dapper;
using Npgsql;
using SiteSync.API.Common;
using SiteSync.API.Models;

namespace SiteSync.API.Data;

public static class DatabaseInitializer
{
    public static void Initialize(IConfiguration config, IWebHostEnvironment env)
    {
        var rawConn = config["DATABASE_URL"]
            ?? config.GetConnectionString("DefaultConnection")
            ?? Environment.GetEnvironmentVariable("DATABASE_URL")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' or 'DATABASE_URL' not found.");

        var connString = PostgresConnectionHelper.NormalizeConnectionString(rawConn);
        var builder = new NpgsqlConnectionStringBuilder(connString);
        var targetDb = string.IsNullOrWhiteSpace(builder.Database) ? "postgres" : builder.Database;
        var isLocal = !string.IsNullOrWhiteSpace(builder.Host) &&
                      (builder.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                       builder.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase));

        // 1. Ensure target database exists (Only attempted for local PostgreSQL)
        if (isLocal && !targetDb.Equals("postgres", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                var adminBuilder = new NpgsqlConnectionStringBuilder(connString)
                {
                    Database = "postgres"
                };

                using var adminConn = new NpgsqlConnection(adminBuilder.ConnectionString);
                adminConn.Open();
                var dbExists = adminConn.ExecuteScalar<int>(
                    "SELECT COUNT(*) FROM pg_database WHERE datname = @TargetDb",
                    new { TargetDb = targetDb }) > 0;

                if (!dbExists)
                {
                    adminConn.Execute($"CREATE DATABASE \"{targetDb}\"");
                    Console.WriteLine($"✅ Local PostgreSQL database '{targetDb}' created successfully.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DB Init Notice]: {ex.Message}");
            }
        }

        // 2. Connect to the target DB and execute schema script
        builder.Database = targetDb;
        using (var appConn = new NpgsqlConnection(builder.ConnectionString))
        {
            appConn.Open();
            Console.WriteLine($"✅ Connected to PostgreSQL host '{builder.Host}', database '{targetDb}'");

            // Locate schema file in local, publish, or parent paths
            var schemaPaths = new[]
            {
                Path.Combine(AppContext.BaseDirectory, "Data", "001_Postgres_Schema.sql"),
                Path.Combine(AppContext.BaseDirectory, "001_Postgres_Schema.sql"),
                Path.Combine(env.ContentRootPath, "Data", "001_Postgres_Schema.sql"),
                Path.Combine(env.ContentRootPath, "001_Postgres_Schema.sql"),
                Path.Combine(env.ContentRootPath, "..", "SiteSync.DB", "001_Postgres_Schema.sql")
            };

            string? schemaSql = null;
            foreach (var path in schemaPaths)
            {
                if (File.Exists(path))
                {
                    schemaSql = File.ReadAllText(path);
                    break;
                }
            }

            try
            {
                appConn.Execute("ALTER TABLE AuditLogs ADD COLUMN IF NOT EXISTS Status VARCHAR(50) NOT NULL DEFAULT 'SUCCESS';");
                appConn.Execute("CREATE INDEX IF NOT EXISTS IX_AuditLogs_UserId ON AuditLogs(UserId);");
                appConn.Execute("CREATE INDEX IF NOT EXISTS IX_AuditLogs_Action ON AuditLogs(Action);");
                appConn.Execute("CREATE INDEX IF NOT EXISTS IX_AuditLogs_OrgId_CreatedAt ON AuditLogs(OrgId, CreatedAt DESC);");
            }
            catch { }

            if (!string.IsNullOrWhiteSpace(schemaSql))
            {
                appConn.Execute(schemaSql);
                Console.WriteLine("✅ PostgreSQL schema verified and applied successfully.");
            }

            // 3. Seed / Verify Super Admin
            SeedSuperAdmin(appConn);
        }
    }

    private static void SeedSuperAdmin(IDbConnection conn)
    {
        try
        {
            var superAdmin = conn.QueryFirstOrDefault<User>(
                "SELECT * FROM Users WHERE Role = @Role",
                new { Role = AppConstants.Roles.SuperAdmin });

            if (superAdmin == null)
            {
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

                Console.WriteLine("✅ Super Admin seeded in PostgreSQL: superadmin / SuperAdmin@123");
            }
            else
            {
                if (!BCrypt.Net.BCrypt.Verify("SuperAdmin@123", superAdmin.PasswordHash))
                {
                    var newHash = BCrypt.Net.BCrypt.HashPassword("SuperAdmin@123", 12);
                    conn.Execute("UPDATE Users SET PasswordHash = @Hash, IsActive = TRUE WHERE Id = @Id",
                        new { Hash = newHash, Id = superAdmin.Id });
                    Console.WriteLine("✅ Super Admin password refreshed: superadmin / SuperAdmin@123");
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[SuperAdmin Seeder]: {ex.Message}");
        }
    }
}
