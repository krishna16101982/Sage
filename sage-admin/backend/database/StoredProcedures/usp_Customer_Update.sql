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
