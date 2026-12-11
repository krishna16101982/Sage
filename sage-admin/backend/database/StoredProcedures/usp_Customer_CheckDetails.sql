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
