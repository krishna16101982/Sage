-- =====================================================================================================
-- Sage release 2026-12-03 (2): the new lead form and the lead details page (User Panel > Lead Records).
--   DDL 046  dbo.Leads: client street address, city, state, country, web site, follow up time, junk status reason.
--            dbo.LeadProductLinks (several products per lead; filled from each lead's current product),
--            dbo.LeadComments (Comments box), dbo.LeadUpdates ("View All Updates": every change, comment and order).
--            No column is removed: the fields the new form does not show keep their values.
--   Function fn_LeadFieldValues (a lead's fields as people see them, to record what changed)
--   Procedures: usp_Lead_Save (products list, new fields, change history), usp_Lead_GetPaged (products, new fields),
--            usp_LeadComment_Add / usp_LeadComment_GetPaged / usp_LeadUpdate_GetPaged (new)
-- Run once on the staging database (BACK IT UP FIRST), after 2026-12-03_Company_Details.sql, then deploy both APIs and
-- the User Panel. Safe to run twice: the DDL checks before changing, the function and procedures are CREATE OR ALTER,
-- and the DDL is recorded in dbo.SchemaVersions so Deploy-Database.ps1 skips it later.
-- =====================================================================================================
SET XACT_ABORT ON;
GO

-- ---- DDL/046_Alter_Leads_DetailsPage.sql ----
-- 046: the lead form and lead details page of the old portal (User Panel > Lead Records).
--   Leads: the client's street address, city, state and country (filled from the company, kept on the lead), web site,
--     follow-up time and the junk status reason. The form's Description is Requirement, Expected Closer Date is
--     ClosingDate, Follow Up Date is NextFollowUpDate and Tentative Cost (monthly) is MonthlyExpectedRevenue.
--   LeadProductLinks: a lead can have several products (Leads.ProductId keeps the first one, for the dashboard).
--   LeadComments: the Comments box of the details page.
--   LeadUpdates: "View All Updates": one row per change of a field, comment or order made from the lead.
IF COL_LENGTH(N'dbo.Leads', N'Website') IS NULL
BEGIN
    ALTER TABLE dbo.Leads ADD
        ClientAddress  NVARCHAR(500)  NULL,
        ClientCity     NVARCHAR(100)  NULL,
        ClientState    NVARCHAR(100)  NULL,
        ClientCountry  NVARCHAR(100)  NULL,
        Website        NVARCHAR(256)  NULL,
        FollowUpTime   TIME(0)        NULL,
        StatusReason   NVARCHAR(500)  NULL;
END
GO

IF OBJECT_ID(N'dbo.LeadProductLinks', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LeadProductLinks
    (
        LeadId         BIGINT NOT NULL,
        LeadProductId  INT    NOT NULL,
        CONSTRAINT PK_LeadProductLinks PRIMARY KEY CLUSTERED (LeadId, LeadProductId),
        CONSTRAINT FK_LeadProductLinks_Lead FOREIGN KEY (LeadId) REFERENCES dbo.Leads (Id),
        CONSTRAINT FK_LeadProductLinks_Product FOREIGN KEY (LeadProductId) REFERENCES dbo.LeadProducts (Id)
    );
    CREATE NONCLUSTERED INDEX IX_LeadProductLinks_Product ON dbo.LeadProductLinks (LeadProductId);
END
GO
-- Leads saved before: their one product.
INSERT dbo.LeadProductLinks (LeadId, LeadProductId)
SELECT l.Id, l.ProductId FROM dbo.Leads l
WHERE l.ProductId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.LeadProductLinks x WHERE x.LeadId = l.Id);
GO

IF OBJECT_ID(N'dbo.LeadComments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LeadComments
    (
        Id            BIGINT IDENTITY(1,1) NOT NULL,
        LeadId        BIGINT          NOT NULL,
        Comment       NVARCHAR(2000)  NOT NULL,
        SalesUserId   BIGINT          NOT NULL,
        CreatedAtUtc  DATETIME2(3)    NOT NULL CONSTRAINT DF_LeadComments_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_LeadComments PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_LeadComments_Lead FOREIGN KEY (LeadId) REFERENCES dbo.Leads (Id),
        CONSTRAINT FK_LeadComments_SalesUser FOREIGN KEY (SalesUserId) REFERENCES dbo.SalesUsers (Id)
    );
    CREATE NONCLUSTERED INDEX IX_LeadComments_Lead ON dbo.LeadComments (LeadId, Id DESC);
END
GO

-- Kind: Created (the lead was added), Changed (Field went from OldValue to NewValue), Comment (NewValue = the comment),
-- Order (NewValue = the order number). Values are as people see them (names, dd-MM-yyyy dates).
IF OBJECT_ID(N'dbo.LeadUpdates', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LeadUpdates
    (
        Id            BIGINT IDENTITY(1,1) NOT NULL,
        LeadId        BIGINT          NOT NULL,
        Kind          VARCHAR(10)     NOT NULL,
        Field         NVARCHAR(50)    NULL,
        OldValue      NVARCHAR(2000)  NULL,
        NewValue      NVARCHAR(2000)  NULL,
        SalesUserId   BIGINT          NOT NULL,
        CreatedAtUtc  DATETIME2(3)    NOT NULL CONSTRAINT DF_LeadUpdates_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_LeadUpdates PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_LeadUpdates_Lead FOREIGN KEY (LeadId) REFERENCES dbo.Leads (Id),
        CONSTRAINT FK_LeadUpdates_SalesUser FOREIGN KEY (SalesUserId) REFERENCES dbo.SalesUsers (Id),
        CONSTRAINT CK_LeadUpdates_Kind CHECK (Kind IN ('Created', 'Changed', 'Comment', 'Order'))
    );
    CREATE NONCLUSTERED INDEX IX_LeadUpdates_Lead ON dbo.LeadUpdates (LeadId, Id DESC);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'DDL/046_Alter_Leads_DetailsPage.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'DDL/046_Alter_Leads_DetailsPage.sql', '1894203e0a51c6f0fb6f957564ce55962d0874dccb989fb793bfd243227de021');
GO

-- ---- Functions/fn_LeadFieldValues.sql ----
-- One row per field of a lead, as people see it (names, dd-MM-yyyy dates, "1,234.50"). usp_Lead_Save reads it before
-- and after a change and records every field that differs in dbo.LeadUpdates ("View All Updates").
CREATE OR ALTER FUNCTION dbo.fn_LeadFieldValues (@LeadId BIGINT)
RETURNS TABLE
AS
RETURN
    SELECT v.SortOrder, v.Field, v.Value
    FROM dbo.Leads l
    LEFT JOIN dbo.LeadSources so ON so.Id = l.SourceId
    LEFT JOIN dbo.LeadStatuses st ON st.Id = l.StatusId
    LEFT JOIN dbo.LeadTypes ty ON ty.Id = l.TypeId
    LEFT JOIN dbo.LeadBillingCycles bc ON bc.Id = l.BillingCycleId
    LEFT JOIN dbo.SalesUsers asg ON asg.Id = l.AssignedSalesUserId
    LEFT JOIN dbo.SalesUsers gb ON gb.Id = l.GeneratedBySalesUserId
    CROSS APPLY (SELECT STRING_AGG(p.Name, N', ') WITHIN GROUP (ORDER BY p.SortOrder, p.Name) AS Names
                 FROM dbo.LeadProductLinks x JOIN dbo.LeadProducts p ON p.Id = x.LeadProductId
                 WHERE x.LeadId = l.Id) pr
    CROSS APPLY (VALUES
        (1,  N'Client name',            CAST(l.ClientName AS NVARCHAR(2000))),
        (2,  N'Client designation',     l.ClientDesignation),
        (3,  N'Email address',          l.ClientEmail),
        (4,  N'Phone number',           l.ClientPhone),
        (5,  N'Street address',         l.ClientAddress),
        (6,  N'City',                   l.ClientCity),
        (7,  N'State',                  l.ClientState),
        (8,  N'Country',                l.ClientCountry),
        (9,  N'Secondary client',       NULLIF(CONCAT_WS(N', ', l.SecondaryClientName, l.SecondaryClientDesignation, l.SecondaryClientEmail, l.SecondaryClientPhone), N'')),
        (10, N'Assigned to',            CONCAT(asg.FirstName, N' ', asg.LastName)),
        (11, N'Lead status',            st.Name),
        (12, N'Junk status reason',     l.StatusReason),
        (13, N'Lead source',            so.Name),
        (14, N'Products',               pr.Names),
        (15, N'Follow up date',         CONVERT(NVARCHAR(10), l.NextFollowUpDate, 105)),
        (16, N'Follow up time',         CONVERT(NVARCHAR(5), l.FollowUpTime, 108)),
        (17, N'Expected closer date',   CONVERT(NVARCHAR(10), l.ClosingDate, 105)),
        (18, N'Tentative cost (monthly)', FORMAT(l.MonthlyExpectedRevenue, N'#,##0.00')),
        (19, N'Web site',               l.Website),
        (20, N'Description',            l.Requirement),
        (21, N'Lead type',              ty.Name),
        (22, N'Lead generated by',      CONCAT(gb.FirstName, N' ', gb.LastName)),
        (23, N'Billing cycle',          bc.Name),
        (24, N'Created date',           CONVERT(NVARCHAR(10), l.LeadDate, 105)),
        (25, N'Remarks',                l.Remarks)
    ) AS v (SortOrder, Field, Value)
    WHERE l.Id = @LeadId;
GO

-- ---- StoredProcedures/usp_Lead_Save.sql ----
-- User Panel > Lead Records: adds a lead (@LeadPublicId NULL) or changes one (DDL 035).
--   Change: only the person who created the lead or that person's (current) manager; a deleted lead cannot be changed;
--   the company cannot be changed.
--   Lists: products (@ProductIds, comma-separated: a lead can have several), source and billing cycle must be active
--   values (a value turned off later may stay on the lead);
--   status and lead type from their fixed tables. Lead generated by / assigned person: active sales users (persons or
--   managers); one who was switched off later may stay on the lead.
--   Every change is recorded in dbo.LeadUpdates (one row per field that changed, from dbo.fn_LeadFieldValues), and a
--   new lead gets a "Created" row.
-- Raises 50404 (lead / company not found) or 50400 (anything not allowed). Returns the lead's PublicId.
CREATE OR ALTER PROCEDURE dbo.usp_Lead_Save
    @LeadPublicId                 UNIQUEIDENTIFIER = NULL,
    @ActorSalesUserId             BIGINT,
    @CustomerPublicId             UNIQUEIDENTIFIER,
    @ClientName                   NVARCHAR(150)  = NULL,
    @ClientDesignation            NVARCHAR(100)  = NULL,
    @ClientEmail                  NVARCHAR(256)  = NULL,
    @ClientPhone                  NVARCHAR(20)   = NULL,
    @SecondaryClientName          NVARCHAR(150)  = NULL,
    @SecondaryClientDesignation   NVARCHAR(100)  = NULL,
    @SecondaryClientEmail         NVARCHAR(256)  = NULL,
    @SecondaryClientPhone         NVARCHAR(20)   = NULL,
    @ProductIds                   NVARCHAR(1000) = NULL,
    @SourceId                     INT            = NULL,
    @Requirement                  NVARCHAR(2000) = NULL,
    @StatusId                     INT,
    @TypeId                       INT,
    @GeneratedByPublicId          UNIQUEIDENTIFIER,
    @AssignedPublicId             UNIQUEIDENTIFIER,
    @MonthlyExpectedRevenue       DECIMAL(18,2)  = NULL,
    @BillingCycleId               INT            = NULL,
    @NextFollowUpDate             DATE           = NULL,
    @LeadDate                     DATE,
    @ClosingDate                  DATE           = NULL,
    @Remarks                      NVARCHAR(2000) = NULL,
    @ClientAddress                NVARCHAR(500)  = NULL,
    @ClientCity                   NVARCHAR(100)  = NULL,
    @ClientState                  NVARCHAR(100)  = NULL,
    @ClientCountry                NVARCHAR(100)  = NULL,
    @Website                      NVARCHAR(256)  = NULL,
    @FollowUpTime                 TIME(0)        = NULL,
    @StatusReason                 NVARCHAR(500)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.SalesUsers WHERE Id = @ActorSalesUserId AND IsDeleted = 0 AND Status = 'Active')
        THROW 50400, 'Your account is not active', 1;

    -- The lead being changed, as it is now.
    DECLARE @leadId BIGINT, @curCustomerId BIGINT, @curSourceId INT, @curBillingCycleId INT,
            @curGeneratedById BIGINT, @curAssignedId BIGINT, @creatorId BIGINT;
    IF @LeadPublicId IS NOT NULL
    BEGIN
        SELECT @leadId = Id, @curCustomerId = CustomerId, @curSourceId = SourceId,
               @curBillingCycleId = BillingCycleId, @curGeneratedById = GeneratedBySalesUserId,
               @curAssignedId = AssignedSalesUserId, @creatorId = CreatedBySalesUserId
        FROM dbo.Leads WHERE PublicId = @LeadPublicId AND IsDeleted = 0;
        IF @leadId IS NULL
            THROW 50404, 'Lead not found', 1;
        IF @creatorId <> @ActorSalesUserId
           AND NOT EXISTS (SELECT 1 FROM dbo.SalesUsers WHERE Id = @creatorId AND ManagerId = @ActorSalesUserId)
            THROW 50400, 'Only the person who created this lead and their manager can change it', 1;
    END

    -- Company: chosen when the lead is added, then fixed.
    DECLARE @customerId BIGINT, @customerActive BIT;
    SELECT @customerId = Id, @customerActive = IsActive FROM dbo.Customers WHERE PublicId = @CustomerPublicId;
    IF @customerId IS NULL
        THROW 50404, 'Company not found', 1;
    IF @leadId IS NOT NULL AND @customerId <> @curCustomerId
        THROW 50400, 'The company of a lead cannot be changed', 1;
    IF @leadId IS NULL AND @customerActive = 0
        THROW 50400, 'This company is inactive', 1;

    -- Lists.
    DECLARE @products TABLE (Id INT PRIMARY KEY);
    IF NULLIF(LTRIM(@ProductIds), N'') IS NOT NULL
    BEGIN
        IF EXISTS (SELECT 1 FROM STRING_SPLIT(@ProductIds, N',') WHERE TRY_CAST(LTRIM(RTRIM(value)) AS INT) IS NULL)
            THROW 50400, 'Choose the products from the list', 1;
        INSERT @products (Id) SELECT DISTINCT CAST(LTRIM(RTRIM(value)) AS INT) FROM STRING_SPLIT(@ProductIds, N',');
    END
    IF EXISTS (SELECT 1 FROM @products x
               WHERE NOT EXISTS (SELECT 1 FROM dbo.LeadProducts p WHERE p.Id = x.Id
                                   AND (p.IsActive = 1 OR EXISTS (SELECT 1 FROM dbo.LeadProductLinks k WHERE k.LeadId = @leadId AND k.LeadProductId = p.Id))))
        THROW 50400, 'Choose the products from the list', 1;
    -- Leads.ProductId keeps the first product (the dashboard counts by it).
    DECLARE @ProductId INT = (SELECT TOP (1) p.Id FROM @products x JOIN dbo.LeadProducts p ON p.Id = x.Id ORDER BY p.SortOrder, p.Name);
    IF @SourceId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.LeadSources WHERE Id = @SourceId AND (IsActive = 1 OR @SourceId = @curSourceId))
        THROW 50400, 'Choose a lead source from the list', 1;
    IF @BillingCycleId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.LeadBillingCycles WHERE Id = @BillingCycleId AND (IsActive = 1 OR @BillingCycleId = @curBillingCycleId))
        THROW 50400, 'Choose a billing cycle from the list', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.LeadStatuses WHERE Id = @StatusId)
        THROW 50400, 'Choose a lead status from the list', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.LeadTypes WHERE Id = @TypeId)
        THROW 50400, 'Choose a lead type from the list', 1;

    -- People.
    DECLARE @generatedById BIGINT, @assignedId BIGINT;
    SELECT @generatedById = Id FROM dbo.SalesUsers
    WHERE PublicId = @GeneratedByPublicId AND IsDeleted = 0 AND (Status = 'Active' OR Id = @curGeneratedById);
    IF @generatedById IS NULL
        THROW 50400, 'Choose who generated the lead from the list of active sales users', 1;
    SELECT @assignedId = Id FROM dbo.SalesUsers
    WHERE PublicId = @AssignedPublicId AND IsDeleted = 0 AND (Status = 'Active' OR Id = @curAssignedId);
    IF @assignedId IS NULL
        THROW 50400, 'Choose the assigned person from the list of active sales users', 1;

    IF @MonthlyExpectedRevenue < 0
        THROW 50400, 'Monthly expected revenue cannot be negative', 1;
    IF @LeadDate IS NULL
        THROW 50400, 'Enter the created date', 1;

    BEGIN TRAN;

    -- The fields as they are now, to record what changes.
    DECLARE @before TABLE (SortOrder INT, Field NVARCHAR(50), Value NVARCHAR(2000));
    IF @leadId IS NOT NULL
        INSERT @before SELECT SortOrder, Field, Value FROM dbo.fn_LeadFieldValues(@leadId);

    IF @leadId IS NULL
    BEGIN
        DECLARE @n BIGINT = NEXT VALUE FOR dbo.LeadNumberSequence;
        DECLARE @digits VARCHAR(20) = CAST(@n AS VARCHAR(20));
        DECLARE @leadNumber VARCHAR(20) = CONCAT('LD-', CASE WHEN LEN(@digits) < 4 THEN RIGHT('0000' + @digits, 4) ELSE @digits END);
        SET @LeadPublicId = NEWID();

        INSERT dbo.Leads (PublicId, LeadNumber, CustomerId, ClientName, ClientDesignation, ClientEmail, ClientPhone,
                          SecondaryClientName, SecondaryClientDesignation, SecondaryClientEmail, SecondaryClientPhone,
                          ProductId, SourceId, Requirement, StatusId, TypeId, GeneratedBySalesUserId, AssignedSalesUserId,
                          MonthlyExpectedRevenue, BillingCycleId, NextFollowUpDate, LeadDate, ClosingDate, Remarks, CreatedBySalesUserId,
                          ClientAddress, ClientCity, ClientState, ClientCountry, Website, FollowUpTime, StatusReason)
        VALUES (@LeadPublicId, @leadNumber, @customerId, @ClientName, @ClientDesignation, @ClientEmail, @ClientPhone,
                @SecondaryClientName, @SecondaryClientDesignation, @SecondaryClientEmail, @SecondaryClientPhone,
                @ProductId, @SourceId, @Requirement, @StatusId, @TypeId, @generatedById, @assignedId,
                @MonthlyExpectedRevenue, @BillingCycleId, @NextFollowUpDate, @LeadDate, @ClosingDate, @Remarks, @ActorSalesUserId,
                @ClientAddress, @ClientCity, @ClientState, @ClientCountry, @Website, @FollowUpTime, @StatusReason);
        SET @leadId = SCOPE_IDENTITY();
        INSERT dbo.LeadProductLinks (LeadId, LeadProductId) SELECT @leadId, Id FROM @products;
        INSERT dbo.LeadUpdates (LeadId, Kind, NewValue, SalesUserId) VALUES (@leadId, 'Created', @leadNumber, @ActorSalesUserId);
    END
    ELSE
        UPDATE dbo.Leads
        SET ClientName = @ClientName, ClientDesignation = @ClientDesignation, ClientEmail = @ClientEmail, ClientPhone = @ClientPhone,
            SecondaryClientName = @SecondaryClientName, SecondaryClientDesignation = @SecondaryClientDesignation,
            SecondaryClientEmail = @SecondaryClientEmail, SecondaryClientPhone = @SecondaryClientPhone,
            ProductId = @ProductId, SourceId = @SourceId, Requirement = @Requirement, StatusId = @StatusId, TypeId = @TypeId,
            GeneratedBySalesUserId = @generatedById, AssignedSalesUserId = @assignedId,
            MonthlyExpectedRevenue = @MonthlyExpectedRevenue, BillingCycleId = @BillingCycleId,
            NextFollowUpDate = @NextFollowUpDate, LeadDate = @LeadDate, ClosingDate = @ClosingDate, Remarks = @Remarks,
            ClientAddress = @ClientAddress, ClientCity = @ClientCity, ClientState = @ClientState, ClientCountry = @ClientCountry,
            Website = @Website, FollowUpTime = @FollowUpTime, StatusReason = @StatusReason,
            UpdatedBySalesUserId = @ActorSalesUserId, UpdatedAtUtc = SYSUTCDATETIME()
        WHERE Id = @leadId;

    IF EXISTS (SELECT 1 FROM @before)
    BEGIN
        DELETE dbo.LeadProductLinks WHERE LeadId = @leadId AND LeadProductId NOT IN (SELECT Id FROM @products);
        INSERT dbo.LeadProductLinks (LeadId, LeadProductId)
        SELECT @leadId, x.Id FROM @products x WHERE NOT EXISTS (SELECT 1 FROM dbo.LeadProductLinks k WHERE k.LeadId = @leadId AND k.LeadProductId = x.Id);

        INSERT dbo.LeadUpdates (LeadId, Kind, Field, OldValue, NewValue, SalesUserId)
        SELECT @leadId, 'Changed', a.Field, NULLIF(b.Value, N''), NULLIF(a.Value, N''), @ActorSalesUserId
        FROM dbo.fn_LeadFieldValues(@leadId) a
        JOIN @before b ON b.SortOrder = a.SortOrder
        WHERE ISNULL(NULLIF(a.Value, N''), N'') <> ISNULL(NULLIF(b.Value, N''), N'') COLLATE Latin1_General_BIN2
        ORDER BY a.SortOrder;
    END

    COMMIT;

    SELECT @LeadPublicId;
END
GO

-- ---- StoredProcedures/usp_Lead_GetPaged.sql ----
-- User Panel > Lead Records: one page of leads (every sales user sees every lead that is not deleted), or one lead
-- (@LeadPublicId). Paging, filters and sorting all happen here, never in the browser.
--   @Search: a ready LIKE pattern ('\' escape) matched against lead number, company, client names and people's names.
--   @StatusId / @ProductId / @AssignedPublicId / @GeneratedByPublicId: exact filters (NULL = all); @ProductId matches any
--   of the lead's products (dbo.LeadProductLinks). ProductIds / ProductNames: all of them, comma-separated.
--   @Aging: days since the lead's created date (India time): 'lt7' (< 7), '7to30', '31to60', 'gt60' (> 60).
--   @From / @To: the lead's created date. @SortBy: leadNumber (default), leadDate, company, revenue, aging.
-- For @ActorSalesUserId each row also says what that person may do:
--   CanEdit   the creator or the creator's manager;   CanDelete   CanEdit and a sales manager;
--   CanOrder  a Won lead with no order yet, for CanEdit or the assigned person.
CREATE OR ALTER PROCEDURE dbo.usp_Lead_GetPaged
    @ActorSalesUserId     BIGINT,
    @LeadPublicId         UNIQUEIDENTIFIER = NULL,
    @Search               NVARCHAR(210)    = NULL,
    @StatusId             INT              = NULL,
    @ProductId            INT              = NULL,
    @AssignedPublicId     UNIQUEIDENTIFIER = NULL,
    @GeneratedByPublicId  UNIQUEIDENTIFIER = NULL,
    @Aging                VARCHAR(10)      = NULL,
    @From                 DATE             = NULL,
    @To                   DATE             = NULL,
    @WithoutOrder         BIT              = 0,      -- 1: only leads no order was made from yet (the order form's lead picker)
    @SortBy               VARCHAR(20)      = 'leadNumber',
    @SortDirection        VARCHAR(4)       = 'DESC',
    @Offset               INT              = 0,
    @PageSize             INT              = 20,
    @TotalCount           INT              OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @desc BIT = CASE WHEN @SortDirection = 'DESC' THEN 1 ELSE 0 END;
    DECLARE @today DATE = CAST(SWITCHOFFSET(SYSDATETIMEOFFSET(), '+05:30') AS DATE);
    DECLARE @isManager BIT = CASE WHEN EXISTS (SELECT 1 FROM dbo.SalesUsers WHERE Id = @ActorSalesUserId AND Role = 'SalesManager') THEN 1 ELSE 0 END;
    DECLARE @assignedId BIGINT = NULL, @generatedById BIGINT = NULL;
    IF @AssignedPublicId IS NOT NULL
        SET @assignedId = ISNULL((SELECT Id FROM dbo.SalesUsers WHERE PublicId = @AssignedPublicId), -1);      -- unknown: empty result
    IF @GeneratedByPublicId IS NOT NULL
        SET @generatedById = ISNULL((SELECT Id FROM dbo.SalesUsers WHERE PublicId = @GeneratedByPublicId), -1);
    -- Aging bucket as a range of created dates.
    DECLARE @agingFrom DATE = CASE @Aging WHEN 'lt7' THEN DATEADD(DAY, -6, @today) WHEN '7to30' THEN DATEADD(DAY, -30, @today)
                                          WHEN '31to60' THEN DATEADD(DAY, -60, @today) END;
    DECLARE @agingTo DATE = CASE @Aging WHEN '7to30' THEN DATEADD(DAY, -7, @today) WHEN '31to60' THEN DATEADD(DAY, -31, @today)
                                        WHEN 'gt60' THEN DATEADD(DAY, -61, @today) END;

    ;WITH matching AS
    (
        SELECT l.Id
        FROM dbo.Leads l
        JOIN dbo.Customers cu ON cu.Id = l.CustomerId
        JOIN dbo.SalesUsers gb ON gb.Id = l.GeneratedBySalesUserId
        JOIN dbo.SalesUsers asg ON asg.Id = l.AssignedSalesUserId
        WHERE l.IsDeleted = 0
          AND (@LeadPublicId IS NULL OR l.PublicId = @LeadPublicId)
          AND (@StatusId IS NULL OR l.StatusId = @StatusId)
          AND (@ProductId IS NULL OR EXISTS (SELECT 1 FROM dbo.LeadProductLinks k WHERE k.LeadId = l.Id AND k.LeadProductId = @ProductId))
          AND (@assignedId IS NULL OR l.AssignedSalesUserId = @assignedId)
          AND (@generatedById IS NULL OR l.GeneratedBySalesUserId = @generatedById)
          AND (@agingFrom IS NULL OR l.LeadDate >= @agingFrom)
          AND (@agingTo IS NULL OR l.LeadDate <= @agingTo)
          AND (@From IS NULL OR l.LeadDate >= @From)
          AND (@To IS NULL OR l.LeadDate <= @To)
          AND (ISNULL(@WithoutOrder, 0) = 0 OR l.SaleId IS NULL)
          AND (@Search IS NULL OR l.LeadNumber LIKE @Search ESCAPE '\' OR cu.Name LIKE @Search ESCAPE '\'
               OR l.ClientName LIKE @Search ESCAPE '\' OR l.SecondaryClientName LIKE @Search ESCAPE '\'
               OR CONCAT(gb.FirstName, N' ', gb.LastName) LIKE @Search ESCAPE '\'
               OR CONCAT(asg.FirstName, N' ', asg.LastName) LIKE @Search ESCAPE '\')
    )
    SELECT @TotalCount = COUNT(*) FROM matching
    OPTION (RECOMPILE);

    SELECT l.PublicId, l.LeadNumber, cu.PublicId AS CustomerPublicId, cu.Name AS CompanyName,
           l.ClientName, l.ClientDesignation, l.ClientEmail, l.ClientPhone,
           l.SecondaryClientName, l.SecondaryClientDesignation, l.SecondaryClientEmail, l.SecondaryClientPhone,
           l.ProductId, pr.Name AS ProductName, lp.ProductIds, lp.ProductNames, l.SourceId, so.Name AS SourceName, l.Requirement,
           l.StatusId, st.Code AS StatusCode, st.Name AS StatusName, l.TypeId, ty.Name AS TypeName,
           gb.PublicId AS GeneratedByPublicId, CONCAT(gb.FirstName, N' ', gb.LastName) AS GeneratedByName,
           asg.PublicId AS AssignedPublicId, CONCAT(asg.FirstName, N' ', asg.LastName) AS AssignedName,
           l.MonthlyExpectedRevenue, l.BillingCycleId, bc.Name AS BillingCycleName,
           l.NextFollowUpDate, l.LeadDate, l.ClosingDate, l.Remarks,
           l.ClientAddress, l.ClientCity, l.ClientState, l.ClientCountry, l.Website, l.FollowUpTime, l.StatusReason,
           DATEDIFF(DAY, l.LeadDate, @today) AS AgingDays,
           s.PublicId AS SalePublicId, s.SaleNumber,
           CONCAT(cb.FirstName, N' ', cb.LastName) AS CreatedByName, l.CreatedAtUtc, l.UpdatedAtUtc,
           CAST(x.CanEdit AS BIT) AS CanEdit,
           CAST(CASE WHEN x.CanEdit = 1 AND @isManager = 1 THEN 1 ELSE 0 END AS BIT) AS CanDelete,
           CAST(CASE WHEN st.Code = 'WON' AND l.SaleId IS NULL AND (x.CanEdit = 1 OR l.AssignedSalesUserId = @ActorSalesUserId) THEN 1 ELSE 0 END AS BIT) AS CanOrder
    FROM dbo.Leads l
    JOIN dbo.Customers cu ON cu.Id = l.CustomerId
    JOIN dbo.SalesUsers gb ON gb.Id = l.GeneratedBySalesUserId
    JOIN dbo.SalesUsers asg ON asg.Id = l.AssignedSalesUserId
    JOIN dbo.SalesUsers cb ON cb.Id = l.CreatedBySalesUserId
    JOIN dbo.LeadStatuses st ON st.Id = l.StatusId
    JOIN dbo.LeadTypes ty ON ty.Id = l.TypeId
    LEFT JOIN dbo.LeadProducts pr ON pr.Id = l.ProductId
    LEFT JOIN dbo.LeadSources so ON so.Id = l.SourceId
    LEFT JOIN dbo.LeadBillingCycles bc ON bc.Id = l.BillingCycleId
    LEFT JOIN dbo.Sales s ON s.Id = l.SaleId
    OUTER APPLY (SELECT STRING_AGG(CAST(p.Id AS VARCHAR(12)), ',') WITHIN GROUP (ORDER BY p.SortOrder, p.Name) AS ProductIds,
                        STRING_AGG(p.Name, N', ') WITHIN GROUP (ORDER BY p.SortOrder, p.Name) AS ProductNames
                 FROM dbo.LeadProductLinks k JOIN dbo.LeadProducts p ON p.Id = k.LeadProductId
                 WHERE k.LeadId = l.Id) lp
    CROSS APPLY (SELECT CASE WHEN l.CreatedBySalesUserId = @ActorSalesUserId OR cb.ManagerId = @ActorSalesUserId THEN 1 ELSE 0 END AS CanEdit) x
    WHERE l.IsDeleted = 0
      AND (@LeadPublicId IS NULL OR l.PublicId = @LeadPublicId)
      AND (@StatusId IS NULL OR l.StatusId = @StatusId)
      AND (@ProductId IS NULL OR EXISTS (SELECT 1 FROM dbo.LeadProductLinks k WHERE k.LeadId = l.Id AND k.LeadProductId = @ProductId))
      AND (@assignedId IS NULL OR l.AssignedSalesUserId = @assignedId)
      AND (@generatedById IS NULL OR l.GeneratedBySalesUserId = @generatedById)
      AND (@agingFrom IS NULL OR l.LeadDate >= @agingFrom)
      AND (@agingTo IS NULL OR l.LeadDate <= @agingTo)
      AND (@From IS NULL OR l.LeadDate >= @From)
      AND (@To IS NULL OR l.LeadDate <= @To)
      AND (ISNULL(@WithoutOrder, 0) = 0 OR l.SaleId IS NULL)
      AND (@Search IS NULL OR l.LeadNumber LIKE @Search ESCAPE '\' OR cu.Name LIKE @Search ESCAPE '\'
           OR l.ClientName LIKE @Search ESCAPE '\' OR l.SecondaryClientName LIKE @Search ESCAPE '\'
           OR CONCAT(gb.FirstName, N' ', gb.LastName) LIKE @Search ESCAPE '\'
           OR CONCAT(asg.FirstName, N' ', asg.LastName) LIKE @Search ESCAPE '\')
    ORDER BY
        CASE WHEN @SortBy = 'leadNumber' AND @desc = 0 THEN l.Id END ASC,
        CASE WHEN @SortBy = 'leadNumber' AND @desc = 1 THEN l.Id END DESC,
        CASE WHEN @SortBy = 'leadDate'   AND @desc = 0 THEN l.LeadDate END ASC,
        CASE WHEN @SortBy = 'leadDate'   AND @desc = 1 THEN l.LeadDate END DESC,
        CASE WHEN @SortBy = 'aging'      AND @desc = 0 THEN l.LeadDate END DESC,
        CASE WHEN @SortBy = 'aging'      AND @desc = 1 THEN l.LeadDate END ASC,
        CASE WHEN @SortBy = 'company'    AND @desc = 0 THEN cu.Name END ASC,
        CASE WHEN @SortBy = 'company'    AND @desc = 1 THEN cu.Name END DESC,
        CASE WHEN @SortBy = 'revenue'    AND @desc = 0 THEN l.MonthlyExpectedRevenue END ASC,
        CASE WHEN @SortBy = 'revenue'    AND @desc = 1 THEN l.MonthlyExpectedRevenue END DESC,
        l.Id DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
    OPTION (RECOMPILE);
END
GO

-- ---- StoredProcedures/usp_LeadComment_Add.sql ----
-- User Panel > lead details page > Comments: any active sales user can comment on a lead that is not deleted (every
-- sales user sees every lead). The comment is also listed in "View All Updates" (dbo.LeadUpdates, Kind 'Comment').
-- Raises 50404 (lead not found) or 50400. Returns the new comment's Id.
CREATE OR ALTER PROCEDURE dbo.usp_LeadComment_Add
    @LeadPublicId      UNIQUEIDENTIFIER,
    @ActorSalesUserId  BIGINT,
    @Comment           NVARCHAR(2000)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.SalesUsers WHERE Id = @ActorSalesUserId AND IsDeleted = 0 AND Status = 'Active')
        THROW 50400, 'Your account is not active', 1;
    DECLARE @leadId BIGINT = (SELECT Id FROM dbo.Leads WHERE PublicId = @LeadPublicId AND IsDeleted = 0);
    IF @leadId IS NULL
        THROW 50404, 'Lead not found', 1;
    SET @Comment = NULLIF(LTRIM(RTRIM(@Comment)), N'');
    IF @Comment IS NULL
        THROW 50400, 'Write a comment', 1;

    BEGIN TRAN;
    INSERT dbo.LeadComments (LeadId, Comment, SalesUserId) VALUES (@leadId, @Comment, @ActorSalesUserId);
    DECLARE @id BIGINT = SCOPE_IDENTITY();
    INSERT dbo.LeadUpdates (LeadId, Kind, NewValue, SalesUserId) VALUES (@leadId, 'Comment', @Comment, @ActorSalesUserId);
    UPDATE dbo.Leads SET UpdatedBySalesUserId = @ActorSalesUserId, UpdatedAtUtc = SYSUTCDATETIME() WHERE Id = @leadId;
    COMMIT;

    SELECT @id;
END
GO

-- ---- StoredProcedures/usp_LeadComment_GetPaged.sql ----
-- User Panel > lead details page > Comments: one page of a lead's comments, newest first.
-- Raises 50404 when the lead is not found (or deleted).
CREATE OR ALTER PROCEDURE dbo.usp_LeadComment_GetPaged
    @LeadPublicId  UNIQUEIDENTIFIER,
    @Offset        INT = 0,
    @PageSize      INT = 10,
    @TotalCount    INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @leadId BIGINT = (SELECT Id FROM dbo.Leads WHERE PublicId = @LeadPublicId AND IsDeleted = 0);
    IF @leadId IS NULL
        THROW 50404, 'Lead not found', 1;

    SELECT @TotalCount = COUNT(*) FROM dbo.LeadComments WHERE LeadId = @leadId;

    SELECT c.Id, c.Comment, c.CreatedAtUtc, su.PublicId AS ByPublicId, CONCAT(su.FirstName, N' ', su.LastName) AS ByName
    FROM dbo.LeadComments c
    JOIN dbo.SalesUsers su ON su.Id = c.SalesUserId
    WHERE c.LeadId = @leadId
    ORDER BY c.Id DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

-- ---- StoredProcedures/usp_LeadUpdate_GetPaged.sql ----
-- User Panel > lead details page > "View All Updates": one page of a lead's history, newest first, one row per change
-- (Kind Created / Changed / Comment / Order; Field, OldValue and NewValue as people see them).
-- Raises 50404 when the lead is not found (or deleted).
CREATE OR ALTER PROCEDURE dbo.usp_LeadUpdate_GetPaged
    @LeadPublicId  UNIQUEIDENTIFIER,
    @Offset        INT = 0,
    @PageSize      INT = 20,
    @TotalCount    INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @leadId BIGINT = (SELECT Id FROM dbo.Leads WHERE PublicId = @LeadPublicId AND IsDeleted = 0);
    IF @leadId IS NULL
        THROW 50404, 'Lead not found', 1;

    SELECT @TotalCount = COUNT(*) FROM dbo.LeadUpdates WHERE LeadId = @leadId;

    SELECT u.Id, u.Kind, u.Field, u.OldValue, u.NewValue, u.CreatedAtUtc,
           su.PublicId AS ByPublicId, CONCAT(su.FirstName, N' ', su.LastName) AS ByName
    FROM dbo.LeadUpdates u
    JOIN dbo.SalesUsers su ON su.Id = u.SalesUserId
    WHERE u.LeadId = @leadId
    ORDER BY u.Id DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

PRINT 'Release 2026-12-03 (2) (lead form, lead details page: products, comments, updates) applied.';
GO
