-- =====================================================================================================
-- Sage release 2026-12-10: Cyber Security products with solution area and distributor.
--   DDL 054   the 'SolutionArea' list (dbo.MasterValues) and dbo.Products.SolutionAreaId / DistributorId.
--   Seed 022  the 7 solution areas, distributor iValue, the 7 OEM products in Cyber Security (CrowdStrike, Checkpoint,
--             Proofpoint, Netskope, HALTDOS, TTBS, Threatcop) and the same names in the lead page's product list.
--   Procs     usp_Product_Create, usp_Product_Update (solution area, distributor), usp_MasterValue_Save (the new list).
-- Run once on the staging database (BACK IT UP FIRST), then deploy both APIs and both panels.
-- Safe to run twice: the DDL and seed check before adding and are recorded in dbo.SchemaVersions.
-- Plans and prices for the new products are added afterwards in Admin Panel > Products.
-- =====================================================================================================
SET XACT_ABORT ON;
GO
-- ---- DDL/054_Alter_Products_SolutionArea_Distributor.sql ----
-- 054: Cyber Security products (one per OEM / technology partner, e.g. CrowdStrike) carry two optional list values:
--   SolutionAreaId  the cybersecurity solution area (Endpoint Security, SIEM & SOAR, ...): a new list in dbo.MasterValues,
--                   MasterType 'SolutionArea' (Admin Panel > Settings > Lists). Starting values: SeedData/022.
--   DistributorId   the distributor ("Disti", e.g. iValue): the existing 'Distributor' list.
--   The product's Description holds its enterprise sales positioning. Products of other categories leave both empty.
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_MasterValues_Type' AND definition NOT LIKE '%SolutionArea%')
BEGIN
    ALTER TABLE dbo.MasterValues DROP CONSTRAINT CK_MasterValues_Type;
    ALTER TABLE dbo.MasterValues ADD CONSTRAINT CK_MasterValues_Type
        CHECK (MasterType IN ('BillingFrequency', 'BillingMethod', 'PaymentMethod', 'PaymentTerm', 'Currency',
                              'CompanyFor', 'ClientType', 'Distributor', 'Industry', 'BusinessType', 'CustomerType',
                              'PaidMonths', 'SolutionArea'));
END
GO

IF COL_LENGTH(N'dbo.Products', N'SolutionAreaId') IS NULL
    ALTER TABLE dbo.Products ADD SolutionAreaId INT NULL
        CONSTRAINT FK_Products_SolutionArea FOREIGN KEY REFERENCES dbo.MasterValues (Id);
GO

IF COL_LENGTH(N'dbo.Products', N'DistributorId') IS NULL
    ALTER TABLE dbo.Products ADD DistributorId INT NULL
        CONSTRAINT FK_Products_Distributor FOREIGN KEY REFERENCES dbo.MasterValues (Id);
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'DDL/054_Alter_Products_SolutionArea_Distributor.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'DDL/054_Alter_Products_SolutionArea_Distributor.sql', '91e242667b9565b68c14acfc7060962d330046a0a0a22644c967ddca377e33b9');
GO

-- ---- StoredProcedures/usp_Product_Create.sql ----
-- Creates a product in a category. Raises 50404 (category not found), 50400 (category inactive) or
-- 50409 (code taken, or name taken within the category). Returns the new Id. Solution area and distributor (DDL 054) are
-- optional active list values; 50400 otherwise.
CREATE OR ALTER PROCEDURE dbo.usp_Product_Create
    @CategoryId  BIGINT,
    @Code        VARCHAR(50),
    @Name        NVARCHAR(100),
    @Description NVARCHAR(500) = NULL,
    @SortOrder   INT           = 0,
    @ActorUserId BIGINT        = NULL,
    @UnitName    NVARCHAR(30)  = NULL,  -- what it is counted in, singular (DDL 042); NULL = Seat
    @SolutionAreaId INT        = NULL,  -- MasterValues 'SolutionArea' (DDL 054)
    @DistributorId  INT        = NULL   -- MasterValues 'Distributor' (DDL 054)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRAN;

    DECLARE @categoryActive BIT;
    SELECT @categoryActive = IsActive FROM dbo.ProductCategories WITH (HOLDLOCK) WHERE Id = @CategoryId;
    IF @categoryActive IS NULL
        THROW 50404, 'Category not found', 1;
    IF @categoryActive = 0
        THROW 50400, 'Products cannot be added to an inactive category', 1;

    IF EXISTS (SELECT 1 FROM dbo.Products WITH (UPDLOCK, HOLDLOCK) WHERE Code = @Code)
        THROW 50409, 'A product with this code already exists', 1;
    IF EXISTS (SELECT 1 FROM dbo.Products WITH (UPDLOCK, HOLDLOCK) WHERE CategoryId = @CategoryId AND Name = @Name)
        THROW 50409, 'A product with this name already exists in the category', 1;

    DECLARE @oldSolutionAreaId INT = NULL, @oldDistributorId INT = NULL;
    -- Solution area and distributor (DDL 054): optional; a value from its own list, and active unless the product
    -- already had it.
    IF @SolutionAreaId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.MasterValues WHERE Id = @SolutionAreaId AND MasterType = 'SolutionArea'
            AND (IsActive = 1 OR @SolutionAreaId = @oldSolutionAreaId))
        THROW 50400, 'Choose an active solution area', 1;
    IF @DistributorId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.MasterValues WHERE Id = @DistributorId AND MasterType = 'Distributor'
            AND (IsActive = 1 OR @DistributorId = @oldDistributorId))
        THROW 50400, 'Choose an active distributor', 1;

    INSERT dbo.Products (CategoryId, Code, Name, Description, SortOrder, IsActive, CreatedBy, UnitName, SolutionAreaId, DistributorId)
    VALUES (@CategoryId, @Code, @Name, @Description, @SortOrder, 1, @ActorUserId, NULLIF(LTRIM(RTRIM(@UnitName)), N''), @SolutionAreaId, @DistributorId);

    DECLARE @newId BIGINT = SCOPE_IDENTITY();

    COMMIT;

    SELECT @newId;
END
GO

-- ---- StoredProcedures/usp_Product_Update.sql ----
-- Updates a product (the code never changes). The product may move to another category, but not into an inactive one.
-- Raises 50404 (product or category not found), 50400 (target category inactive) or 50409 (name taken in the category).
-- Solution area and distributor (DDL 054) are optional list values (an inactive one only if the product already had it).
CREATE OR ALTER PROCEDURE dbo.usp_Product_Update
    @Id          BIGINT,
    @CategoryId  BIGINT,
    @Name        NVARCHAR(100),
    @Description NVARCHAR(500) = NULL,
    @SortOrder   INT,
    @IsActive    BIT,
    @ActorUserId BIGINT        = NULL,
    @UnitName    NVARCHAR(30)  = NULL,  -- what it is counted in, singular (DDL 042); NULL = Seat
    @SolutionAreaId INT        = NULL,  -- MasterValues 'SolutionArea' (DDL 054)
    @DistributorId  INT        = NULL   -- MasterValues 'Distributor' (DDL 054)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRAN;

    DECLARE @oldCategoryId BIGINT, @oldSolutionAreaId INT, @oldDistributorId INT;
    SELECT @oldCategoryId = CategoryId, @oldSolutionAreaId = SolutionAreaId, @oldDistributorId = DistributorId
    FROM dbo.Products WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id;
    IF @oldCategoryId IS NULL
        THROW 50404, 'Product not found', 1;

    DECLARE @categoryActive BIT;
    SELECT @categoryActive = IsActive FROM dbo.ProductCategories WITH (HOLDLOCK) WHERE Id = @CategoryId;
    IF @categoryActive IS NULL
        THROW 50404, 'Category not found', 1;
    IF @categoryActive = 0 AND @CategoryId <> @oldCategoryId
        THROW 50400, 'Products cannot be moved into an inactive category', 1;

    IF EXISTS (SELECT 1 FROM dbo.Products WITH (UPDLOCK, HOLDLOCK) WHERE CategoryId = @CategoryId AND Name = @Name AND Id <> @Id)
        THROW 50409, 'A product with this name already exists in the category', 1;

    -- Solution area and distributor (DDL 054): optional; a value from its own list, and active unless the product
    -- already had it.
    IF @SolutionAreaId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.MasterValues WHERE Id = @SolutionAreaId AND MasterType = 'SolutionArea'
            AND (IsActive = 1 OR @SolutionAreaId = @oldSolutionAreaId))
        THROW 50400, 'Choose an active solution area', 1;
    IF @DistributorId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.MasterValues WHERE Id = @DistributorId AND MasterType = 'Distributor'
            AND (IsActive = 1 OR @DistributorId = @oldDistributorId))
        THROW 50400, 'Choose an active distributor', 1;

    UPDATE dbo.Products
    SET CategoryId = @CategoryId, Name = @Name, Description = @Description, SortOrder = @SortOrder, IsActive = @IsActive,
        UnitName = NULLIF(LTRIM(RTRIM(@UnitName)), N''), SolutionAreaId = @SolutionAreaId, DistributorId = @DistributorId,
        UpdatedAtUtc = SYSUTCDATETIME(), UpdatedBy = @ActorUserId
    WHERE Id = @Id;

    COMMIT;

    SELECT CAST(1 AS BIGINT);
END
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
                           'CompanyFor', 'ClientType', 'Distributor', 'Industry', 'BusinessType', 'CustomerType', 'PaidMonths',
                           'SolutionArea')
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

-- ---- SeedData/022_Seed_CyberSecurity_Products.sql ----
-- Cyber Security (category CyberSecurity, SeedData/002): the solution areas (DDL 054), the distributor iValue, and one
-- product per OEM / technology partner with its solution area, distributor and sales positioning (Description).
-- Added only when missing (by code), so what an admin changed later is kept. Plans and prices are added in
-- Admin Panel > Products. The OEMs are added to the lead page's product list too (dbo.LeadProducts).
MERGE dbo.MasterValues AS t
USING (VALUES
    ('SolutionArea', 'ENDPOINT_SECURITY', N'Endpoint Security',                 10),
    ('SolutionArea', 'SIEM_SOAR',         N'SIEM & SOAR',                       20),
    ('SolutionArea', 'DLP',               N'Data Loss Prevention (DLP)',        30),
    ('SolutionArea', 'ZTNA',              N'Zero Trust Network Access (ZTNA)',  40),
    ('SolutionArea', 'WAF_DDOS',          N'WAF, DDoS Protection',              50),
    ('SolutionArea', 'DPDP_PRIVACY',      N'DPDP / Data Privacy',               60),
    ('SolutionArea', 'TDMARC_TLMS_TSAT',  N'TDMARC, TLMS, TSAT',                70),
    ('Distributor',  'IVALUE',            N'iValue',                            20)
) AS s (MasterType, Code, Name, SortOrder)
ON t.MasterType = s.MasterType AND (t.Code = s.Code OR t.Name = s.Name)
WHEN NOT MATCHED THEN
    INSERT (MasterType, Code, Name, SortOrder) VALUES (s.MasterType, s.Code, s.Name, s.SortOrder);
GO

DECLARE @categoryId BIGINT = (SELECT Id FROM dbo.ProductCategories WHERE Code = 'CyberSecurity');
IF @categoryId IS NOT NULL
    MERGE dbo.Products AS t
    USING (
        SELECT s.Code, s.Name, s.Description, s.SortOrder, sa.Id AS SolutionAreaId, d.Id AS DistributorId
        FROM (VALUES
            ('CrowdStrike', N'CrowdStrike', N'Secure users, workloads and endpoints across hybrid environments.',                10, 'ENDPOINT_SECURITY', NULL),
            ('Checkpoint',  N'Checkpoint',  N'Centralize security telemetry and automate investigation and response.',           20, 'SIEM_SOAR',         'IVALUE'),
            ('Proofpoint',  N'Proofpoint',  N'Protect sensitive information and support data-loss and privacy requirements.',    30, 'DLP',               'IVALUE'),
            ('Netskope',    N'Netskope',    N'Strengthen network controls and move toward identity-aware access.',               40, 'ZTNA',              'IVALUE'),
            ('HALTDOS',     N'HALTDOS',     NULL,                                                                               50, 'WAF_DDOS',          NULL),
            ('TTBS',        N'TTBS',        N'Protect sensitive information and support data-loss and privacy requirements.',    60, 'DPDP_PRIVACY',      NULL),
            ('Threatcop',   N'Threatcop',   N'Protect email from phishing and sensitive information through DMARC services.',     70, 'TDMARC_TLMS_TSAT',  NULL)
        ) AS s (Code, Name, Description, SortOrder, AreaCode, DistiCode)
        LEFT JOIN dbo.MasterValues sa ON sa.MasterType = 'SolutionArea' AND sa.Code = s.AreaCode
        LEFT JOIN dbo.MasterValues d  ON d.MasterType = 'Distributor'  AND d.Code = s.DistiCode
    ) AS s
    ON t.Code = s.Code
    WHEN NOT MATCHED THEN
        INSERT (CategoryId, Code, Name, Description, SortOrder, IsActive, SolutionAreaId, DistributorId)
        VALUES (@categoryId, s.Code, s.Name, s.Description, s.SortOrder, 1, s.SolutionAreaId, s.DistributorId);
GO

MERGE dbo.LeadProducts AS t
USING (VALUES (N'CrowdStrike', 10), (N'Checkpoint', 11), (N'Proofpoint', 12), (N'Netskope', 13), (N'HALTDOS', 14), (N'TTBS', 15), (N'Threatcop', 16))
    AS s (Name, SortOrder)
ON t.Name = s.Name
WHEN NOT MATCHED THEN
    INSERT (Name, SortOrder) VALUES (s.Name, s.SortOrder);
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'SeedData/022_Seed_CyberSecurity_Products.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'SeedData/022_Seed_CyberSecurity_Products.sql', '501c8b609251fbd0cb335eed89dca27dba139fb51b88dd51a4e9b32b90ca4a04');
GO

SELECT p.Code, p.Name, sa.Name AS SolutionArea, d.Name AS Disti FROM dbo.Products p JOIN dbo.ProductCategories c ON c.Id = p.CategoryId
LEFT JOIN dbo.MasterValues sa ON sa.Id = p.SolutionAreaId LEFT JOIN dbo.MasterValues d ON d.Id = p.DistributorId WHERE c.Code = 'CyberSecurity' ORDER BY p.SortOrder;
PRINT 'Release 2026-12-10_CyberSecurity_Products applied.';
GO
