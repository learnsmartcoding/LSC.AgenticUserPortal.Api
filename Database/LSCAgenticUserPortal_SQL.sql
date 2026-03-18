use [master]
go

-- ==========================================
-- Create Database
-- ==========================================
IF NOT EXISTS (SELECT 1 FROM sys.databases WHERE name = 'LSCAgenticUserPortal')
BEGIN
    -- Create the database
    CREATE DATABASE LSCAgenticUserPortal;
END
ELSE
BEGIN
   DROP DATABASE LSCAgenticUserPortal;
END

Go
use LSCAgenticUserPortal


-- ==========================================
-- Roles Table
-- ==========================================
CREATE TABLE dbo.Roles (
    Id INT IDENTITY(1,1) NOT NULL,
    Name NVARCHAR(100) NOT NULL,
    Description NVARCHAR(255) NULL,
    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Roles_CreatedAt DEFAULT SYSUTCDATETIME(),

    CONSTRAINT PK_Roles PRIMARY KEY (Id),
    CONSTRAINT UQ_Roles_Name UNIQUE (Name)
);
GO

-- ==========================================
-- UserProfiles Table
-- ==========================================
CREATE TABLE dbo.UserProfiles (
    Id INT IDENTITY(1,1) NOT NULL,
    FirstName NVARCHAR(150) NOT NULL,
    LastName NVARCHAR(150) NOT NULL,
    Email NVARCHAR(255) NOT NULL,
    IsActive BIT NOT NULL CONSTRAINT DF_UserProfiles_IsActive DEFAULT 1,
    IsDeleted BIT NOT NULL CONSTRAINT DF_UserProfiles_IsDeleted DEFAULT 0,
    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_UserProfiles_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt DATETIME2 NULL,

    CONSTRAINT PK_UserProfiles PRIMARY KEY (Id),
    CONSTRAINT UQ_UserProfiles_Email UNIQUE (Email)
);
GO

-- ==========================================
-- UserRoles Table
-- ==========================================
CREATE TABLE dbo.UserRoles (
    UserId INT NOT NULL,
    RoleId INT NOT NULL,
    AssignedAt DATETIME2 NOT NULL CONSTRAINT DF_UserRoles_AssignedAt DEFAULT SYSUTCDATETIME(),

    CONSTRAINT PK_UserRoles PRIMARY KEY (UserId, RoleId),

    CONSTRAINT FK_UserRoles_UserProfiles 
        FOREIGN KEY (UserId)
        REFERENCES dbo.UserProfiles(Id)
        ON DELETE CASCADE,

    CONSTRAINT FK_UserRoles_Roles
        FOREIGN KEY (RoleId)
        REFERENCES dbo.Roles(Id)
        ON DELETE CASCADE
);
GO

-- ==========================================
-- Indexes
-- ==========================================
CREATE INDEX IX_UserProfiles_LastName ON dbo.UserProfiles(LastName);
CREATE INDEX IX_UserProfiles_IsActive ON dbo.UserProfiles(IsActive);
CREATE INDEX IX_UserRoles_RoleId ON dbo.UserRoles(RoleId);
GO

-- ==========================================
-- Seed Roles
-- ==========================================
INSERT INTO dbo.Roles (Name, Description)
VALUES 
('Admin', 'System Administrator with full access'),
('Manager', 'Business Manager with limited modification rights'),
('Viewer', 'Read-only access to system data');
GO

-- ==========================================
-- Seed UserProfiles (30 realistic users)
-- ==========================================
INSERT INTO dbo.UserProfiles (FirstName, LastName, Email)
VALUES
('John', 'Doe', 'john.doe@lscportal.com'),
('Jane', 'Smith', 'jane.smith@lscportal.com'),
('Michael', 'Johnson', 'michael.johnson@lscportal.com'),
('Emily', 'Davis', 'emily.davis@lscportal.com'),
('David', 'Wilson', 'david.wilson@lscportal.com'),
('Sophia', 'Martinez', 'sophia.martinez@lscportal.com'),
('Daniel', 'Anderson', 'daniel.anderson@lscportal.com'),
('Olivia', 'Thomas', 'olivia.thomas@lscportal.com'),
('James', 'Taylor', 'james.taylor@lscportal.com'),
('Ava', 'Moore', 'ava.moore@lscportal.com'),
('William', 'Jackson', 'william.jackson@lscportal.com'),
('Isabella', 'White', 'isabella.white@lscportal.com'),
('Benjamin', 'Harris', 'benjamin.harris@lscportal.com'),
('Mia', 'Clark', 'mia.clark@lscportal.com'),
('Lucas', 'Lewis', 'lucas.lewis@lscportal.com'),
('Charlotte', 'Walker', 'charlotte.walker@lscportal.com'),
('Henry', 'Hall', 'henry.hall@lscportal.com'),
('Amelia', 'Allen', 'amelia.allen@lscportal.com'),
('Alexander', 'Young', 'alexander.young@lscportal.com'),
('Harper', 'King', 'harper.king@lscportal.com'),
('Ethan', 'Wright', 'ethan.wright@lscportal.com'),
('Evelyn', 'Scott', 'evelyn.scott@lscportal.com'),
('Sebastian', 'Green', 'sebastian.green@lscportal.com'),
('Abigail', 'Baker', 'abigail.baker@lscportal.com'),
('Matthew', 'Nelson', 'matthew.nelson@lscportal.com'),
('Ella', 'Carter', 'ella.carter@lscportal.com'),
('Jackson', 'Mitchell', 'jackson.mitchell@lscportal.com'),
('Scarlett', 'Perez', 'scarlett.perez@lscportal.com'),
('Logan', 'Roberts', 'logan.roberts@lscportal.com'),
('Grace', 'Turner', 'grace.turner@lscportal.com');
GO

-- ==========================================
-- Assign Roles
-- ==========================================

-- Admins (first 3 users)
INSERT INTO dbo.UserRoles (UserId, RoleId)
SELECT Id, 1 FROM dbo.UserProfiles WHERE Id IN (1,2,3);

-- Managers (next 7 users)
INSERT INTO dbo.UserRoles (UserId, RoleId)
SELECT Id, 2 FROM dbo.UserProfiles WHERE Id BETWEEN 4 AND 10;

-- Viewers (remaining users)
INSERT INTO dbo.UserRoles (UserId, RoleId)
SELECT Id, 3 FROM dbo.UserProfiles WHERE Id > 10;

GO