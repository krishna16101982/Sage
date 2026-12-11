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
