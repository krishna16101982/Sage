-- =====================================================================================================
-- Sage release 2026-12-03: the full company page (as on the old portal), in both panels.
--   DDL 045  dbo.Customers: pin code, PAN, CIN, TAN, industry, business type, type of customer, IT and finance contacts,
--            monitoring login contact; edit page only: company for, client type, distributor, key account manager,
--            account manager. Six new lists in dbo.MasterValues (Admin Panel > Settings > Lists).
--   View     vw_CustomerDetails (one company with the names of its list values and managers)
--   Procedures: usp_Customer_CheckDetails (new), usp_Customer_Create / _Update / _UpdateDetails / _GetPaged,
--            usp_MasterValue_Save (the new list types)
--   Seed 019 starting values of the six lists (only the ones that are missing)
-- Run once on the staging database (BACK IT UP FIRST), after 2026-11-30_Customers_ContactDesignation.sql, then deploy
-- both APIs and both panels. Safe to run twice: the DDL checks before changing, the view and procedures are CREATE OR
-- ALTER, the seed adds only missing values, and DDL / seed are recorded in dbo.SchemaVersions so Deploy-Database.ps1
-- skips them later.
-- =====================================================================================================
SET XACT_ABORT ON;
GO

-- ---- DDL/045_Alter_Customers_CompanyDetails.sql ----
-- 045: the full company page (as on the old portal).
--   Add company: pin code, PAN / CIN / TAN, industry, business type, type of customer, and the IT and finance contacts
--     (the primary contact / CEO stays in ContactPerson, ContactDesignation, Email and Phone).
--   Edit company only: company for (our selling company), client type, distributor, key account manager and account manager.
--   MonitoringContact: which contact gets the monitoring (Cacti / Zabbix) login: Primary, IT or Finance.
--   Every drop-down is a list in dbo.MasterValues (Admin Panel > Settings > Lists), so six new list types.
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_MasterValues_Type' AND definition NOT LIKE '%CustomerType%')
BEGIN
    ALTER TABLE dbo.MasterValues DROP CONSTRAINT CK_MasterValues_Type;
    ALTER TABLE dbo.MasterValues ADD CONSTRAINT CK_MasterValues_Type
        CHECK (MasterType IN ('BillingFrequency', 'BillingMethod', 'PaymentMethod', 'PaymentTerm', 'Currency',
                              'CompanyFor', 'ClientType', 'Distributor', 'Industry', 'BusinessType', 'CustomerType'));
END
GO

IF COL_LENGTH(N'dbo.Customers', N'Pincode') IS NULL
BEGIN
    ALTER TABLE dbo.Customers ADD
        Pincode                NVARCHAR(10)   NULL,
        PAN                    VARCHAR(10)    NULL,
        CIN                    VARCHAR(21)    NULL,
        TAN                    VARCHAR(10)    NULL,
        IndustryId             INT            NULL CONSTRAINT FK_Customers_Industry REFERENCES dbo.MasterValues (Id),
        BusinessTypeId         INT            NULL CONSTRAINT FK_Customers_BusinessType REFERENCES dbo.MasterValues (Id),
        CustomerTypeId         INT            NULL CONSTRAINT FK_Customers_CustomerType REFERENCES dbo.MasterValues (Id),
        ItContactName          NVARCHAR(150)  NULL,
        ItContactEmail         NVARCHAR(256)  NULL,
        ItContactPhone         NVARCHAR(20)   NULL,
        FinanceContactName     NVARCHAR(150)  NULL,
        FinanceContactEmail    NVARCHAR(256)  NULL,
        FinanceContactPhone    NVARCHAR(20)   NULL,
        MonitoringContact      VARCHAR(10)    NULL CONSTRAINT CK_Customers_MonitoringContact CHECK (MonitoringContact IN ('Primary', 'IT', 'Finance')),
        CompanyForId           INT            NULL CONSTRAINT FK_Customers_CompanyFor REFERENCES dbo.MasterValues (Id),
        ClientTypeId           INT            NULL CONSTRAINT FK_Customers_ClientType REFERENCES dbo.MasterValues (Id),
        DistributorId          INT            NULL CONSTRAINT FK_Customers_Distributor REFERENCES dbo.MasterValues (Id),
        KeyAccountManagerId    BIGINT         NULL CONSTRAINT FK_Customers_KeyAccountManager REFERENCES dbo.SalesUsers (Id),
        AccountManagerId       BIGINT         NULL CONSTRAINT FK_Customers_AccountManager REFERENCES dbo.SalesUsers (Id);
END
GO

-- PAN: 5 letters, 4 digits, 1 letter. TAN: 4 letters, 5 digits, 1 letter.
-- CIN: L/U, 5 digits (industry), 2 letters (state), 4 digits (year), 3 letters (company type), 6 digits.
IF OBJECT_ID(N'dbo.CK_Customers_PAN', N'C') IS NULL
    ALTER TABLE dbo.Customers ADD CONSTRAINT CK_Customers_PAN
        CHECK (PAN IS NULL OR PAN LIKE '[A-Z][A-Z][A-Z][A-Z][A-Z][0-9][0-9][0-9][0-9][A-Z]');
GO
IF OBJECT_ID(N'dbo.CK_Customers_TAN', N'C') IS NULL
    ALTER TABLE dbo.Customers ADD CONSTRAINT CK_Customers_TAN
        CHECK (TAN IS NULL OR TAN LIKE '[A-Z][A-Z][A-Z][A-Z][0-9][0-9][0-9][0-9][0-9][A-Z]');
GO
IF OBJECT_ID(N'dbo.CK_Customers_CIN', N'C') IS NULL
    ALTER TABLE dbo.Customers ADD CONSTRAINT CK_Customers_CIN
        CHECK (CIN IS NULL OR CIN LIKE '[LU][0-9][0-9][0-9][0-9][0-9][A-Z][A-Z][0-9][0-9][0-9][0-9][A-Z][A-Z][A-Z][0-9][0-9][0-9][0-9][0-9][0-9]');
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'DDL/045_Alter_Customers_CompanyDetails.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'DDL/045_Alter_Customers_CompanyDetails.sql', '709308d8941ef5976ebf2221cfce0a441af69c40590a89198b40058520989377');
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

-- ---- StoredProcedures/usp_Customer_CheckDetails.sql ----
-- Used by usp_Customer_Create / _Update / _UpdateDetails: checks the company page's drop-downs before a save.
--   Each list value must be a value of its own list (dbo.MasterValues) and active, unless the company already has it
--   (a value turned off later stays on the companies that use it).
--   Key account manager / account manager: a sales user (by PublicId) who is active and not deleted, unless the
--   company already has that person. Returns their internal Ids in the OUTPUT parameters.
--   @CustomerId is NULL for a new company. Raises 50400 with the field's name.
CREATE OR ALTER PROCEDURE dbo.usp_Customer_CheckDetails
    @CustomerId                 BIGINT           = NULL,
    @IndustryId                 INT              = NULL,
    @BusinessTypeId             INT              = NULL,
    @CustomerTypeId             INT              = NULL,
    @CompanyForId               INT              = NULL,
    @ClientTypeId               INT              = NULL,
    @DistributorId              INT              = NULL,
    @MonitoringContact          VARCHAR(10)      = NULL,
    @KeyAccountManagerPublicId  UNIQUEIDENTIFIER = NULL,
    @AccountManagerPublicId     UNIQUEIDENTIFIER = NULL,
    @KeyAccountManagerId        BIGINT           OUTPUT,
    @AccountManagerId           BIGINT           OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    IF @MonitoringContact IS NOT NULL AND @MonitoringContact NOT IN ('Primary', 'IT', 'Finance')
        THROW 50400, 'Choose which contact gets the monitoring login: Primary, IT or Finance', 1;

    DECLARE @lists TABLE (MasterType VARCHAR(30), Label NVARCHAR(50), ValueId INT, SavedId INT);
    INSERT @lists (MasterType, Label, ValueId, SavedId)
    SELECT v.MasterType, v.Label, v.ValueId,
           CASE v.MasterType WHEN 'Industry' THEN c.IndustryId WHEN 'BusinessType' THEN c.BusinessTypeId
                             WHEN 'CustomerType' THEN c.CustomerTypeId WHEN 'CompanyFor' THEN c.CompanyForId
                             WHEN 'ClientType' THEN c.ClientTypeId WHEN 'Distributor' THEN c.DistributorId END
    FROM (VALUES ('Industry', N'industry', @IndustryId), ('BusinessType', N'business type', @BusinessTypeId),
                 ('CustomerType', N'type of customer', @CustomerTypeId), ('CompanyFor', N'company for', @CompanyForId),
                 ('ClientType', N'client type', @ClientTypeId), ('Distributor', N'distributor', @DistributorId)) AS v (MasterType, Label, ValueId)
    LEFT JOIN dbo.Customers c ON c.Id = @CustomerId
    WHERE v.ValueId IS NOT NULL;

    DECLARE @bad NVARCHAR(50) =
        (SELECT TOP (1) l.Label FROM @lists l
         WHERE NOT EXISTS (SELECT 1 FROM dbo.MasterValues m
                           WHERE m.Id = l.ValueId AND m.MasterType = l.MasterType
                             AND (m.IsActive = 1 OR m.Id = l.SavedId)));
    IF @bad IS NOT NULL
    BEGIN
        DECLARE @message NVARCHAR(200) = CONCAT(N'Choose the ', @bad, N' from the list');
        THROW 50400, @message, 1;
    END

    SET @KeyAccountManagerId = NULL;
    SET @AccountManagerId = NULL;

    IF @KeyAccountManagerPublicId IS NOT NULL
    BEGIN
        SELECT @KeyAccountManagerId = u.Id FROM dbo.SalesUsers u
        WHERE u.PublicId = @KeyAccountManagerPublicId
          AND ((u.IsDeleted = 0 AND u.Status = 'Active')
               OR EXISTS (SELECT 1 FROM dbo.Customers c WHERE c.Id = @CustomerId AND c.KeyAccountManagerId = u.Id));
        IF @KeyAccountManagerId IS NULL
            THROW 50400, 'Choose an active sales user as the key account manager', 1;
    END

    IF @AccountManagerPublicId IS NOT NULL
    BEGIN
        SELECT @AccountManagerId = u.Id FROM dbo.SalesUsers u
        WHERE u.PublicId = @AccountManagerPublicId
          AND ((u.IsDeleted = 0 AND u.Status = 'Active')
               OR EXISTS (SELECT 1 FROM dbo.Customers c WHERE c.Id = @CustomerId AND c.AccountManagerId = u.Id));
        IF @AccountManagerId IS NULL
            THROW 50400, 'Choose an active sales user as the account manager', 1;
    END
END
GO

-- ---- StoredProcedures/usp_Customer_Create.sql ----
-- Adds a customer, from the User Panel (@SalesUserId) or the Admin Panel (@AdminUserId). Raises 50409 when the GSTIN
-- is already used, or when a customer with the same name already exists in the same city; 50400 when a list value or a
-- manager cannot be chosen (usp_Customer_CheckDetails). Returns the new PublicId.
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
    @AdminUserId          BIGINT        = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRAN;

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
                          CreatedBySalesUserId, CreatedByAdminUserId)
    VALUES (@publicId, @Name, @ContactPerson, @ContactDesignation, @Email, @Phone, @GSTIN, @Address, @City, @State, ISNULL(@Country, N'India'),
            @Pincode, @PAN, @CIN, @TAN, @IndustryId, @BusinessTypeId, @CustomerTypeId,
            @ItContactName, @ItContactEmail, @ItContactPhone, @FinanceContactName, @FinanceContactEmail, @FinanceContactPhone, @MonitoringContact,
            @CompanyForId, @ClientTypeId, @DistributorId, @kamId, @amId,
            @SalesUserId, @AdminUserId);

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

    DECLARE @id BIGINT, @name NVARCHAR(200);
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

-- ---- StoredProcedures/usp_Customer_GetPaged.sql ----
-- One page of customers (shared by all sales users) with how many active sales each has, plus @TotalCount OUTPUT.
-- The columns are those of dbo.vw_CustomerDetails (the APIs read one company from the same view).
-- @SortBy is one of: name, city, createdAtUtc (the API maps anything else to 'name').
-- @Search is a ready LIKE pattern with '\' as the escape character, or NULL.
CREATE OR ALTER PROCEDURE dbo.usp_Customer_GetPaged
    @Search         NVARCHAR(210) = NULL,
    @SortBy         VARCHAR(20)   = 'name',
    @SortDirection  VARCHAR(4)    = 'ASC',
    @Offset         INT           = 0,
    @PageSize       INT           = 20,
    @TotalCount     INT           OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @desc BIT = CASE WHEN @SortDirection = 'DESC' THEN 1 ELSE 0 END;

    SELECT @TotalCount = COUNT(*)
    FROM dbo.Customers c
    WHERE c.IsActive = 1
      AND (@Search IS NULL OR c.Name LIKE @Search ESCAPE '\' OR c.ContactPerson LIKE @Search ESCAPE '\' OR c.Email LIKE @Search ESCAPE '\'
           OR c.Phone LIKE @Search ESCAPE '\' OR c.GSTIN LIKE @Search ESCAPE '\' OR c.City LIKE @Search ESCAPE '\')
    OPTION (RECOMPILE);

    SELECT c.*
    FROM dbo.vw_CustomerDetails c
    WHERE c.IsActive = 1
      AND (@Search IS NULL OR c.Name LIKE @Search ESCAPE '\' OR c.ContactPerson LIKE @Search ESCAPE '\' OR c.Email LIKE @Search ESCAPE '\'
           OR c.Phone LIKE @Search ESCAPE '\' OR c.GSTIN LIKE @Search ESCAPE '\' OR c.City LIKE @Search ESCAPE '\')
    ORDER BY
        CASE WHEN @SortBy = 'name'         AND @desc = 0 THEN c.Name         END ASC,
        CASE WHEN @SortBy = 'name'         AND @desc = 1 THEN c.Name         END DESC,
        CASE WHEN @SortBy = 'city'         AND @desc = 0 THEN c.City         END ASC,
        CASE WHEN @SortBy = 'city'         AND @desc = 1 THEN c.City         END DESC,
        CASE WHEN @SortBy = 'createdAtUtc' AND @desc = 0 THEN c.CreatedAtUtc END ASC,
        CASE WHEN @SortBy = 'createdAtUtc' AND @desc = 1 THEN c.CreatedAtUtc END DESC,
        c.Name ASC, c.Id ASC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
    OPTION (RECOMPILE);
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
                           'CompanyFor', 'ClientType', 'Distributor', 'Industry', 'BusinessType', 'CustomerType')
        THROW 50400, 'Unknown list', 1;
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

-- ---- SeedData/019_Seed_Company_Lists.sql (adds only missing values) ----
-- Starting values for the company page's drop-downs (DDL 045). Admins add, rename and turn off values in
-- Admin Panel > Settings > Lists. Added only when missing, so values changed by an admin are kept.
MERGE dbo.MasterValues AS t
USING (VALUES
    ('CompanyFor',   'I2K2',               N'i2k2',                10),
    ('ClientType',   'DIRECT',             N'Direct',              10),
    ('ClientType',   'DISTRIBUTOR',        N'Distributor',         20),
    ('Distributor',  'I2K2_INTERNAL',      N'i2k2 internal',       10),
    ('Industry',     'IT_SOFTWARE',        N'IT / Software',       10),
    ('Industry',     'MANUFACTURING',      N'Manufacturing',       20),
    ('Industry',     'HEALTHCARE',         N'Healthcare',          30),
    ('Industry',     'EDUCATION',          N'Education',           40),
    ('Industry',     'BFSI',               N'Banking / Finance',   50),
    ('Industry',     'RETAIL',             N'Retail / E-commerce', 60),
    ('Industry',     'OTHER',              N'Other',               1000),
    ('BusinessType', 'COMMERCIAL',         N'Commercial Business', 10),
    ('BusinessType', 'GOVERNMENT',         N'Government',          20),
    ('BusinessType', 'NON_PROFIT',         N'Non-Profit',          30),
    ('CustomerType', 'SMB',                N'SMB',                 10),
    ('CustomerType', 'ENTERPRISE',         N'Enterprise',          20)
) AS s (MasterType, Code, Name, SortOrder)
ON t.MasterType = s.MasterType AND t.Code = s.Code
WHEN NOT MATCHED THEN
    INSERT (MasterType, Code, Name, SortOrder) VALUES (s.MasterType, s.Code, s.Name, s.SortOrder);
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'SeedData/019_Seed_Company_Lists.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'SeedData/019_Seed_Company_Lists.sql', '0456a165538884affe1a70679d9de39daadb3228d77118fcc5c2bcf7a45b3008');
GO

PRINT 'Release 2026-12-03 (full company page: details, contacts, account fields, six lists) applied.';
GO
