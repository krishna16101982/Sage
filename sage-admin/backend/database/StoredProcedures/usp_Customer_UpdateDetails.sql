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
