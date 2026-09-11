-- ============================================================
--  SiteSync — Complete MSSQL Database Schema
--  Multi-tenant SaaS for Construction Management
--  Run this script once on your MSSQL server
-- ============================================================

USE master;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'SiteSyncDB')
    CREATE DATABASE SiteSyncDB;
GO

USE SiteSyncDB;
GO

-- ══════════════════════════════════════════════════════════════
--  1. ORGANIZATIONS (Tenants)
-- ══════════════════════════════════════════════════════════════
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Organizations')
CREATE TABLE Organizations (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    Name            NVARCHAR(200)   NOT NULL,
    Email           NVARCHAR(200)   NULL,
    Phone           NVARCHAR(20)    NULL,
    Address         NVARCHAR(500)   NULL,
    City            NVARCHAR(100)   NULL,
    State           NVARCHAR(100)   NULL,
    GstNumber       NVARCHAR(50)    NULL,
    LogoUrl         NVARCHAR(500)   NULL,
    Status          NVARCHAR(20)    NOT NULL DEFAULT 'ACTIVE'
                        CHECK (Status IN ('ACTIVE','SUSPENDED','INACTIVE')),
    CreatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE()
);
GO

-- ══════════════════════════════════════════════════════════════
--  2. SUBSCRIPTION PLANS
-- ══════════════════════════════════════════════════════════════
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'SubscriptionPlans')
CREATE TABLE SubscriptionPlans (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    Name            NVARCHAR(50)    NOT NULL UNIQUE,
    DisplayName     NVARCHAR(100)   NOT NULL,
    MaxProjects     INT             NOT NULL DEFAULT 5,
    MaxEmployees    INT             NOT NULL DEFAULT 20,
    MaxStorageMB    INT             NOT NULL DEFAULT 500,
    Features        NVARCHAR(MAX)   NULL,         -- JSON array of feature keys
    PriceMonthly    DECIMAL(10,2)   NOT NULL DEFAULT 0,
    PriceYearly     DECIMAL(10,2)   NOT NULL DEFAULT 0,
    BillingCycle    NVARCHAR(20)    NOT NULL DEFAULT 'MONTHLY'
                        CHECK (BillingCycle IN ('MONTHLY','YEARLY','LIFETIME')),
    IsActive        BIT             NOT NULL DEFAULT 1,
    TrialDays       INT             NOT NULL DEFAULT 0,
    CreatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE()
);
GO

-- ══════════════════════════════════════════════════════════════
--  3. SUBSCRIPTIONS (Org ↔ Plan)
-- ══════════════════════════════════════════════════════════════
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Subscriptions')
CREATE TABLE Subscriptions (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    OrgId           INT             NOT NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
    PlanId          INT             NOT NULL REFERENCES SubscriptionPlans(Id),
    Status          NVARCHAR(20)    NOT NULL DEFAULT 'ACTIVE'
                        CHECK (Status IN ('ACTIVE','EXPIRED','CANCELLED','TRIAL')),
    StartDate       DATE            NOT NULL DEFAULT CAST(GETUTCDATE() AS DATE),
    EndDate         DATE            NULL,
    TrialEndsAt     DATE            NULL,
    CreatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE()
);
GO

-- ══════════════════════════════════════════════════════════════
--  4. USERS (All roles in one table)
-- ══════════════════════════════════════════════════════════════
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Users')
CREATE TABLE Users (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    OrgId           INT             NULL REFERENCES Organizations(Id) ON DELETE SET NULL,
    Username        NVARCHAR(100)   NOT NULL UNIQUE,
    Email           NVARCHAR(200)   NULL,
    Phone           NVARCHAR(20)    NULL,
    PasswordHash    NVARCHAR(200)   NOT NULL,
    FullName        NVARCHAR(200)   NOT NULL,
    Role            NVARCHAR(20)    NOT NULL
                        CHECK (Role IN ('SUPER_ADMIN','COMPANY_OWNER','ADMIN','MANAGER','SUPERVISOR','LABOUR')),
    EmployeeId      NVARCHAR(50)    NULL,
    Address         NVARCHAR(500)   NULL,
    City            NVARCHAR(100)   NULL,
    State           NVARCHAR(100)   NULL,
    Skill           NVARCHAR(100)   NULL,
    DailyWage       DECIMAL(10,2)   NOT NULL DEFAULT 0,
    JoiningDate     DATE            NULL,
    ProfileImageUrl NVARCHAR(500)   NULL,
    EmergencyContact NVARCHAR(100)  NULL,
    IsActive        BIT             NOT NULL DEFAULT 1,
    MustChangePassword BIT          NOT NULL DEFAULT 0,
    LastLoginAt     DATETIME2       NULL,
    CreatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE()
);
GO

-- ══════════════════════════════════════════════════════════════
--  5. PROJECTS
-- ══════════════════════════════════════════════════════════════
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Projects')
CREATE TABLE Projects (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    OrgId           INT             NOT NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
    ProjectCode     NVARCHAR(50)    NULL,
    Name            NVARCHAR(200)   NOT NULL,
    ClientName      NVARCHAR(200)   NULL,
    ClientPhone     NVARCHAR(20)    NULL,
    ClientEmail     NVARCHAR(200)   NULL,
    ProjectType     NVARCHAR(100)   NULL,
    Address         NVARCHAR(500)   NULL,
    City            NVARCHAR(100)   NULL,
    Description     NVARCHAR(MAX)   NULL,
    StartDate       DATE            NULL,
    ExpectedEndDate DATE            NULL,
    ActualEndDate   DATE            NULL,
    Budget          DECIMAL(18,2)   NOT NULL DEFAULT 0,
    Progress        INT             NOT NULL DEFAULT 0 CHECK (Progress BETWEEN 0 AND 100),
    Status          NVARCHAR(20)    NOT NULL DEFAULT 'PLANNED'
                        CHECK (Status IN ('PLANNED','ACTIVE','ON_HOLD','COMPLETED','CANCELLED')),
    CreatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE()
);
GO

-- ══════════════════════════════════════════════════════════════
--  6. PROJECT ASSIGNMENTS (User ↔ Project many-to-many)
-- ══════════════════════════════════════════════════════════════
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'ProjectAssignments')
CREATE TABLE ProjectAssignments (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    ProjectId       INT             NOT NULL REFERENCES Projects(Id) ON DELETE CASCADE,
    UserId          INT             NOT NULL REFERENCES Users(Id) ON DELETE CASCADE,
    AssignedAt      DATETIME2       NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT UQ_ProjectAssignment UNIQUE (ProjectId, UserId)
);
GO

-- ══════════════════════════════════════════════════════════════
--  7. ATTENDANCE
-- ══════════════════════════════════════════════════════════════
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Attendance')
CREATE TABLE Attendance (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    OrgId           INT             NOT NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
    UserId          INT             NOT NULL REFERENCES Users(Id),
    ProjectId       INT             NULL REFERENCES Projects(Id),
    Date            DATE            NOT NULL,
    Status          NVARCHAR(20)    NOT NULL DEFAULT 'PRESENT'
                        CHECK (Status IN ('PRESENT','ABSENT','HALF_DAY','LEAVE','LATE')),
    HoursWorked     DECIMAL(5,2)    NOT NULL DEFAULT 8,
    MarkedBy        INT             NULL REFERENCES Users(Id),
    Notes           NVARCHAR(500)   NULL,
    CreatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT UQ_Attendance_User_Date UNIQUE (UserId, Date)
);
GO

-- ══════════════════════════════════════════════════════════════
--  8. TASKS
-- ══════════════════════════════════════════════════════════════
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Tasks')
CREATE TABLE Tasks (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    OrgId           INT             NOT NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
    ProjectId       INT             NOT NULL REFERENCES Projects(Id),
    Title           NVARCHAR(300)   NOT NULL,
    Description     NVARCHAR(MAX)   NULL,
    AssignedTo      INT             NULL REFERENCES Users(Id),
    AssignedBy      INT             NULL REFERENCES Users(Id),
    Priority        NVARCHAR(10)    NOT NULL DEFAULT 'MEDIUM'
                        CHECK (Priority IN ('LOW','MEDIUM','HIGH','URGENT')),
    Status          NVARCHAR(20)    NOT NULL DEFAULT 'TODO'
                        CHECK (Status IN ('TODO','IN_PROGRESS','BLOCKED','COMPLETED')),
    Progress        INT             NOT NULL DEFAULT 0 CHECK (Progress BETWEEN 0 AND 100),
    StartDate       DATE            NULL,
    DueDate         DATE            NULL,
    CompletionDate  DATE            NULL,
    CreatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE()
);
GO

-- ══════════════════════════════════════════════════════════════
--  9. TASK COMMENTS
-- ══════════════════════════════════════════════════════════════
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'TaskComments')
CREATE TABLE TaskComments (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    TaskId          INT             NOT NULL REFERENCES Tasks(Id) ON DELETE CASCADE,
    UserId          INT             NOT NULL REFERENCES Users(Id),
    Comment         NVARCHAR(MAX)   NOT NULL,
    CreatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE()
);
GO

-- ══════════════════════════════════════════════════════════════
--  10. EXPENSES
-- ══════════════════════════════════════════════════════════════
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Expenses')
CREATE TABLE Expenses (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    OrgId           INT             NOT NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
    ProjectId       INT             NULL REFERENCES Projects(Id),
    Category        NVARCHAR(50)    NOT NULL
                        CHECK (Category IN ('LABOUR','MATERIAL','EQUIPMENT','TRANSPORT',
                               'FUEL','CONTRACTOR_PAYMENT','MAINTENANCE','FOOD','MISCELLANEOUS')),
    Amount          DECIMAL(18,2)   NOT NULL,
    Date            DATE            NOT NULL,
    PaymentMethod   NVARCHAR(30)    NULL
                        CHECK (PaymentMethod IS NULL OR PaymentMethod IN ('CASH','UPI','BANK_TRANSFER','CHEQUE','CARD','OTHER')),
    Description     NVARCHAR(500)   NULL,
    ReceiptUrl      NVARCHAR(500)   NULL,
    ApprovalStatus  NVARCHAR(20)    NOT NULL DEFAULT 'APPROVED'
                        CHECK (ApprovalStatus IN ('PENDING','APPROVED','REJECTED')),
    AddedBy         INT             NULL REFERENCES Users(Id),
    CreatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE()
);
GO

-- ══════════════════════════════════════════════════════════════
--  11. PAYMENTS (Wages)
-- ══════════════════════════════════════════════════════════════
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Payments')
CREATE TABLE Payments (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    OrgId           INT             NOT NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
    UserId          INT             NOT NULL REFERENCES Users(Id),
    ProjectId       INT             NULL REFERENCES Projects(Id),
    Amount          DECIMAL(18,2)   NOT NULL,
    PaymentDate     DATE            NOT NULL,
    PaymentType     NVARCHAR(20)    NOT NULL DEFAULT 'DAILY'
                        CHECK (PaymentType IN ('DAILY','WEEKLY','MONTHLY','ADVANCE','BONUS','DEDUCTION')),
    PaymentMethod   NVARCHAR(30)    NULL
                        CHECK (PaymentMethod IS NULL OR PaymentMethod IN ('CASH','UPI','BANK_TRANSFER','CHEQUE','CARD','OTHER')),
    ReferenceNumber NVARCHAR(100)   NULL,
    Notes           NVARCHAR(500)   NULL,
    PaidBy          INT             NULL REFERENCES Users(Id),
    CreatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE()
);
GO

-- ══════════════════════════════════════════════════════════════
--  12. MATERIALS (Inventory)
-- ══════════════════════════════════════════════════════════════
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Materials')
CREATE TABLE Materials (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    OrgId           INT             NOT NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
    Name            NVARCHAR(200)   NOT NULL,
    MaterialCode    NVARCHAR(50)    NULL,
    Category        NVARCHAR(50)    NULL,
    Unit            NVARCHAR(30)    NOT NULL DEFAULT 'KG',
    AvailableQty    DECIMAL(18,2)   NOT NULL DEFAULT 0,
    MinStockLevel   DECIMAL(18,2)   NOT NULL DEFAULT 0,
    UnitPrice       DECIMAL(18,2)   NOT NULL DEFAULT 0,
    Supplier        NVARCHAR(200)   NULL,
    StorageLocation NVARCHAR(200)   NULL,
    IsActive        BIT             NOT NULL DEFAULT 1,
    CreatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE()
);
GO

-- ══════════════════════════════════════════════════════════════
--  13. STOCK MOVEMENTS (In / Out)
-- ══════════════════════════════════════════════════════════════
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'StockMovements')
CREATE TABLE StockMovements (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    MaterialId      INT             NOT NULL REFERENCES Materials(Id) ON DELETE CASCADE,
    ProjectId       INT             NULL REFERENCES Projects(Id),
    MovementType    NVARCHAR(10)    NOT NULL CHECK (MovementType IN ('IN','OUT')),
    Quantity        DECIMAL(18,2)   NOT NULL,
    Notes           NVARCHAR(500)   NULL,
    MovedBy         INT             NULL REFERENCES Users(Id),
    CreatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE()
);
GO

-- ══════════════════════════════════════════════════════════════
--  14. MATERIAL REQUESTS
-- ══════════════════════════════════════════════════════════════
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'MaterialRequests')
CREATE TABLE MaterialRequests (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    OrgId           INT             NOT NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
    ProjectId       INT             NOT NULL REFERENCES Projects(Id),
    MaterialId      INT             NOT NULL REFERENCES Materials(Id),
    RequestedQty    DECIMAL(18,2)   NOT NULL,
    IssuedQty       DECIMAL(18,2)   NULL,
    Reason          NVARCHAR(500)   NULL,
    Status          NVARCHAR(20)    NOT NULL DEFAULT 'PENDING'
                        CHECK (Status IN ('PENDING','APPROVED','REJECTED','PARTIALLY_ISSUED','ISSUED')),
    RequestedBy     INT             NOT NULL REFERENCES Users(Id),
    ReviewedBy      INT             NULL REFERENCES Users(Id),
    ReviewRemarks   NVARCHAR(500)   NULL,
    IssuedDate      DATE            NULL,
    CreatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE()
);
GO

-- ══════════════════════════════════════════════════════════════
--  15. DAILY PROGRESS REPORTS
-- ══════════════════════════════════════════════════════════════
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'DailyReports')
CREATE TABLE DailyReports (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    OrgId           INT             NOT NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
    ProjectId       INT             NOT NULL REFERENCES Projects(Id),
    ReportDate      DATE            NOT NULL,
    WorkCompleted   NVARCHAR(MAX)   NULL,
    WorkInProgress  NVARCHAR(MAX)   NULL,
    LabourCount     INT             NOT NULL DEFAULT 0,
    AttendanceSummary NVARCHAR(500) NULL,
    MaterialsUsed   NVARCHAR(MAX)   NULL,
    Issues          NVARCHAR(MAX)   NULL,
    Delays          NVARCHAR(MAX)   NULL,
    Weather         NVARCHAR(50)    NULL,
    PlannedWork     NVARCHAR(MAX)   NULL,
    SubmittedBy     INT             NOT NULL REFERENCES Users(Id),
    CreatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE()
);
GO

-- ══════════════════════════════════════════════════════════════
--  16. SITE ISSUES
-- ══════════════════════════════════════════════════════════════
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'SiteIssues')
CREATE TABLE SiteIssues (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    OrgId           INT             NOT NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
    ProjectId       INT             NOT NULL REFERENCES Projects(Id),
    Title           NVARCHAR(300)   NOT NULL,
    Description     NVARCHAR(MAX)   NULL,
    Priority        NVARCHAR(10)    NOT NULL DEFAULT 'MEDIUM'
                        CHECK (Priority IN ('LOW','MEDIUM','HIGH','CRITICAL')),
    Status          NVARCHAR(20)    NOT NULL DEFAULT 'OPEN'
                        CHECK (Status IN ('OPEN','IN_PROGRESS','RESOLVED','CLOSED')),
    ReportedBy      INT             NOT NULL REFERENCES Users(Id),
    AssignedTo      INT             NULL REFERENCES Users(Id),
    ResolutionNotes NVARCHAR(MAX)   NULL,
    CreatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE()
);
GO

-- ══════════════════════════════════════════════════════════════
--  17. DOCUMENTS
-- ══════════════════════════════════════════════════════════════
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Documents')
CREATE TABLE Documents (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    OrgId           INT             NOT NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
    ProjectId       INT             NULL REFERENCES Projects(Id),
    RelatedEntity   NVARCHAR(50)    NULL,          -- 'DailyReport','SiteIssue','Task', etc.
    RelatedEntityId INT             NULL,
    FileName        NVARCHAR(300)   NOT NULL,
    FileUrl         NVARCHAR(500)   NOT NULL,
    FileType        NVARCHAR(50)    NULL,
    FileSizeBytes   BIGINT          NOT NULL DEFAULT 0,
    Category        NVARCHAR(50)    NULL,           -- 'DRAWING','CONTRACT','BILL','INVOICE','RECEIPT','PHOTO','REPORT','OTHER'
    UploadedBy      INT             NOT NULL REFERENCES Users(Id),
    CreatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE()
);
GO

-- ══════════════════════════════════════════════════════════════
--  18. NOTIFICATIONS
-- ══════════════════════════════════════════════════════════════
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Notifications')
CREATE TABLE Notifications (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    OrgId           INT             NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
    UserId          INT             NOT NULL REFERENCES Users(Id),
    Title           NVARCHAR(300)   NOT NULL,
    Message         NVARCHAR(MAX)   NULL,
    Type            NVARCHAR(50)    NOT NULL DEFAULT 'INFO',
    ReferenceEntity NVARCHAR(50)    NULL,
    ReferenceId     INT             NULL,
    IsRead          BIT             NOT NULL DEFAULT 0,
    CreatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE()
);
GO

-- ══════════════════════════════════════════════════════════════
--  19. ANNOUNCEMENTS
-- ══════════════════════════════════════════════════════════════
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Announcements')
CREATE TABLE Announcements (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    OrgId           INT             NOT NULL REFERENCES Organizations(Id) ON DELETE CASCADE,
    Title           NVARCHAR(300)   NOT NULL,
    Message         NVARCHAR(MAX)   NOT NULL,
    TargetRole      NVARCHAR(20)    NULL,           -- NULL = all roles in org
    ProjectId       INT             NULL REFERENCES Projects(Id),
    CreatedBy       INT             NOT NULL REFERENCES Users(Id),
    CreatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE()
);
GO

-- ══════════════════════════════════════════════════════════════
--  20. AUDIT LOGS
-- ══════════════════════════════════════════════════════════════
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AuditLogs')
CREATE TABLE AuditLogs (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    OrgId           INT             NULL REFERENCES Organizations(Id),
    UserId          INT             NULL REFERENCES Users(Id),
    Action          NVARCHAR(100)   NOT NULL,
    Entity          NVARCHAR(50)    NOT NULL,
    EntityId        INT             NULL,
    Details         NVARCHAR(MAX)   NULL,
    IpAddress       NVARCHAR(50)    NULL,
    CreatedAt       DATETIME2       NOT NULL DEFAULT GETUTCDATE()
);
GO

-- ══════════════════════════════════════════════════════════════
--  INDEXES
-- ══════════════════════════════════════════════════════════════

-- Organizations
CREATE INDEX IX_Organizations_Status ON Organizations(Status);

-- Users
CREATE INDEX IX_Users_OrgId ON Users(OrgId);
CREATE INDEX IX_Users_Role ON Users(Role);
CREATE INDEX IX_Users_Email ON Users(Email);
CREATE INDEX IX_Users_EmployeeId ON Users(EmployeeId);

-- Projects
CREATE INDEX IX_Projects_OrgId ON Projects(OrgId);
CREATE INDEX IX_Projects_Status ON Projects(Status);

-- ProjectAssignments
CREATE INDEX IX_ProjectAssignments_UserId ON ProjectAssignments(UserId);

-- Attendance
CREATE INDEX IX_Attendance_OrgId ON Attendance(OrgId);
CREATE INDEX IX_Attendance_Date ON Attendance(Date);
CREATE INDEX IX_Attendance_UserId ON Attendance(UserId);

-- Tasks
CREATE INDEX IX_Tasks_OrgId ON Tasks(OrgId);
CREATE INDEX IX_Tasks_ProjectId ON Tasks(ProjectId);
CREATE INDEX IX_Tasks_AssignedTo ON Tasks(AssignedTo);
CREATE INDEX IX_Tasks_Status ON Tasks(Status);

-- Expenses
CREATE INDEX IX_Expenses_OrgId ON Expenses(OrgId);
CREATE INDEX IX_Expenses_ProjectId ON Expenses(ProjectId);
CREATE INDEX IX_Expenses_Date ON Expenses(Date);

-- Payments
CREATE INDEX IX_Payments_OrgId ON Payments(OrgId);
CREATE INDEX IX_Payments_UserId ON Payments(UserId);
CREATE INDEX IX_Payments_Date ON Payments(PaymentDate);

-- Materials
CREATE INDEX IX_Materials_OrgId ON Materials(OrgId);

-- MaterialRequests
CREATE INDEX IX_MaterialRequests_OrgId ON MaterialRequests(OrgId);
CREATE INDEX IX_MaterialRequests_Status ON MaterialRequests(Status);

-- DailyReports
CREATE INDEX IX_DailyReports_OrgId ON DailyReports(OrgId);
CREATE INDEX IX_DailyReports_ProjectId ON DailyReports(ProjectId);
CREATE INDEX IX_DailyReports_Date ON DailyReports(ReportDate);

-- SiteIssues
CREATE INDEX IX_SiteIssues_OrgId ON SiteIssues(OrgId);
CREATE INDEX IX_SiteIssues_ProjectId ON SiteIssues(ProjectId);
CREATE INDEX IX_SiteIssues_Status ON SiteIssues(Status);

-- Documents
CREATE INDEX IX_Documents_OrgId ON Documents(OrgId);
CREATE INDEX IX_Documents_ProjectId ON Documents(ProjectId);

-- Notifications
CREATE INDEX IX_Notifications_UserId ON Notifications(UserId);
CREATE INDEX IX_Notifications_IsRead ON Notifications(IsRead);

-- AuditLogs
CREATE INDEX IX_AuditLogs_OrgId ON AuditLogs(OrgId);
CREATE INDEX IX_AuditLogs_CreatedAt ON AuditLogs(CreatedAt DESC);
CREATE INDEX IX_AuditLogs_Entity ON AuditLogs(Entity);
GO

-- ══════════════════════════════════════════════════════════════
--  DEFAULT SUBSCRIPTION PLANS
-- ══════════════════════════════════════════════════════════════
INSERT INTO SubscriptionPlans (Name, DisplayName, MaxProjects, MaxEmployees, MaxStorageMB, PriceMonthly, PriceYearly, TrialDays, Features) VALUES
('FREE_TRIAL',    'Free Trial',    3,    10,   100,   0,       0,       14, '["projects","attendance","tasks"]'),
('BASIC',         'Basic',         10,   50,   1000,  999,     9990,    0,  '["projects","attendance","tasks","expenses","payments"]'),
('PROFESSIONAL',  'Professional',  50,   200,  5000,  2499,    24990,   0,  '["projects","attendance","tasks","expenses","payments","materials","reports","documents"]'),
('ENTERPRISE',    'Enterprise',    999,  9999, 50000, 4999,    49990,   0,  '["projects","attendance","tasks","expenses","payments","materials","reports","documents","issues","analytics","api"]');
GO

PRINT 'SiteSync schema created successfully.';
GO
