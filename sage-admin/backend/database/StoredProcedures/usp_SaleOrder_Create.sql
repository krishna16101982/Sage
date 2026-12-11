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
