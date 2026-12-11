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
