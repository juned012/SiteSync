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
                appConn.Execute("CREATE INDEX IF NOT EXISTS IX_Users_Phone ON Users(Phone) WHERE Phone IS NOT NULL AND Phone != '';");
            }
            catch { }

            // Subscription system migrations
            try
            {
                // Add SUSPENDED status to Subscriptions if not already present
                appConn.Execute(@"
                    DO $$
                    BEGIN
                        ALTER TABLE Subscriptions DROP CONSTRAINT IF EXISTS subscriptions_status_check;
                        ALTER TABLE Subscriptions ADD CONSTRAINT subscriptions_status_check
                            CHECK (Status IN ('ACTIVE','EXPIRED','CANCELLED','TRIAL','SUSPENDED'));
                    EXCEPTION WHEN OTHERS THEN NULL;
                    END $$;");

                // Clean up any potential duplicate active/trial subscriptions (keep latest, cancel older)
                appConn.Execute(@"
                    WITH RankedActive AS (
                        SELECT Id, OrgId,
                               ROW_NUMBER() OVER (PARTITION BY OrgId ORDER BY CreatedAt DESC, Id DESC) as rn
                        FROM Subscriptions
                        WHERE Status IN ('ACTIVE', 'TRIAL')
                    )
                    UPDATE Subscriptions
                    SET Status = 'CANCELLED', UpdatedAt = CURRENT_TIMESTAMP
                    WHERE Id IN (SELECT Id FROM RankedActive WHERE rn > 1);");

                // Create unique index ensuring at most ONE active/trial subscription per organization
                appConn.Execute("CREATE UNIQUE INDEX IF NOT EXISTS UQ_Subscriptions_ActiveOrg ON Subscriptions(OrgId) WHERE Status IN ('ACTIVE', 'TRIAL');");

                // Create BillingInvoices table if it does not exist
                appConn.Execute(@"
                    CREATE TABLE IF NOT EXISTS BillingInvoices (
                        Id                  SERIAL PRIMARY KEY,
                        OrgId               INT            NOT NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
                        SubscriptionId      INT            NULL REFERENCES Subscriptions(Id) ON DELETE SET NULL,
                        InvoiceNumber       VARCHAR(50)    NULL,
                        PlanId              INT            NOT NULL REFERENCES SubscriptionPlans(Id),
                        PlanName            VARCHAR(100)   NOT NULL,
                        BillingCycle        VARCHAR(20)    NOT NULL DEFAULT 'MONTHLY',
                        Amount              DECIMAL(10,2)  NOT NULL DEFAULT 0,
                        Currency            VARCHAR(10)    NOT NULL DEFAULT 'INR',
                        Status              VARCHAR(20)    NOT NULL DEFAULT 'PAID'
                                                CHECK (Status IN ('PAID','PENDING','WAIVED','REFUNDED')),
                        PaymentReference    VARCHAR(100)   NULL,
                        PaymentMethod       VARCHAR(30)    NULL,
                        PeriodStart         DATE           NOT NULL,
                        PeriodEnd           DATE           NULL,
                        Notes               TEXT           NULL,
                        CreatedBy           INT            NULL REFERENCES Users(Id),
                        CreatedAt           TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP
                    );");

                // Add columns to BillingInvoices if table already existed without them
                appConn.Execute("ALTER TABLE BillingInvoices ADD COLUMN IF NOT EXISTS InvoiceNumber VARCHAR(50) NULL;");
                appConn.Execute("ALTER TABLE BillingInvoices ADD COLUMN IF NOT EXISTS PaymentReference VARCHAR(100) NULL;");
                appConn.Execute("ALTER TABLE BillingInvoices ADD COLUMN IF NOT EXISTS PaymentMethod VARCHAR(30) NULL;");

                appConn.Execute("ALTER TABLE Subscriptions ADD COLUMN IF NOT EXISTS ScheduledDowngradePlanId INT NULL REFERENCES SubscriptionPlans(Id);");
                appConn.Execute("ALTER TABLE Subscriptions ADD COLUMN IF NOT EXISTS ScheduledDowngradeAt TIMESTAMP NULL;");
                appConn.Execute("CREATE INDEX IF NOT EXISTS IX_Subscriptions_ScheduledDowngrade ON Subscriptions(ScheduledDowngradePlanId) WHERE ScheduledDowngradePlanId IS NOT NULL;");

                appConn.Execute("CREATE INDEX IF NOT EXISTS IX_Subscriptions_OrgId ON Subscriptions(OrgId);");
                appConn.Execute("CREATE INDEX IF NOT EXISTS IX_Subscriptions_Status ON Subscriptions(Status);");
                appConn.Execute("CREATE INDEX IF NOT EXISTS IX_BillingInvoices_OrgId ON BillingInvoices(OrgId);");
                appConn.Execute("CREATE INDEX IF NOT EXISTS IX_BillingInvoices_SubscriptionId ON BillingInvoices(SubscriptionId);");
                appConn.Execute("CREATE UNIQUE INDEX IF NOT EXISTS UQ_BillingInvoices_InvoiceNumber ON BillingInvoices(InvoiceNumber) WHERE InvoiceNumber IS NOT NULL;");

                // Create SubscriptionFeatures table
                appConn.Execute(@"
                    CREATE TABLE IF NOT EXISTS SubscriptionFeatures (
                        Id          SERIAL PRIMARY KEY,
                        Key         VARCHAR(50)    NOT NULL UNIQUE,
                        Name        VARCHAR(100)   NOT NULL,
                        Description VARCHAR(255)   NULL,
                        Category    VARCHAR(50)    NOT NULL DEFAULT 'operations',
                        IsActive    BOOLEAN        NOT NULL DEFAULT TRUE,
                        CreatedAt   TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        UpdatedAt   TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP
                    );");

                appConn.Execute(@"
                    INSERT INTO SubscriptionFeatures (Key, Name, Description, Category, IsActive)
                    VALUES
                        ('projects',   'Project & Site Management', 'Create construction projects, phases, milestones & sites', 'core', true),
                        ('tasks',      'Tasks & Work Orders', 'Task assignment, subtasks, work orders & field task tracking', 'core', true),
                        ('attendance', 'Attendance & Muster Roll', 'Daily roll-call, bulk attendance marking & muster reporting', 'core', true),
                        ('reports',    'Daily Progress Reports (DPR)', 'Daily field progress reports, workforce count & weather logs', 'operations', true),
                        ('materials',  'Materials & Inventory', 'Stock levels, material movement, requests & requisitions', 'operations', true),
                        ('documents',  'Engineering Drawings & Vault', 'Blueprints, drawings, certificates, contracts & attachments', 'operations', true),
                        ('issues',     'Issues & Incidents Log', 'Site hazards, incident reporting, resolution tracking & risk control', 'operations', true),
                        ('expenses',   'Expenses & Petty Cash', 'Site expenses, budget caps, receipts & financial summaries', 'finance', true),
                        ('payments',   'Labour Wages & Payroll', 'Labour daily/weekly wage calculation, cash advances & payouts', 'finance', true),
                        ('analytics',  'Reports & Analytics Center', 'Executive performance dashboards, CSV / PDF analytics exports', 'analytics', true),
                        ('audit',      'Audit Trail & Compliance', 'Immutable activity log of all business & security actions', 'governance', true)
                    ON CONFLICT (Key) DO UPDATE SET
                        Name = EXCLUDED.Name,
                        Description = EXCLUDED.Description,
                        Category = EXCLUDED.Category;");

                // Clean up any typos or inconsistent arrays in default plans
                appConn.Execute(@"
                    UPDATE SubscriptionPlans
                    SET Features = '[""projects"",""attendance"",""tasks""]'
                    WHERE Name = 'FREE_TRIAL' AND (Features LIKE '%coomon%' OR Features LIKE '%reports%' OR Features IS NULL);");

                Console.WriteLine("✅ Subscription system and feature registry migration applied successfully.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Subscription Migration]: {ex.Message}");
            }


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
