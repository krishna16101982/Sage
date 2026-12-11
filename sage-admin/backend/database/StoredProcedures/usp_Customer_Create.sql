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
