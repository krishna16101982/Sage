-- =====================================================================================================
-- Sage release 2026-12-07: the order form's Sale Price and One Time Charge (OTC).
--   DDL 049  dbo.Sales.PriceListUnitPrice DECIMAL(18,2) NULL (the price list's unit price, shown only; UnitPrice now
--            holds the Sale Price), dbo.Sales.OtcAmount DECIMAL(18,2) NOT NULL DEFAULT 0 (>= 0), and the computed
--            TotalAmount recreated as SaleAmount + OtcAmount + TaxAmount.
--   Procedures: usp_SaleOrder_Create, usp_SaleOrder_Update (@SalePrice, @OtcAmount; GST on the sale + OTC; the amount
--            after the discount must be more than 0).
-- Run once on the staging database (BACK IT UP FIRST), after 2026-12-07_Order_Poc.sql, then deploy both APIs, the
-- User Panel and the Admin Panel. Safe to run twice: the DDL checks before changing, procedures are CREATE OR ALTER,
-- and the DDL is recorded in dbo.SchemaVersions so Deploy-Database.ps1 skips it later.
-- =====================================================================================================
SET XACT_ABORT ON;
GO
-- ---- DDL/049_Alter_Sales_SalePrice_Otc.sql ----
-- 049: The order form's Sale Price and One Time Charge (OTC).
--   PriceListUnitPrice  the price list's unit price for the paid term, shown only. UnitPrice now holds the Sale Price
--                       (the price list's by default, the seller may change it, never 0): ListAmount = UnitPrice x
--                       Quantity and the discount applies to it. NULL (orders saved before this) = UnitPrice.
--   OtcAmount           one amount per order, added before GST: TaxAmount = (SaleAmount + OtcAmount) x GST.
--   TotalAmount         recomputed: SaleAmount + OtcAmount + TaxAmount (was SaleAmount + TaxAmount).
IF COL_LENGTH(N'dbo.Sales', N'PriceListUnitPrice') IS NULL
    ALTER TABLE dbo.Sales ADD PriceListUnitPrice DECIMAL(18,2) NULL;
GO

IF COL_LENGTH(N'dbo.Sales', N'OtcAmount') IS NULL
    ALTER TABLE dbo.Sales ADD OtcAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Sales_OtcAmount DEFAULT 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Sales_OtcAmount')
    ALTER TABLE dbo.Sales ADD CONSTRAINT CK_Sales_OtcAmount CHECK (OtcAmount >= 0);
GO

IF NOT EXISTS (SELECT 1 FROM sys.computed_columns
               WHERE object_id = OBJECT_ID(N'dbo.Sales') AND name = N'TotalAmount' AND definition LIKE N'%OtcAmount%')
BEGIN
    ALTER TABLE dbo.Sales DROP COLUMN TotalAmount;
    ALTER TABLE dbo.Sales ADD TotalAmount AS (SaleAmount + OtcAmount + TaxAmount) PERSISTED;
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'DDL/049_Alter_Sales_SalePrice_Otc.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'DDL/049_Alter_Sales_SalePrice_Otc.sql', 'b468c9bd4bb3fcdf5b2487d6d377f22b90b409f7d3f3be2d4717ce2cbc347698');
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
    @OtcAmount                  DECIMAL(18,2)  = 0      -- One Time Charge for the order, before GST (DDL 049)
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

    BEGIN TRAN;

    -- The sale itself: seller, customer, plan, duration, sale number, exactly as the "New sale" page. It is created at the
    -- plan's plain price with no discount and gets this order's amounts right after.
    DECLARE @created TABLE (PublicId UNIQUEIDENTIFIER);
    INSERT @created
    EXEC dbo.usp_Sale_Create
        @SalesUserId = @SalesUserId, @CustomerPublicId = @CustomerPublicId, @PlanId = @PlanId, @Quantity = @Quantity,
        @SaleAmount = NULL, @DiscountAmount = 0, @DurationUnit = @DurationUnit, @DurationCount = @DurationCount,
        @StartDate = @StartDate, @RenewalDate = @RenewalDate, @Notes = @Notes;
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

    COMMIT;

    SELECT @publicId;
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
            @currentCustomerId BIGINT, @currentPlanId BIGINT;
    SELECT @saleId = Id, @status = Status, @createdAtUtc = CreatedAtUtc,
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

    SELECT @SalePublicId;
END
GO

PRINT 'Release 2026-12-07_Order_SalePrice_Otc applied.';
GO
