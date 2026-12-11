-- =====================================================================================================
-- Sage release 2026-11-30: designation of a company's contact person; product / module logos kept as files.
--   DDL 043  dbo.Customers.ContactDesignation NVARCHAR(100) NULL
--   DDL 044  dbo.Products.LogoPath / dbo.ProductModules.LogoPath: the logo file, relative to OrderFormPdf:LogoPath
--   Procedures: usp_Customer_Create / _Update / _UpdateDetails (@ContactDesignation), usp_Customer_GetPaged (returns it)
-- Run once on the staging database (BACK IT UP FIRST), after 2026-11-27_ProductModules_Logos.sql, then deploy both APIs
-- and both panels. Safe to run twice: the DDL checks before changing, procedures are CREATE OR ALTER, and the DDL is
-- recorded in dbo.SchemaVersions so Deploy-Database.ps1 skips it later.
-- =====================================================================================================
SET XACT_ABORT ON;
GO

-- ---- DDL/043_Alter_Customers_ContactDesignation.sql ----
-- 043: The designation of a company's contact person (User Panel > Companies > Add / Edit, Admin Panel > Companies).
--   Choosing the company on the order form or a lead fills the contact's designation from it.
IF COL_LENGTH(N'dbo.Customers', N'ContactDesignation') IS NULL
    ALTER TABLE dbo.Customers ADD ContactDesignation NVARCHAR(100) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'DDL/043_Alter_Customers_ContactDesignation.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'DDL/043_Alter_Customers_ContactDesignation.sql', '6beba18ea6a8fe2f16ed5e163928777243268f189137e4f4dd299c05ea4e5c1b');
GO

-- ---- DDL/044_Alter_Products_LogoPath.sql ----
-- 044: Logos are files, not database data. The Admin Panel saves a product's or module's logo as a PNG file in the
--   logo folder (appsettings OrderFormPdf:LogoPath, the same folder in both APIs, e.g. storage/assets/logos) and
--   keeps its path here, relative to that folder (e.g. product-12.png). The PDF / Word read the file from that path.
--   The Logo column (DDL 037) stays for logos uploaded before this change; uploading again moves them to a file.
IF COL_LENGTH(N'dbo.Products', N'LogoPath') IS NULL
    ALTER TABLE dbo.Products ADD LogoPath NVARCHAR(260) NULL;
GO
IF COL_LENGTH(N'dbo.ProductModules', N'LogoPath') IS NULL
    ALTER TABLE dbo.ProductModules ADD LogoPath NVARCHAR(260) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'DDL/044_Alter_Products_LogoPath.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'DDL/044_Alter_Products_LogoPath.sql', '137e23644bcd6fdb8192f2d969f1665e29e8c326036d3792e0477b37f1390610');
GO

-- ---- StoredProcedures/usp_Customer_Create.sql ----
-- Adds a customer, from the User Panel (@SalesUserId) or the Admin Panel (@AdminUserId). Raises 50409 when the GSTIN
-- is already used, or when a customer with the same name already exists in the same city. Returns the new PublicId.
CREATE OR ALTER PROCEDURE dbo.usp_Customer_Create
    @Name           NVARCHAR(200),
    @ContactPerson  NVARCHAR(150) = NULL,
    @ContactDesignation NVARCHAR(100) = NULL,
    @Email          NVARCHAR(256) = NULL,
    @Phone          NVARCHAR(20)  = NULL,
    @GSTIN          VARCHAR(15)   = NULL,
    @Address        NVARCHAR(500) = NULL,
    @City           NVARCHAR(100) = NULL,
    @State          NVARCHAR(100) = NULL,
    @Country        NVARCHAR(100) = N'India',
    @SalesUserId    BIGINT        = NULL,
    @AdminUserId    BIGINT        = NULL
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

    DECLARE @publicId UNIQUEIDENTIFIER = NEWID();

    INSERT dbo.Customers (PublicId, Name, ContactPerson, ContactDesignation, Email, Phone, GSTIN, Address, City, State, Country, CreatedBySalesUserId, CreatedByAdminUserId)
    VALUES (@publicId, @Name, @ContactPerson, @ContactDesignation, @Email, @Phone, @GSTIN, @Address, @City, @State, ISNULL(@Country, N'India'), @SalesUserId, @AdminUserId);

    COMMIT;

    SELECT @publicId;
END
GO

-- ---- StoredProcedures/usp_Customer_Update.sql ----
-- Edits a customer (Admin Panel). Raises 50404 when it does not exist, 50409 when another customer already has the
-- GSTIN, or the same name in the same city. Past sales keep pointing at the customer, so they show the new details.
CREATE OR ALTER PROCEDURE dbo.usp_Customer_Update
    @PublicId       UNIQUEIDENTIFIER,
    @Name           NVARCHAR(200),
    @ContactPerson  NVARCHAR(150) = NULL,
    @ContactDesignation NVARCHAR(100) = NULL,
    @Email          NVARCHAR(256) = NULL,
    @Phone          NVARCHAR(20)  = NULL,
    @GSTIN          VARCHAR(15)   = NULL,
    @Address        NVARCHAR(500) = NULL,
    @City           NVARCHAR(100) = NULL,
    @State          NVARCHAR(100) = NULL,
    @Country        NVARCHAR(100) = N'India',
    @AdminUserId    BIGINT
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

    UPDATE dbo.Customers
    SET Name = @Name, ContactPerson = @ContactPerson, ContactDesignation = @ContactDesignation, Email = @Email, Phone = @Phone, GSTIN = @GSTIN, Address = @Address,
        City = @City, State = @State, Country = ISNULL(@Country, N'India'), UpdatedAtUtc = SYSUTCDATETIME(), UpdatedByAdminUserId = @AdminUserId
    WHERE Id = @id;
    DECLARE @rows INT = @@ROWCOUNT;

    COMMIT;

    SELECT @rows;
END
GO

-- ---- StoredProcedures/usp_Customer_UpdateDetails.sql ----
-- User Panel > Companies > Edit: changes a company's contact, GSTIN and address. The company name cannot be changed here
-- (it is read-only on the screen). Companies are shared, so any active sales user may edit them; the API audits who did.
-- Raises 50404 (not found), 50409 (another company has the GSTIN, or the same name in the new city) or 50400.
CREATE OR ALTER PROCEDURE dbo.usp_Customer_UpdateDetails
    @PublicId       UNIQUEIDENTIFIER,
    @ContactPerson  NVARCHAR(150) = NULL,
    @ContactDesignation NVARCHAR(100) = NULL,
    @Email          NVARCHAR(256) = NULL,
    @Phone          NVARCHAR(20)  = NULL,
    @GSTIN          VARCHAR(15)   = NULL,
    @Address        NVARCHAR(500) = NULL,
    @City           NVARCHAR(100) = NULL,
    @State          NVARCHAR(100) = NULL,
    @Country        NVARCHAR(100) = N'India',
    @SalesUserId    BIGINT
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

    UPDATE dbo.Customers
    SET ContactPerson = @ContactPerson, ContactDesignation = @ContactDesignation, Email = @Email, Phone = @Phone, GSTIN = @GSTIN, Address = @Address,
        City = @City, State = @State, Country = ISNULL(@Country, N'India'), UpdatedAtUtc = SYSUTCDATETIME()
    WHERE Id = @id;

    COMMIT;

    SELECT @PublicId;
END
GO

-- ---- StoredProcedures/usp_Customer_GetPaged.sql ----
-- One page of customers (shared by all sales users) with how many active sales each has, plus @TotalCount OUTPUT.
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

    SELECT c.PublicId, c.Name, c.ContactPerson, c.ContactDesignation, c.Email, c.Phone, c.GSTIN, c.Address, c.City, c.State, c.Country, c.CreatedAtUtc,
           CASE WHEN u.Id IS NOT NULL THEN CONCAT(u.FirstName, N' ', u.LastName) WHEN a.Id IS NOT NULL THEN CONCAT(a.FirstName, N' ', a.LastName, N' (Admin)') END AS CreatedByName,
           (SELECT COUNT(*) FROM dbo.Sales s WHERE s.CustomerId = c.Id AND s.Status = 'Active') AS SaleCount
    FROM dbo.Customers c
    LEFT JOIN dbo.SalesUsers u ON u.Id = c.CreatedBySalesUserId
    LEFT JOIN dbo.AdminUsers a ON a.Id = c.CreatedByAdminUserId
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

PRINT 'Release 2026-11-30 (company contact designation, logo files) applied.';
GO
