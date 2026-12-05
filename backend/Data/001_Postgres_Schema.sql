-- ============================================================
--  SiteSync — Complete PostgreSQL Database Schema
--  Multi-tenant SaaS for Construction Management
-- ============================================================

-- 1. ORGANIZATIONS (Tenants)
CREATE TABLE IF NOT EXISTS Organizations (
    Id              SERIAL PRIMARY KEY,
    Name            VARCHAR(200)   NOT NULL,
    Email           VARCHAR(200)   NULL,
    Phone           VARCHAR(20)    NULL,
    Address         VARCHAR(500)   NULL,
    City            VARCHAR(100)   NULL,
    State           VARCHAR(100)   NULL,
    GstNumber       VARCHAR(50)    NULL,
    LogoUrl         VARCHAR(500)   NULL,
    Status          VARCHAR(20)    NOT NULL DEFAULT 'ACTIVE'
                        CHECK (Status IN ('ACTIVE','SUSPENDED','INACTIVE')),
    CreatedAt       TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt       TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- 2. SUBSCRIPTION PLANS
CREATE TABLE IF NOT EXISTS SubscriptionPlans (
    Id              SERIAL PRIMARY KEY,
    Name            VARCHAR(50)    NOT NULL UNIQUE,
    DisplayName     VARCHAR(100)   NOT NULL,
    MaxProjects     INT            NOT NULL DEFAULT 5,
    MaxEmployees    INT            NOT NULL DEFAULT 20,
    MaxStorageMB    INT            NOT NULL DEFAULT 500,
    Features        TEXT           NULL,         -- JSON array of feature keys
    PriceMonthly    DECIMAL(10,2)  NOT NULL DEFAULT 0,
    PriceYearly     DECIMAL(10,2)  NOT NULL DEFAULT 0,
    BillingCycle    VARCHAR(20)    NOT NULL DEFAULT 'MONTHLY'
                        CHECK (BillingCycle IN ('MONTHLY','YEARLY','LIFETIME')),
    IsActive        BOOLEAN        NOT NULL DEFAULT TRUE,
    TrialDays       INT            NOT NULL DEFAULT 0,
    CreatedAt       TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt       TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- 3. SUBSCRIPTIONS (Org ↔ Plan)
CREATE TABLE IF NOT EXISTS Subscriptions (
    Id              SERIAL PRIMARY KEY,
    OrgId           INT            NOT NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
    PlanId          INT            NOT NULL REFERENCES SubscriptionPlans(Id),
    Status          VARCHAR(20)    NOT NULL DEFAULT 'ACTIVE'
                        CHECK (Status IN ('ACTIVE','EXPIRED','CANCELLED','TRIAL','SUSPENDED')),
    StartDate       DATE           NOT NULL DEFAULT CURRENT_DATE,
    EndDate         DATE           NULL,
    TrialEndsAt     DATE           NULL,
    ScheduledDowngradePlanId INT   NULL REFERENCES SubscriptionPlans(Id),
    ScheduledDowngradeAt TIMESTAMPTZ NULL,
    CreatedAt       TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt       TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- 3a. BILLING INVOICES (Subscription payment/billing history)
CREATE TABLE IF NOT EXISTS BillingInvoices (
    Id                  SERIAL PRIMARY KEY,
    OrgId               INT            NOT NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
    SubscriptionId      INT            NULL REFERENCES Subscriptions(Id) ON DELETE SET NULL,
    InvoiceNumber       VARCHAR(50)    NULL UNIQUE,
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
    CreatedAt           TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- 4. USERS (All roles in one table)
CREATE TABLE IF NOT EXISTS Users (
    Id              SERIAL PRIMARY KEY,
    OrgId           INT            NULL REFERENCES Organizations(Id) ON DELETE SET NULL,
    Username        VARCHAR(100)   NOT NULL UNIQUE,
    Email           VARCHAR(200)   NULL,
    Phone           VARCHAR(20)    NULL,
    PasswordHash    VARCHAR(200)   NOT NULL,
    FullName        VARCHAR(200)   NOT NULL,
    Role            VARCHAR(20)    NOT NULL
                        CHECK (Role IN ('SUPER_ADMIN','COMPANY_OWNER','ADMIN','MANAGER','SUPERVISOR','LABOUR')),
    EmployeeId      VARCHAR(50)    NULL,
    Address         VARCHAR(500)   NULL,
    City            VARCHAR(100)   NULL,
    State           VARCHAR(100)   NULL,
    Skill           VARCHAR(100)   NULL,
    DailyWage       DECIMAL(10,2)  NOT NULL DEFAULT 0,
    JoiningDate     DATE           NULL,
    ProfileImageUrl VARCHAR(500)   NULL,
    EmergencyContact VARCHAR(100)  NULL,
    IsActive        BOOLEAN        NOT NULL DEFAULT TRUE,
    MustChangePassword BOOLEAN     NOT NULL DEFAULT FALSE,
    LastLoginAt     TIMESTAMPTZ      NULL,
    CreatedAt       TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt       TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- 5. PROJECTS
CREATE TABLE IF NOT EXISTS Projects (
    Id              SERIAL PRIMARY KEY,
    OrgId           INT            NOT NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
    ProjectCode     VARCHAR(50)    NULL,
    Name            VARCHAR(200)   NOT NULL,
    ClientName      VARCHAR(200)   NULL,
    ClientPhone     VARCHAR(20)    NULL,
    ClientEmail     VARCHAR(200)   NULL,
    ProjectType     VARCHAR(100)   NULL,
    Address         VARCHAR(500)   NULL,
    City            VARCHAR(100)   NULL,
    Description     TEXT           NULL,
    StartDate       DATE           NULL,
    ExpectedEndDate DATE           NULL,
    ActualEndDate   DATE           NULL,
    Budget          DECIMAL(18,2)  NOT NULL DEFAULT 0,
    Progress        INT            NOT NULL DEFAULT 0 CHECK (Progress BETWEEN 0 AND 100),
    Status          VARCHAR(20)    NOT NULL DEFAULT 'PLANNED'
                        CHECK (Status IN ('PLANNED','ACTIVE','ON_HOLD','COMPLETED','CANCELLED')),
    CreatedAt       TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt       TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- 6. PROJECT ASSIGNMENTS
CREATE TABLE IF NOT EXISTS ProjectAssignments (
    Id              SERIAL PRIMARY KEY,
    ProjectId       INT            NOT NULL REFERENCES Projects(Id) ON DELETE CASCADE,
    UserId          INT            NOT NULL REFERENCES Users(Id) ON DELETE CASCADE,
    AssignedAt      TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT UQ_ProjectAssignment UNIQUE (ProjectId, UserId)
);

-- 7. ATTENDANCE
CREATE TABLE IF NOT EXISTS Attendance (
    Id              SERIAL PRIMARY KEY,
    OrgId           INT            NOT NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
    UserId          INT            NOT NULL REFERENCES Users(Id),
    ProjectId       INT            NULL REFERENCES Projects(Id),
    Date            DATE           NOT NULL,
    Status          VARCHAR(20)    NOT NULL DEFAULT 'PRESENT'
                        CHECK (Status IN ('PRESENT','ABSENT','HALF_DAY','LEAVE','LATE')),
    HoursWorked     DECIMAL(5,2)   NOT NULL DEFAULT 8,
    MarkedBy        INT            NULL REFERENCES Users(Id),
    Notes           VARCHAR(500)   NULL,
    CreatedAt       TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT UQ_Attendance_User_Date UNIQUE (UserId, Date)
);

-- 8. TASKS
CREATE TABLE IF NOT EXISTS Tasks (
    Id              SERIAL PRIMARY KEY,
    OrgId           INT            NOT NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
    ProjectId       INT            NOT NULL REFERENCES Projects(Id),
    Title           VARCHAR(300)   NOT NULL,
    Description     TEXT           NULL,
    AssignedTo      INT            NULL REFERENCES Users(Id),
    AssignedBy      INT            NULL REFERENCES Users(Id),
    Priority        VARCHAR(10)    NOT NULL DEFAULT 'MEDIUM'
                        CHECK (Priority IN ('LOW','MEDIUM','HIGH','URGENT')),
    Status          VARCHAR(20)    NOT NULL DEFAULT 'TODO'
                        CHECK (Status IN ('TODO','IN_PROGRESS','BLOCKED','COMPLETED')),
    Progress        INT            NOT NULL DEFAULT 0 CHECK (Progress BETWEEN 0 AND 100),
    StartDate       DATE           NULL,
    DueDate         DATE           NULL,
    CompletionDate  DATE           NULL,
    CreatedAt       TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt       TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- 9. TASK COMMENTS
CREATE TABLE IF NOT EXISTS TaskComments (
    Id              SERIAL PRIMARY KEY,
    TaskId          INT            NOT NULL REFERENCES Tasks(Id) ON DELETE CASCADE,
    UserId          INT            NOT NULL REFERENCES Users(Id),
    Comment         TEXT           NOT NULL,
    CreatedAt       TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- 10. EXPENSES
CREATE TABLE IF NOT EXISTS Expenses (
    Id              SERIAL PRIMARY KEY,
    OrgId           INT            NOT NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
    ProjectId       INT            NULL REFERENCES Projects(Id),
    Category        VARCHAR(50)    NOT NULL
                        CHECK (Category IN ('LABOUR','MATERIAL','EQUIPMENT','TRANSPORT',
                               'FUEL','CONTRACTOR_PAYMENT','MAINTENANCE','FOOD','MISCELLANEOUS')),
    Amount          DECIMAL(18,2)  NOT NULL,
    Date            DATE           NOT NULL,
    PaymentMethod   VARCHAR(30)    NULL
                        CHECK (PaymentMethod IS NULL OR PaymentMethod IN ('CASH','UPI','BANK_TRANSFER','CHEQUE','CARD','OTHER')),
    Description     VARCHAR(500)   NULL,
    ReceiptUrl      VARCHAR(500)   NULL,
    ApprovalStatus  VARCHAR(20)    NOT NULL DEFAULT 'APPROVED'
                        CHECK (ApprovalStatus IN ('PENDING','APPROVED','REJECTED')),
    AddedBy         INT            NULL REFERENCES Users(Id),
    CreatedAt       TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt       TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- 11. PAYMENTS (Wages)
CREATE TABLE IF NOT EXISTS Payments (
    Id              SERIAL PRIMARY KEY,
    OrgId           INT            NOT NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
    UserId          INT            NOT NULL REFERENCES Users(Id),
    ProjectId       INT            NULL REFERENCES Projects(Id),
    Amount          DECIMAL(18,2)  NOT NULL,
    PaymentDate     DATE           NOT NULL,
    PaymentType     VARCHAR(20)    NOT NULL DEFAULT 'DAILY'
                        CHECK (PaymentType IN ('DAILY','WEEKLY','MONTHLY','ADVANCE','BONUS','DEDUCTION')),
    PaymentMethod   VARCHAR(30)    NULL
                        CHECK (PaymentMethod IS NULL OR PaymentMethod IN ('CASH','UPI','BANK_TRANSFER','CHEQUE','CARD','OTHER')),
    ReferenceNumber VARCHAR(100)   NULL,
    Notes           VARCHAR(500)   NULL,
    PaidBy          INT            NULL REFERENCES Users(Id),
    CreatedAt       TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- 12. MATERIALS (Inventory)
CREATE TABLE IF NOT EXISTS Materials (
    Id              SERIAL PRIMARY KEY,
    OrgId           INT            NOT NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
    Name            VARCHAR(200)   NOT NULL,
    MaterialCode    VARCHAR(50)    NULL,
    Category        VARCHAR(50)    NULL,
    Unit            VARCHAR(30)    NOT NULL DEFAULT 'KG',
    AvailableQty    DECIMAL(18,2)  NOT NULL DEFAULT 0,
    MinStockLevel   DECIMAL(18,2)  NOT NULL DEFAULT 0,
    UnitPrice       DECIMAL(18,2)  NOT NULL DEFAULT 0,
    Supplier        VARCHAR(200)   NULL,
    StorageLocation VARCHAR(200)   NULL,
    IsActive        BOOLEAN        NOT NULL DEFAULT TRUE,
    CreatedAt       TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt       TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- 13. STOCK MOVEMENTS (In / Out)
CREATE TABLE IF NOT EXISTS StockMovements (
    Id              SERIAL PRIMARY KEY,
    MaterialId      INT            NOT NULL REFERENCES Materials(Id) ON DELETE CASCADE,
    ProjectId       INT            NULL REFERENCES Projects(Id),
    MovementType    VARCHAR(10)    NOT NULL CHECK (MovementType IN ('IN','OUT')),
    Quantity        DECIMAL(18,2)  NOT NULL,
    Notes           VARCHAR(500)   NULL,
    MovedBy         INT            NULL REFERENCES Users(Id),
    CreatedAt       TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- 14. MATERIAL REQUESTS
CREATE TABLE IF NOT EXISTS MaterialRequests (
    Id              SERIAL PRIMARY KEY,
    OrgId           INT            NOT NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
    ProjectId       INT            NOT NULL REFERENCES Projects(Id),
    MaterialId      INT            NOT NULL REFERENCES Materials(Id),
    RequestedQty    DECIMAL(18,2)  NOT NULL,
    IssuedQty       DECIMAL(18,2)  NULL,
    Reason          VARCHAR(500)   NULL,
    Status          VARCHAR(20)    NOT NULL DEFAULT 'PENDING'
                        CHECK (Status IN ('PENDING','APPROVED','REJECTED','PARTIALLY_ISSUED','ISSUED')),
    RequestedBy     INT            NOT NULL REFERENCES Users(Id),
    ReviewedBy      INT            NULL REFERENCES Users(Id),
    ReviewRemarks   VARCHAR(500)   NULL,
    IssuedDate      DATE           NULL,
    CreatedAt       TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt       TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- 15. DAILY PROGRESS REPORTS
CREATE TABLE IF NOT EXISTS DailyReports (
    Id              SERIAL PRIMARY KEY,
    OrgId           INT            NOT NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
    ProjectId       INT            NOT NULL REFERENCES Projects(Id),
    ReportDate      DATE           NOT NULL,
    WorkCompleted   TEXT           NULL,
    WorkInProgress  TEXT           NULL,
    LabourCount     INT            NOT NULL DEFAULT 0,
    AttendanceSummary VARCHAR(500) NULL,
    MaterialsUsed   TEXT           NULL,
    Issues          TEXT           NULL,
    Delays          TEXT           NULL,
    Weather         VARCHAR(50)    NULL,
    PlannedWork     TEXT           NULL,
    SubmittedBy     INT            NOT NULL REFERENCES Users(Id),
    CreatedAt       TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt       TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- 16. SITE ISSUES
CREATE TABLE IF NOT EXISTS SiteIssues (
    Id              SERIAL PRIMARY KEY,
    OrgId           INT            NOT NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
    ProjectId       INT            NOT NULL REFERENCES Projects(Id),
    Title           VARCHAR(300)   NOT NULL,
    Description     TEXT           NULL,
    Priority        VARCHAR(10)    NOT NULL DEFAULT 'MEDIUM'
                        CHECK (Priority IN ('LOW','MEDIUM','HIGH','CRITICAL')),
    Status          VARCHAR(20)    NOT NULL DEFAULT 'OPEN'
                        CHECK (Status IN ('OPEN','IN_PROGRESS','RESOLVED','CLOSED')),
    ReportedBy      INT            NOT NULL REFERENCES Users(Id),
    AssignedTo      INT            NULL REFERENCES Users(Id),
    ResolutionNotes TEXT           NULL,
    CreatedAt       TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt       TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- 17. DOCUMENTS
CREATE TABLE IF NOT EXISTS Documents (
    Id              SERIAL PRIMARY KEY,
    OrgId           INT            NOT NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
    ProjectId       INT            NULL REFERENCES Projects(Id),
    RelatedEntity   VARCHAR(50)    NULL,
    RelatedEntityId INT            NULL,
    FileName        VARCHAR(300)   NOT NULL,
    FileUrl         VARCHAR(500)   NOT NULL,
    FileType        VARCHAR(50)    NULL,
    FileSizeBytes   BIGINT         NOT NULL DEFAULT 0,
    Category        VARCHAR(50)    NULL,
    UploadedBy      INT            NOT NULL REFERENCES Users(Id),
    CreatedAt       TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- 17b. STORAGE RESERVATIONS (Concurrency-Safe Quota Enforcement)
CREATE TABLE IF NOT EXISTS StorageReservations (
    Id            UUID PRIMARY KEY,
    OrgId         INT NOT NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
    ReservedBytes BIGINT NOT NULL,
    ExpiresAt     TIMESTAMPTZ NOT NULL,
    CreatedAt     TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- 18. NOTIFICATIONS
CREATE TABLE IF NOT EXISTS Notifications (
    Id              SERIAL PRIMARY KEY,
    OrgId           INT            NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
    UserId          INT            NOT NULL REFERENCES Users(Id),
    Title           VARCHAR(300)   NOT NULL,
    Message         TEXT           NULL,
    Type            VARCHAR(50)    NOT NULL DEFAULT 'INFO',
    ReferenceEntity VARCHAR(50)    NULL,
    ReferenceId     INT            NULL,
    IsRead          BOOLEAN        NOT NULL DEFAULT FALSE,
    CreatedAt       TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- 19. ANNOUNCEMENTS
CREATE TABLE IF NOT EXISTS Announcements (
    Id              SERIAL PRIMARY KEY,
    OrgId           INT            NOT NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
    Title           VARCHAR(300)   NOT NULL,
    Message         TEXT           NOT NULL,
    TargetRole      VARCHAR(20)    NULL,
    ProjectId       INT            NULL REFERENCES Projects(Id),
    CreatedBy       INT            NOT NULL REFERENCES Users(Id),
    CreatedAt       TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- 20. AUDIT LOGS
CREATE TABLE IF NOT EXISTS AuditLogs (
    Id              SERIAL PRIMARY KEY,
    OrgId           INT            NULL REFERENCES Organizations(Id),
    UserId          INT            NULL REFERENCES Users(Id),
    Action          VARCHAR(100)   NOT NULL,
    Entity          VARCHAR(50)    NOT NULL,
    EntityId        INT            NULL,
    Details         TEXT           NULL,
    IpAddress       VARCHAR(50)    NULL,
    Status          VARCHAR(50)    NOT NULL DEFAULT 'SUCCESS',
    CreatedAt       TIMESTAMPTZ      NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- ============================================================
--  INDEXES
-- ============================================================

CREATE INDEX IF NOT EXISTS IX_Organizations_Status ON Organizations(Status);

CREATE INDEX IF NOT EXISTS IX_Users_OrgId ON Users(OrgId);
CREATE INDEX IF NOT EXISTS IX_Users_Role ON Users(Role);
CREATE INDEX IF NOT EXISTS IX_Users_Email ON Users(Email);
CREATE UNIQUE INDEX IF NOT EXISTS UQ_Users_NormalizedEmail ON Users(LOWER(TRIM(Email))) WHERE Email IS NOT NULL AND Email <> '';
CREATE INDEX IF NOT EXISTS IX_Users_EmployeeId ON Users(EmployeeId);

CREATE INDEX IF NOT EXISTS IX_Projects_OrgId ON Projects(OrgId);
CREATE INDEX IF NOT EXISTS IX_Projects_Status ON Projects(Status);

CREATE INDEX IF NOT EXISTS IX_ProjectAssignments_UserId ON ProjectAssignments(UserId);
CREATE INDEX IF NOT EXISTS IX_ProjectAssignments_ProjectId ON ProjectAssignments(ProjectId);

CREATE INDEX IF NOT EXISTS IX_Attendance_OrgId ON Attendance(OrgId);
CREATE INDEX IF NOT EXISTS IX_Attendance_Date ON Attendance(Date);
CREATE INDEX IF NOT EXISTS IX_Attendance_UserId ON Attendance(UserId);
CREATE INDEX IF NOT EXISTS IX_Attendance_OrgId_Date ON Attendance(OrgId, Date);

CREATE INDEX IF NOT EXISTS IX_Tasks_OrgId ON Tasks(OrgId);
CREATE INDEX IF NOT EXISTS IX_Tasks_ProjectId ON Tasks(ProjectId);
CREATE INDEX IF NOT EXISTS IX_Tasks_AssignedTo ON Tasks(AssignedTo);
CREATE INDEX IF NOT EXISTS IX_Tasks_Status ON Tasks(Status);
CREATE INDEX IF NOT EXISTS IX_Tasks_OrgId_Status ON Tasks(OrgId, Status);

CREATE INDEX IF NOT EXISTS IX_Expenses_OrgId ON Expenses(OrgId);
CREATE INDEX IF NOT EXISTS IX_Expenses_ProjectId ON Expenses(ProjectId);
CREATE INDEX IF NOT EXISTS IX_Expenses_Date ON Expenses(Date);
CREATE INDEX IF NOT EXISTS IX_Expenses_OrgId_Date ON Expenses(OrgId, Date);

CREATE INDEX IF NOT EXISTS IX_Payments_OrgId ON Payments(OrgId);
CREATE INDEX IF NOT EXISTS IX_Payments_UserId ON Payments(UserId);
CREATE INDEX IF NOT EXISTS IX_Payments_Date ON Payments(PaymentDate);

CREATE INDEX IF NOT EXISTS IX_Materials_OrgId ON Materials(OrgId);
CREATE INDEX IF NOT EXISTS IX_Materials_OrgId_IsActive ON Materials(OrgId, IsActive);
CREATE INDEX IF NOT EXISTS IX_StockMovements_MaterialId ON StockMovements(MaterialId);

CREATE INDEX IF NOT EXISTS IX_MaterialRequests_OrgId ON MaterialRequests(OrgId);
CREATE INDEX IF NOT EXISTS IX_MaterialRequests_MaterialId ON MaterialRequests(MaterialId);
CREATE INDEX IF NOT EXISTS IX_MaterialRequests_Status ON MaterialRequests(Status);
CREATE INDEX IF NOT EXISTS IX_MaterialRequests_OrgId_Status ON MaterialRequests(OrgId, Status);

CREATE INDEX IF NOT EXISTS IX_DailyReports_OrgId ON DailyReports(OrgId);
CREATE INDEX IF NOT EXISTS IX_DailyReports_ProjectId ON DailyReports(ProjectId);
CREATE INDEX IF NOT EXISTS IX_DailyReports_Date ON DailyReports(ReportDate);
CREATE INDEX IF NOT EXISTS IX_DailyReports_OrgId_Date ON DailyReports(OrgId, ReportDate DESC);

CREATE INDEX IF NOT EXISTS IX_SiteIssues_OrgId ON SiteIssues(OrgId);
CREATE INDEX IF NOT EXISTS IX_SiteIssues_ProjectId ON SiteIssues(ProjectId);
CREATE INDEX IF NOT EXISTS IX_SiteIssues_Status ON SiteIssues(Status);
CREATE INDEX IF NOT EXISTS IX_SiteIssues_OrgId_Status ON SiteIssues(OrgId, Status);

CREATE INDEX IF NOT EXISTS IX_Documents_OrgId ON Documents(OrgId);
CREATE INDEX IF NOT EXISTS IX_Documents_ProjectId ON Documents(ProjectId);

CREATE INDEX IF NOT EXISTS IX_StorageReservations_OrgId ON StorageReservations(OrgId);
CREATE INDEX IF NOT EXISTS IX_StorageReservations_ExpiresAt ON StorageReservations(ExpiresAt);

CREATE INDEX IF NOT EXISTS IX_Notifications_UserId ON Notifications(UserId);
CREATE INDEX IF NOT EXISTS IX_Notifications_IsRead ON Notifications(IsRead);

CREATE INDEX IF NOT EXISTS IX_AuditLogs_OrgId ON AuditLogs(OrgId);
CREATE INDEX IF NOT EXISTS IX_AuditLogs_UserId ON AuditLogs(UserId);
CREATE INDEX IF NOT EXISTS IX_AuditLogs_Action ON AuditLogs(Action);
CREATE INDEX IF NOT EXISTS IX_AuditLogs_Entity ON AuditLogs(Entity);
CREATE INDEX IF NOT EXISTS IX_AuditLogs_CreatedAt ON AuditLogs(CreatedAt DESC);
CREATE INDEX IF NOT EXISTS IX_AuditLogs_OrgId_CreatedAt ON AuditLogs(OrgId, CreatedAt DESC);

CREATE INDEX IF NOT EXISTS IX_Subscriptions_OrgId ON Subscriptions(OrgId);
CREATE INDEX IF NOT EXISTS IX_Subscriptions_Status ON Subscriptions(Status);
CREATE UNIQUE INDEX IF NOT EXISTS UQ_Subscriptions_ActiveOrg ON Subscriptions(OrgId) WHERE Status IN ('ACTIVE', 'TRIAL');
CREATE INDEX IF NOT EXISTS IX_BillingInvoices_OrgId ON BillingInvoices(OrgId);
CREATE INDEX IF NOT EXISTS IX_BillingInvoices_SubscriptionId ON BillingInvoices(SubscriptionId);

-- ============================================================
--  DEFAULT SUBSCRIPTION PLANS
-- ============================================================
INSERT INTO SubscriptionPlans (Name, DisplayName, MaxProjects, MaxEmployees, MaxStorageMB, PriceMonthly, PriceYearly, TrialDays, Features)
VALUES
('FREE_TRIAL',    'Free Trial',    3,    10,   100,   0,       0,       14, '["projects","attendance","tasks"]'),
('BASIC',         'Basic',         10,   50,   1000,  999,     9990,    0,  '["projects","attendance","tasks","expenses","payments"]'),
('PROFESSIONAL',  'Professional',  50,   200,  5000,  2499,    24990,   0,  '["projects","attendance","tasks","expenses","payments","materials","reports","documents"]'),
('ENTERPRISE',    'Enterprise',    999,  9999, 50000, 4999,    49990,   0,  '["projects","attendance","tasks","expenses","payments","materials","reports","documents","issues","analytics","api"]')
ON CONFLICT (Name) DO NOTHING;

