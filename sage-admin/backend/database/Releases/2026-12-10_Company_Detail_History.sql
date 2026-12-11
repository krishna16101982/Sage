-- =====================================================================================================
-- Sage release 2026-12-10: company details saved from the lead form, with their history.
--   DDL 052  dbo.CustomerDetailHistory: a company's details as they were before a change, one row per change.
--   Proc     dbo.usp_Customer_SaveI2k2Details: saves the lead form's details on the Sage company of an i2k2 company
--            (one Sage company per i2k2 company id), keeping the old details in dbo.CustomerDetailHistory first.
-- Run once on the staging database (BACK IT UP FIRST), then deploy the User API and the User Panel.
-- Safe to run twice: the DDL checks before creating and is recorded in dbo.SchemaVersions so Deploy-Database.ps1 skips it.
-- =====================================================================================================
SET XACT_ABORT ON;
GO
-- ---- DDL/052_Create_CustomerDetailHistory.sql ----
-- 052: A company's details as they were before a change saved from the User Panel (signing in through i2k2): saving a
--   lead for an i2k2 company updates that company's Sage details (one Sage company per i2k2 company id) and keeps the old
--   values here, one row per change, for looking back later. Only changed companies get a row.
IF OBJECT_ID(N'dbo.CustomerDetailHistory', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CustomerDetailHistory
    (
        Id                    BIGINT IDENTITY(1,1) NOT NULL,
        CustomerId            BIGINT          NOT NULL,
        I2k2CompanyId         BIGINT          NULL,
        -- The details before the change.
        Name                  NVARCHAR(255)   NOT NULL,
        ContactPerson         NVARCHAR(150)   NULL,
        Email                 NVARCHAR(256)   NULL,
        Phone                 NVARCHAR(20)    NULL,
        Address               NVARCHAR(500)   NULL,
        City                  NVARCHAR(100)   NULL,
        State                 NVARCHAR(100)   NULL,
        Country               NVARCHAR(100)   NULL,
        -- Where the change came from (Lead) and who saved it.
        Source                NVARCHAR(30)    NOT NULL,
        ChangedBySalesUserId  BIGINT          NULL,
        ChangedAtUtc          DATETIME2(3)    NOT NULL CONSTRAINT DF_CustomerDetailHistory_ChangedAtUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_CustomerDetailHistory PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CustomerDetailHistory_Customers FOREIGN KEY (CustomerId) REFERENCES dbo.Customers (Id),
        CONSTRAINT FK_CustomerDetailHistory_SalesUsers FOREIGN KEY (ChangedBySalesUserId) REFERENCES dbo.SalesUsers (Id)
    );
    CREATE NONCLUSTERED INDEX IX_CustomerDetailHistory_CustomerId ON dbo.CustomerDetailHistory (CustomerId, ChangedAtUtc DESC);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'DDL/052_Create_CustomerDetailHistory.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'DDL/052_Create_CustomerDetailHistory.sql', 'f89e2fd692a6e4bfc76ccbaf696fc6cc233815b1721069645680e7ecf6883230');
GO

-- ---- StoredProcedures/usp_Customer_SaveI2k2Details.sql ----
-- Saves the details of the Sage company linked to an i2k2 company (dbo.Customers.I2k2CompanyId: one Sage company per
-- i2k2 company), as entered when saving a lead in the User Panel. An empty value keeps what is saved. When anything
-- changes, the old details go to dbo.CustomerDetailHistory first. Raises 50404 when no Sage company has this i2k2
-- company id, 50409 when the new name and city are another company's. Returns PublicId and Changed (1 = updated).
CREATE OR ALTER PROCEDURE dbo.usp_Customer_SaveI2k2Details
    @I2k2CompanyId  BIGINT,
    @Name           NVARCHAR(255) = NULL,
    @ContactPerson  NVARCHAR(150) = NULL,
    @Email          NVARCHAR(256) = NULL,
    @Phone          NVARCHAR(20)  = NULL,
    @Address        NVARCHAR(500) = NULL,
    @City           NVARCHAR(100) = NULL,
    @State          NVARCHAR(100) = NULL,
    @Country        NVARCHAR(100) = NULL,
    @Source         NVARCHAR(30)  = N'Lead',
    @SalesUserId    BIGINT        = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRAN;

    DECLARE @id BIGINT, @publicId UNIQUEIDENTIFIER;
    SELECT @id = Id, @publicId = PublicId FROM dbo.Customers WITH (UPDLOCK, HOLDLOCK) WHERE I2k2CompanyId = @I2k2CompanyId;
    IF @id IS NULL
        THROW 50404, 'This i2k2 company is not in Sage', 1;

    -- The details after saving: each new value, or the saved one when it is empty.
    DECLARE @n NVARCHAR(255), @cp NVARCHAR(150), @e NVARCHAR(256), @p NVARCHAR(20), @a NVARCHAR(500), @ci NVARCHAR(100), @s NVARCHAR(100), @co NVARCHAR(100);
    SELECT @n  = COALESCE(NULLIF(LTRIM(RTRIM(@Name)), N''), Name),
           @cp = COALESCE(NULLIF(LTRIM(RTRIM(@ContactPerson)), N''), ContactPerson),
           @e  = COALESCE(NULLIF(LTRIM(RTRIM(@Email)), N''), Email),
           @p  = COALESCE(NULLIF(LTRIM(RTRIM(@Phone)), N''), Phone),
           @a  = COALESCE(NULLIF(LTRIM(RTRIM(@Address)), N''), Address),
           @ci = COALESCE(NULLIF(LTRIM(RTRIM(@City)), N''), City),
           @s  = COALESCE(NULLIF(LTRIM(RTRIM(@State)), N''), State),
           @co = COALESCE(NULLIF(LTRIM(RTRIM(@Country)), N''), Country)
    FROM dbo.Customers WHERE Id = @id;

    -- Changed at all? (EXCEPT compares NULLs as equal; a change of case counts as a change.)
    DECLARE @changed BIT = 0;
    IF EXISTS (
        SELECT CAST(Name AS VARBINARY(510)), CAST(ContactPerson AS VARBINARY(300)), CAST(Email AS VARBINARY(512)), CAST(Phone AS VARBINARY(40)),
               CAST(Address AS VARBINARY(1000)), CAST(City AS VARBINARY(200)), CAST(State AS VARBINARY(200)), CAST(Country AS VARBINARY(200))
        FROM dbo.Customers WHERE Id = @id
        EXCEPT
        SELECT CAST(@n AS VARBINARY(510)), CAST(@cp AS VARBINARY(300)), CAST(@e AS VARBINARY(512)), CAST(@p AS VARBINARY(40)),
               CAST(@a AS VARBINARY(1000)), CAST(@ci AS VARBINARY(200)), CAST(@s AS VARBINARY(200)), CAST(@co AS VARBINARY(200)))
        SET @changed = 1;

    IF @changed = 1
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.Customers WITH (UPDLOCK, HOLDLOCK)
                   WHERE Id <> @id AND Name = @n AND ISNULL(City, N'') = ISNULL(@ci, N''))
            THROW 50409, 'Another company with this name already exists in this city', 1;

        INSERT dbo.CustomerDetailHistory (CustomerId, I2k2CompanyId, Name, ContactPerson, Email, Phone, Address, City, State, Country,
                                          Source, ChangedBySalesUserId)
        SELECT Id, I2k2CompanyId, Name, ContactPerson, Email, Phone, Address, City, State, Country, ISNULL(NULLIF(@Source, N''), N'Lead'), @SalesUserId
        FROM dbo.Customers WHERE Id = @id;

        UPDATE dbo.Customers
        SET Name = @n, ContactPerson = @cp, Email = @e, Phone = @p, Address = @a, City = @ci, State = @s, Country = @co,
            UpdatedAtUtc = SYSUTCDATETIME()
        WHERE Id = @id;
    END

    COMMIT;

    SELECT @publicId AS PublicId, @changed AS Changed;
END
GO

PRINT 'Release 2026-12-10_Company_Detail_History applied.';
GO
