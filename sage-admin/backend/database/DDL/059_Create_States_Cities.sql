-- 059: India's states / union territories and their cities (Admin Panel > Settings > States and cities).
--   The User Panel's Add company and lead pages pick State and City from these lists when it signs in from Sage's own
--   database (AuthSettings:LoginSource = Database); with i2k2 sign-in the lists come from i2k2 instead.
--   A company or lead keeps the names (Customers.State / City, Leads.ClientState / ClientCity), so renaming or turning
--   off a value never changes saved records. Values are turned off, never deleted. Starting values: SeedData/024.
IF OBJECT_ID(N'dbo.States', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.States
    (
        Id            INT            IDENTITY(1, 1) NOT NULL CONSTRAINT PK_States PRIMARY KEY,
        Name          NVARCHAR(100)  NOT NULL,
        SortOrder     INT            NOT NULL CONSTRAINT DF_States_SortOrder DEFAULT (0),
        IsActive      BIT            NOT NULL CONSTRAINT DF_States_IsActive DEFAULT (1),
        CreatedAtUtc  DATETIME2(3)   NOT NULL CONSTRAINT DF_States_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc  DATETIME2(3)   NULL,
        UpdatedBy     BIGINT         NULL,
        CONSTRAINT UQ_States_Name UNIQUE (Name)
    );
END
GO

IF OBJECT_ID(N'dbo.Cities', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Cities
    (
        Id            INT            IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Cities PRIMARY KEY,
        StateId       INT            NOT NULL CONSTRAINT FK_Cities_State FOREIGN KEY REFERENCES dbo.States (Id),
        Name          NVARCHAR(100)  NOT NULL,
        IsActive      BIT            NOT NULL CONSTRAINT DF_Cities_IsActive DEFAULT (1),
        CreatedAtUtc  DATETIME2(3)   NOT NULL CONSTRAINT DF_Cities_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc  DATETIME2(3)   NULL,
        UpdatedBy     BIGINT         NULL,
        CONSTRAINT UQ_Cities_State_Name UNIQUE (StateId, Name)
    );
    CREATE INDEX IX_Cities_Name ON dbo.Cities (Name) INCLUDE (StateId, IsActive);
END
GO
