-- =====================================================================================================
-- Sage release 2026-12-10: lead products belong to a product category (the lead page's Category drop-down).
--   DDL 055   dbo.LeadProducts.CategoryId (dbo.ProductCategories; NULL = listed under every category).
--   Seed 023  the category of the known lead products (SaaS products, the Cyber Security OEMs).
--   Proc      usp_LeadListValue_Save: Admin Panel > Settings > Lead lists saves the product's category.
-- Run once on the staging database (BACK IT UP FIRST), AFTER 2026-12-10_CyberSecurity_Products.sql, then deploy both
-- APIs and both panels. Safe to run twice: recorded in dbo.SchemaVersions.
-- =====================================================================================================
SET XACT_ABORT ON;
GO
-- ---- DDL/055_Alter_LeadProducts_CategoryId.sql ----
-- 055: A lead product (dbo.LeadProducts, Admin Panel > Settings > Lead lists) belongs to a product category
--   (dbo.ProductCategories: SaaS, Cyber Security, ...). The lead page asks for the category first and then lists only
--   its products. NULL = no category (listed under every category). Starting values: SeedData/023.
IF COL_LENGTH(N'dbo.LeadProducts', N'CategoryId') IS NULL
    ALTER TABLE dbo.LeadProducts ADD CategoryId BIGINT NULL
        CONSTRAINT FK_LeadProducts_Category FOREIGN KEY REFERENCES dbo.ProductCategories (Id);
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'DDL/055_Alter_LeadProducts_CategoryId.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'DDL/055_Alter_LeadProducts_CategoryId.sql', '1f65435d582af512508d1e295a5ec88e758fc3fb67f1d07559dc3975d647f268');
GO

-- ---- StoredProcedures/usp_LeadListValue_Save.sql ----
-- Admin Panel > Settings > Lead lists: adds (@Id NULL) or changes one value of a lead list (DDL 035).
-- @List: Product (dbo.LeadProducts), Source (dbo.LeadSources) or BillingCycle (dbo.LeadBillingCycles).
-- A value is turned off rather than deleted, so leads that use it keep showing it.
-- Products have a product category (@CategoryId, DDL 055; NULL = none): an active one, or the one it already has.
-- Raises 50404 (not found), 50409 (same name already in the list) or 50400. Returns the value's Id.
CREATE OR ALTER PROCEDURE dbo.usp_LeadListValue_Save
    @List         VARCHAR(20),
    @Id           INT            = NULL,
    @Name         NVARCHAR(100),
    @SortOrder    INT            = 0,
    @IsActive     BIT            = 1,
    @ActorUserId  BIGINT         = NULL,
    @CategoryId   BIGINT         = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NULLIF(LTRIM(RTRIM(@Name)), N'') IS NULL
        THROW 50400, 'Name is required', 1;

    BEGIN TRAN;

    IF @List = 'Product'
    BEGIN
        IF @Id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.LeadProducts WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id)
            THROW 50404, 'List value not found', 1;
        IF EXISTS (SELECT 1 FROM dbo.LeadProducts WITH (UPDLOCK, HOLDLOCK) WHERE Name = @Name AND (@Id IS NULL OR Id <> @Id))
            THROW 50409, 'This list already has a value with the same name', 1;
        IF @CategoryId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.ProductCategories c WHERE c.Id = @CategoryId
                AND (c.IsActive = 1 OR EXISTS (SELECT 1 FROM dbo.LeadProducts p WHERE p.Id = @Id AND p.CategoryId = @CategoryId)))
            THROW 50400, 'Choose an active product category', 1;
        IF @Id IS NULL
        BEGIN
            INSERT dbo.LeadProducts (Name, SortOrder, IsActive, UpdatedBy, CategoryId) VALUES (@Name, @SortOrder, @IsActive, @ActorUserId, @CategoryId);
            SET @Id = SCOPE_IDENTITY();
        END
        ELSE
            UPDATE dbo.LeadProducts SET Name = @Name, SortOrder = @SortOrder, IsActive = @IsActive, CategoryId = @CategoryId,
                UpdatedAtUtc = SYSUTCDATETIME(), UpdatedBy = @ActorUserId WHERE Id = @Id;
    END
    ELSE IF @List = 'Source'
    BEGIN
        IF @Id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.LeadSources WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id)
            THROW 50404, 'List value not found', 1;
        IF EXISTS (SELECT 1 FROM dbo.LeadSources WITH (UPDLOCK, HOLDLOCK) WHERE Name = @Name AND (@Id IS NULL OR Id <> @Id))
            THROW 50409, 'This list already has a value with the same name', 1;
        IF @Id IS NULL
        BEGIN
            INSERT dbo.LeadSources (Name, SortOrder, IsActive, UpdatedBy) VALUES (@Name, @SortOrder, @IsActive, @ActorUserId);
            SET @Id = SCOPE_IDENTITY();
        END
        ELSE
            UPDATE dbo.LeadSources SET Name = @Name, SortOrder = @SortOrder, IsActive = @IsActive, UpdatedAtUtc = SYSUTCDATETIME(), UpdatedBy = @ActorUserId WHERE Id = @Id;
    END
    ELSE IF @List = 'BillingCycle'
    BEGIN
        IF @Id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.LeadBillingCycles WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id)
            THROW 50404, 'List value not found', 1;
        IF EXISTS (SELECT 1 FROM dbo.LeadBillingCycles WITH (UPDLOCK, HOLDLOCK) WHERE Name = @Name AND (@Id IS NULL OR Id <> @Id))
            THROW 50409, 'This list already has a value with the same name', 1;
        IF @Id IS NULL
        BEGIN
            INSERT dbo.LeadBillingCycles (Name, SortOrder, IsActive, UpdatedBy) VALUES (@Name, @SortOrder, @IsActive, @ActorUserId);
            SET @Id = SCOPE_IDENTITY();
        END
        ELSE
            UPDATE dbo.LeadBillingCycles SET Name = @Name, SortOrder = @SortOrder, IsActive = @IsActive, UpdatedAtUtc = SYSUTCDATETIME(), UpdatedBy = @ActorUserId WHERE Id = @Id;
    END
    ELSE
        THROW 50400, 'Unknown list', 1;

    COMMIT;

    SELECT CAST(@Id AS BIGINT);
END
GO

-- ---- SeedData/023_Seed_LeadProduct_Categories.sql ----
-- The category of each lead product (DDL 055), by name: the SaaS products and the Cyber Security OEMs (SeedData/022).
-- Only lead products with no category yet, so a category an admin chose later is kept.
UPDATE lp
SET CategoryId = c.Id
FROM dbo.LeadProducts lp
JOIN (VALUES
    (N'LinkedIn Sales Nav', 'SaaS'), (N'greytHR', 'SaaS'), (N'Freshworks', 'SaaS'), (N'Zoho', 'SaaS'),
    (N'CrowdStrike', 'CyberSecurity'), (N'Checkpoint', 'CyberSecurity'), (N'Proofpoint', 'CyberSecurity'), (N'Netskope', 'CyberSecurity'),
    (N'HALTDOS', 'CyberSecurity'), (N'TTBS', 'CyberSecurity'), (N'Threatcop', 'CyberSecurity')
) AS s (Name, CategoryCode) ON s.Name = lp.Name
JOIN dbo.ProductCategories c ON c.Code = s.CategoryCode
WHERE lp.CategoryId IS NULL;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'SeedData/023_Seed_LeadProduct_Categories.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'SeedData/023_Seed_LeadProduct_Categories.sql', 'fcb16099ae00f932294e774f9882855cdd1fb5ca08d0be618483e68d034a858e');
GO

SELECT lp.Name, c.Name AS Category FROM dbo.LeadProducts lp LEFT JOIN dbo.ProductCategories c ON c.Id = lp.CategoryId ORDER BY c.Name, lp.SortOrder;
PRINT 'Release 2026-12-10_LeadProduct_Categories applied.';
GO
