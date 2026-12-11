-- =====================================================================================================
-- Sage release 2026-12-10: lead statuses Demo / POC / Proposal, and quotations.
--   DDL 058   Tracking status changes are recorded in the quotation / order log.
--   DDL 057   Order forms saved before quotations (active) become Pending quotations (QT numbers; their leads Proposal).
--   DDL 056   LeadStatuses Demo, POC, Proposal (screen order); Sales quotation columns (QuoteStatus, QuoteNumber,
--             QuoteLeadId, decided at / by); dbo.QuoteNumberSequence; dbo.QuotationUpdates (log and comments);
--             LeadUpdates Kind 'Quote'.
--   Procs     usp_Sale_Create, usp_SaleOrder_Create (save as a quotation), usp_Quotation_SetStatus,
--             usp_QuotationComment_Add, usp_QuotationUpdate_GetPaged; quotations not approved are left out of
--             usp_Sale_GetPaged (Order forms), usp_Sale_AdminGetPaged, usp_Sale_Summary and vw_CustomerDetails, and cannot
--             be cancelled or tracked (usp_Sale_Cancel, usp_SaleCancelRequest_Create, usp_SaleOrder_SetTracking); a
--             rejected one cannot be edited (usp_SaleOrder_Update); usp_Lead_GetPaged: Generate Quote for Proposal leads;
--             a lead with a quotation waiting or an order is locked, Won is final, and a quoted lead keeps its product
--             (usp_Lead_Save, usp_Lead_GetPaged).
--             Every order form is saved as a quotation; its document is tracked (Draft / Sent to DocuSign / Signed) and
--             it is approved or rejected only once Signed (usp_SaleOrder_SetTracking, usp_Quotation_SetStatus); a signed or approved
--             one is not edited any more (usp_SaleOrder_Update). Comments on any order-form sale (usp_QuotationComment_Add,
--             usp_QuotationUpdate_GetPaged).
-- Run once on the staging database (BACK IT UP FIRST), AFTER 2026-12-10_LeadProduct_Categories.sql, then deploy both
-- APIs and both panels together. Safe to run twice: recorded in dbo.SchemaVersions.
-- =====================================================================================================
SET XACT_ABORT ON;
GO
-- ---- DDL/056_Create_Quotations.sql ----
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

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'DDL/056_Create_Quotations.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'DDL/056_Create_Quotations.sql', '7c54ae98af1a75e6cd4c9c2de0e41468a268cb316f187538f1b7fddd20204b04');
GO

-- ---- DDL/057_Convert_OrderForms_To_Quotations.sql ----
-- Quotations (DDL 056): every order form is a quotation until it is approved. Order forms saved before that (active, saved
-- with the order form, no quotation status) become Pending quotations once:
--   * a QT number (QT-yyyy-nnnnnn, dbo.QuoteNumberSequence) as SaleNumber and QuoteNumber; the old S number is noted in
--     the quotation's log. Approving it gives it a new order number (usp_Quotation_SetStatus).
--   * its tracking status is kept (a Signed one can be approved straight away).
--   * the lead it was linked to (Leads.SaleId) becomes the quotation's lead (QuoteLeadId) with no order yet, in Proposal
--     (Won when approved), with "View All Updates" lines for the status change and the quotation.
-- Left as they are: cancelled sales, and sales with a cancellation request waiting (a quotation cannot be cancelled).
-- The order form PDF is made again under the new number when it is next opened.
SET XACT_ABORT ON;
BEGIN TRAN;

DECLARE @proposal INT = (SELECT Id FROM dbo.LeadStatuses WHERE Code = 'PROPOSAL');
DECLARE @year VARCHAR(4) = CAST(YEAR(SYSUTCDATETIME()) AS VARCHAR(4));

DECLARE @convert TABLE (SaleId BIGINT PRIMARY KEY, OldNumber VARCHAR(20), N BIGINT, SalesUserId BIGINT, LeadId BIGINT NULL);
INSERT @convert (SaleId, OldNumber, N, SalesUserId, LeadId)
SELECT s.Id, s.SaleNumber, NEXT VALUE FOR dbo.QuoteNumberSequence OVER (ORDER BY s.Id), s.SalesUserId,
       (SELECT TOP (1) l.Id FROM dbo.Leads l WHERE l.SaleId = s.Id ORDER BY l.Id)
FROM dbo.Sales s
WHERE s.BillingFrequencyId IS NOT NULL AND s.QuoteStatus IS NULL AND s.Status = 'Active'
  AND NOT EXISTS (SELECT 1 FROM dbo.SaleCancelRequests r WHERE r.SaleId = s.Id AND r.Status = 'Pending');

DECLARE @numbered TABLE (SaleId BIGINT PRIMARY KEY, QuoteNumber VARCHAR(20));
INSERT @numbered (SaleId, QuoteNumber)
SELECT SaleId, CONCAT('QT-', @year, '-', CASE WHEN LEN(CAST(N AS VARCHAR(20))) < 6 THEN RIGHT('000000' + CAST(N AS VARCHAR(20)), 6) ELSE CAST(N AS VARCHAR(20)) END)
FROM @convert;

UPDATE s
SET QuoteStatus = 'Pending', QuoteNumber = n.QuoteNumber, SaleNumber = n.QuoteNumber, QuoteLeadId = c.LeadId
FROM dbo.Sales s
JOIN @convert c ON c.SaleId = s.Id
JOIN @numbered n ON n.SaleId = s.Id;

INSERT dbo.QuotationUpdates (SaleId, Kind, NewValue, Note, SalesUserId)
SELECT c.SaleId, 'Created', n.QuoteNumber, CONCAT('Was order ', c.OldNumber), c.SalesUserId
FROM @convert c JOIN @numbered n ON n.SaleId = c.SaleId;

-- The leads: no order yet, in Proposal, and their history says why.
INSERT dbo.LeadUpdates (LeadId, Kind, Field, OldValue, NewValue, SalesUserId)
SELECT c.LeadId, 'Changed', N'Lead status', o.Name, p.Name, c.SalesUserId
FROM @convert c
JOIN dbo.Leads l ON l.Id = c.LeadId
JOIN dbo.LeadStatuses o ON o.Id = l.StatusId
JOIN dbo.LeadStatuses p ON p.Id = @proposal
WHERE l.StatusId <> @proposal;

INSERT dbo.LeadUpdates (LeadId, Kind, Field, NewValue, SalesUserId)
SELECT c.LeadId, 'Quote', N'Generated', n.QuoteNumber, c.SalesUserId
FROM @convert c JOIN @numbered n ON n.SaleId = c.SaleId
WHERE c.LeadId IS NOT NULL;

UPDATE l SET SaleId = NULL, StatusId = @proposal, UpdatedAtUtc = SYSUTCDATETIME()
FROM dbo.Leads l JOIN @convert c ON c.LeadId = l.Id;

COMMIT;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'DDL/057_Convert_OrderForms_To_Quotations.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'DDL/057_Convert_OrderForms_To_Quotations.sql', '41ceaf0c12bd2dbf6b26c4c199640bd4b0d04a737c649ad9249f312256ab7d63');
GO

-- ---- DDL/058_Alter_QuotationUpdates_Tracking.sql ----
-- Quotation / order log (DDL 056): tracking status changes are recorded too (Kind 'Tracking': OldValue -> NewValue, the
-- status names), so "View all updates" shows Draft -> Sent to DocuSign -> Signed with who and when.
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_QuotationUpdates_Kind'
           AND definition NOT LIKE N'%Tracking%')
    ALTER TABLE dbo.QuotationUpdates DROP CONSTRAINT CK_QuotationUpdates_Kind;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_QuotationUpdates_Kind')
    ALTER TABLE dbo.QuotationUpdates ADD CONSTRAINT CK_QuotationUpdates_Kind CHECK (Kind IN ('Created', 'Status', 'Comment', 'Tracking'));
GO
IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'DDL/058_Alter_QuotationUpdates_Tracking.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'DDL/058_Alter_QuotationUpdates_Tracking.sql', 'f8f4c7d45ee81559e355d3bbb58bff45266b0dce476b9dc3296c4b0c89eee0e9');
GO

-- ---- Views/vw_CustomerDetails.sql ----
-- Every company with the names of its list values and people: one place for the columns the Admin and User APIs read
-- (the company list, usp_Customer_GetPaged, and one company by PublicId). Ids of list values are MasterValues.Id;
-- people are given by their PublicId, as the APIs show them.
CREATE OR ALTER VIEW dbo.vw_CustomerDetails
AS
SELECT c.Id, c.PublicId, c.IsActive, c.Name, c.ContactPerson, c.ContactDesignation, c.Email, c.Phone, c.GSTIN,
       c.Address, c.City, c.State, c.Country, c.Pincode, c.PAN, c.CIN, c.TAN,
       c.IndustryId, ind.Name AS IndustryName, c.BusinessTypeId, bt.Name AS BusinessTypeName, c.CustomerTypeId, ct.Name AS CustomerTypeName,
       c.ItContactName, c.ItContactEmail, c.ItContactPhone, c.FinanceContactName, c.FinanceContactEmail, c.FinanceContactPhone, c.MonitoringContact,
       c.CompanyForId, cf.Name AS CompanyForName, c.ClientTypeId, cl.Name AS ClientTypeName, c.DistributorId, d.Name AS DistributorName,
       kam.PublicId AS KeyAccountManagerId, CASE WHEN kam.Id IS NOT NULL THEN CONCAT(kam.FirstName, N' ', kam.LastName) END AS KeyAccountManagerName,
       am.PublicId AS AccountManagerId, CASE WHEN am.Id IS NOT NULL THEN CONCAT(am.FirstName, N' ', am.LastName) END AS AccountManagerName,
       c.I2k2CompanyId,
       c.CreatedAtUtc,
       CASE WHEN u.Id IS NOT NULL THEN CONCAT(u.FirstName, N' ', u.LastName)
            WHEN a.Id IS NOT NULL THEN CONCAT(a.FirstName, N' ', a.LastName, N' (Admin)') END AS CreatedByName,
       (SELECT COUNT(*) FROM dbo.Sales s WHERE s.CustomerId = c.Id AND s.Status = 'Active' AND (s.QuoteStatus IS NULL OR s.QuoteStatus = 'Approved')) AS SaleCount
FROM dbo.Customers c
LEFT JOIN dbo.SalesUsers u    ON u.Id = c.CreatedBySalesUserId
LEFT JOIN dbo.AdminUsers a    ON a.Id = c.CreatedByAdminUserId
LEFT JOIN dbo.MasterValues ind ON ind.Id = c.IndustryId
LEFT JOIN dbo.MasterValues bt  ON bt.Id = c.BusinessTypeId
LEFT JOIN dbo.MasterValues ct  ON ct.Id = c.CustomerTypeId
LEFT JOIN dbo.MasterValues cf  ON cf.Id = c.CompanyForId
LEFT JOIN dbo.MasterValues cl  ON cl.Id = c.ClientTypeId
LEFT JOIN dbo.MasterValues d   ON d.Id = c.DistributorId
LEFT JOIN dbo.SalesUsers kam   ON kam.Id = c.KeyAccountManagerId
LEFT JOIN dbo.SalesUsers am    ON am.Id = c.AccountManagerId;
GO

-- ---- StoredProcedures/usp_Sale_Create.sql ----
-- Records a sale for @SalesUserId. Price and cost come from the price list (dbo.ProductPlans), never from the caller:
--   ListAmount = Price x Quantity, CostAmount = Cost x Quantity.
-- The caller gives EITHER @SaleAmount OR @DiscountAmount (amounts in INR); the other is calculated.
-- Duration defaults to the plan's; RenewalDate defaults to StartDate + duration and may be overridden (must be after StartDate).
-- The discount may not exceed Settings Sales.MaxDiscountPercent; the sale number starts with Sales.SaleNumberPrefix.
-- @AsQuotation = 1 (DDL 056): numbered QT-yyyy-nnnnnn from dbo.QuoteNumberSequence instead (the order number comes on approval).
-- Raises 50404 (customer / plan not found) or 50400 (anything not allowed). Returns the new sale's PublicId.
CREATE OR ALTER PROCEDURE dbo.usp_Sale_Create
    @SalesUserId       BIGINT,
    @CustomerPublicId  UNIQUEIDENTIFIER,
    @PlanId            BIGINT,
    @Quantity          INT,
    @SaleAmount        DECIMAL(18,2)  = NULL,
    @DiscountAmount    DECIMAL(18,2)  = NULL,
    @DurationUnit      VARCHAR(10)    = NULL,
    @DurationCount     INT            = NULL,
    @StartDate         DATE,
    @RenewalDate       DATE           = NULL,
    @Notes             NVARCHAR(1000) = NULL,
    @AsQuotation       BIT            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- Seller (must be an active sales user). ManagerId is snapshotted for "team sales".
    DECLARE @managerId BIGINT, @sellerOk BIT = 0;
    SELECT @sellerOk = 1, @managerId = ManagerId
    FROM dbo.SalesUsers WHERE Id = @SalesUserId AND IsDeleted = 0 AND Status = 'Active';
    IF @sellerOk = 0
        THROW 50400, 'Your account is not active', 1;

    -- Customer
    DECLARE @customerId BIGINT, @customerActive BIT;
    SELECT @customerId = Id, @customerActive = IsActive FROM dbo.Customers WHERE PublicId = @CustomerPublicId;
    IF @customerId IS NULL
        THROW 50404, 'Customer not found', 1;
    IF @customerActive = 0
        THROW 50400, 'This customer is inactive', 1;

    -- Plan, product and category must all be active.
    DECLARE @productId BIGINT, @categoryId BIGINT, @price DECIMAL(18,2), @cost DECIMAL(18,2),
            @planUnit VARCHAR(10), @planCount INT, @available BIT;
    SELECT @productId = p.Id, @categoryId = c.Id, @price = pl.Price, @cost = pl.Cost, @planUnit = pl.DurationUnit, @planCount = pl.DurationCount,
           @available = CASE WHEN pl.IsActive = 1 AND p.IsActive = 1 AND c.IsActive = 1 THEN 1 ELSE 0 END
    FROM dbo.ProductPlans pl
    JOIN dbo.Products p ON p.Id = pl.ProductId
    JOIN dbo.ProductCategories c ON c.Id = p.CategoryId
    WHERE pl.Id = @PlanId;
    IF @productId IS NULL
        THROW 50404, 'Plan not found', 1;
    IF @available = 0
        THROW 50400, 'This plan is not available for sale', 1;

    IF @Quantity IS NULL OR @Quantity < 1 OR @Quantity > 100000
        THROW 50400, 'Quantity must be between 1 and 100000', 1;

    -- Amounts: exactly one of sale price / discount.
    IF (@SaleAmount IS NULL AND @DiscountAmount IS NULL) OR (@SaleAmount IS NOT NULL AND @DiscountAmount IS NOT NULL)
        THROW 50400, 'Enter either the sale price or the discount', 1;

    DECLARE @list DECIMAL(18,2) = @price * @Quantity;
    DECLARE @costAmount DECIMAL(18,2) = @cost * @Quantity;
    DECLARE @sale DECIMAL(18,2);

    IF @DiscountAmount IS NOT NULL
    BEGIN
        IF @DiscountAmount < 0
            THROW 50400, 'Discount cannot be negative', 1;
        IF @DiscountAmount > @list
            THROW 50400, 'Discount cannot be more than the list amount', 1;
        SET @sale = @list - @DiscountAmount;
    END
    ELSE
    BEGIN
        IF @SaleAmount < 0
            THROW 50400, 'Sale price cannot be negative', 1;
        IF @SaleAmount > @list
            THROW 50400, 'Sale price cannot be more than the list amount', 1;
        SET @sale = @SaleAmount;
    END

    -- Company limit on the discount (Admin Panel > Settings > Maximum discount). 100 or missing = no limit.
    DECLARE @maxDiscount DECIMAL(9,2) = ISNULL(TRY_CAST((SELECT SettingValue FROM dbo.Settings WHERE SettingKey = 'Sales.MaxDiscountPercent') AS DECIMAL(9,2)), 100);
    IF @list > 0 AND @maxDiscount < 100 AND (@list - @sale) * 100 > @maxDiscount * @list
    BEGIN
        DECLARE @limitMessage NVARCHAR(200) = CONCAT(N'The discount cannot be more than ', FORMAT(@maxDiscount, '0.##'), N' percent of the list amount (company limit)');
        THROW 50400, @limitMessage, 1;
    END

    -- Duration and renewal date.
    DECLARE @unit VARCHAR(10) = ISNULL(@DurationUnit, @planUnit);
    DECLARE @count INT = ISNULL(@DurationCount, @planCount);
    IF @unit NOT IN ('Month', 'Quarter', 'Year')
        THROW 50400, 'Duration unit must be Month, Quarter or Year', 1;
    IF @count < 1 OR @count > 120
        THROW 50400, 'Duration must be between 1 and 120', 1;
    IF @StartDate IS NULL
        THROW 50400, 'Start date is required', 1;

    DECLARE @renewal DATE = ISNULL(@RenewalDate,
        CASE @unit WHEN 'Month' THEN DATEADD(MONTH, @count, @StartDate)
                   WHEN 'Quarter' THEN DATEADD(MONTH, 3 * @count, @StartDate)
                   ELSE DATEADD(YEAR, @count, @StartDate) END);
    IF @renewal <= @StartDate
        THROW 50400, 'Renewal date must be after the start date', 1;

    DECLARE @n BIGINT, @prefix VARCHAR(5);
    IF @AsQuotation = 1
    BEGIN
        SET @n = NEXT VALUE FOR dbo.QuoteNumberSequence;
        SET @prefix = 'QT';
    END
    ELSE
    BEGIN
        SET @n = NEXT VALUE FOR dbo.SaleNumberSequence;
        -- Prefix from Admin Panel > Settings (1-5 capital letters); 'S' when missing or invalid.
        SET @prefix = (SELECT CAST(SettingValue AS VARCHAR(5)) FROM dbo.Settings WHERE SettingKey = 'Sales.SaleNumberPrefix');
        IF @prefix IS NULL OR @prefix = '' OR @prefix LIKE '%[^A-Z]%' COLLATE Latin1_General_CS_AS OR @prefix = 'QT' SET @prefix = 'S';
    END
    DECLARE @digits VARCHAR(20) = CAST(@n AS VARCHAR(20));
    DECLARE @saleNumber VARCHAR(20) = CONCAT(@prefix, '-', YEAR(SYSUTCDATETIME()), '-', CASE WHEN LEN(@digits) < 6 THEN RIGHT('000000' + @digits, 6) ELSE @digits END);
    DECLARE @publicId UNIQUEIDENTIFIER = NEWID();

    INSERT dbo.Sales (PublicId, SaleNumber, CustomerId, CategoryId, ProductId, PlanId, SalesUserId, ManagerId, Quantity,
                      UnitPrice, UnitCost, ListAmount, SaleAmount, DiscountAmount, CostAmount,
                      DurationUnit, DurationCount, StartDate, RenewalDate, Notes)
    VALUES (@publicId, @saleNumber, @customerId, @categoryId, @productId, @PlanId, @SalesUserId, @managerId, @Quantity,
            @price, @cost, @list, @sale, @list - @sale, @costAmount,
            @unit, @count, @StartDate, @renewal, @Notes);

    SELECT @publicId;
END
GO

-- ---- StoredProcedures/usp_SaleOrder_Create.sql ----
-- User Panel "New order form": records the sale through dbo.usp_Sale_Create (same price-list rules, same Sales row) and,
-- in the same transaction, adds the order-form details (DDL 029):
--   @GstPercent 0-28 -> TaxAmount = (SaleAmount + OtcAmount) x GST.   @FreeMonths 0 to Settings Sales.MaxFreeMonths: added to the
--   renewal date at the same price (unless @RenewalDate is given).   Billing frequency / method and payment method / term:
--   (and currency) active values of the right list in dbo.MasterValues.   Contacts and bill-to address are stored as given (the API
--   checks their format).
-- Price: one plan term per unit = the seat range's price for seat-priced plans (DDL 032: every seat at the price of the
--   range the quantity falls in, financial year of the order date) or the plan's own price; times the number of plan
--   terms paid for (24 paid months of a 1-year plan = x2). The sale/discount and the company discount limit are checked
--   against that list amount. UnitPrice / UnitCost are stored for the whole paid term.
-- Sale Price / OTC (DDL 049): @SalePrice replaces the price list's unit price (kept in PriceListUnitPrice) and the
--   discount applies to it; the amount after the discount is never 0. @OtcAmount is added before GST.
-- Quotation (DDL 056): @AsQuotation = 1 (the User Panel's order form always) saves it with QuoteStatus Pending and a QT
--   number, logged in dbo.QuotationUpdates; it becomes an order when approved (usp_Quotation_SetStatus).
--   @QuoteLeadPublicId = its lead (Generate Quote, or the lead picked on the form): no order and no quotation waiting
--   (50400); a lead in another status moves to Proposal. @AsQuotation = 0 with no lead: an order at once (kept for tests
--   and internal use).
-- Raises 50404 / 50400 like usp_Sale_Create. Returns the new sale's PublicId.
CREATE OR ALTER PROCEDURE dbo.usp_SaleOrder_Create
    @SalesUserId                BIGINT,
    @CustomerPublicId           UNIQUEIDENTIFIER,
    @PlanId                     BIGINT,
    @Quantity                   INT,
    @SaleAmount                 DECIMAL(18,2)  = NULL,
    @DiscountAmount             DECIMAL(18,2)  = NULL,
    @DurationUnit               VARCHAR(10)    = NULL,
    @DurationCount              INT            = NULL,
    @StartDate                  DATE,
    @RenewalDate                DATE           = NULL,
    @Notes                      NVARCHAR(1000) = NULL,
    @GstPercent                 DECIMAL(5,2),
    @FreeMonths                 INT            = 0,
    @BillingFrequencyId         INT,
    @BillingMethodId            INT,
    @PaymentMethodId            INT,
    @PaymentTermId              INT,
    @CurrencyId                 INT,
    @PrimaryContactName         NVARCHAR(150),
    @PrimaryContactDesignation  NVARCHAR(100)  = NULL,
    @PrimaryContactEmail        NVARCHAR(256)  = NULL,
    @PrimaryContactPhone        NVARCHAR(20)   = NULL,
    @BillingContactName         NVARCHAR(150)  = NULL,
    @BillingContactDesignation  NVARCHAR(100)  = NULL,
    @BillingContactEmail        NVARCHAR(256)  = NULL,
    @BillingContactPhone        NVARCHAR(20)   = NULL,
    @BillToAddress              NVARCHAR(500)  = NULL,
    @OrderWording               NVARCHAR(MAX)  = NULL,  -- JSON: the order form's wording sections (DDL 031)
    @IncludedItemQuantity       INT            = NULL,  -- quantity of the plan's included item, e.g. Team Link Extend seats (DDL 034)
    @TrackingStatusId           INT            = 1,     -- Draft / Sent to DocuSign / Signed (DDL 036); a new order is never Cancelled
    @ModuleId                   BIGINT         = NULL,  -- Module / Solutions of the plan's product (DDL 037)
    @EnteredUnitPrice           DECIMAL(18,2)  = NULL,  -- price of one plan term per unit, only for open-price plans (price 0)
    @SalePrice                  DECIMAL(18,2)  = NULL,  -- Sale Price of one plan term per unit (DDL 049); NULL = the price list's
    @OtcAmount                  DECIMAL(18,2)  = 0,     -- One Time Charge for the order, before GST (DDL 049)
    @QuoteLeadPublicId          UNIQUEIDENTIFIER = NULL, -- the quotation's lead (DDL 056)
    @AsQuotation                BIT            = 0      -- save as a quotation (DDL 056)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- Order-form details are checked first, so nothing is saved when one is wrong.
    IF @GstPercent IS NULL OR @GstPercent < 0 OR @GstPercent > 28
        THROW 50400, 'GST must be between 0 and 28 percent', 1;

    DECLARE @free INT = ISNULL(@FreeMonths, 0);
    DECLARE @maxFree INT = ISNULL(TRY_CAST((SELECT SettingValue FROM dbo.Settings WHERE SettingKey = 'Sales.MaxFreeMonths') AS INT), 12);
    IF @free < 0 OR @free > @maxFree
    BEGIN
        DECLARE @freeMessage NVARCHAR(200) = CONCAT(N'Free months must be between 0 and ', @maxFree, N' (company setting)');
        THROW 50400, @freeMessage, 1;
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.MasterValues WHERE Id = @BillingFrequencyId AND MasterType = 'BillingFrequency' AND IsActive = 1)
        THROW 50400, 'Choose a billing frequency from the list', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.MasterValues WHERE Id = @BillingMethodId AND MasterType = 'BillingMethod' AND IsActive = 1)
        THROW 50400, 'Choose a billing method from the list', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.MasterValues WHERE Id = @PaymentMethodId AND MasterType = 'PaymentMethod' AND IsActive = 1)
        THROW 50400, 'Choose a payment method from the list', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.MasterValues WHERE Id = @PaymentTermId AND MasterType = 'PaymentTerm' AND IsActive = 1)
        THROW 50400, 'Choose a payment term from the list', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.MasterValues WHERE Id = @CurrencyId AND MasterType = 'Currency' AND IsActive = 1)
        THROW 50400, 'Choose a currency from the list', 1;
    IF @OrderWording IS NOT NULL AND ISJSON(@OrderWording) = 0
        THROW 50400, 'The order wording is not valid', 1;
    IF @IncludedItemQuantity IS NOT NULL AND (@IncludedItemQuantity < 1 OR @IncludedItemQuantity > 10000000)
        THROW 50400, 'The Team Link Extend seat quantity must be between 1 and 10000000', 1;
    IF NULLIF(LTRIM(RTRIM(@PrimaryContactName)), N'') IS NULL
        THROW 50400, 'Enter the primary contact''s name', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.OrderTrackingStatuses WHERE Id = ISNULL(@TrackingStatusId, 1) AND Code <> 'CANCELLED')
        THROW 50400, 'Choose Draft, Sent to DocuSign or Signed for a new order', 1;

    -- Price of one plan term (per unit): the seat range's for seat-priced plans (financial year of the order date, India
    -- time; FY27 = Apr 2026 - Mar 2027), otherwise the plan's own. The paid term may be several plan terms: 24 paid months
    -- of a 1-year plan = 2 terms, so the unit price and cost are multiplied by paid months / plan months.
    DECLARE @planPrice DECIMAL(18,2), @planCost DECIMAL(18,2), @planUnit VARCHAR(10), @planCount INT;
    SELECT @planPrice = Price, @planCost = Cost, @planUnit = DurationUnit, @planCount = DurationCount FROM dbo.ProductPlans WHERE Id = @PlanId;
    IF @planPrice IS NULL
        THROW 50404, 'Plan not found', 1;

    -- Module (DDL 037): one of the product's active modules, required when the product has any.
    DECLARE @planProductId BIGINT = (SELECT ProductId FROM dbo.ProductPlans WHERE Id = @PlanId);
    IF @ModuleId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.ProductModules WHERE Id = @ModuleId AND ProductId = @planProductId AND IsActive = 1)
        THROW 50400, 'Choose a module of this product from the list', 1;
    IF @ModuleId IS NULL AND EXISTS (SELECT 1 FROM dbo.ProductModules WHERE ProductId = @planProductId AND IsActive = 1)
        THROW 50400, 'Choose the module', 1;
    IF @Quantity IS NULL OR @Quantity < 1 OR @Quantity > 100000
        THROW 50400, 'Quantity must be between 1 and 100000', 1;

    DECLARE @paidMonths INT = CASE ISNULL(@DurationUnit, @planUnit) WHEN 'Year' THEN 12 WHEN 'Quarter' THEN 3 ELSE 1 END * ISNULL(@DurationCount, @planCount);
    DECLARE @planMonths INT = CASE @planUnit WHEN 'Year' THEN 12 WHEN 'Quarter' THEN 3 ELSE 1 END * @planCount;
    -- (A wrong duration is refused by usp_Sale_Create below.)
    DECLARE @terms DECIMAL(18,6) = CASE WHEN @paidMonths >= 1 AND @planMonths >= 1 THEN CAST(@paidMonths AS DECIMAL(18,6)) / @planMonths ELSE 1 END;

    DECLARE @today DATE = CAST(SWITCHOFFSET(SYSDATETIMEOFFSET(), '+05:30') AS DATE);
    DECLARE @fiscalYear INT = CASE WHEN MONTH(@today) >= 4 THEN YEAR(@today) + 1 ELSE YEAR(@today) END;
    -- The plan's price type (DDL 040): Fixed, SeatRanges, Open (entered on the order form) or BasePlusExtra.
    DECLARE @priceType VARCHAR(20) = (SELECT PriceType FROM dbo.ProductPlans WHERE Id = @PlanId);
    DECLARE @seatPriced BIT = CASE WHEN @priceType = 'SeatRanges' THEN 1 ELSE 0 END;
    DECLARE @unitPrice DECIMAL(18,2) = @planPrice, @unitCost DECIMAL(18,2) = @planCost, @seatRange NVARCHAR(30),
            @list DECIMAL(18,2), @costAmount DECIMAL(18,2), @sale DECIMAL(18,2);

    IF @seatPriced = 1
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.ProductPlanSeatPrices WHERE PlanId = @PlanId AND FiscalYear = @fiscalYear)
        BEGIN
            DECLARE @yearMessage NVARCHAR(200) = CONCAT(N'This plan has no seat prices for FY', RIGHT(CAST(@fiscalYear AS VARCHAR(4)), 2), N' - ask the admin to add them');
            THROW 50400, @yearMessage, 1;
        END
        SET @unitPrice = NULL;
        SELECT TOP 1 @unitPrice = sp.Price, @unitCost = ISNULL(sp.Cost, @planCost),
               @seatRange = CASE WHEN sp.MaxSeats IS NULL THEN CONCAT(sp.MinSeats, '+') ELSE CONCAT(sp.MinSeats, '-', sp.MaxSeats) END
        FROM dbo.ProductPlanSeatPrices sp
        WHERE sp.PlanId = @PlanId AND sp.FiscalYear = @fiscalYear
          AND sp.MinSeats <= @Quantity AND (sp.MaxSeats IS NULL OR sp.MaxSeats >= @Quantity)
        ORDER BY sp.MinSeats DESC;
        IF @unitPrice IS NULL
            THROW 50400, 'No seat price covers this number of seats', 1;
    END

    -- Open price: a plan priced 0 with no seat prices has no fixed price; the seller enters the price of one plan term
    -- per unit on the order form (@EnteredUnitPrice), e.g. Zoho (price from Pre-Sales) or greytHR Premium (custom price).
    IF @priceType = 'Open'
    BEGIN
        IF @EnteredUnitPrice IS NULL OR @EnteredUnitPrice <= 0 OR @EnteredUnitPrice > 100000000
            THROW 50400, 'Enter the unit price: this plan has no fixed price', 1;
        SET @unitPrice = @EnteredUnitPrice;
    END

    SET @unitPrice = ROUND(@unitPrice * @terms, 2);
    SET @unitCost = ROUND(@unitCost * @terms, 2);
    SET @list = @unitPrice * @Quantity;
    SET @costAmount = @unitCost * @Quantity;

    -- Base + extra (DDL 038), plans without seat prices: one plan term = Price for the first IncludedUnits units +
    -- ExtraUnitPrice for each unit above. The list amount is exact; UnitPrice is the average per unit (rounded).
    DECLARE @includedUnits INT, @extraPrice DECIMAL(18,2), @extraCost DECIMAL(18,2), @priceNote NVARCHAR(300);
    DECLARE @unitName NVARCHAR(30);
    SELECT @includedUnits = pl.IncludedUnits, @extraPrice = pl.ExtraUnitPrice, @extraCost = ISNULL(pl.ExtraUnitCost, 0),
           @unitName = LOWER(ISNULL(NULLIF(p.UnitName, N''), N'Seat'))
    FROM dbo.ProductPlans pl JOIN dbo.Products p ON p.Id = pl.ProductId WHERE pl.Id = @PlanId;
    IF @priceType = 'BasePlusExtra' AND @includedUnits IS NOT NULL
    BEGIN
        DECLARE @extraUnits INT = CASE WHEN @Quantity > @includedUnits THEN @Quantity - @includedUnits ELSE 0 END;
        SET @list = ROUND((@planPrice + @extraUnits * @extraPrice) * @terms, 2);
        SET @costAmount = ROUND((@planCost + @extraUnits * @extraCost) * @terms, 2);
        SET @unitPrice = ROUND(@list / @Quantity, 2);
        SET @unitCost = ROUND(@costAmount / @Quantity, 2);
        SET @priceNote = CONCAT(N'Rs. ', FORMAT(@planPrice, 'N0', 'en-IN'), N' for the first ', @includedUnits,
                                N' + Rs. ', FORMAT(@extraPrice, 'N0', 'en-IN'), N' per additional ', @unitName,
                                CASE WHEN @extraUnits > 0 THEN CONCAT(N' (', @extraUnits, N' additional)') ELSE N'' END,
                                CASE WHEN @planCount = 1 THEN CONCAT(N', per ', LOWER(@planUnit)) ELSE CONCAT(N', per ', @planCount, N' ', LOWER(@planUnit), N's') END,
                                CASE WHEN @terms <> 1 THEN CONCAT(N' x ', FORMAT(@terms, '0.##')) ELSE N'' END);
    END

    -- Sale Price (DDL 049): the price list's unit price above is kept, to show; the seller may change the price of one
    -- plan term per unit on the order form (@SalePrice, never 0) and every amount follows it: list = sale price x quantity
    -- (a base + extra plan's exact list and note are replaced). NULL = the price list's.
    DECLARE @priceListUnitPrice DECIMAL(18,2) = @unitPrice;
    IF @SalePrice IS NOT NULL
    BEGIN
        IF @SalePrice <= 0 OR @SalePrice > 100000000
            THROW 50400, 'The sale price must be more than 0', 1;
        SET @unitPrice = ROUND(@SalePrice * @terms, 2);
        SET @list = @unitPrice * @Quantity;
        SET @priceNote = NULL;
    END
    -- One Time Charge (DDL 049): one amount for the order, taxed with it.
    DECLARE @otc DECIMAL(18,2) = ISNULL(@OtcAmount, 0);
    IF @otc < 0 OR @otc > 100000000
        THROW 50400, 'The one time charge must be between 0 and 100000000', 1;

    -- The same amount rules as usp_Sale_Create, against this list amount.
    IF (@SaleAmount IS NULL AND @DiscountAmount IS NULL) OR (@SaleAmount IS NOT NULL AND @DiscountAmount IS NOT NULL)
        THROW 50400, 'Enter either the sale price or the discount', 1;
    IF @DiscountAmount < 0
        THROW 50400, 'Discount cannot be negative', 1;
    IF @DiscountAmount > @list
        THROW 50400, 'Discount cannot be more than the list amount', 1;
    IF @SaleAmount < 0
        THROW 50400, 'Sale price cannot be negative', 1;
    IF @SaleAmount > @list
        THROW 50400, 'Sale price cannot be more than the list amount', 1;
    SET @sale = ISNULL(@SaleAmount, @list - @DiscountAmount);
    IF @sale <= 0
        THROW 50400, 'The amount after the discount must be more than 0', 1;

    DECLARE @maxDiscount DECIMAL(9,2) = ISNULL(TRY_CAST((SELECT SettingValue FROM dbo.Settings WHERE SettingKey = 'Sales.MaxDiscountPercent') AS DECIMAL(9,2)), 100);
    IF @list > 0 AND @maxDiscount < 100 AND (@list - @sale) * 100 > @maxDiscount * @list
    BEGIN
        DECLARE @limitMessage NVARCHAR(200) = CONCAT(N'The discount cannot be more than ', FORMAT(@maxDiscount, '0.##'), N' percent of the list amount (company limit)');
        THROW 50400, @limitMessage, 1;
    END

    -- A quotation's lead: no order and no quotation waiting.
    DECLARE @quoteLeadId BIGINT = NULL, @leadStatusId INT = NULL;
    IF @QuoteLeadPublicId IS NOT NULL
    BEGIN
        DECLARE @leadStatus VARCHAR(20), @leadSaleId BIGINT;
        SELECT @quoteLeadId = l.Id, @leadStatus = st.Code, @leadSaleId = l.SaleId, @leadStatusId = l.StatusId
        FROM dbo.Leads l JOIN dbo.LeadStatuses st ON st.Id = l.StatusId
        WHERE l.PublicId = @QuoteLeadPublicId AND l.IsDeleted = 0;
        IF @quoteLeadId IS NULL
            THROW 50404, 'Lead not found', 1;
        IF @leadSaleId IS NOT NULL
            THROW 50400, 'An order was already made from this lead', 1;
        IF EXISTS (SELECT 1 FROM dbo.Sales WHERE QuoteLeadId = @quoteLeadId AND QuoteStatus = 'Pending')
            THROW 50400, 'This lead already has a quotation waiting for approval', 1;
    END
    DECLARE @saveAsQuote BIT = CASE WHEN @quoteLeadId IS NOT NULL OR @AsQuotation = 1 THEN 1 ELSE 0 END;

    BEGIN TRAN;

    -- The sale itself: seller, customer, plan, duration, sale number, exactly as the "New sale" page. It is created at the
    -- plan's plain price with no discount and gets this order's amounts right after.
    DECLARE @created TABLE (PublicId UNIQUEIDENTIFIER);
    INSERT @created
    EXEC dbo.usp_Sale_Create
        @SalesUserId = @SalesUserId, @CustomerPublicId = @CustomerPublicId, @PlanId = @PlanId, @Quantity = @Quantity,
        @SaleAmount = NULL, @DiscountAmount = 0, @DurationUnit = @DurationUnit, @DurationCount = @DurationCount,
        @StartDate = @StartDate, @RenewalDate = @RenewalDate, @Notes = @Notes, @AsQuotation = @saveAsQuote;
    DECLARE @publicId UNIQUEIDENTIFIER = (SELECT TOP 1 PublicId FROM @created);

    UPDATE dbo.Sales
    SET UnitPrice = @unitPrice, PriceListUnitPrice = @priceListUnitPrice, OtcAmount = @otc,
        UnitCost = @unitCost, ListAmount = @list, SaleAmount = @sale,
        DiscountAmount = @list - @sale, CostAmount = @costAmount,
        PriceFiscalYear = CASE WHEN @seatPriced = 1 THEN @fiscalYear END, PriceSeatRange = @seatRange,
        PriceNote = @priceNote   -- in this statement: the amount checks allow base + extra amounts only with a note (DDL 039)
    WHERE PublicId = @publicId;

    UPDATE dbo.Sales
    SET GstPercent = @GstPercent,
        TaxAmount = ROUND((SaleAmount + OtcAmount) * @GstPercent / 100, 2),   -- GST on the sale and the OTC (DDL 049)
        FreeMonths = @free,
        RenewalDate = CASE WHEN @RenewalDate IS NULL THEN DATEADD(MONTH, @free, RenewalDate) ELSE RenewalDate END,
        BillingFrequencyId = @BillingFrequencyId, BillingMethodId = @BillingMethodId,
        PaymentMethodId = @PaymentMethodId, PaymentTermId = @PaymentTermId, CurrencyId = @CurrencyId,
        PrimaryContactName = @PrimaryContactName, PrimaryContactDesignation = @PrimaryContactDesignation,
        PrimaryContactEmail = @PrimaryContactEmail, PrimaryContactPhone = @PrimaryContactPhone,
        BillingContactName = @BillingContactName, BillingContactDesignation = @BillingContactDesignation,
        BillingContactEmail = @BillingContactEmail, BillingContactPhone = @BillingContactPhone,
        BillToAddress = @BillToAddress,
        OrderWording = @OrderWording,
        IncludedItemQuantity = @IncludedItemQuantity,
        TrackingStatusId = ISNULL(@TrackingStatusId, 1),
        ModuleId = @ModuleId
    WHERE PublicId = @publicId;

    IF @saveAsQuote = 1
    BEGIN
        UPDATE dbo.Sales SET QuoteStatus = 'Pending', QuoteNumber = SaleNumber, QuoteLeadId = @quoteLeadId WHERE PublicId = @publicId;
        INSERT dbo.QuotationUpdates (SaleId, Kind, NewValue, SalesUserId)
        SELECT Id, 'Created', QuoteNumber, @SalesUserId FROM dbo.Sales WHERE PublicId = @publicId;
        IF @quoteLeadId IS NOT NULL
        BEGIN
            INSERT dbo.LeadUpdates (LeadId, Kind, Field, NewValue, SalesUserId)
            SELECT @quoteLeadId, 'Quote', N'Generated', QuoteNumber, @SalesUserId FROM dbo.Sales WHERE PublicId = @publicId;
            -- A quotation was sent: the lead is in Proposal (shown in "View All Updates" like any status change); a Won lead
            -- stays Won (Won is final).
            DECLARE @proposal INT = (SELECT Id FROM dbo.LeadStatuses WHERE Code = 'PROPOSAL');
            IF @leadStatusId <> @proposal AND @leadStatus <> 'WON'
            BEGIN
                UPDATE dbo.Leads SET StatusId = @proposal WHERE Id = @quoteLeadId;
                INSERT dbo.LeadUpdates (LeadId, Kind, Field, OldValue, NewValue, SalesUserId)
                SELECT @quoteLeadId, 'Changed', N'Lead status', o.Name, p.Name, @SalesUserId
                FROM dbo.LeadStatuses o JOIN dbo.LeadStatuses p ON p.Id = @proposal WHERE o.Id = @leadStatusId;
            END
            UPDATE dbo.Leads SET UpdatedBySalesUserId = @SalesUserId, UpdatedAtUtc = SYSUTCDATETIME() WHERE Id = @quoteLeadId;
        END
    END

    COMMIT;

    SELECT @publicId;
END
GO

-- ---- StoredProcedures/usp_Quotation_SetStatus.sql ----
-- Quotations (DDL 056): the seller or their manager sets a waiting (Pending) quotation to Approved or Rejected, once.
--   Approved or Rejected only once its document is Signed (tracking status, DDL 036).
--   Approved: the quotation gets an order number (SaleNumber S-yyyy-nnnnnn, the QT number is kept in QuoteNumber) and is
--   an order from now on (Order forms, totals, reports). It becomes its lead's order (Leads.SaleId) and the lead is Won.
--   Rejected: kept as a record; the lead can get a new quotation.
-- Logged in dbo.QuotationUpdates (who and when) and on the lead; @Comment (optional) is added as a comment.
-- Raises 50404 (not found / not yours) or 50400. Returns the sale's PublicId.
CREATE OR ALTER PROCEDURE dbo.usp_Quotation_SetStatus
    @SalePublicId      UNIQUEIDENTIFIER,
    @Status            VARCHAR(20),
    @ActorSalesUserId  BIGINT,
    @Comment           NVARCHAR(2000) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Status NOT IN ('Approved', 'Rejected')
        THROW 50400, 'Choose Approved or Rejected', 1;

    BEGIN TRAN;

    DECLARE @saleId BIGINT, @quoteStatus VARCHAR(20), @leadId BIGINT, @quoteNumber VARCHAR(20), @saleStatus VARCHAR(20), @trackingId INT;
    SELECT @saleId = Id, @quoteStatus = QuoteStatus, @leadId = QuoteLeadId, @quoteNumber = QuoteNumber, @saleStatus = Status, @trackingId = TrackingStatusId
    FROM dbo.Sales WITH (UPDLOCK, HOLDLOCK)
    WHERE PublicId = @SalePublicId AND (SalesUserId = @ActorSalesUserId OR ManagerId = @ActorSalesUserId);
    IF @saleId IS NULL
        THROW 50404, 'Quotation not found', 1;
    IF @quoteStatus IS NULL
        THROW 50400, 'This is an order, not a quotation', 1;
    IF @quoteStatus <> 'Pending'
        THROW 50400, 'This quotation was already approved or rejected', 1;
    IF @saleStatus <> 'Active'
        THROW 50400, 'This quotation is cancelled', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.OrderTrackingStatuses WHERE Id = @trackingId AND Code = 'SIGNED')
        THROW 50400, 'Approve or reject the quotation once its document is Signed (set its tracking status to Signed first)', 1;

    DECLARE @orderNumber VARCHAR(20) = NULL;
    IF @Status = 'Approved'
    BEGIN
        -- The order number, exactly as usp_Sale_Create makes it.
        DECLARE @n BIGINT = NEXT VALUE FOR dbo.SaleNumberSequence;
        DECLARE @digits VARCHAR(20) = CAST(@n AS VARCHAR(20));
        DECLARE @prefix VARCHAR(5) = (SELECT CAST(SettingValue AS VARCHAR(5)) FROM dbo.Settings WHERE SettingKey = 'Sales.SaleNumberPrefix');
        IF @prefix IS NULL OR @prefix = '' OR @prefix LIKE '%[^A-Z]%' COLLATE Latin1_General_CS_AS OR @prefix = 'QT' SET @prefix = 'S';
        SET @orderNumber = CONCAT(@prefix, '-', YEAR(SYSUTCDATETIME()), '-', CASE WHEN LEN(@digits) < 6 THEN RIGHT('000000' + @digits, 6) ELSE @digits END);
    END

    UPDATE dbo.Sales
    SET QuoteStatus = @Status, SaleNumber = ISNULL(@orderNumber, SaleNumber),
        QuoteDecidedAtUtc = SYSUTCDATETIME(), QuoteDecidedBySalesUserId = @ActorSalesUserId
    WHERE Id = @saleId;

    INSERT dbo.QuotationUpdates (SaleId, Kind, OldValue, NewValue, Note, SalesUserId)
    VALUES (@saleId, 'Status', 'Pending', @Status, @orderNumber, @ActorSalesUserId);
    DECLARE @clean NVARCHAR(2000) = NULLIF(LTRIM(RTRIM(@Comment)), N'');
    IF @clean IS NOT NULL
        INSERT dbo.QuotationUpdates (SaleId, Kind, NewValue, SalesUserId) VALUES (@saleId, 'Comment', @clean, @ActorSalesUserId);

    IF @leadId IS NOT NULL
    BEGIN
        INSERT dbo.LeadUpdates (LeadId, Kind, Field, NewValue, SalesUserId)
        VALUES (@leadId, 'Quote', CAST(@Status AS NVARCHAR(50)), @quoteNumber, @ActorSalesUserId);

        -- Approved: the lead's order, and the lead is Won (as when an order is made from a lead; both in "View All Updates").
        IF @Status = 'Approved'
        BEGIN
            UPDATE dbo.Leads SET SaleId = @saleId, UpdatedBySalesUserId = @ActorSalesUserId, UpdatedAtUtc = SYSUTCDATETIME()
            WHERE Id = @leadId AND SaleId IS NULL AND IsDeleted = 0;
            IF @@ROWCOUNT > 0
            BEGIN
                INSERT dbo.LeadUpdates (LeadId, Kind, NewValue, SalesUserId) VALUES (@leadId, 'Order', @orderNumber, @ActorSalesUserId);
                DECLARE @won INT = (SELECT Id FROM dbo.LeadStatuses WHERE Code = 'WON');
                DECLARE @oldStatusId INT = (SELECT StatusId FROM dbo.Leads WHERE Id = @leadId);
                IF @oldStatusId <> @won
                BEGIN
                    UPDATE dbo.Leads SET StatusId = @won WHERE Id = @leadId;
                    INSERT dbo.LeadUpdates (LeadId, Kind, Field, OldValue, NewValue, SalesUserId)
                    SELECT @leadId, 'Changed', N'Lead status', o.Name, w.Name, @ActorSalesUserId
                    FROM dbo.LeadStatuses o JOIN dbo.LeadStatuses w ON w.Id = @won
                    WHERE o.Id = @oldStatusId;
                END
            END
        END
    END

    COMMIT;

    SELECT @SalePublicId;
END
GO

-- ---- StoredProcedures/usp_QuotationComment_Add.sql ----
-- Quotations (DDL 056): a comment on a quotation by its seller or their manager (any quotation status), or on an order
-- saved with the order form before quotations (the Tracking box's Comment on the order form).
-- Raises 50404 (not found / not yours) or 50400. Returns the new comment's Id.
CREATE OR ALTER PROCEDURE dbo.usp_QuotationComment_Add
    @SalePublicId      UNIQUEIDENTIFIER,
    @ActorSalesUserId  BIGINT,
    @Comment           NVARCHAR(2000)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @clean NVARCHAR(2000) = NULLIF(LTRIM(RTRIM(@Comment)), N'');
    IF @clean IS NULL
        THROW 50400, 'Comment is required', 1;

    DECLARE @saleId BIGINT = (SELECT Id FROM dbo.Sales
                              WHERE PublicId = @SalePublicId AND (QuoteStatus IS NOT NULL OR BillingFrequencyId IS NOT NULL)
                                AND (SalesUserId = @ActorSalesUserId OR ManagerId = @ActorSalesUserId));
    IF @saleId IS NULL
        THROW 50404, 'Quotation not found', 1;

    INSERT dbo.QuotationUpdates (SaleId, Kind, NewValue, SalesUserId) VALUES (@saleId, 'Comment', @clean, @ActorSalesUserId);
    SELECT CAST(SCOPE_IDENTITY() AS BIGINT);
END
GO

-- ---- StoredProcedures/usp_QuotationUpdate_GetPaged.sql ----
-- User Panel > quotation page: one page of a quotation's log, newest first (DDL 056). Kind Created (NewValue = QT number),
-- Status (OldValue -> NewValue, Note = the order number when approved) or Comment (NewValue = the comment), with who and when.
-- Tracking (OldValue -> NewValue, DDL 058). @Kind NULL = everything, 'Comment' = comments only. Only for the seller or
-- their manager (50404 for anyone else); @AsAdmin = 1 (Admin Panel > sale page, Sales.View) reads any sale's log.
-- An order saved with the order form before quotations has comments only.
CREATE OR ALTER PROCEDURE dbo.usp_QuotationUpdate_GetPaged
    @SalePublicId      UNIQUEIDENTIFIER,
    @ActorSalesUserId  BIGINT = NULL,
    @AsAdmin           BIT = 0,
    @Kind              VARCHAR(10) = NULL,
    @Offset            INT = 0,
    @PageSize          INT = 20,
    @TotalCount        INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @saleId BIGINT = (SELECT Id FROM dbo.Sales
                              WHERE PublicId = @SalePublicId AND (QuoteStatus IS NOT NULL OR BillingFrequencyId IS NOT NULL)
                                AND (@AsAdmin = 1 OR SalesUserId = @ActorSalesUserId OR ManagerId = @ActorSalesUserId));
    IF @saleId IS NULL
        THROW 50404, 'Quotation not found', 1;

    SELECT @TotalCount = COUNT(*) FROM dbo.QuotationUpdates WHERE SaleId = @saleId AND (@Kind IS NULL OR Kind = @Kind);

    SELECT u.Id, u.Kind, u.OldValue, u.NewValue, u.Note, u.CreatedAtUtc,
           su.PublicId AS ByPublicId, CONCAT(su.FirstName, N' ', su.LastName) AS ByName
    FROM dbo.QuotationUpdates u
    JOIN dbo.SalesUsers su ON su.Id = u.SalesUserId
    WHERE u.SaleId = @saleId AND (@Kind IS NULL OR u.Kind = @Kind)
    ORDER BY u.Id DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

-- ---- StoredProcedures/usp_Sale_Cancel.sql ----
-- Cancels a sale directly. Only sales managers: the seller's manager (the sale's ManagerId), or a manager for their own
-- sale. A sales person asks instead (usp_SaleCancelRequest_Create). An open cancellation request for the sale is closed
-- as Approved. Raises 50404 when the sale does not exist or is not visible to @SalesUserId, 50400 when it is already
-- cancelled or when @SalesUserId is not allowed to cancel it.
CREATE OR ALTER PROCEDURE dbo.usp_Sale_Cancel
    @SalePublicId  UNIQUEIDENTIFIER,
    @SalesUserId   BIGINT,
    @Reason        NVARCHAR(500)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRAN;

    DECLARE @id BIGINT, @status VARCHAR(20), @managerId BIGINT;
    SELECT @id = Id, @status = Status, @managerId = ManagerId
    FROM dbo.Sales WITH (UPDLOCK, HOLDLOCK)
    WHERE PublicId = @SalePublicId AND (SalesUserId = @SalesUserId OR ManagerId = @SalesUserId);

    IF @id IS NULL
        THROW 50404, 'Sale not found', 1;
    IF @status = 'Cancelled'
        THROW 50400, 'This sale is already cancelled', 1;
    IF EXISTS (SELECT 1 FROM dbo.Sales WHERE Id = @id AND QuoteStatus IN ('Pending', 'Rejected'))
        THROW 50400, 'A quotation that is not approved is not an order and cannot be cancelled', 1;

    -- Not the sale's manager: only a sales manager may cancel their own sale.
    IF (@managerId IS NULL OR @managerId <> @SalesUserId)
       AND NOT EXISTS (SELECT 1 FROM dbo.SalesUsers WHERE Id = @SalesUserId AND Role = 'SalesManager')
        THROW 50400, 'Only your manager can cancel a sale. Ask them to cancel it', 1;

    DECLARE @now DATETIME2(3) = SYSUTCDATETIME();

    UPDATE dbo.Sales
    SET Status = 'Cancelled', CancelledAtUtc = @now, CancelledBySalesUserId = @SalesUserId, CancelReason = @Reason
    WHERE Id = @id;
    DECLARE @rows INT = @@ROWCOUNT;

    UPDATE dbo.SaleCancelRequests
    SET Status = 'Approved', DecidedBySalesUserId = @SalesUserId, DecidedAtUtc = @now, DecisionNote = N'Sale cancelled by the manager'
    WHERE SaleId = @id AND Status = 'Pending';

    COMMIT;

    SELECT @rows;
END
GO

-- ---- StoredProcedures/usp_SaleCancelRequest_Create.sql ----
-- A sales person asks their manager to cancel one of their own sales. Needs SalesUsers.CanRequestCancellation (set by
-- the manager) and a manager on the sale. Raises 50404 (sale not found / not theirs), 50400 (not allowed, sale already
-- cancelled, no manager) or 50409 (a request is already waiting). Returns the request's PublicId.
CREATE OR ALTER PROCEDURE dbo.usp_SaleCancelRequest_Create
    @SalePublicId  UNIQUEIDENTIFIER,
    @SalesUserId   BIGINT,
    @Reason        NVARCHAR(500)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRAN;

    IF NOT EXISTS (SELECT 1 FROM dbo.SalesUsers WHERE Id = @SalesUserId AND CanRequestCancellation = 1 AND Role = 'SalesPerson')
        THROW 50400, 'Your manager has not allowed you to request cancellations', 1;

    DECLARE @saleId BIGINT, @status VARCHAR(20), @managerId BIGINT;
    SELECT @saleId = Id, @status = Status, @managerId = ManagerId
    FROM dbo.Sales WITH (UPDLOCK, HOLDLOCK)
    WHERE PublicId = @SalePublicId AND SalesUserId = @SalesUserId;

    IF @saleId IS NULL
        THROW 50404, 'Sale not found', 1;
    IF @status = 'Cancelled'
        THROW 50400, 'This sale is already cancelled', 1;
    IF @managerId IS NULL
        THROW 50400, 'This sale has no manager to approve a cancellation', 1;
    IF EXISTS (SELECT 1 FROM dbo.Sales WHERE Id = @saleId AND QuoteStatus IN ('Pending', 'Rejected'))
        THROW 50400, 'A quotation that is not approved is not an order and cannot be cancelled', 1;
    IF EXISTS (SELECT 1 FROM dbo.SaleCancelRequests WITH (UPDLOCK, HOLDLOCK) WHERE SaleId = @saleId AND Status = 'Pending')
        THROW 50409, 'A cancellation request for this sale is already waiting for your manager', 1;

    DECLARE @publicId UNIQUEIDENTIFIER = NEWID();
    INSERT dbo.SaleCancelRequests (PublicId, SaleId, RequestedBySalesUserId, Reason)
    VALUES (@publicId, @saleId, @SalesUserId, @Reason);

    COMMIT;

    SELECT @publicId;
END
GO

-- ---- StoredProcedures/usp_SaleOrder_SetTracking.sql ----
-- Order forms list: changes an order's tracking status (Draft, Sent to DocuSign, Signed; DDL 036) without opening it.
-- The seller or the seller's manager, for an active order saved with the order form. Cancelled is not set here: the API
-- cancels the sale (manager) or sends a cancellation request (sales person) instead. A quotation waiting for approval
-- is tracked the same way (its document is sent and signed, then approved); a rejected one is not, nor an approved one
-- (it stays Signed; only comments are added after that, or the order is cancelled).
-- Raises 50404 (not found) or 50400. Returns the sale's PublicId.
CREATE OR ALTER PROCEDURE dbo.usp_SaleOrder_SetTracking
    @SalePublicId      UNIQUEIDENTIFIER,
    @SalesUserId       BIGINT,
    @TrackingStatusId  INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @saleId BIGINT, @status VARCHAR(20), @hasOrderForm BIT;
    SELECT @saleId = Id, @status = Status, @hasOrderForm = CASE WHEN BillingFrequencyId IS NOT NULL THEN 1 ELSE 0 END
    FROM dbo.Sales
    WHERE PublicId = @SalePublicId AND (SalesUserId = @SalesUserId OR ManagerId = @SalesUserId);
    IF @saleId IS NULL
        THROW 50404, 'Sale not found', 1;
    IF @hasOrderForm = 0
        THROW 50400, 'Only orders saved with the New order form have a tracking status', 1;
    IF @status <> 'Active'
        THROW 50400, 'A cancelled order cannot change its tracking status', 1;
    IF EXISTS (SELECT 1 FROM dbo.Sales WHERE Id = @saleId AND QuoteStatus = 'Rejected')
        THROW 50400, 'A rejected quotation cannot change its tracking status', 1;
    IF EXISTS (SELECT 1 FROM dbo.Sales WHERE Id = @saleId AND QuoteStatus = 'Approved')
        THROW 50400, 'An approved quotation stays Signed: add a comment instead', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.OrderTrackingStatuses WHERE Id = @TrackingStatusId AND Code <> 'CANCELLED')
        THROW 50400, 'Choose Draft, Sent to DocuSign or Signed', 1;

    DECLARE @oldTracking INT = (SELECT TrackingStatusId FROM dbo.Sales WHERE Id = @saleId);
    UPDATE dbo.Sales SET TrackingStatusId = @TrackingStatusId WHERE Id = @saleId;
    -- "View all updates": who changed it and when (DDL 058).
    IF ISNULL(@oldTracking, 0) <> @TrackingStatusId
        INSERT dbo.QuotationUpdates (SaleId, Kind, OldValue, NewValue, SalesUserId)
        SELECT @saleId, 'Tracking', o.Name, n.Name, @SalesUserId
        FROM dbo.OrderTrackingStatuses n LEFT JOIN dbo.OrderTrackingStatuses o ON o.Id = @oldTracking
        WHERE n.Id = @TrackingStatusId;
    SELECT @SalePublicId;
END
GO

-- ---- StoredProcedures/usp_SaleOrder_Update.sql ----
-- User Panel: edits an order saved with the "New order form" (dbo.usp_SaleOrder_Create). Everything on the form can
-- change: customer, plan, seats, sale price / discount, duration, start date, free months, GST, the five list values,
-- contacts, bill-to address, wording and the included item quantity. The sale number, seller, manager and order date stay.
--   Who: the seller or the seller's manager (ManagerId saved with the sale), and their account must be active.
--   Which: active orders saved with the order form, with no cancellation request waiting.
--   Price: worked out again with the same rules as usp_SaleOrder_Create; seat prices are those of the financial year of
--   the ORDER DATE (CreatedAtUtc, India time), so an order edited after 1 April keeps its year's prices.
--   A changed customer must be active and a changed plan available for sale; the order's own customer / plan may have
--   been switched off since without blocking the edit.
--   Renewal date = start + paid duration + free months (unless @RenewalDate is given), as when the order was saved.
-- Raises 50404 (sale / customer / plan not found) or 50400 (anything not allowed). Returns the sale's PublicId.
CREATE OR ALTER PROCEDURE dbo.usp_SaleOrder_Update
    @SalePublicId               UNIQUEIDENTIFIER,
    @EditorSalesUserId          BIGINT,
    @CustomerPublicId           UNIQUEIDENTIFIER,
    @PlanId                     BIGINT,
    @Quantity                   INT,
    @SaleAmount                 DECIMAL(18,2)  = NULL,
    @DiscountAmount             DECIMAL(18,2)  = NULL,
    @DurationUnit               VARCHAR(10)    = NULL,
    @DurationCount              INT            = NULL,
    @StartDate                  DATE,
    @RenewalDate                DATE           = NULL,
    @Notes                      NVARCHAR(1000) = NULL,
    @GstPercent                 DECIMAL(5,2),
    @FreeMonths                 INT            = 0,
    @BillingFrequencyId         INT,
    @BillingMethodId            INT,
    @PaymentMethodId            INT,
    @PaymentTermId              INT,
    @CurrencyId                 INT,
    @PrimaryContactName         NVARCHAR(150),
    @PrimaryContactDesignation  NVARCHAR(100)  = NULL,
    @PrimaryContactEmail        NVARCHAR(256)  = NULL,
    @PrimaryContactPhone        NVARCHAR(20)   = NULL,
    @BillingContactName         NVARCHAR(150)  = NULL,
    @BillingContactDesignation  NVARCHAR(100)  = NULL,
    @BillingContactEmail        NVARCHAR(256)  = NULL,
    @BillingContactPhone        NVARCHAR(20)   = NULL,
    @BillToAddress              NVARCHAR(500)  = NULL,
    @OrderWording               NVARCHAR(MAX)  = NULL,
    @IncludedItemQuantity       INT            = NULL,
    @TrackingStatusId           INT            = NULL,  -- Draft / Sent to DocuSign / Signed; NULL keeps it (Cancelled is done by cancelling the sale)
    @ModuleId                   BIGINT         = NULL,  -- Module / Solutions of the plan's product (DDL 037)
    @EnteredUnitPrice           DECIMAL(18,2)  = NULL,  -- price of one plan term per unit, only for open-price plans (price 0)
    @SalePrice                  DECIMAL(18,2)  = NULL,  -- Sale Price of one plan term per unit (DDL 049); NULL = the price list's
    @OtcAmount                  DECIMAL(18,2)  = 0      -- One Time Charge for the order, before GST (DDL 049)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- The order, as the editor may see it (their own, or their team's for the manager).
    DECLARE @saleId BIGINT, @status VARCHAR(20), @hasOrderForm BIT, @createdAtUtc DATETIME2(3),
            @currentCustomerId BIGINT, @currentPlanId BIGINT, @oldTracking INT;
    SELECT @saleId = Id, @status = Status, @createdAtUtc = CreatedAtUtc, @oldTracking = TrackingStatusId,
           @hasOrderForm = CASE WHEN BillingFrequencyId IS NOT NULL THEN 1 ELSE 0 END,
           @currentCustomerId = CustomerId, @currentPlanId = PlanId
    FROM dbo.Sales
    WHERE PublicId = @SalePublicId AND (SalesUserId = @EditorSalesUserId OR ManagerId = @EditorSalesUserId);
    IF @saleId IS NULL
        THROW 50404, 'Sale not found', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.SalesUsers WHERE Id = @EditorSalesUserId AND IsDeleted = 0 AND Status = 'Active')
        THROW 50400, 'Your account is not active', 1;
    IF @hasOrderForm = 0
        THROW 50400, 'Only orders saved with the New order form can be edited', 1;
    IF @status <> 'Active'
        THROW 50400, 'A cancelled order cannot be edited', 1;
    -- A quotation (DDL 056) can be edited while it waits for approval, not once it is rejected, nor once it is approved (its
    -- signed document is the order; only its tracking status and comments change after that).
    IF EXISTS (SELECT 1 FROM dbo.Sales WHERE Id = @saleId AND QuoteStatus = 'Rejected')
        THROW 50400, 'A rejected quotation cannot be edited', 1;
    IF EXISTS (SELECT 1 FROM dbo.Sales WHERE Id = @saleId AND QuoteStatus = 'Approved')
        THROW 50400, 'An approved quotation cannot be edited: update its tracking status or add a comment instead', 1;
    -- Its document is Signed: the signed form stays as it is (set the tracking status back first to change it).
    IF EXISTS (SELECT 1 FROM dbo.Sales s JOIN dbo.OrderTrackingStatuses t ON t.Id = s.TrackingStatusId WHERE s.Id = @saleId AND t.Code = 'SIGNED')
        THROW 50400, 'A signed order form cannot be edited: set its tracking status back from Signed first', 1;
    IF EXISTS (SELECT 1 FROM dbo.SaleCancelRequests WHERE SaleId = @saleId AND Status = 'Pending')
        THROW 50400, 'This order has a cancellation request waiting for the manager; it cannot be edited until it is decided', 1;

    -- Order-form details (same checks as usp_SaleOrder_Create).
    IF @GstPercent IS NULL OR @GstPercent < 0 OR @GstPercent > 28
        THROW 50400, 'GST must be between 0 and 28 percent', 1;

    DECLARE @free INT = ISNULL(@FreeMonths, 0);
    DECLARE @maxFree INT = ISNULL(TRY_CAST((SELECT SettingValue FROM dbo.Settings WHERE SettingKey = 'Sales.MaxFreeMonths') AS INT), 12);
    IF @free < 0 OR @free > @maxFree
    BEGIN
        DECLARE @freeMessage NVARCHAR(200) = CONCAT(N'Free months must be between 0 and ', @maxFree, N' (company setting)');
        THROW 50400, @freeMessage, 1;
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.MasterValues WHERE Id = @BillingFrequencyId AND MasterType = 'BillingFrequency' AND IsActive = 1)
        THROW 50400, 'Choose a billing frequency from the list', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.MasterValues WHERE Id = @BillingMethodId AND MasterType = 'BillingMethod' AND IsActive = 1)
        THROW 50400, 'Choose a billing method from the list', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.MasterValues WHERE Id = @PaymentMethodId AND MasterType = 'PaymentMethod' AND IsActive = 1)
        THROW 50400, 'Choose a payment method from the list', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.MasterValues WHERE Id = @PaymentTermId AND MasterType = 'PaymentTerm' AND IsActive = 1)
        THROW 50400, 'Choose a payment term from the list', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.MasterValues WHERE Id = @CurrencyId AND MasterType = 'Currency' AND IsActive = 1)
        THROW 50400, 'Choose a currency from the list', 1;
    IF @OrderWording IS NOT NULL AND ISJSON(@OrderWording) = 0
        THROW 50400, 'The order wording is not valid', 1;
    IF @IncludedItemQuantity IS NOT NULL AND (@IncludedItemQuantity < 1 OR @IncludedItemQuantity > 10000000)
        THROW 50400, 'The Team Link Extend seat quantity must be between 1 and 10000000', 1;
    IF NULLIF(LTRIM(RTRIM(@PrimaryContactName)), N'') IS NULL
        THROW 50400, 'Enter the primary contact''s name', 1;
    IF @TrackingStatusId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.OrderTrackingStatuses WHERE Id = @TrackingStatusId AND Code <> 'CANCELLED')
        THROW 50400, 'Choose Draft, Sent to DocuSign or Signed (Cancelled cancels the sale)', 1;

    -- Customer: a different one must be active.
    DECLARE @customerId BIGINT, @customerActive BIT;
    SELECT @customerId = Id, @customerActive = IsActive FROM dbo.Customers WHERE PublicId = @CustomerPublicId;
    IF @customerId IS NULL
        THROW 50404, 'Company not found', 1;
    IF @customerActive = 0 AND @customerId <> @currentCustomerId
        THROW 50400, 'This company is inactive', 1;

    -- Plan: a different one must be available for sale (plan, product and category active).
    DECLARE @productId BIGINT, @categoryId BIGINT, @planPrice DECIMAL(18,2), @planCost DECIMAL(18,2),
            @planUnit VARCHAR(10), @planCount INT, @available BIT;
    SELECT @productId = p.Id, @categoryId = c.Id, @planPrice = pl.Price, @planCost = pl.Cost,
           @planUnit = pl.DurationUnit, @planCount = pl.DurationCount,
           @available = CASE WHEN pl.IsActive = 1 AND p.IsActive = 1 AND c.IsActive = 1 THEN 1 ELSE 0 END
    FROM dbo.ProductPlans pl
    JOIN dbo.Products p ON p.Id = pl.ProductId
    JOIN dbo.ProductCategories c ON c.Id = p.CategoryId
    WHERE pl.Id = @PlanId;
    IF @productId IS NULL
        THROW 50404, 'Plan not found', 1;
    IF @available = 0 AND @PlanId <> @currentPlanId
        THROW 50400, 'This plan is not available for sale', 1;

    -- Module (DDL 037): one of the product's modules (the order's own module may have been switched off since),
    -- required when the product has active modules.
    DECLARE @currentModuleId BIGINT = (SELECT ModuleId FROM dbo.Sales WHERE Id = @saleId);
    IF @ModuleId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.ProductModules WHERE Id = @ModuleId AND ProductId = @productId AND (IsActive = 1 OR Id = @currentModuleId))
        THROW 50400, 'Choose a module of this product from the list', 1;
    IF @ModuleId IS NULL AND EXISTS (SELECT 1 FROM dbo.ProductModules WHERE ProductId = @productId AND IsActive = 1)
        THROW 50400, 'Choose the module', 1;

    IF @Quantity IS NULL OR @Quantity < 1 OR @Quantity > 100000
        THROW 50400, 'Quantity must be between 1 and 100000', 1;

    -- Duration and start date.
    DECLARE @unit VARCHAR(10) = ISNULL(@DurationUnit, @planUnit);
    DECLARE @count INT = ISNULL(@DurationCount, @planCount);
    IF @unit NOT IN ('Month', 'Quarter', 'Year')
        THROW 50400, 'Duration unit must be Month, Quarter or Year', 1;
    IF @count < 1 OR @count > 120
        THROW 50400, 'Duration must be between 1 and 120', 1;
    IF @StartDate IS NULL
        THROW 50400, 'Start date is required', 1;

    -- Price, as usp_SaleOrder_Create, with the financial year of the order date (India time).
    DECLARE @paidMonths INT = CASE @unit WHEN 'Year' THEN 12 WHEN 'Quarter' THEN 3 ELSE 1 END * @count;
    DECLARE @planMonths INT = CASE @planUnit WHEN 'Year' THEN 12 WHEN 'Quarter' THEN 3 ELSE 1 END * @planCount;
    DECLARE @terms DECIMAL(18,6) = CASE WHEN @paidMonths >= 1 AND @planMonths >= 1 THEN CAST(@paidMonths AS DECIMAL(18,6)) / @planMonths ELSE 1 END;

    DECLARE @orderDate DATE = CAST(SWITCHOFFSET(CAST(@createdAtUtc AS DATETIMEOFFSET), '+05:30') AS DATE);
    DECLARE @fiscalYear INT = CASE WHEN MONTH(@orderDate) >= 4 THEN YEAR(@orderDate) + 1 ELSE YEAR(@orderDate) END;
    -- The plan's price type (DDL 040): Fixed, SeatRanges, Open (entered on the order form) or BasePlusExtra.
    DECLARE @priceType VARCHAR(20) = (SELECT PriceType FROM dbo.ProductPlans WHERE Id = @PlanId);
    DECLARE @seatPriced BIT = CASE WHEN @priceType = 'SeatRanges' THEN 1 ELSE 0 END;
    DECLARE @unitPrice DECIMAL(18,2) = @planPrice, @unitCost DECIMAL(18,2) = @planCost, @seatRange NVARCHAR(30),
            @list DECIMAL(18,2), @costAmount DECIMAL(18,2), @sale DECIMAL(18,2);

    IF @seatPriced = 1
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.ProductPlanSeatPrices WHERE PlanId = @PlanId AND FiscalYear = @fiscalYear)
        BEGIN
            DECLARE @yearMessage NVARCHAR(200) = CONCAT(N'This plan has no seat prices for FY', RIGHT(CAST(@fiscalYear AS VARCHAR(4)), 2), N' (the order''s year) - ask the admin to add them');
            THROW 50400, @yearMessage, 1;
        END
        SET @unitPrice = NULL;
        SELECT TOP 1 @unitPrice = sp.Price, @unitCost = ISNULL(sp.Cost, @planCost),
               @seatRange = CASE WHEN sp.MaxSeats IS NULL THEN CONCAT(sp.MinSeats, '+') ELSE CONCAT(sp.MinSeats, '-', sp.MaxSeats) END
        FROM dbo.ProductPlanSeatPrices sp
        WHERE sp.PlanId = @PlanId AND sp.FiscalYear = @fiscalYear
          AND sp.MinSeats <= @Quantity AND (sp.MaxSeats IS NULL OR sp.MaxSeats >= @Quantity)
        ORDER BY sp.MinSeats DESC;
        IF @unitPrice IS NULL
            THROW 50400, 'No seat price covers this number of seats', 1;
    END

    -- Open price: a plan priced 0 with no seat prices has no fixed price; the seller enters the price of one plan term
    -- per unit on the order form (@EnteredUnitPrice), e.g. Zoho (price from Pre-Sales) or greytHR Premium (custom price).
    IF @priceType = 'Open'
    BEGIN
        IF @EnteredUnitPrice IS NULL OR @EnteredUnitPrice <= 0 OR @EnteredUnitPrice > 100000000
            THROW 50400, 'Enter the unit price: this plan has no fixed price', 1;
        SET @unitPrice = @EnteredUnitPrice;
    END

    SET @unitPrice = ROUND(@unitPrice * @terms, 2);
    SET @unitCost = ROUND(@unitCost * @terms, 2);
    SET @list = @unitPrice * @Quantity;
    SET @costAmount = @unitCost * @Quantity;

    -- Base + extra (DDL 038), plans without seat prices: one plan term = Price for the first IncludedUnits units +
    -- ExtraUnitPrice for each unit above. The list amount is exact; UnitPrice is the average per unit (rounded).
    DECLARE @includedUnits INT, @extraPrice DECIMAL(18,2), @extraCost DECIMAL(18,2), @priceNote NVARCHAR(300);
    DECLARE @unitName NVARCHAR(30);
    SELECT @includedUnits = pl.IncludedUnits, @extraPrice = pl.ExtraUnitPrice, @extraCost = ISNULL(pl.ExtraUnitCost, 0),
           @unitName = LOWER(ISNULL(NULLIF(p.UnitName, N''), N'Seat'))
    FROM dbo.ProductPlans pl JOIN dbo.Products p ON p.Id = pl.ProductId WHERE pl.Id = @PlanId;
    IF @priceType = 'BasePlusExtra' AND @includedUnits IS NOT NULL
    BEGIN
        DECLARE @extraUnits INT = CASE WHEN @Quantity > @includedUnits THEN @Quantity - @includedUnits ELSE 0 END;
        SET @list = ROUND((@planPrice + @extraUnits * @extraPrice) * @terms, 2);
        SET @costAmount = ROUND((@planCost + @extraUnits * @extraCost) * @terms, 2);
        SET @unitPrice = ROUND(@list / @Quantity, 2);
        SET @unitCost = ROUND(@costAmount / @Quantity, 2);
        SET @priceNote = CONCAT(N'Rs. ', FORMAT(@planPrice, 'N0', 'en-IN'), N' for the first ', @includedUnits,
                                N' + Rs. ', FORMAT(@extraPrice, 'N0', 'en-IN'), N' per additional ', @unitName,
                                CASE WHEN @extraUnits > 0 THEN CONCAT(N' (', @extraUnits, N' additional)') ELSE N'' END,
                                CASE WHEN @planCount = 1 THEN CONCAT(N', per ', LOWER(@planUnit)) ELSE CONCAT(N', per ', @planCount, N' ', LOWER(@planUnit), N's') END,
                                CASE WHEN @terms <> 1 THEN CONCAT(N' x ', FORMAT(@terms, '0.##')) ELSE N'' END);
    END

    -- Sale Price (DDL 049): the price list's unit price above is kept, to show; the seller may change the price of one
    -- plan term per unit on the order form (@SalePrice, never 0) and every amount follows it: list = sale price x quantity
    -- (a base + extra plan's exact list and note are replaced). NULL = the price list's.
    DECLARE @priceListUnitPrice DECIMAL(18,2) = @unitPrice;
    IF @SalePrice IS NOT NULL
    BEGIN
        IF @SalePrice <= 0 OR @SalePrice > 100000000
            THROW 50400, 'The sale price must be more than 0', 1;
        SET @unitPrice = ROUND(@SalePrice * @terms, 2);
        SET @list = @unitPrice * @Quantity;
        SET @priceNote = NULL;
    END
    -- One Time Charge (DDL 049): one amount for the order, taxed with it.
    DECLARE @otc DECIMAL(18,2) = ISNULL(@OtcAmount, 0);
    IF @otc < 0 OR @otc > 100000000
        THROW 50400, 'The one time charge must be between 0 and 100000000', 1;

    IF (@SaleAmount IS NULL AND @DiscountAmount IS NULL) OR (@SaleAmount IS NOT NULL AND @DiscountAmount IS NOT NULL)
        THROW 50400, 'Enter either the sale price or the discount', 1;
    IF @DiscountAmount < 0
        THROW 50400, 'Discount cannot be negative', 1;
    IF @DiscountAmount > @list
        THROW 50400, 'Discount cannot be more than the list amount', 1;
    IF @SaleAmount < 0
        THROW 50400, 'Sale price cannot be negative', 1;
    IF @SaleAmount > @list
        THROW 50400, 'Sale price cannot be more than the list amount', 1;
    SET @sale = ISNULL(@SaleAmount, @list - @DiscountAmount);
    IF @sale <= 0
        THROW 50400, 'The amount after the discount must be more than 0', 1;

    DECLARE @maxDiscount DECIMAL(9,2) = ISNULL(TRY_CAST((SELECT SettingValue FROM dbo.Settings WHERE SettingKey = 'Sales.MaxDiscountPercent') AS DECIMAL(9,2)), 100);
    IF @list > 0 AND @maxDiscount < 100 AND (@list - @sale) * 100 > @maxDiscount * @list
    BEGIN
        DECLARE @limitMessage NVARCHAR(200) = CONCAT(N'The discount cannot be more than ', FORMAT(@maxDiscount, '0.##'), N' percent of the list amount (company limit)');
        THROW 50400, @limitMessage, 1;
    END

    -- Renewal date: start + paid duration + free months, as when the order was saved.
    DECLARE @renewal DATE = ISNULL(@RenewalDate,
        DATEADD(MONTH, @free, CASE @unit WHEN 'Month' THEN DATEADD(MONTH, @count, @StartDate)
                                         WHEN 'Quarter' THEN DATEADD(MONTH, 3 * @count, @StartDate)
                                         ELSE DATEADD(YEAR, @count, @StartDate) END));
    IF @renewal <= @StartDate
        THROW 50400, 'Renewal date must be after the start date', 1;

    UPDATE dbo.Sales
    SET CustomerId = @customerId, CategoryId = @categoryId, ProductId = @productId, PlanId = @PlanId, Quantity = @Quantity,
        UnitPrice = @unitPrice, PriceListUnitPrice = @priceListUnitPrice, OtcAmount = @otc,
        UnitCost = @unitCost, ListAmount = @list, SaleAmount = @sale,
        DiscountAmount = @list - @sale, CostAmount = @costAmount,
        PriceFiscalYear = CASE WHEN @seatPriced = 1 THEN @fiscalYear END, PriceSeatRange = @seatRange,
        DurationUnit = @unit, DurationCount = @count, StartDate = @StartDate, RenewalDate = @renewal, Notes = @Notes,
        GstPercent = @GstPercent, TaxAmount = ROUND((@sale + @otc) * @GstPercent / 100, 2), FreeMonths = @free,
        BillingFrequencyId = @BillingFrequencyId, BillingMethodId = @BillingMethodId,
        PaymentMethodId = @PaymentMethodId, PaymentTermId = @PaymentTermId, CurrencyId = @CurrencyId,
        PrimaryContactName = @PrimaryContactName, PrimaryContactDesignation = @PrimaryContactDesignation,
        PrimaryContactEmail = @PrimaryContactEmail, PrimaryContactPhone = @PrimaryContactPhone,
        BillingContactName = @BillingContactName, BillingContactDesignation = @BillingContactDesignation,
        BillingContactEmail = @BillingContactEmail, BillingContactPhone = @BillingContactPhone,
        BillToAddress = @BillToAddress,
        OrderWording = @OrderWording,
        IncludedItemQuantity = @IncludedItemQuantity,
        TrackingStatusId = ISNULL(@TrackingStatusId, TrackingStatusId),
        ModuleId = @ModuleId,
        PriceNote = @priceNote
    WHERE Id = @saleId;

    -- A tracking status changed with the form: in "View all updates" (DDL 058).
    IF @TrackingStatusId IS NOT NULL AND ISNULL(@oldTracking, 0) <> @TrackingStatusId
        INSERT dbo.QuotationUpdates (SaleId, Kind, OldValue, NewValue, SalesUserId)
        SELECT @saleId, 'Tracking', o.Name, n.Name, @EditorSalesUserId
        FROM dbo.OrderTrackingStatuses n LEFT JOIN dbo.OrderTrackingStatuses o ON o.Id = @oldTracking
        WHERE n.Id = @TrackingStatusId;

    SELECT @SalePublicId;
END
GO

-- ---- StoredProcedures/usp_Sale_GetPaged.sql ----
-- One page of sales for a sales user, plus totals.
--   @Scope 'mine': sales made by @SalesUserId.
--   @Scope 'team': sales made by the people @SalesUserId manages (the sale's ManagerId); @SellerPublicId narrows to one person.
-- @Search is a ready LIKE pattern ('\' escape) matched against sale number, company, product and the lead number the
-- order was made from; @Status is Active / Cancelled / NULL.
-- @SoldFrom / @SoldTo filter on the date the sale was recorded (UTC). @SortBy: soldAt, saleNumber, customer, product, saleAmount, renewalDate.
-- @Quotes 0 (Order forms): orders only, i.e. direct orders and approved quotations (DDL 056).
-- @Quotes 1 (Quotations): quotations only, every quotation status or @QuoteStatus (Pending / Approved / Rejected).
-- @TotalSaleAmount and @TotalMargin cover the matching ACTIVE sales (cancelled sales are not counted).
-- Column order is the same as the API's single-sale query; the last columns say whether a cancellation request is waiting
-- and whether the sale was saved with the New order form (it can then be edited).
CREATE OR ALTER PROCEDURE dbo.usp_Sale_GetPaged
    @SalesUserId      BIGINT,
    @Scope            VARCHAR(10)      = 'mine',
    @SellerPublicId   UNIQUEIDENTIFIER = NULL,
    @Search           NVARCHAR(210)    = NULL,
    @Status           VARCHAR(20)      = NULL,
    @SoldFrom         DATE             = NULL,
    @SoldTo           DATE             = NULL,
    @SortBy           VARCHAR(20)      = 'soldAt',
    @SortDirection    VARCHAR(4)       = 'DESC',
    @Offset           INT              = 0,
    @PageSize         INT              = 20,
    @Quotes           BIT              = 0,
    @QuoteStatus      VARCHAR(20)      = NULL,
    @TotalCount       INT              OUTPUT,
    @TotalSaleAmount  DECIMAL(18,2)    OUTPUT,
    @TotalMargin      DECIMAL(18,2)    OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @desc BIT = CASE WHEN @SortDirection = 'DESC' THEN 1 ELSE 0 END;
    DECLARE @team BIT = CASE WHEN @Scope = 'team' THEN 1 ELSE 0 END;
    DECLARE @sellerId BIGINT = NULL;
    IF @SellerPublicId IS NOT NULL
        SET @sellerId = ISNULL((SELECT Id FROM dbo.SalesUsers WHERE PublicId = @SellerPublicId), -1); -- unknown: empty result
    DECLARE @fromUtc DATETIME2(3) = CAST(@SoldFrom AS DATETIME2(3));
    DECLARE @toUtc DATETIME2(3) = DATEADD(DAY, 1, CAST(@SoldTo AS DATETIME2(3)));

    SELECT @TotalCount = COUNT(*),
           @TotalSaleAmount = ISNULL(SUM(CASE WHEN s.Status = 'Active' THEN s.SaleAmount END), 0),
           @TotalMargin = ISNULL(SUM(CASE WHEN s.Status = 'Active' THEN s.SaleAmount - s.CostAmount END), 0)
    FROM dbo.Sales s
    JOIN dbo.Customers cu ON cu.Id = s.CustomerId
    JOIN dbo.Products p ON p.Id = s.ProductId
    WHERE ((@team = 0 AND s.SalesUserId = @SalesUserId) OR (@team = 1 AND s.ManagerId = @SalesUserId))
      AND (@sellerId IS NULL OR s.SalesUserId = @sellerId)
      AND ((@Quotes = 0 AND (s.QuoteStatus IS NULL OR s.QuoteStatus = 'Approved'))
           OR (@Quotes = 1 AND s.QuoteStatus IS NOT NULL AND (@QuoteStatus IS NULL OR s.QuoteStatus = @QuoteStatus)))
      AND (@Status IS NULL OR s.Status = @Status)
      AND (@fromUtc IS NULL OR s.CreatedAtUtc >= @fromUtc)
      AND (@toUtc IS NULL OR s.CreatedAtUtc < @toUtc)
      AND (@Search IS NULL OR s.SaleNumber LIKE @Search ESCAPE '\' OR s.QuoteNumber LIKE @Search ESCAPE '\' OR cu.Name LIKE @Search ESCAPE '\' OR p.Name LIKE @Search ESCAPE '\'
           OR EXISTS (SELECT 1 FROM dbo.Leads l WHERE (l.SaleId = s.Id OR l.Id = s.QuoteLeadId) AND l.LeadNumber LIKE @Search ESCAPE '\'))
    OPTION (RECOMPILE);

    SELECT s.PublicId, s.SaleNumber, cu.PublicId AS CustomerPublicId, cu.Name AS CustomerName, c.Name AS CategoryName,
           p.Name AS ProductName, pl.Name AS PlanName, pm.Name AS ModuleName,
           su.PublicId AS SellerPublicId, CONCAT(su.FirstName, N' ', su.LastName) AS SellerName,
           s.Quantity, s.UnitPrice, s.UnitCost, s.ListAmount, s.SaleAmount, s.DiscountAmount, s.CostAmount,
           s.DurationUnit, s.DurationCount, s.StartDate, s.RenewalDate, s.Status, s.Notes, s.CreatedAtUtc,
           s.CancelledAtUtc, CASE WHEN cb.Id IS NULL THEN NULL ELSE CONCAT(cb.FirstName, N' ', cb.LastName) END AS CancelledByName, s.CancelReason,
           CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.SaleCancelRequests r WHERE r.SaleId = s.Id AND r.Status = 'Pending') THEN 1 ELSE 0 END AS BIT) AS HasPendingCancelRequest,
           CAST(CASE WHEN s.BillingFrequencyId IS NOT NULL THEN 1 ELSE 0 END AS BIT) AS HasOrderForm,
           -- Order forms list: tracking status (a cancelled order shows Cancelled), total with GST, free months, its lead.
           s.TrackingStatusId,
           CASE WHEN s.BillingFrequencyId IS NULL THEN NULL WHEN s.Status = 'Cancelled' THEN 'CANCELLED' ELSE ts.Code END AS TrackingCode,
           CASE WHEN s.BillingFrequencyId IS NULL THEN NULL WHEN s.Status = 'Cancelled' THEN N'Cancelled' ELSE ts.Name END AS TrackingName,
           s.FreeMonths, s.TotalAmount, ld.LeadNumber, ld.PublicId AS LeadPublicId,
           -- Quotations (DDL 056): status, QT number, who decided and when.
           s.QuoteStatus, s.QuoteNumber, s.QuoteDecidedAtUtc, CASE WHEN qd.Id IS NULL THEN NULL ELSE CONCAT(qd.FirstName, N' ', qd.LastName) END AS QuoteDecidedByName
    FROM dbo.Sales s
    LEFT JOIN dbo.OrderTrackingStatuses ts ON ts.Id = s.TrackingStatusId
    OUTER APPLY (SELECT TOP 1 l.LeadNumber, l.PublicId FROM dbo.Leads l WHERE l.SaleId = s.Id OR l.Id = s.QuoteLeadId ORDER BY CASE WHEN l.SaleId = s.Id THEN 0 ELSE 1 END) ld
    LEFT JOIN dbo.SalesUsers qd ON qd.Id = s.QuoteDecidedBySalesUserId
    JOIN dbo.Customers cu ON cu.Id = s.CustomerId
    JOIN dbo.ProductCategories c ON c.Id = s.CategoryId
    JOIN dbo.Products p ON p.Id = s.ProductId
    JOIN dbo.ProductPlans pl ON pl.Id = s.PlanId
    LEFT JOIN dbo.ProductModules pm ON pm.Id = s.ModuleId
    JOIN dbo.SalesUsers su ON su.Id = s.SalesUserId
    LEFT JOIN dbo.SalesUsers cb ON cb.Id = s.CancelledBySalesUserId
    WHERE ((@team = 0 AND s.SalesUserId = @SalesUserId) OR (@team = 1 AND s.ManagerId = @SalesUserId))
      AND (@sellerId IS NULL OR s.SalesUserId = @sellerId)
      AND ((@Quotes = 0 AND (s.QuoteStatus IS NULL OR s.QuoteStatus = 'Approved'))
           OR (@Quotes = 1 AND s.QuoteStatus IS NOT NULL AND (@QuoteStatus IS NULL OR s.QuoteStatus = @QuoteStatus)))
      AND (@Status IS NULL OR s.Status = @Status)
      AND (@fromUtc IS NULL OR s.CreatedAtUtc >= @fromUtc)
      AND (@toUtc IS NULL OR s.CreatedAtUtc < @toUtc)
      AND (@Search IS NULL OR s.SaleNumber LIKE @Search ESCAPE '\' OR s.QuoteNumber LIKE @Search ESCAPE '\' OR cu.Name LIKE @Search ESCAPE '\' OR p.Name LIKE @Search ESCAPE '\'
           OR EXISTS (SELECT 1 FROM dbo.Leads l WHERE (l.SaleId = s.Id OR l.Id = s.QuoteLeadId) AND l.LeadNumber LIKE @Search ESCAPE '\'))
    ORDER BY
        CASE WHEN @SortBy = 'soldAt'      AND @desc = 0 THEN s.CreatedAtUtc END ASC,
        CASE WHEN @SortBy = 'soldAt'      AND @desc = 1 THEN s.CreatedAtUtc END DESC,
        CASE WHEN @SortBy = 'saleNumber'  AND @desc = 0 THEN s.SaleNumber   END ASC,
        CASE WHEN @SortBy = 'saleNumber'  AND @desc = 1 THEN s.SaleNumber   END DESC,
        CASE WHEN @SortBy = 'customer'    AND @desc = 0 THEN cu.Name        END ASC,
        CASE WHEN @SortBy = 'customer'    AND @desc = 1 THEN cu.Name        END DESC,
        CASE WHEN @SortBy = 'product'     AND @desc = 0 THEN p.Name         END ASC,
        CASE WHEN @SortBy = 'product'     AND @desc = 1 THEN p.Name         END DESC,
        CASE WHEN @SortBy = 'saleAmount'  AND @desc = 0 THEN s.SaleAmount   END ASC,
        CASE WHEN @SortBy = 'saleAmount'  AND @desc = 1 THEN s.SaleAmount   END DESC,
        CASE WHEN @SortBy = 'renewalDate' AND @desc = 0 THEN s.RenewalDate  END ASC,
        CASE WHEN @SortBy = 'renewalDate' AND @desc = 1 THEN s.RenewalDate  END DESC,
        s.Id DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
    OPTION (RECOMPILE);
END
GO

-- ---- StoredProcedures/usp_Sale_AdminGetPaged.sql ----
-- Admin Panel: one page of ALL sales, plus totals of the matching active sales.
--   @SellerPublicId:  sales made by one sales person (or manager).
--   @ManagerPublicId: manager-wise = the manager's own sales plus the sales of the people who reported to them when
--                     the sale was made (Sales.ManagerId).
-- @Search is a ready LIKE pattern ('\' escape) on sale number, customer and product; @Status Active / Cancelled / NULL;
-- @SoldFrom / @SoldTo filter on the day the sale was recorded (UTC). @SortBy: soldAt, saleNumber, customer, product,
-- seller, saleAmount, renewalDate. Column order is the same as the Admin API's single-sale query.
CREATE OR ALTER PROCEDURE dbo.usp_Sale_AdminGetPaged
    @SellerPublicId    UNIQUEIDENTIFIER = NULL,
    @ManagerPublicId   UNIQUEIDENTIFIER = NULL,
    @CustomerPublicId  UNIQUEIDENTIFIER = NULL,
    @Search            NVARCHAR(210)    = NULL,
    @Status            VARCHAR(20)      = NULL,
    @SoldFrom          DATE             = NULL,
    @SoldTo            DATE             = NULL,
    @SortBy            VARCHAR(20)      = 'soldAt',
    @SortDirection     VARCHAR(4)       = 'DESC',
    @Offset            INT              = 0,
    @PageSize          INT              = 20,
    @TotalCount        INT              OUTPUT,
    @TotalSaleAmount   DECIMAL(18,2)    OUTPUT,
    @TotalMargin       DECIMAL(18,2)    OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @desc BIT = CASE WHEN @SortDirection = 'DESC' THEN 1 ELSE 0 END;
    DECLARE @sellerId BIGINT = NULL, @managerId BIGINT = NULL, @customerId BIGINT = NULL;
    IF @SellerPublicId IS NOT NULL SET @sellerId = ISNULL((SELECT Id FROM dbo.SalesUsers WHERE PublicId = @SellerPublicId), -1);
    IF @ManagerPublicId IS NOT NULL SET @managerId = ISNULL((SELECT Id FROM dbo.SalesUsers WHERE PublicId = @ManagerPublicId), -1);
    IF @CustomerPublicId IS NOT NULL SET @customerId = ISNULL((SELECT Id FROM dbo.Customers WHERE PublicId = @CustomerPublicId), -1);
    DECLARE @fromUtc DATETIME2(3) = CAST(@SoldFrom AS DATETIME2(3));
    DECLARE @toUtc DATETIME2(3) = DATEADD(DAY, 1, CAST(@SoldTo AS DATETIME2(3)));

    SELECT @TotalCount = COUNT(*),
           @TotalSaleAmount = ISNULL(SUM(CASE WHEN s.Status = 'Active' THEN s.SaleAmount END), 0),
           @TotalMargin = ISNULL(SUM(CASE WHEN s.Status = 'Active' THEN s.SaleAmount - s.CostAmount END), 0)
    FROM dbo.Sales s
    JOIN dbo.Customers cu ON cu.Id = s.CustomerId
    JOIN dbo.Products p ON p.Id = s.ProductId
    WHERE (@sellerId IS NULL OR s.SalesUserId = @sellerId)
      AND (s.QuoteStatus IS NULL OR s.QuoteStatus = 'Approved')   -- orders only: not quotations waiting or rejected (DDL 056)
      AND (@managerId IS NULL OR s.ManagerId = @managerId OR s.SalesUserId = @managerId)
      AND (@customerId IS NULL OR s.CustomerId = @customerId)
      AND (@Status IS NULL OR s.Status = @Status)
      AND (@fromUtc IS NULL OR s.CreatedAtUtc >= @fromUtc)
      AND (@toUtc IS NULL OR s.CreatedAtUtc < @toUtc)
      AND (@Search IS NULL OR s.SaleNumber LIKE @Search ESCAPE '\' OR cu.Name LIKE @Search ESCAPE '\' OR p.Name LIKE @Search ESCAPE '\')
    OPTION (RECOMPILE);

    SELECT s.PublicId, s.SaleNumber, cu.PublicId AS CustomerPublicId, cu.Name AS CustomerName, c.Name AS CategoryName,
           p.Name AS ProductName, pl.Name AS PlanName, pm.Name AS ModuleName,
           su.PublicId AS SellerPublicId, CONCAT(su.FirstName, N' ', su.LastName) AS SellerName, su.Role AS SellerRole,
           CASE WHEN mg.Id IS NULL THEN NULL ELSE CONCAT(mg.FirstName, N' ', mg.LastName) END AS ManagerName,
           s.Quantity, s.UnitPrice, s.UnitCost, s.ListAmount, s.SaleAmount, s.DiscountAmount, s.CostAmount,
           s.DurationUnit, s.DurationCount, s.StartDate, s.RenewalDate, s.Status, s.Notes, s.CreatedAtUtc,
           s.CancelledAtUtc, CASE WHEN cb.Id IS NULL THEN NULL ELSE CONCAT(cb.FirstName, N' ', cb.LastName) END AS CancelledByName, s.CancelReason, s.GstPercent, s.TaxAmount, s.TotalAmount, s.FreeMonths,
           -- Order form tracking status (DDL 036): a cancelled order shows Cancelled; NULL for a sale from the simple page.
           CASE WHEN s.BillingFrequencyId IS NULL THEN NULL WHEN s.Status = 'Cancelled' THEN 'CANCELLED' ELSE ts.Code END AS TrackingCode,
           CASE WHEN s.BillingFrequencyId IS NULL THEN NULL WHEN s.Status = 'Cancelled' THEN N'Cancelled' ELSE ts.Name END AS TrackingName
    FROM dbo.Sales s
    LEFT JOIN dbo.OrderTrackingStatuses ts ON ts.Id = s.TrackingStatusId
    JOIN dbo.Customers cu ON cu.Id = s.CustomerId
    JOIN dbo.ProductCategories c ON c.Id = s.CategoryId
    JOIN dbo.Products p ON p.Id = s.ProductId
    JOIN dbo.ProductPlans pl ON pl.Id = s.PlanId
    LEFT JOIN dbo.ProductModules pm ON pm.Id = s.ModuleId
    JOIN dbo.SalesUsers su ON su.Id = s.SalesUserId
    LEFT JOIN dbo.SalesUsers mg ON mg.Id = s.ManagerId
    LEFT JOIN dbo.SalesUsers cb ON cb.Id = s.CancelledBySalesUserId
    WHERE (@sellerId IS NULL OR s.SalesUserId = @sellerId)
      AND (s.QuoteStatus IS NULL OR s.QuoteStatus = 'Approved')   -- orders only: not quotations waiting or rejected (DDL 056)
      AND (@managerId IS NULL OR s.ManagerId = @managerId OR s.SalesUserId = @managerId)
      AND (@customerId IS NULL OR s.CustomerId = @customerId)
      AND (@Status IS NULL OR s.Status = @Status)
      AND (@fromUtc IS NULL OR s.CreatedAtUtc >= @fromUtc)
      AND (@toUtc IS NULL OR s.CreatedAtUtc < @toUtc)
      AND (@Search IS NULL OR s.SaleNumber LIKE @Search ESCAPE '\' OR cu.Name LIKE @Search ESCAPE '\' OR p.Name LIKE @Search ESCAPE '\')
    ORDER BY
        CASE WHEN @SortBy = 'soldAt'      AND @desc = 0 THEN s.CreatedAtUtc END ASC,
        CASE WHEN @SortBy = 'soldAt'      AND @desc = 1 THEN s.CreatedAtUtc END DESC,
        CASE WHEN @SortBy = 'saleNumber'  AND @desc = 0 THEN s.SaleNumber   END ASC,
        CASE WHEN @SortBy = 'saleNumber'  AND @desc = 1 THEN s.SaleNumber   END DESC,
        CASE WHEN @SortBy = 'customer'    AND @desc = 0 THEN cu.Name        END ASC,
        CASE WHEN @SortBy = 'customer'    AND @desc = 1 THEN cu.Name        END DESC,
        CASE WHEN @SortBy = 'product'     AND @desc = 0 THEN p.Name         END ASC,
        CASE WHEN @SortBy = 'product'     AND @desc = 1 THEN p.Name         END DESC,
        CASE WHEN @SortBy = 'seller'      AND @desc = 0 THEN su.FirstName   END ASC,
        CASE WHEN @SortBy = 'seller'      AND @desc = 1 THEN su.FirstName   END DESC,
        CASE WHEN @SortBy = 'saleAmount'  AND @desc = 0 THEN s.SaleAmount   END ASC,
        CASE WHEN @SortBy = 'saleAmount'  AND @desc = 1 THEN s.SaleAmount   END DESC,
        CASE WHEN @SortBy = 'renewalDate' AND @desc = 0 THEN s.RenewalDate  END ASC,
        CASE WHEN @SortBy = 'renewalDate' AND @desc = 1 THEN s.RenewalDate  END DESC,
        s.Id DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
    OPTION (RECOMPILE);
END
GO

-- ---- StoredProcedures/usp_Sale_Summary.sql ----
-- Admin Panel: sales totals per sales person (@GroupBy 'seller') or per manager (@GroupBy 'manager').
--   seller:  every sales user, with the sales they made.
--   manager: every sales manager, with their own sales plus their team's (the sale's ManagerId at the time of sale).
-- Amounts cover ACTIVE sales only; CancelledCount counts cancelled ones. @SoldFrom / @SoldTo filter on the recorded day.
-- People with no sales in the period are listed with zeros (deleted users only when they have sales in the period).
CREATE OR ALTER PROCEDURE dbo.usp_Sale_Summary
    @GroupBy   VARCHAR(10) = 'seller',
    @SoldFrom  DATE        = NULL,
    @SoldTo    DATE        = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @manager BIT = CASE WHEN @GroupBy = 'manager' THEN 1 ELSE 0 END;
    DECLARE @fromUtc DATETIME2(3) = CAST(@SoldFrom AS DATETIME2(3));
    DECLARE @toUtc DATETIME2(3) = DATEADD(DAY, 1, CAST(@SoldTo AS DATETIME2(3)));

    WITH agg AS
    (
        SELECT CASE WHEN @manager = 1 THEN ISNULL(s.ManagerId, s.SalesUserId) ELSE s.SalesUserId END AS UserId,
               SUM(CASE WHEN s.Status = 'Active' THEN 1 ELSE 0 END) AS SaleCount,
               SUM(CASE WHEN s.Status = 'Cancelled' THEN 1 ELSE 0 END) AS CancelledCount,
               SUM(CASE WHEN s.Status = 'Active' THEN s.Quantity ELSE 0 END) AS Quantity,
               SUM(CASE WHEN s.Status = 'Active' THEN s.ListAmount ELSE 0 END) AS ListAmount,
               SUM(CASE WHEN s.Status = 'Active' THEN s.DiscountAmount ELSE 0 END) AS DiscountAmount,
               SUM(CASE WHEN s.Status = 'Active' THEN s.SaleAmount ELSE 0 END) AS SaleAmount,
               SUM(CASE WHEN s.Status = 'Active' THEN s.CostAmount ELSE 0 END) AS CostAmount
        FROM dbo.Sales s
        WHERE (s.QuoteStatus IS NULL OR s.QuoteStatus = 'Approved')   -- orders only, not quotations waiting or rejected (DDL 056)
          AND (@fromUtc IS NULL OR s.CreatedAtUtc >= @fromUtc)
          AND (@toUtc IS NULL OR s.CreatedAtUtc < @toUtc)
        GROUP BY CASE WHEN @manager = 1 THEN ISNULL(s.ManagerId, s.SalesUserId) ELSE s.SalesUserId END
    )
    SELECT u.PublicId, CONCAT(u.FirstName, N' ', u.LastName) AS Name, u.Username, u.Role,
           CASE WHEN m.Id IS NULL THEN NULL ELSE CONCAT(m.FirstName, N' ', m.LastName) END AS ManagerName,
           (SELECT COUNT(*) FROM dbo.SalesUsers t WHERE t.ManagerId = u.Id AND t.IsDeleted = 0) AS TeamSize,
           ISNULL(a.SaleCount, 0) AS SaleCount, ISNULL(a.CancelledCount, 0) AS CancelledCount, ISNULL(a.Quantity, 0) AS Quantity,
           ISNULL(a.ListAmount, 0) AS ListAmount, ISNULL(a.DiscountAmount, 0) AS DiscountAmount, ISNULL(a.SaleAmount, 0) AS SaleAmount,
           ISNULL(a.CostAmount, 0) AS CostAmount,
           ISNULL(a.SaleAmount, 0) - ISNULL(a.CostAmount, 0) AS Margin
    FROM dbo.SalesUsers u
    LEFT JOIN dbo.SalesUsers m ON m.Id = u.ManagerId
    LEFT JOIN agg a ON a.UserId = u.Id
    WHERE (a.UserId IS NOT NULL OR u.IsDeleted = 0)
      AND (@manager = 0 OR u.Role = 'SalesManager' OR a.UserId IS NOT NULL)
    ORDER BY ISNULL(a.SaleAmount, 0) DESC, u.FirstName, u.LastName
    OPTION (RECOMPILE);   -- the date filter is optional: plan each call for the dates given (IX_Sales_CreatedAtUtc, DDL 027)
END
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
        -- A quotation was generated (DDL 056): the lead stays as it is while the quotation waits and once it is an order.
        IF EXISTS (SELECT 1 FROM dbo.Leads WHERE Id = @leadId AND SaleId IS NOT NULL)
           OR EXISTS (SELECT 1 FROM dbo.Sales WHERE QuoteLeadId = @leadId AND QuoteStatus = 'Pending')
            THROW 50400, 'This lead has a quotation or an order and can no longer be changed (add a comment instead)', 1;
        -- Won is final: the status of a Won lead does not change.
        IF EXISTS (SELECT 1 FROM dbo.Leads l JOIN dbo.LeadStatuses s ON s.Id = l.StatusId WHERE l.Id = @leadId AND s.Code = 'WON')
           AND NOT EXISTS (SELECT 1 FROM dbo.LeadStatuses WHERE Id = @StatusId AND Code = 'WON')
            THROW 50400, 'A Won lead keeps its status', 1;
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
    -- Once a quotation was generated for the lead (any status, DDL 056) its products stay as they are.
    IF @leadId IS NOT NULL AND EXISTS (SELECT 1 FROM dbo.Sales WHERE QuoteLeadId = @leadId)
       AND (EXISTS (SELECT 1 FROM @products x WHERE NOT EXISTS (SELECT 1 FROM dbo.LeadProductLinks k WHERE k.LeadId = @leadId AND k.LeadProductId = x.Id))
            OR EXISTS (SELECT 1 FROM dbo.LeadProductLinks k WHERE k.LeadId = @leadId AND NOT EXISTS (SELECT 1 FROM @products x WHERE x.Id = k.LeadProductId)))
        THROW 50400, 'The product of a lead cannot be changed once a quotation was generated', 1;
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
-- User Panel > Lead Records: one page of leads, or one lead (@LeadPublicId). Paging, filters and sorting all happen here,
-- never in the browser. Who sees a lead (deleted leads never): the sales user who created it, generated it or is assigned
-- to it, and that person's sales manager (dbo.fn_SalesUserCircle). @SeeAll = 1: every lead (Admin Panel > Sales > Leads,
-- with @ActorSalesUserId NULL, so nothing can be edited or ordered).
--   @Search: a ready LIKE pattern ('\' escape) matched against lead number, company, client names and people's names.
--   @StatusId / @ProductId / @AssignedPublicId / @GeneratedByPublicId: exact filters (NULL = all); @ProductId matches any
--   of the lead's products (dbo.LeadProductLinks). ProductIds / ProductNames: all of them, comma-separated.
--   @Aging: days since the lead's created date (India time): 'lt7' (< 7), '7to30', '31to60', 'gt60' (> 60).
--   @From / @To: the lead's created date. @SortBy: leadNumber (default), leadDate, company, revenue, aging.
-- For @ActorSalesUserId each row also says what that person may do:
--   CanEdit   the creator or the creator's manager, while the lead has no quotation waiting and no order (a quotation
--             locks it; a rejected one unlocks it);   CanDelete   the creator or their manager, and a sales manager;
--   CanOrder  Generate Quote: a Proposal lead with no order and no quotation waiting (DDL 056). The quotation, once
--             approved, is the lead's order and makes it Won. QuotePublicId / QuoteNumber / QuoteStatus: its latest quotation.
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
    @WithoutOrder         BIT              = 0,      -- 1: only leads with no order and no quotation waiting (the order form's lead picker)
    @SeeAll               BIT              = 0,      -- 1: every lead, whoever's (Admin Panel)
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
          AND (ISNULL(@SeeAll, 0) = 1 OR EXISTS (SELECT 1 FROM dbo.fn_SalesUserCircle(@ActorSalesUserId) c
                                                 WHERE c.Id IN (l.CreatedBySalesUserId, l.GeneratedBySalesUserId, l.AssignedSalesUserId)))
          AND (@LeadPublicId IS NULL OR l.PublicId = @LeadPublicId)
          AND (@StatusId IS NULL OR l.StatusId = @StatusId)
          AND (@ProductId IS NULL OR EXISTS (SELECT 1 FROM dbo.LeadProductLinks k WHERE k.LeadId = l.Id AND k.LeadProductId = @ProductId))
          AND (@assignedId IS NULL OR l.AssignedSalesUserId = @assignedId)
          AND (@generatedById IS NULL OR l.GeneratedBySalesUserId = @generatedById)
          AND (@agingFrom IS NULL OR l.LeadDate >= @agingFrom)
          AND (@agingTo IS NULL OR l.LeadDate <= @agingTo)
          AND (@From IS NULL OR l.LeadDate >= @From)
          AND (@To IS NULL OR l.LeadDate <= @To)
          AND (ISNULL(@WithoutOrder, 0) = 0 OR (l.SaleId IS NULL AND NOT EXISTS (SELECT 1 FROM dbo.Sales wq WHERE wq.QuoteLeadId = l.Id AND wq.QuoteStatus = 'Pending')))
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
           CAST(CASE WHEN x.CanEdit = 1 AND l.SaleId IS NULL AND ISNULL(q.QuoteStatus, '') <> 'Pending' THEN 1 ELSE 0 END AS BIT) AS CanEdit,
           CAST(CASE WHEN x.CanEdit = 1 AND @isManager = 1 THEN 1 ELSE 0 END AS BIT) AS CanDelete,
           q.PublicId AS QuotePublicId, q.QuoteNumber, q.QuoteStatus,
           CAST(CASE WHEN l.SaleId IS NULL AND @ActorSalesUserId IS NOT NULL AND st.Code = 'PROPOSAL' AND ISNULL(q.QuoteStatus, '') <> 'Pending'
                     THEN 1 ELSE 0 END AS BIT) AS CanOrder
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
    OUTER APPLY (SELECT TOP 1 qs.PublicId, qs.QuoteNumber, qs.QuoteStatus FROM dbo.Sales qs WHERE qs.QuoteLeadId = l.Id ORDER BY qs.Id DESC) q
    OUTER APPLY (SELECT STRING_AGG(CAST(p.Id AS VARCHAR(12)), ',') WITHIN GROUP (ORDER BY p.SortOrder, p.Name) AS ProductIds,
                        STRING_AGG(p.Name, N', ') WITHIN GROUP (ORDER BY p.SortOrder, p.Name) AS ProductNames
                 FROM dbo.LeadProductLinks k JOIN dbo.LeadProducts p ON p.Id = k.LeadProductId
                 WHERE k.LeadId = l.Id) lp
    CROSS APPLY (SELECT CASE WHEN l.CreatedBySalesUserId = @ActorSalesUserId OR cb.ManagerId = @ActorSalesUserId THEN 1 ELSE 0 END AS CanEdit) x
    WHERE l.IsDeleted = 0
      AND (ISNULL(@SeeAll, 0) = 1 OR EXISTS (SELECT 1 FROM dbo.fn_SalesUserCircle(@ActorSalesUserId) c
                                             WHERE c.Id IN (l.CreatedBySalesUserId, l.GeneratedBySalesUserId, l.AssignedSalesUserId)))
      AND (@LeadPublicId IS NULL OR l.PublicId = @LeadPublicId)
      AND (@StatusId IS NULL OR l.StatusId = @StatusId)
      AND (@ProductId IS NULL OR EXISTS (SELECT 1 FROM dbo.LeadProductLinks k WHERE k.LeadId = l.Id AND k.LeadProductId = @ProductId))
      AND (@assignedId IS NULL OR l.AssignedSalesUserId = @assignedId)
      AND (@generatedById IS NULL OR l.GeneratedBySalesUserId = @generatedById)
      AND (@agingFrom IS NULL OR l.LeadDate >= @agingFrom)
      AND (@agingTo IS NULL OR l.LeadDate <= @agingTo)
      AND (@From IS NULL OR l.LeadDate >= @From)
      AND (@To IS NULL OR l.LeadDate <= @To)
      AND (ISNULL(@WithoutOrder, 0) = 0 OR (l.SaleId IS NULL AND NOT EXISTS (SELECT 1 FROM dbo.Sales wq WHERE wq.QuoteLeadId = l.Id AND wq.QuoteStatus = 'Pending')))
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

SELECT Id, Code, Name, SortOrder FROM dbo.LeadStatuses ORDER BY SortOrder;
PRINT 'Release 2026-12-10_Quotations applied.';
GO
