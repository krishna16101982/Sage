-- =====================================================================================================
-- Sage release 2026-12-07: company names up to 255 characters.
--   DDL 051     dbo.Customers.Name NVARCHAR(255) (was 200); IX_Customers_Name and IX_Customers_City created again.
--   Procedures: usp_Customer_Create, usp_Customer_Update, usp_Customer_UpdateDetails (@Name / @name NVARCHAR(255)).
-- Run once on the staging database (BACK IT UP FIRST), then deploy both APIs, the User Panel and the Admin Panel.
-- Safe to run twice: the DDL checks before changing, procedures are CREATE OR ALTER, and the DDL is recorded in
-- dbo.SchemaVersions so Deploy-Database.ps1 skips it later.
-- =====================================================================================================
SET XACT_ABORT ON;
GO
-- ---- DDL/051_Alter_Customers_Name255.sql ----
-- 051: company names up to 255 characters (was 200). The two indexes on Name are dropped and created again around the
--   change, exactly as before (IX_Customers_Name from DDL 020, IX_Customers_City from DDL 027).
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Customers') AND name = N'Name' AND max_length < 510)
BEGIN
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Customers') AND name = N'IX_Customers_Name')
        DROP INDEX IX_Customers_Name ON dbo.Customers;
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Customers') AND name = N'IX_Customers_City')
        DROP INDEX IX_Customers_City ON dbo.Customers;
    ALTER TABLE dbo.Customers ALTER COLUMN Name NVARCHAR(255) NOT NULL;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Customers') AND name = N'IX_Customers_Name')
    CREATE NONCLUSTERED INDEX IX_Customers_Name ON dbo.Customers (Name);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Customers') AND name = N'IX_Customers_City')
    CREATE NONCLUSTERED INDEX IX_Customers_City ON dbo.Customers (City, Name) WHERE IsActive = 1;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'DDL/051_Alter_Customers_Name255.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'DDL/051_Alter_Customers_Name255.sql', '1a5171e69f0a6cb21e6e56c841e1c284d8880a727ba70dda9d2e6d394769612c');
GO

-- ---- StoredProcedures/usp_Customer_Create.sql ----
-- Adds a customer, from the User Panel (@SalesUserId) or the Admin Panel (@AdminUserId). Raises 50409 when the GSTIN
-- is already used, or when a customer with the same name already exists in the same city; 50400 when a list value or a
-- manager cannot be chosen (usp_Customer_CheckDetails), 50409 too when the i2k2 company is already linked to a Sage
-- company. Returns the new PublicId.
CREATE OR ALTER PROCEDURE dbo.usp_Customer_Create
    @Name                 NVARCHAR(255),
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

-- ---- StoredProcedures/usp_Customer_Update.sql ----
-- Edits a customer (Admin Panel). Raises 50404 when it does not exist, 50409 when another customer already has the
-- GSTIN, or the same name in the same city, 50400 when a list value or a manager cannot be chosen
-- (usp_Customer_CheckDetails). Past sales keep pointing at the customer, so they show the new details.
CREATE OR ALTER PROCEDURE dbo.usp_Customer_Update
    @PublicId             UNIQUEIDENTIFIER,
    @Name                 NVARCHAR(255),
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
    @AdminUserId          BIGINT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRAN;

    DECLARE @id BIGINT = (SELECT Id FROM dbo.Customers WITH (UPDLOCK, HOLDLOCK) WHERE PublicId = @PublicId AND IsActive = 1);
    IF @id IS NULL
        THROW 50404, 'Company not found', 1;

    IF @GSTIN IS NOT NULL AND EXISTS (SELECT 1 FROM dbo.Customers WITH (UPDLOCK, HOLDLOCK) WHERE GSTIN = @GSTIN AND Id <> @id)
        THROW 50409, 'Another company already has this GSTIN', 1;

    IF EXISTS (SELECT 1 FROM dbo.Customers WITH (UPDLOCK, HOLDLOCK)
               WHERE Name = @Name AND ISNULL(City, N'') = ISNULL(@City, N'') AND Id <> @id)
        THROW 50409, 'Another company with this name already exists in this city', 1;

    DECLARE @kamId BIGINT, @amId BIGINT;
    EXEC dbo.usp_Customer_CheckDetails @CustomerId = @id,
        @IndustryId = @IndustryId, @BusinessTypeId = @BusinessTypeId, @CustomerTypeId = @CustomerTypeId,
        @CompanyForId = @CompanyForId, @ClientTypeId = @ClientTypeId, @DistributorId = @DistributorId, @MonitoringContact = @MonitoringContact,
        @KeyAccountManagerPublicId = @KeyAccountManagerId, @AccountManagerPublicId = @AccountManagerId,
        @KeyAccountManagerId = @kamId OUTPUT, @AccountManagerId = @amId OUTPUT;

    UPDATE dbo.Customers
    SET Name = @Name, ContactPerson = @ContactPerson, ContactDesignation = @ContactDesignation, Email = @Email, Phone = @Phone, GSTIN = @GSTIN, Address = @Address,
        City = @City, State = @State, Country = ISNULL(@Country, N'India'),
        Pincode = @Pincode, PAN = @PAN, CIN = @CIN, TAN = @TAN, IndustryId = @IndustryId, BusinessTypeId = @BusinessTypeId, CustomerTypeId = @CustomerTypeId,
        ItContactName = @ItContactName, ItContactEmail = @ItContactEmail, ItContactPhone = @ItContactPhone,
        FinanceContactName = @FinanceContactName, FinanceContactEmail = @FinanceContactEmail, FinanceContactPhone = @FinanceContactPhone,
        MonitoringContact = @MonitoringContact, CompanyForId = @CompanyForId, ClientTypeId = @ClientTypeId, DistributorId = @DistributorId,
        KeyAccountManagerId = @kamId, AccountManagerId = @amId,
        UpdatedAtUtc = SYSUTCDATETIME(), UpdatedByAdminUserId = @AdminUserId
    WHERE Id = @id;
    DECLARE @rows INT = @@ROWCOUNT;

    COMMIT;

    SELECT @rows;
END
GO

-- ---- StoredProcedures/usp_Customer_UpdateDetails.sql ----
-- User Panel > Companies > Edit: changes everything on the company page except the company name (it is read-only on
-- the screen). Companies are shared, so any active sales user may edit them; the API audits who did.
-- Raises 50404 (not found), 50409 (another company has the GSTIN, or the same name in the new city) or 50400 (inactive
-- account, or a list value or manager that cannot be chosen: usp_Customer_CheckDetails).
CREATE OR ALTER PROCEDURE dbo.usp_Customer_UpdateDetails
    @PublicId             UNIQUEIDENTIFIER,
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
    @SalesUserId          BIGINT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.SalesUsers WHERE Id = @SalesUserId AND IsDeleted = 0 AND Status = 'Active')
        THROW 50400, 'Your account is not active', 1;

    BEGIN TRAN;

    DECLARE @id BIGINT, @name NVARCHAR(255);
    SELECT @id = Id, @name = Name FROM dbo.Customers WITH (UPDLOCK, HOLDLOCK) WHERE PublicId = @PublicId AND IsActive = 1;
    IF @id IS NULL
        THROW 50404, 'Company not found', 1;

    IF @GSTIN IS NOT NULL AND EXISTS (SELECT 1 FROM dbo.Customers WITH (UPDLOCK, HOLDLOCK) WHERE GSTIN = @GSTIN AND Id <> @id)
        THROW 50409, 'Another company already has this GSTIN', 1;

    IF EXISTS (SELECT 1 FROM dbo.Customers WITH (UPDLOCK, HOLDLOCK)
               WHERE Name = @name AND ISNULL(City, N'') = ISNULL(@City, N'') AND Id <> @id)
        THROW 50409, 'Another company with this name already exists in this city', 1;

    DECLARE @kamId BIGINT, @amId BIGINT;
    EXEC dbo.usp_Customer_CheckDetails @CustomerId = @id,
        @IndustryId = @IndustryId, @BusinessTypeId = @BusinessTypeId, @CustomerTypeId = @CustomerTypeId,
        @CompanyForId = @CompanyForId, @ClientTypeId = @ClientTypeId, @DistributorId = @DistributorId, @MonitoringContact = @MonitoringContact,
        @KeyAccountManagerPublicId = @KeyAccountManagerId, @AccountManagerPublicId = @AccountManagerId,
        @KeyAccountManagerId = @kamId OUTPUT, @AccountManagerId = @amId OUTPUT;

    UPDATE dbo.Customers
    SET ContactPerson = @ContactPerson, ContactDesignation = @ContactDesignation, Email = @Email, Phone = @Phone, GSTIN = @GSTIN, Address = @Address,
        City = @City, State = @State, Country = ISNULL(@Country, N'India'),
        Pincode = @Pincode, PAN = @PAN, CIN = @CIN, TAN = @TAN, IndustryId = @IndustryId, BusinessTypeId = @BusinessTypeId, CustomerTypeId = @CustomerTypeId,
        ItContactName = @ItContactName, ItContactEmail = @ItContactEmail, ItContactPhone = @ItContactPhone,
        FinanceContactName = @FinanceContactName, FinanceContactEmail = @FinanceContactEmail, FinanceContactPhone = @FinanceContactPhone,
        MonitoringContact = @MonitoringContact, CompanyForId = @CompanyForId, ClientTypeId = @ClientTypeId, DistributorId = @DistributorId,
        KeyAccountManagerId = @kamId, AccountManagerId = @amId,
        UpdatedAtUtc = SYSUTCDATETIME()
    WHERE Id = @id;

    COMMIT;

    SELECT @PublicId;
END
GO

PRINT 'Release 2026-12-07_Company_Name_Length applied.';
GO
