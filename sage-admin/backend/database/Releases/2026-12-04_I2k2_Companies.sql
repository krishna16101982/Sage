-- =====================================================================================================
-- Sage release 2026-12-04: companies added through i2k2.
--   DDL 047  dbo.Customers.I2k2CompanyId BIGINT NULL (unique when set): the company's id in i2k2
--   View     vw_CustomerDetails (returns I2k2CompanyId)
--   Procedures: usp_Customer_Create (@I2k2CompanyId), usp_MasterValue_EnsureI2k2 (new: i2k2 industry / business type /
--            type of customer as Sage list values)
-- Run once on the staging database (BACK IT UP FIRST), after 2026-12-03_Lead_Details_Page.sql, then deploy both APIs
-- and the User Panel. Safe to run twice: the DDL checks before changing, procedures are CREATE OR ALTER, and the DDL is
-- recorded in dbo.SchemaVersions so Deploy-Database.ps1 skips it later.
-- =====================================================================================================
SET XACT_ABORT ON;
GO
-- ---- DDL/047_Alter_Customers_I2k2CompanyId.sql ----
-- 047: A company added in the User Panel is created in i2k2 first (addCompanyDetails.php), then saved in Sage with the
--   company id i2k2 gave it (last_insert_companyid). One Sage company per i2k2 company. Companies added before this, or
--   while the User API signs in with Sage passwords (AuthSettings:LoginSource = Database), have none.
IF COL_LENGTH(N'dbo.Customers', N'I2k2CompanyId') IS NULL
    ALTER TABLE dbo.Customers ADD I2k2CompanyId BIGINT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Customers_I2k2CompanyId' AND object_id = OBJECT_ID(N'dbo.Customers'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_Customers_I2k2CompanyId ON dbo.Customers (I2k2CompanyId) WHERE I2k2CompanyId IS NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'DDL/047_Alter_Customers_I2k2CompanyId.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'DDL/047_Alter_Customers_I2k2CompanyId.sql', 'c51f95e4ff0c9a11794c178aae76bc54572f7b63a959ce15d39b98b0079a286f');
GO

-- ---- Views/vw_CustomerDetails.sql ----
-- Every company with the names of its list values and people: one place for the columns the Admin and User APIs read
-- (the company list, usp_Customer_GetPaged, and one company by PublicId). Ids of list values are MasterValues.Id;
-- people are given by their PublicId, as the APIs show them.
CREATE OR ALTER VIEW dbo.vw_CustomerDetails
AS
SELECT c.Id, c.PublicId, c.IsActive, c.Name, c.ContactPerson, c.ContactDesignation, c.Email, c.Phone, c.GSTIN,
       c.Address, c.City, c.State, c.Country, c.Pincode, c.PAN, c.CIN, c.TAN,
       c.IndustryId, ind.Name AS IndustryName, c.BusinessTypeId, bt.Name AS BusinessTypeName, c.CustomerTypeId, ct.Name AS CustomerTypeName,
       c.ItContactName, c.ItContactEmail, c.ItContactPhone, c.FinanceContactName, c.FinanceContactEmail, c.FinanceContactPhone, c.MonitoringContact,
       c.CompanyForId, cf.Name AS CompanyForName, c.ClientTypeId, cl.Name AS ClientTypeName, c.DistributorId, d.Name AS DistributorName,
       kam.PublicId AS KeyAccountManagerId, CASE WHEN kam.Id IS NOT NULL THEN CONCAT(kam.FirstName, N' ', kam.LastName) END AS KeyAccountManagerName,
       am.PublicId AS AccountManagerId, CASE WHEN am.Id IS NOT NULL THEN CONCAT(am.FirstName, N' ', am.LastName) END AS AccountManagerName,
       c.I2k2CompanyId,
       c.CreatedAtUtc,
       CASE WHEN u.Id IS NOT NULL THEN CONCAT(u.FirstName, N' ', u.LastName)
            WHEN a.Id IS NOT NULL THEN CONCAT(a.FirstName, N' ', a.LastName, N' (Admin)') END AS CreatedByName,
       (SELECT COUNT(*) FROM dbo.Sales s WHERE s.CustomerId = c.Id AND s.Status = 'Active') AS SaleCount
FROM dbo.Customers c
LEFT JOIN dbo.SalesUsers u    ON u.Id = c.CreatedBySalesUserId
LEFT JOIN dbo.AdminUsers a    ON a.Id = c.CreatedByAdminUserId
LEFT JOIN dbo.MasterValues ind ON ind.Id = c.IndustryId
LEFT JOIN dbo.MasterValues bt  ON bt.Id = c.BusinessTypeId
LEFT JOIN dbo.MasterValues ct  ON ct.Id = c.CustomerTypeId
LEFT JOIN dbo.MasterValues cf  ON cf.Id = c.CompanyForId
LEFT JOIN dbo.MasterValues cl  ON cl.Id = c.ClientTypeId
LEFT JOIN dbo.MasterValues d   ON d.Id = c.DistributorId
LEFT JOIN dbo.SalesUsers kam   ON kam.Id = c.KeyAccountManagerId
LEFT JOIN dbo.SalesUsers am    ON am.Id = c.AccountManagerId;
GO

-- ---- StoredProcedures/usp_Customer_Create.sql ----
-- Adds a customer, from the User Panel (@SalesUserId) or the Admin Panel (@AdminUserId). Raises 50409 when the GSTIN
-- is already used, or when a customer with the same name already exists in the same city; 50400 when a list value or a
-- manager cannot be chosen (usp_Customer_CheckDetails), 50409 too when the i2k2 company is already linked to a Sage
-- company. Returns the new PublicId.
CREATE OR ALTER PROCEDURE dbo.usp_Customer_Create
    @Name                 NVARCHAR(200),
    @ContactPerson        NVARCHAR(150) = NULL,
    @ContactDesignation   NVARCHAR(100) = NULL,
    @Email                NVARCHAR(256) = NULL,
    @Phone                NVARCHAR(20)  = NULL,
    @GSTIN                VARCHAR(15)   = NULL,
    @Address              NVARCHAR(500) = NULL,
    @City                 NVARCHAR(100) = NULL,
    @State                NVARCHAR(100) = NULL,
    @Country              NVARCHAR(100) = N'India',
    @Pincode              NVARCHAR(10)  = NULL,
    @PAN                  VARCHAR(10)   = NULL,
    @CIN                  VARCHAR(21)   = NULL,
    @TAN                  VARCHAR(10)   = NULL,
    @IndustryId           INT           = NULL,
    @BusinessTypeId       INT           = NULL,
    @CustomerTypeId       INT           = NULL,
    @ItContactName        NVARCHAR(150) = NULL,
    @ItContactEmail       NVARCHAR(256) = NULL,
    @ItContactPhone       NVARCHAR(20)  = NULL,
    @FinanceContactName   NVARCHAR(150) = NULL,
    @FinanceContactEmail  NVARCHAR(256) = NULL,
    @FinanceContactPhone  NVARCHAR(20)  = NULL,
    @MonitoringContact    VARCHAR(10)   = NULL,
    @CompanyForId         INT           = NULL,
    @ClientTypeId         INT           = NULL,
    @DistributorId        INT           = NULL,
    @KeyAccountManagerId  UNIQUEIDENTIFIER = NULL,
    @AccountManagerId     UNIQUEIDENTIFIER = NULL,
    @SalesUserId          BIGINT        = NULL,
    @AdminUserId          BIGINT        = NULL,
    -- The company id i2k2 gave it (the User Panel adds the company in i2k2 first); NULL otherwise.
    @I2k2CompanyId        BIGINT        = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRAN;

    IF @I2k2CompanyId IS NOT NULL AND EXISTS (SELECT 1 FROM dbo.Customers WITH (UPDLOCK, HOLDLOCK) WHERE I2k2CompanyId = @I2k2CompanyId)
        THROW 50409, 'This i2k2 company is already in Sage', 1;

    IF @GSTIN IS NOT NULL AND EXISTS (SELECT 1 FROM dbo.Customers WITH (UPDLOCK, HOLDLOCK) WHERE GSTIN = @GSTIN)
        THROW 50409, 'A company with this GSTIN already exists', 1;

    IF EXISTS (SELECT 1 FROM dbo.Customers WITH (UPDLOCK, HOLDLOCK)
               WHERE Name = @Name AND ISNULL(City, N'') = ISNULL(@City, N''))
        THROW 50409, 'A company with this name already exists in this city. Search for it instead of adding it again', 1;

    DECLARE @kamId BIGINT, @amId BIGINT;
    EXEC dbo.usp_Customer_CheckDetails @CustomerId = NULL,
        @IndustryId = @IndustryId, @BusinessTypeId = @BusinessTypeId, @CustomerTypeId = @CustomerTypeId,
        @CompanyForId = @CompanyForId, @ClientTypeId = @ClientTypeId, @DistributorId = @DistributorId, @MonitoringContact = @MonitoringContact,
        @KeyAccountManagerPublicId = @KeyAccountManagerId, @AccountManagerPublicId = @AccountManagerId,
        @KeyAccountManagerId = @kamId OUTPUT, @AccountManagerId = @amId OUTPUT;

    DECLARE @publicId UNIQUEIDENTIFIER = NEWID();

    INSERT dbo.Customers (PublicId, Name, ContactPerson, ContactDesignation, Email, Phone, GSTIN, Address, City, State, Country,
                          Pincode, PAN, CIN, TAN, IndustryId, BusinessTypeId, CustomerTypeId,
                          ItContactName, ItContactEmail, ItContactPhone, FinanceContactName, FinanceContactEmail, FinanceContactPhone, MonitoringContact,
                          CompanyForId, ClientTypeId, DistributorId, KeyAccountManagerId, AccountManagerId,
                          CreatedBySalesUserId, CreatedByAdminUserId, I2k2CompanyId)
    VALUES (@publicId, @Name, @ContactPerson, @ContactDesignation, @Email, @Phone, @GSTIN, @Address, @City, @State, ISNULL(@Country, N'India'),
            @Pincode, @PAN, @CIN, @TAN, @IndustryId, @BusinessTypeId, @CustomerTypeId,
            @ItContactName, @ItContactEmail, @ItContactPhone, @FinanceContactName, @FinanceContactEmail, @FinanceContactPhone, @MonitoringContact,
            @CompanyForId, @ClientTypeId, @DistributorId, @kamId, @amId,
            @SalesUserId, @AdminUserId, @I2k2CompanyId);

    COMMIT;

    SELECT @publicId;
END
GO

-- ---- StoredProcedures/usp_MasterValue_EnsureI2k2.sql ----
-- The Sage list value (dbo.MasterValues) for a value chosen from an i2k2 list on the Add company page (industry,
-- business type, type of customer), so the company keeps using Sage's lists (the Edit page, reports).
--   Found by its code (I2K2-<i2k2 id>), else by its name (a value an admin already added), else added at the end of
--   the list. A value found turned off is turned on again: i2k2 offers it, so it can be chosen.
-- Returns the MasterValues Id.
CREATE OR ALTER PROCEDURE dbo.usp_MasterValue_EnsureI2k2
    @MasterType  VARCHAR(30),
    @I2k2Id      NVARCHAR(20),
    @Name        NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @MasterType NOT IN ('Industry', 'BusinessType', 'CustomerType')
        THROW 50400, 'Only industry, business type and type of customer come from i2k2', 1;
    SET @Name = LTRIM(RTRIM(@Name));
    IF ISNULL(@Name, N'') = N'' OR ISNULL(LTRIM(RTRIM(@I2k2Id)), N'') = N''
        THROW 50400, 'The i2k2 list value has no id or name', 1;

    DECLARE @code VARCHAR(30) = LEFT(CONCAT('I2K2-', LTRIM(RTRIM(@I2k2Id))), 30);
    DECLARE @id INT;

    BEGIN TRAN;

    SELECT @id = Id FROM dbo.MasterValues WITH (UPDLOCK, HOLDLOCK) WHERE MasterType = @MasterType AND Code = @code;
    IF @id IS NULL
        SELECT @id = Id FROM dbo.MasterValues WITH (UPDLOCK, HOLDLOCK) WHERE MasterType = @MasterType AND Name = @Name;

    IF @id IS NULL
    BEGIN
        INSERT dbo.MasterValues (MasterType, Code, Name, SortOrder, IsDefault, IsActive)
        VALUES (@MasterType, @code, @Name,
                (SELECT ISNULL(MAX(SortOrder), 0) + 1 FROM dbo.MasterValues WITH (UPDLOCK, HOLDLOCK) WHERE MasterType = @MasterType),
                0, 1);
        SET @id = SCOPE_IDENTITY();
    END
    ELSE
        UPDATE dbo.MasterValues SET IsActive = 1, UpdatedAtUtc = SYSUTCDATETIME() WHERE Id = @id AND IsActive = 0;

    COMMIT;

    SELECT @id;
END
GO

