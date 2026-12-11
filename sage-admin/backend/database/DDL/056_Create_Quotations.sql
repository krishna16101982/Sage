-- 056: Lead statuses Demo, POC and Proposal, and quotations.
-- A quotation is an order form made from a Proposal lead (Lead Records > Generate Quote). It is a dbo.Sales row with
--   QuoteStatus Pending, numbered QT-yyyy-nnnnnn (SaleNumber = QuoteNumber), and is not an order yet: Order forms,
--   totals, reports and the Admin Panel leave it out. The seller or their manager sets Approved or Rejected:
--   Approved gives it an order number (SaleNumber S-...), it joins Order forms and its lead becomes Won;
--   Rejected keeps it as a record only. NULL QuoteStatus = an order saved directly (no quotation step).
-- dbo.QuotationUpdates: the quotation's log (generated, approved / rejected, by whom and when) and its comments.

-- Lead statuses in screen order: Open, Warm, Demo, POC, Proposal, Won, Lost, Hold, Disqualified.
MERGE dbo.LeadStatuses AS t
USING (VALUES (7, 'DEMO', N'Demo'), (8, 'POC', N'POC'), (9, 'PROPOSAL', N'Proposal')) AS s (Id, Code, Name)
    ON t.Id = s.Id
WHEN NOT MATCHED THEN INSERT (Id, Code, Name, SortOrder) VALUES (s.Id, s.Code, s.Name, s.Id);
GO
UPDATE st SET SortOrder = o.SortOrder
FROM dbo.LeadStatuses st
JOIN (VALUES ('OPEN', 1), ('WARM', 2), ('DEMO', 3), ('POC', 4), ('PROPOSAL', 5), ('WON', 6), ('LOST', 7), ('HOLD', 8), ('DISQUALIFIED', 9)) AS o (Code, SortOrder)
    ON o.Code = st.Code;
GO

IF OBJECT_ID(N'dbo.QuoteNumberSequence', N'SO') IS NULL
    CREATE SEQUENCE dbo.QuoteNumberSequence AS BIGINT START WITH 1 INCREMENT BY 1;
GO

IF COL_LENGTH(N'dbo.Sales', N'QuoteStatus') IS NULL
BEGIN
    ALTER TABLE dbo.Sales ADD
        QuoteStatus                VARCHAR(20)   NULL,
        QuoteNumber                VARCHAR(20)   NULL,
        QuoteLeadId                BIGINT        NULL,
        QuoteDecidedAtUtc          DATETIME2(3)  NULL,
        QuoteDecidedBySalesUserId  BIGINT        NULL;
END
GO
IF OBJECT_ID(N'dbo.CK_Sales_QuoteStatus', N'C') IS NULL
    ALTER TABLE dbo.Sales ADD
        CONSTRAINT CK_Sales_QuoteStatus CHECK (QuoteStatus IN ('Pending', 'Approved', 'Rejected')),
        CONSTRAINT FK_Sales_QuoteLead FOREIGN KEY (QuoteLeadId) REFERENCES dbo.Leads (Id),
        CONSTRAINT FK_Sales_QuoteDecidedBy FOREIGN KEY (QuoteDecidedBySalesUserId) REFERENCES dbo.SalesUsers (Id);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Sales_QuoteNumber' AND object_id = OBJECT_ID(N'dbo.Sales'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_Sales_QuoteNumber ON dbo.Sales (QuoteNumber) WHERE QuoteNumber IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Sales_QuoteLead' AND object_id = OBJECT_ID(N'dbo.Sales'))
    CREATE NONCLUSTERED INDEX IX_Sales_QuoteLead ON dbo.Sales (QuoteLeadId, QuoteStatus) WHERE QuoteLeadId IS NOT NULL;
GO

-- Kind: Created (QT number generated), Status (OldValue -> NewValue: Approved / Rejected; Note = the order number when
-- approved), Comment (NewValue = the comment).
IF OBJECT_ID(N'dbo.QuotationUpdates', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.QuotationUpdates
    (
        Id            BIGINT IDENTITY(1,1) NOT NULL,
        SaleId        BIGINT          NOT NULL,
        Kind          VARCHAR(10)     NOT NULL,
        OldValue      NVARCHAR(50)    NULL,
        NewValue      NVARCHAR(2000)  NULL,
        Note          NVARCHAR(50)    NULL,
        SalesUserId   BIGINT          NOT NULL,
        CreatedAtUtc  DATETIME2(3)    NOT NULL CONSTRAINT DF_QuotationUpdates_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_QuotationUpdates PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_QuotationUpdates_Sale FOREIGN KEY (SaleId) REFERENCES dbo.Sales (Id),
        CONSTRAINT FK_QuotationUpdates_SalesUser FOREIGN KEY (SalesUserId) REFERENCES dbo.SalesUsers (Id),
        CONSTRAINT CK_QuotationUpdates_Kind CHECK (Kind IN ('Created', 'Status', 'Comment'))
    );
    CREATE NONCLUSTERED INDEX IX_QuotationUpdates_Sale ON dbo.QuotationUpdates (SaleId, Id DESC);
END
GO

-- The lead's "View All Updates" also shows its quotations (Kind Quote: Field = Generated / Approved / Rejected,
-- NewValue = the QT number).
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_LeadUpdates_Kind' AND definition NOT LIKE N'%Quote%')
BEGIN
    ALTER TABLE dbo.LeadUpdates DROP CONSTRAINT CK_LeadUpdates_Kind;
    ALTER TABLE dbo.LeadUpdates ADD CONSTRAINT CK_LeadUpdates_Kind CHECK (Kind IN ('Created', 'Changed', 'Comment', 'Order', 'Quote'));
END
GO
