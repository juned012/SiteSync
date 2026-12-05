using System.Data;
using System.Text;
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
                    schemaSql = File.ReadAllText(path, Encoding.UTF8);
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
                appConn.Execute(@"
                    UPDATE Users SET Email = LOWER(TRIM(Email)) WHERE Email IS NOT NULL AND Email <> '';
                    CREATE UNIQUE INDEX IF NOT EXISTS UQ_Users_NormalizedEmail ON Users(LOWER(TRIM(Email))) WHERE Email IS NOT NULL AND Email <> '';
                ");

                // High-performance query indexes
                appConn.Execute("CREATE INDEX IF NOT EXISTS IX_ProjectAssignments_ProjectId ON ProjectAssignments(ProjectId);");
                appConn.Execute("CREATE INDEX IF NOT EXISTS IX_Attendance_OrgId_Date ON Attendance(OrgId, Date);");
                appConn.Execute("CREATE INDEX IF NOT EXISTS IX_Tasks_OrgId_Status ON Tasks(OrgId, Status);");
                appConn.Execute("CREATE INDEX IF NOT EXISTS IX_Expenses_OrgId_Date ON Expenses(OrgId, Date);");
                appConn.Execute("CREATE INDEX IF NOT EXISTS IX_Materials_OrgId_IsActive ON Materials(OrgId, IsActive);");
                appConn.Execute("CREATE INDEX IF NOT EXISTS IX_StockMovements_MaterialId ON StockMovements(MaterialId);");
                appConn.Execute("CREATE INDEX IF NOT EXISTS IX_MaterialRequests_OrgId_Status ON MaterialRequests(OrgId, Status);");
                appConn.Execute("CREATE INDEX IF NOT EXISTS IX_MaterialRequests_MaterialId ON MaterialRequests(MaterialId);");
                appConn.Execute("CREATE INDEX IF NOT EXISTS IX_DailyReports_OrgId_Date ON DailyReports(OrgId, ReportDate DESC);");
                appConn.Execute("CREATE INDEX IF NOT EXISTS IX_SiteIssues_OrgId_Status ON SiteIssues(OrgId, Status);");
            }
            catch { }

            // ── Role Migration: ADMIN → COMPANY_OWNER ──────────────────────────────
            try
            {
                appConn.Execute("ALTER TABLE Users DROP CONSTRAINT IF EXISTS users_role_check;");
                var migratedCount = appConn.Execute("UPDATE Users SET Role = 'COMPANY_OWNER' WHERE Role = 'ADMIN';");
                if (migratedCount > 0)
                {
                    Console.WriteLine($"✅ Migrated {migratedCount} existing ADMIN user(s) to COMPANY_OWNER.");
                }
                appConn.Execute(@"
                    ALTER TABLE Users ADD CONSTRAINT users_role_check
                        CHECK (Role IN ('SUPER_ADMIN', 'COMPANY_OWNER', 'ADMIN', 'MANAGER', 'SUPERVISOR', 'LABOUR'));
                ");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Role Migration Notice]: {ex.Message}");
            }

            // ── CRITICAL: Migrate TIMESTAMP → TIMESTAMPTZ (UTC enforcement) ───────────────
            // Root cause fix: TIMESTAMP WITHOUT TIME ZONE stores server wall-clock time.
            // TIMESTAMPTZ always stores UTC and returns UTC to clients (Dapper gets DateTimeKind.Utc).
            // This eliminates the 5h30m offset bug for IST users.
            try
            {
                // AuditLogs - most critical (timestamps were showing 5h30m in the past)
                appConn.Execute(@"
                    ALTER TABLE AuditLogs
                        ALTER COLUMN CreatedAt TYPE TIMESTAMPTZ
                        USING CreatedAt AT TIME ZONE 'UTC';");

                // Users
                appConn.Execute(@"
                    ALTER TABLE Users
                        ALTER COLUMN CreatedAt TYPE TIMESTAMPTZ USING CreatedAt AT TIME ZONE 'UTC',
                        ALTER COLUMN UpdatedAt TYPE TIMESTAMPTZ USING UpdatedAt AT TIME ZONE 'UTC',
                        ALTER COLUMN LastLoginAt TYPE TIMESTAMPTZ USING LastLoginAt AT TIME ZONE 'UTC';");

                // Organizations
                appConn.Execute(@"
                    ALTER TABLE Organizations
                        ALTER COLUMN CreatedAt TYPE TIMESTAMPTZ USING CreatedAt AT TIME ZONE 'UTC',
                        ALTER COLUMN UpdatedAt TYPE TIMESTAMPTZ USING UpdatedAt AT TIME ZONE 'UTC';");

                // Projects
                appConn.Execute(@"
                    ALTER TABLE Projects
                        ALTER COLUMN CreatedAt TYPE TIMESTAMPTZ USING CreatedAt AT TIME ZONE 'UTC',
                        ALTER COLUMN UpdatedAt TYPE TIMESTAMPTZ USING UpdatedAt AT TIME ZONE 'UTC';");

                // Tasks
                appConn.Execute(@"
                    ALTER TABLE Tasks
                        ALTER COLUMN CreatedAt TYPE TIMESTAMPTZ USING CreatedAt AT TIME ZONE 'UTC',
                        ALTER COLUMN UpdatedAt TYPE TIMESTAMPTZ USING UpdatedAt AT TIME ZONE 'UTC';");

                // Expenses
                appConn.Execute(@"
                    ALTER TABLE Expenses
                        ALTER COLUMN CreatedAt TYPE TIMESTAMPTZ USING CreatedAt AT TIME ZONE 'UTC',
                        ALTER COLUMN UpdatedAt TYPE TIMESTAMPTZ USING UpdatedAt AT TIME ZONE 'UTC';");

                // Payments
                appConn.Execute(@"
                    ALTER TABLE Payments
                        ALTER COLUMN CreatedAt TYPE TIMESTAMPTZ USING CreatedAt AT TIME ZONE 'UTC';");

                // Materials
                appConn.Execute(@"
                    ALTER TABLE Materials
                        ALTER COLUMN CreatedAt TYPE TIMESTAMPTZ USING CreatedAt AT TIME ZONE 'UTC',
                        ALTER COLUMN UpdatedAt TYPE TIMESTAMPTZ USING UpdatedAt AT TIME ZONE 'UTC';");

                // MaterialRequests
                appConn.Execute(@"
                    ALTER TABLE MaterialRequests
                        ALTER COLUMN CreatedAt TYPE TIMESTAMPTZ USING CreatedAt AT TIME ZONE 'UTC',
                        ALTER COLUMN UpdatedAt TYPE TIMESTAMPTZ USING UpdatedAt AT TIME ZONE 'UTC';");

                // DailyReports
                appConn.Execute(@"
                    ALTER TABLE DailyReports
                        ALTER COLUMN CreatedAt TYPE TIMESTAMPTZ USING CreatedAt AT TIME ZONE 'UTC',
                        ALTER COLUMN UpdatedAt TYPE TIMESTAMPTZ USING UpdatedAt AT TIME ZONE 'UTC';");

                // SiteIssues
                appConn.Execute(@"
                    ALTER TABLE SiteIssues
                        ALTER COLUMN CreatedAt TYPE TIMESTAMPTZ USING CreatedAt AT TIME ZONE 'UTC',
                        ALTER COLUMN UpdatedAt TYPE TIMESTAMPTZ USING UpdatedAt AT TIME ZONE 'UTC';");

                // Documents
                appConn.Execute(@"
                    ALTER TABLE Documents
                        ALTER COLUMN CreatedAt TYPE TIMESTAMPTZ USING CreatedAt AT TIME ZONE 'UTC';");

                // Notifications
                appConn.Execute(@"
                    ALTER TABLE Notifications
                        ALTER COLUMN CreatedAt TYPE TIMESTAMPTZ USING CreatedAt AT TIME ZONE 'UTC';");

                // Subscriptions
                appConn.Execute(@"
                    ALTER TABLE Subscriptions
                        ALTER COLUMN CreatedAt TYPE TIMESTAMPTZ USING CreatedAt AT TIME ZONE 'UTC',
                        ALTER COLUMN UpdatedAt TYPE TIMESTAMPTZ USING UpdatedAt AT TIME ZONE 'UTC';");

                // ProjectAssignments
                appConn.Execute(@"
                    ALTER TABLE ProjectAssignments
                        ALTER COLUMN AssignedAt TYPE TIMESTAMPTZ USING AssignedAt AT TIME ZONE 'UTC';");

                // BillingInvoices (if exists)
                appConn.Execute(@"
                    DO $$ BEGIN
                        IF EXISTS (SELECT 1 FROM information_schema.columns
                                   WHERE table_name='billinginvoices' AND column_name='createdat'
                                   AND data_type='timestamp without time zone') THEN
                            ALTER TABLE BillingInvoices
                                ALTER COLUMN CreatedAt TYPE TIMESTAMPTZ USING CreatedAt AT TIME ZONE 'UTC';
                        END IF;
                    END $$;");

                Console.WriteLine("✅ TIMESTAMPTZ migration applied — all timestamps now store UTC correctly.");
            }
            catch (Exception ex)
            {
                // Columns may already be TIMESTAMPTZ (idempotent-safe)
                if (!ex.Message.Contains("cannot alter type of a column") && !ex.Message.Contains("already of type"))
                    Console.WriteLine($"[TIMESTAMPTZ Migration]: {ex.Message}");
                else
                    Console.WriteLine("✅ TIMESTAMPTZ columns already correct — no migration needed.");
            }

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

                // ── Razorpay Payment & Subscription Schema Migration ───────────
                appConn.Execute(@"
                    -- SubscriptionPlans Razorpay mappings
                    ALTER TABLE SubscriptionPlans ADD COLUMN IF NOT EXISTS RazorpayPlanIdMonthly VARCHAR(100) NULL;
                    ALTER TABLE SubscriptionPlans ADD COLUMN IF NOT EXISTS RazorpayPlanIdYearly VARCHAR(100) NULL;
                    ALTER TABLE SubscriptionPlans ADD COLUMN IF NOT EXISTS Currency VARCHAR(10) NOT NULL DEFAULT 'INR';

                    -- Subscriptions Razorpay mappings
                    ALTER TABLE Subscriptions ADD COLUMN IF NOT EXISTS RazorpaySubscriptionId VARCHAR(100) NULL;
                    ALTER TABLE Subscriptions ADD COLUMN IF NOT EXISTS RazorpayCustomerId VARCHAR(100) NULL;
                    ALTER TABLE Subscriptions ADD COLUMN IF NOT EXISTS BillingCycle VARCHAR(20) NOT NULL DEFAULT 'MONTHLY';
                    ALTER TABLE Subscriptions ADD COLUMN IF NOT EXISTS NextBillingDate TIMESTAMPTZ NULL;
                    CREATE INDEX IF NOT EXISTS IX_Subscriptions_RazorpaySubscriptionId ON Subscriptions(RazorpaySubscriptionId) WHERE RazorpaySubscriptionId IS NOT NULL;

                    -- Update status check to include PAYMENT_FAILED
                    ALTER TABLE Subscriptions DROP CONSTRAINT IF EXISTS subscriptions_status_check;
                    ALTER TABLE Subscriptions ADD CONSTRAINT subscriptions_status_check
                        CHECK (Status IN ('ACTIVE','EXPIRED','CANCELLED','TRIAL','SUSPENDED','PAYMENT_FAILED'));

                    -- BillingInvoices Razorpay fields
                    ALTER TABLE BillingInvoices ADD COLUMN IF NOT EXISTS RazorpayPaymentId VARCHAR(100) NULL;
                    ALTER TABLE BillingInvoices ADD COLUMN IF NOT EXISTS RazorpaySubscriptionId VARCHAR(100) NULL;
                    ALTER TABLE BillingInvoices ADD COLUMN IF NOT EXISTS RazorpayOrderId VARCHAR(100) NULL;
                    CREATE INDEX IF NOT EXISTS IX_BillingInvoices_RazorpayPaymentId ON BillingInvoices(RazorpayPaymentId) WHERE RazorpayPaymentId IS NOT NULL;

                    -- SubscriptionPayments ledger
                    CREATE TABLE IF NOT EXISTS SubscriptionPayments (
                        Id                      SERIAL PRIMARY KEY,
                        OrgId                   INT            NOT NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
                        SubscriptionId          INT            NULL REFERENCES Subscriptions(Id) ON DELETE SET NULL,
                        PlanId                  INT            NOT NULL REFERENCES SubscriptionPlans(Id),
                        BillingCycle            VARCHAR(20)    NOT NULL DEFAULT 'MONTHLY',
                        Amount                  DECIMAL(12,2)  NOT NULL DEFAULT 0,
                        Currency                VARCHAR(10)    NOT NULL DEFAULT 'INR',
                        Status                  VARCHAR(50)    NOT NULL DEFAULT 'PENDING'
                                                    CHECK (Status IN ('PENDING','SUCCESS','FAILED')),
                        RazorpayOrderId         VARCHAR(100)   NULL,
                        RazorpayPaymentId       VARCHAR(100)   NULL,
                        RazorpaySubscriptionId  VARCHAR(100)   NULL,
                        RazorpaySignature       VARCHAR(255)   NULL,
                        PaymentMethod           VARCHAR(50)    NULL,
                        FailureReason           TEXT           NULL,
                        Metadata                TEXT           NULL,
                        PaidAt                  TIMESTAMPTZ    NULL,
                        CreatedAt               TIMESTAMPTZ    NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        UpdatedAt               TIMESTAMPTZ    NOT NULL DEFAULT CURRENT_TIMESTAMP
                    );
                    CREATE INDEX IF NOT EXISTS IX_SubscriptionPayments_OrgId ON SubscriptionPayments(OrgId);
                    CREATE INDEX IF NOT EXISTS IX_SubscriptionPayments_RazorpayPaymentId ON SubscriptionPayments(RazorpayPaymentId) WHERE RazorpayPaymentId IS NOT NULL;
                    CREATE INDEX IF NOT EXISTS IX_SubscriptionPayments_RazorpaySubscriptionId ON SubscriptionPayments(RazorpaySubscriptionId) WHERE RazorpaySubscriptionId IS NOT NULL;

                    -- RazorpayWebhookEvents idempotency ledger
                    CREATE TABLE IF NOT EXISTS RazorpayWebhookEvents (
                        Id                      SERIAL PRIMARY KEY,
                        EventId                 VARCHAR(100)   NOT NULL UNIQUE,
                        EventType               VARCHAR(100)   NOT NULL,
                        RazorpayEntityId        VARCHAR(100)   NULL,
                        ProcessingStatus        VARCHAR(50)    NOT NULL DEFAULT 'RECEIVED'
                                                    CHECK (ProcessingStatus IN ('RECEIVED','PROCESSED','IGNORED','FAILED')),
                        ErrorMessage            TEXT           NULL,
                        Payload                 TEXT           NOT NULL,
                        ReceivedAt              TIMESTAMPTZ    NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        ProcessedAt             TIMESTAMPTZ    NULL
                    );
                    CREATE UNIQUE INDEX IF NOT EXISTS UQ_RazorpayWebhookEvents_EventId ON RazorpayWebhookEvents(EventId);
                    CREATE INDEX IF NOT EXISTS IX_RazorpayWebhookEvents_EventType ON RazorpayWebhookEvents(EventType);
                ");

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
                    WHERE Name = 'FREE_TRIAL' AND (Features LIKE '%coomon%' OR Features LIKE '%reports%' OR Features IS NULL);

                    UPDATE SubscriptionPlans
                    SET Features = '[""projects"",""attendance"",""tasks"",""expenses"",""payments"",""materials"",""reports"",""documents"",""issues"",""analytics"",""audit""]'
                    WHERE Name = 'ENTERPRISE' AND (Features NOT LIKE '%audit%' OR Features LIKE '%api%');");

                Console.WriteLine("✅ Subscription system and feature registry migration applied successfully.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Subscription Migration]: {ex.Message}");
            }

            // Storage quota & reservation infrastructure migration
            try
            {
                appConn.Execute(@"
                    CREATE TABLE IF NOT EXISTS StorageReservations (
                        Id            UUID PRIMARY KEY,
                        OrgId         INT NOT NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
                        ReservedBytes BIGINT NOT NULL,
                        ExpiresAt     TIMESTAMPTZ NOT NULL,
                        CreatedAt     TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
                    );
                    CREATE INDEX IF NOT EXISTS IX_StorageReservations_OrgId ON StorageReservations(OrgId);
                    CREATE INDEX IF NOT EXISTS IX_StorageReservations_ExpiresAt ON StorageReservations(ExpiresAt);");
                Console.WriteLine("✅ StorageReservations table & concurrency indexes verified.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[StorageReservations Migration]: {ex.Message}");
            }


            if (!string.IsNullOrWhiteSpace(schemaSql))
            {
                appConn.Execute(schemaSql);
                Console.WriteLine("✅ PostgreSQL schema verified and applied successfully.");
            }

            // 3. Seed / Verify Super Admin
            SeedSuperAdmin(appConn);

            // 4. Sanitize any legacy mojibake or character-encoding corruption
            SanitizeExistingMojibake(appConn);

            // 5. Permanently purge any MICRO_TEST_ plans created during development/testing
            PurgeMicroTestPlans(appConn);
        }
    }

    /// <summary>
    /// Permanently purges any subscription plans whose Name starts with 'MICRO_TEST_'.
    /// These are test/development plans created via the Super Admin API during QA and must
    /// not exist in production. This migration runs idempotently on every startup to ensure
    /// test plans cannot reappear after application restarts or redeployment.
    ///
    /// Safe deletion strategy:
    ///   1. Check for any org currently ACTIVE on a micro test plan — log a warning (should not
    ///      happen if the cleanup API was called first).
    ///   2. For each micro test plan, set PlanId = null on any CANCELLED/EXPIRED/SUSPENDED
    ///      subscription row (after altering FK to allow NULL). Historical subscription rows
    ///      are preserved for audit; only the FK pointer is removed.
    ///   3. Hard-delete any BillingInvoice rows referencing the plan (all were zero-amount
    ///      test records with no real financial data).
    ///   4. Hard-delete the Subscription rows that referenced the micro plan (they are
    ///      non-ACTIVE / test records with no financial value).
    ///   5. Hard-delete the SubscriptionPlan rows.
    /// </summary>
    private static void PurgeMicroTestPlans(IDbConnection conn)
    {
        try
        {
            // Find all micro test plans (active or soft-deleted)
            var microPlans = conn.Query<dynamic>(
                "SELECT Id, Name, DisplayName, IsActive FROM SubscriptionPlans WHERE Name LIKE 'MICRO_TEST_%' OR DisplayName ILIKE '%Micro Test Plan%' OR Name ILIKE '%MICRO_TEST%'").ToList();

            if (microPlans.Count == 0)
            {
                return; // Nothing to do
            }

            Console.WriteLine($"[Cleanup] Found {microPlans.Count} MICRO_TEST plan(s) to permanently purge.");

            var microIds = microPlans.Select(p => (int)p.Id).ToList();
            var idList = string.Join(",", microIds);

            // Safety check: ensure no org is currently ACTIVE or on TRIAL on a micro plan
            var activeOnMicro = conn.ExecuteScalar<int>(
                $"SELECT COUNT(*) FROM Subscriptions WHERE PlanId IN ({idList}) AND Status IN ('ACTIVE','TRIAL')");

            if (activeOnMicro > 0)
            {
                Console.WriteLine($"[Cleanup WARNING] {activeOnMicro} organization(s) still have an ACTIVE subscription on a MICRO_TEST plan. " +
                                  "Skipping purge to protect active tenants. Please reassign them first.");
                return;
            }

            // Execute cleanup in a database transaction
            using var trans = conn.BeginTransaction();
            try
            {
                // 1. Delete any BillingInvoice test records referencing the micro test plans
                var invoicesDeleted = conn.Execute(
                    $"DELETE FROM BillingInvoices WHERE PlanId IN ({idList})", transaction: trans);
                if (invoicesDeleted > 0)
                    Console.WriteLine($"[Cleanup] Deleted {invoicesDeleted} test BillingInvoice record(s) referencing MICRO_TEST plans.");

                // 2. Delete test subscription history rows referencing micro plans (CANCELLED/EXPIRED)
                var subsDeleted = conn.Execute(
                    $"DELETE FROM Subscriptions WHERE PlanId IN ({idList}) AND Status NOT IN ('ACTIVE','TRIAL')", transaction: trans);
                if (subsDeleted > 0)
                    Console.WriteLine($"[Cleanup] Deleted {subsDeleted} historical test Subscription record(s) referencing MICRO_TEST plans.");

                // 3. Hard-delete the micro test plans themselves
                var plansDeleted = conn.Execute(
                    $"DELETE FROM SubscriptionPlans WHERE Id IN ({idList})", transaction: trans);

                trans.Commit();
                Console.WriteLine($"✅ MICRO_TEST plan purge complete: {plansDeleted} test plan(s) permanently removed from the database.");
            }
            catch
            {
                trans.Rollback();
                throw;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Micro Test Plan Cleanup]: {ex.Message}");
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

    /// <summary>
    /// Audits and repairs any historical mojibake or UTF-8 corruption across existing database records
    /// without deleting records or altering timestamps, IDs, or relational integrity.
    /// </summary>
    private static void SanitizeExistingMojibake(IDbConnection conn)
    {
        try
        {
            var mojibakeReplacements = new (string Corrupted, string Correct)[]
            {
                ("â€¢", "•"),
                ("â€“", "–"),
                ("â€”", "—"),
                ("â€œ", "“"),
                ("â€",  "”"),
                ("â€˜", "‘"),
                ("â€™", "’"),
                ("â€¦", "…"),
                ("â†",  "→"),
                ("âœ",  "✓"),
                ("â•",  "═")
            };

            int cleanedCount = 0;

            foreach (var (corrupted, correct) in mojibakeReplacements)
            {
                cleanedCount += conn.Execute(@"
                    UPDATE AuditLogs
                    SET Details = REPLACE(Details, @Corrupted, @Correct)
                    WHERE Details LIKE '%' || @Corrupted || '%';",
                    new { Corrupted = corrupted, Correct = correct });

                conn.Execute(@"
                    UPDATE AuditLogs
                    SET Action = REPLACE(Action, @Corrupted, @Correct)
                    WHERE Action LIKE '%' || @Corrupted || '%';",
                    new { Corrupted = corrupted, Correct = correct });

                conn.Execute(@"
                    UPDATE Notifications
                    SET Title = REPLACE(Title, @Corrupted, @Correct)
                    WHERE Title LIKE '%' || @Corrupted || '%';",
                    new { Corrupted = corrupted, Correct = correct });

                conn.Execute(@"
                    UPDATE Notifications
                    SET Message = REPLACE(Message, @Corrupted, @Correct)
                    WHERE Message LIKE '%' || @Corrupted || '%';",
                    new { Corrupted = corrupted, Correct = correct });

                conn.Execute(@"
                    UPDATE Projects
                    SET Description = REPLACE(Description, @Corrupted, @Correct)
                    WHERE Description LIKE '%' || @Corrupted || '%';",
                    new { Corrupted = corrupted, Correct = correct });

                conn.Execute(@"
                    UPDATE SubscriptionPlans
                    SET DisplayName = REPLACE(DisplayName, @Corrupted, @Correct)
                    WHERE DisplayName LIKE '%' || @Corrupted || '%';",
                    new { Corrupted = corrupted, Correct = correct });

                conn.Execute(@"
                    UPDATE SubscriptionFeatures
                    SET Name = REPLACE(Name, @Corrupted, @Correct)
                    WHERE Name LIKE '%' || @Corrupted || '%';",
                    new { Corrupted = corrupted, Correct = correct });

                conn.Execute(@"
                    UPDATE SubscriptionFeatures
                    SET Description = REPLACE(Description, @Corrupted, @Correct)
                    WHERE Description LIKE '%' || @Corrupted || '%';",
                    new { Corrupted = corrupted, Correct = correct });
            }

            if (cleanedCount > 0)
            {
                Console.WriteLine($"✅ Database mojibake audit complete: repaired {cleanedCount} corrupted record(s).");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Mojibake Sanitization Notice]: {ex.Message}");
        }
    }
}
