-- =====================================================================================================
-- Sage release 2026-12-07: the order form's "Paid months" drop-down comes from the database.
--   DDL 050       dbo.MasterValues list type 'PaidMonths' (Code = number of months, Name = what the drop-down shows)
--   SeedData 020  1 month, 3 months (Quarterly), 6 months (Half Yearly), 12, 24 and 36 months (added only when missing)
--   Procedure     usp_MasterValue_Save (accepts PaidMonths; its code must be a number of months, 1 to 120)
-- Admins change the list in Admin Panel > Settings > Lists > Paid months.
-- Run once on the staging database (BACK IT UP FIRST), then deploy both APIs, the User Panel and the Admin Panel.
-- Safe to run twice: the DDL checks before changing, the seed only adds missing values, the procedure is CREATE OR
-- ALTER, and the DDL and seed are recorded in dbo.SchemaVersions so Deploy-Database.ps1 skips them later.
-- =====================================================================================================
SET XACT_ABORT ON;
GO
-- ---- DDL/050_Alter_MasterValues_PaidMonths.sql ----
-- 050: the order form's "Paid months" drop-down comes from a list in dbo.MasterValues (Admin Panel > Settings > Lists),
--   MasterType 'PaidMonths': Code = the number of months (1 to 120), Name = what the drop-down shows, e.g.
--   "3 months (Quarterly)". Starting values: SeedData/020_Seed_PaidMonths.sql.
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_MasterValues_Type' AND definition NOT LIKE '%PaidMonths%')
BEGIN
    ALTER TABLE dbo.MasterValues DROP CONSTRAINT CK_MasterValues_Type;
    ALTER TABLE dbo.MasterValues ADD CONSTRAINT CK_MasterValues_Type
        CHECK (MasterType IN ('BillingFrequency', 'BillingMethod', 'PaymentMethod', 'PaymentTerm', 'Currency',
                              'CompanyFor', 'ClientType', 'Distributor', 'Industry', 'BusinessType', 'CustomerType',
                              'PaidMonths'));
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'DDL/050_Alter_MasterValues_PaidMonths.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'DDL/050_Alter_MasterValues_PaidMonths.sql', '6de49410f2d8acf0e130f66cf143de78a3e152d45ccc02e8d1a96f466c3c16f6');
GO

-- ---- SeedData/020_Seed_PaidMonths.sql ----
-- Starting values for the order form's "Paid months" drop-down (DDL 050). Code = number of months. Admins add, rename,
-- reorder and turn off values in Admin Panel > Settings > Lists. Added only when missing, so admin changes are kept.
MERGE dbo.MasterValues AS t
USING (VALUES
    ('PaidMonths', '1',  N'1 month',                10),
    ('PaidMonths', '3',  N'3 months (Quarterly)',   20),
    ('PaidMonths', '6',  N'6 months (Half Yearly)', 30),
    ('PaidMonths', '12', N'12 months',              40),
    ('PaidMonths', '24', N'24 months',              50),
    ('PaidMonths', '36', N'36 months',              60)
) AS s (MasterType, Code, Name, SortOrder)
ON t.MasterType = s.MasterType AND t.Code = s.Code
WHEN NOT MATCHED THEN
    INSERT (MasterType, Code, Name, SortOrder) VALUES (s.MasterType, s.Code, s.Name, s.SortOrder);
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'SeedData/020_Seed_PaidMonths.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'SeedData/020_Seed_PaidMonths.sql', 'e5a84635304d989110f346fb24fd47b35604efdcd8856e368df3bc04b9001f5a');
GO

-- ---- StoredProcedures/usp_MasterValue_Save.sql ----
-- Admin Panel > Settings > Lists (order form and company page): adds (@Id NULL) or changes one master value. Making a value the default
-- clears the list's previous default in the same transaction. A list always keeps its default: the default cannot be
-- turned off or made "not default" directly (make another value the default instead).
-- Raises 50404 (not found), 50409 (same code or name already in the list) or 50400. Returns the value's Id.
CREATE OR ALTER PROCEDURE dbo.usp_MasterValue_Save
    @Id           INT           = NULL,
    @MasterType   VARCHAR(30),
    @Code         VARCHAR(30),
    @Name         NVARCHAR(100),
    @SortOrder    INT           = 0,
    @IsDefault    BIT           = 0,
    @IsActive     BIT           = 1,
    @ActorUserId  BIGINT        = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @MasterType NOT IN ('BillingFrequency', 'BillingMethod', 'PaymentMethod', 'PaymentTerm', 'Currency',
                           'CompanyFor', 'ClientType', 'Distributor', 'Industry', 'BusinessType', 'CustomerType', 'PaidMonths')
        THROW 50400, 'Unknown list', 1;
    -- Paid months (DDL 050): the code is the number of months.
    IF @MasterType = 'PaidMonths' AND (TRY_CAST(@Code AS INT) IS NULL OR TRY_CAST(@Code AS INT) NOT BETWEEN 1 AND 120 OR @Code LIKE '0%')
        THROW 50400, 'Paid months: the code is the number of months, 1 to 120', 1;
    IF @IsDefault = 1 AND @IsActive = 0
        THROW 50400, 'A default value must be active', 1;

    BEGIN TRAN;

    IF @Id IS NOT NULL
    BEGIN
        DECLARE @wasDefault BIT, @type VARCHAR(30);
        SELECT @wasDefault = IsDefault, @type = MasterType FROM dbo.MasterValues WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id;
        IF @type IS NULL OR @type <> @MasterType
            THROW 50404, 'List value not found', 1;
        IF @wasDefault = 1 AND (@IsDefault = 0 OR @IsActive = 0)
            THROW 50400, 'This is the default. Make another value the default first', 1;
    END

    IF EXISTS (SELECT 1 FROM dbo.MasterValues WITH (UPDLOCK, HOLDLOCK)
               WHERE MasterType = @MasterType AND (Code = @Code OR Name = @Name) AND (@Id IS NULL OR Id <> @Id))
        THROW 50409, 'This list already has a value with the same code or name', 1;

    IF @IsDefault = 1
        UPDATE dbo.MasterValues SET IsDefault = 0, UpdatedAtUtc = SYSUTCDATETIME(), UpdatedBy = @ActorUserId
        WHERE MasterType = @MasterType AND IsDefault = 1 AND (@Id IS NULL OR Id <> @Id);

    IF @Id IS NULL
    BEGIN
        INSERT dbo.MasterValues (MasterType, Code, Name, SortOrder, IsDefault, IsActive, UpdatedBy)
        VALUES (@MasterType, @Code, @Name, @SortOrder, @IsDefault, @IsActive, @ActorUserId);
        SET @Id = SCOPE_IDENTITY();
    END
    ELSE
        UPDATE dbo.MasterValues
        SET Code = @Code, Name = @Name, SortOrder = @SortOrder, IsDefault = @IsDefault, IsActive = @IsActive,
            UpdatedAtUtc = SYSUTCDATETIME(), UpdatedBy = @ActorUserId
        WHERE Id = @Id;

    COMMIT;

    SELECT CAST(@Id AS BIGINT);
END
GO

PRINT 'Release 2026-12-07_Paid_Months applied.';
GO
