-- ============================================================
--  SiteSync — Super Admin Seed Script
--  Creates the first Super Admin account automatically
--  Run AFTER 001_Schema.sql
-- ============================================================

USE SiteSyncDB;
GO

-- Only seed if no Super Admin exists
IF NOT EXISTS (SELECT 1 FROM Users WHERE Role = 'SUPER_ADMIN')
BEGIN
    -- Password: SuperAdmin@123 (BCrypt hash, workfactor 12)
    -- Generated via: BCrypt.Net.BCrypt.HashPassword("SuperAdmin@123", 12)
    DECLARE @Hash NVARCHAR(200) = '$2a$12$LJ3m4ys4FzGWbMqXCQz8/.K4M8r8HX8sCj9gS5kX9v8YGJHey1CdO';

    INSERT INTO Users (OrgId, Username, Email, PasswordHash, FullName, Role, IsActive, MustChangePassword)
    VALUES (NULL, 'superadmin', 'superadmin@sitesync.com', @Hash, 'Super Administrator', 'SUPER_ADMIN', 1, 1);

    PRINT 'Super Admin account created. Username: superadmin / Password: SuperAdmin@123';
END
ELSE
BEGIN
    PRINT 'Super Admin already exists. Skipping seed.';
END
GO
