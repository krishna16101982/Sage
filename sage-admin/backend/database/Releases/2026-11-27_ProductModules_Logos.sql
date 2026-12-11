-- =====================================================================================================
-- Sage release 2026-11-27: product Module / Solutions, order form logos, open-price plans, base + extra prices,
-- SaaS products (Freshworks, Zoho, greytHR).
--   DDL 037  dbo.ProductModules (+ Logo), dbo.Products.Logo, dbo.Sales.ModuleId
--   DDL 038  dbo.ProductPlans.IncludedUnits / ExtraUnitPrice / ExtraUnitCost, dbo.Sales.PriceNote
--   DDL 039  Sales amount checks allow base + extra amounts (orders with a PriceNote)
--   DDL 040  dbo.ProductPlans.PriceType: Fixed | SeatRanges | Open | BasePlusExtra (existing plans filled in)
--   DDL 041  dbo.Products.OrderWording (product's own standard wording);  DDL 042 dbo.Products.UnitName (Employee / User / Seat)
--   Procedures: usp_ProductModule_Save (new); usp_Product_Create / _Update (@UnitName); usp_ProductPlan_Create / _Update (@PriceType); usp_ProductPlanSeatPrice_SaveYear; usp_SaleOrder_Create / _Update
--               (@ModuleId, @EnteredUnitPrice, base + extra); usp_Sale_GetPaged / usp_Sale_AdminGetPaged (ModuleName)
--   Seed 015 Freshworks / Zoho / greytHR plans and modules;  Seed 016 greytHR Growth = Rs. 4,495 for 50 + Rs. 85 each; Seed 017 price types of seeded plans; Seed 018 unit names
-- Run once on the staging database (BACK IT UP FIRST), then deploy both APIs and both panels.
-- Safe to run twice: DDL checks before changing, procedures are CREATE OR ALTER, seeds run only if not yet recorded,
-- and every DDL / seed is recorded in dbo.SchemaVersions so Deploy-Database.ps1 skips it later.
-- =====================================================================================================
SET XACT_ABORT ON;
GO

-- ---- DDL/037_Create_ProductModules_Logos.sql ----
-- 037: Module / Solutions of a product, and logos for the order form.
--   ProductModules: e.g. Freshworks -> IT Service / Customer Service / CRM; Zoho -> Assist, Bigin, CRM, Mail ...
--     A module is only chosen and shown on the order (order form, lists, PDF / Word title). Plans and prices stay with
--     the product: every module of a product has the same plans. A product without modules works as before.
--   Products.Logo / ProductModules.Logo: PNG (max 1 MB, checked by the Admin API) printed at the top of the order form
--     PDF / Word. Module logo first, else the product's, else the file Assets/OrderForm/product-{Code}.png (as before).
--     Kept in the database so IIS and Docker see the same logos.
--   Sales.ModuleId: the module the order is for (NULL for products without modules and for older sales).
IF OBJECT_ID(N'dbo.ProductModules', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ProductModules
    (
        Id                BIGINT IDENTITY(1,1) NOT NULL,
        ProductId         BIGINT           NOT NULL,
        Name              NVARCHAR(100)    NOT NULL,
        SortOrder         INT              NOT NULL CONSTRAINT DF_ProductModules_SortOrder DEFAULT 0,
        IsActive          BIT              NOT NULL CONSTRAINT DF_ProductModules_IsActive DEFAULT 1,
        Logo              VARBINARY(MAX)   NULL,
        LogoUpdatedAtUtc  DATETIME2(3)     NULL,
        CreatedAtUtc      DATETIME2(3)     NOT NULL CONSTRAINT DF_ProductModules_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
        CreatedBy         BIGINT           NULL,
        UpdatedAtUtc      DATETIME2(3)     NULL,
        UpdatedBy         BIGINT           NULL,
        CONSTRAINT PK_ProductModules PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ProductModules_Products FOREIGN KEY (ProductId) REFERENCES dbo.Products (Id),
        CONSTRAINT FK_ProductModules_CreatedBy FOREIGN KEY (CreatedBy) REFERENCES dbo.AdminUsers (Id),
        CONSTRAINT FK_ProductModules_UpdatedBy FOREIGN KEY (UpdatedBy) REFERENCES dbo.AdminUsers (Id),
        CONSTRAINT UQ_ProductModules_Product_Name UNIQUE (ProductId, Name)
    );
END
GO

IF COL_LENGTH(N'dbo.Products', N'Logo') IS NULL
    ALTER TABLE dbo.Products ADD Logo VARBINARY(MAX) NULL, LogoUpdatedAtUtc DATETIME2(3) NULL;
GO

IF COL_LENGTH(N'dbo.Sales', N'ModuleId') IS NULL
    ALTER TABLE dbo.Sales ADD ModuleId BIGINT NULL CONSTRAINT FK_Sales_ProductModules REFERENCES dbo.ProductModules (Id);
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'DDL/037_Create_ProductModules_Logos.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'DDL/037_Create_ProductModules_Logos.sql', 'fc7c51c0958cfc5ac5a8141892e5da65d2a7362e7907737461da7a048ead6691');
GO

-- ---- DDL/038_Alter_ProductPlans_BasePlusExtra.sql ----
-- 038: "Base + extra" price for a plan, e.g. greytHR Growth: Rs. 4,495 per month for the first 50 employees and
--   Rs. 85 per month for each additional employee.
--   ProductPlans.IncludedUnits   the plan's Price covers this many units (50); NULL = a normal per-unit price.
--   ProductPlans.ExtraUnitPrice  price of each unit above IncludedUnits (85), for one plan term.
--   ProductPlans.ExtraUnitCost   cost of each extra unit (the plan's Cost is the cost of the base block).
--   One plan term for Q units = Price + MAX(0, Q - IncludedUnits) x ExtraUnitPrice.
--   Sales.PriceNote: how an order's price was worked out, printed on the order form PDF / Word in place of a single unit
--   price ("Rs. 4,495 for the first 50 + Rs. 85 per additional unit, per 1 month"). NULL for normal prices.
IF COL_LENGTH(N'dbo.ProductPlans', N'IncludedUnits') IS NULL
    ALTER TABLE dbo.ProductPlans ADD IncludedUnits INT NULL, ExtraUnitPrice DECIMAL(18,2) NULL, ExtraUnitCost DECIMAL(18,2) NULL;
GO

IF COL_LENGTH(N'dbo.Sales', N'PriceNote') IS NULL
    ALTER TABLE dbo.Sales ADD PriceNote NVARCHAR(300) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'DDL/038_Alter_ProductPlans_BasePlusExtra.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'DDL/038_Alter_ProductPlans_BasePlusExtra.sql', 'a10dda25b18c5cdfbeec4ae90200d5b7963b46f478ca83b2537b4da5f38865d4');
GO

-- ---- DDL/039_Alter_Sales_PriceChecks.sql ----
-- 039: Base + extra prices (DDL 038). Such an order's list / cost amount is exact (e.g. 4,495 + 20 x 85) while its
--   UnitPrice / UnitCost is the average per unit rounded to paise, so "amount = unit x quantity" can be off by a few
--   paise. The two checks keep that rule for every other order and allow it for orders with a PriceNote.
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Sales_ListAmount' AND parent_object_id = OBJECT_ID(N'dbo.Sales')
           AND definition NOT LIKE N'%PriceNote%')
BEGIN
    ALTER TABLE dbo.Sales DROP CONSTRAINT CK_Sales_ListAmount;
    ALTER TABLE dbo.Sales WITH CHECK ADD CONSTRAINT CK_Sales_ListAmount CHECK (ListAmount = UnitPrice * Quantity OR PriceNote IS NOT NULL);
END
GO

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Sales_CostAmount' AND parent_object_id = OBJECT_ID(N'dbo.Sales')
           AND definition NOT LIKE N'%PriceNote%')
BEGIN
    ALTER TABLE dbo.Sales DROP CONSTRAINT CK_Sales_CostAmount;
    ALTER TABLE dbo.Sales WITH CHECK ADD CONSTRAINT CK_Sales_CostAmount CHECK (CostAmount = UnitCost * Quantity OR PriceNote IS NOT NULL);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'DDL/039_Alter_Sales_PriceChecks.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'DDL/039_Alter_Sales_PriceChecks.sql', '17b5c1b9d2051b618cba58535b1ffbee357d02fdfedfb9cdd0265bed51cd3dfe');
GO

-- ---- DDL/040_Alter_ProductPlans_PriceType.sql ----
-- 040: How a plan is priced, chosen in Admin > Product Catalog (every product's price list can work differently):
--   Fixed          Price per unit for one plan term (e.g. Freshworks Growth Rs. 749 per user per month).
--   SeatRanges     The price per seat depends on how many seats, per Indian financial year (dbo.ProductPlanSeatPrices,
--                  e.g. LinkedIn Sales Navigator). Saving seat ranges sets this type.
--   Open           No fixed price: the seller enters the price on the order form (e.g. Zoho from Pre-Sales, greytHR Premium).
--   BasePlusExtra  Price for the first IncludedUnits units + ExtraUnitPrice for each unit above (DDL 038, greytHR Growth).
-- Existing plans get the type their data already means: seat ranges > base + extra > price 0 = open > fixed.
IF COL_LENGTH(N'dbo.ProductPlans', N'PriceType') IS NULL
BEGIN
    ALTER TABLE dbo.ProductPlans ADD PriceType VARCHAR(20) NOT NULL CONSTRAINT DF_ProductPlans_PriceType DEFAULT 'Fixed'
        CONSTRAINT CK_ProductPlans_PriceType CHECK (PriceType IN ('Fixed', 'SeatRanges', 'Open', 'BasePlusExtra'));
END
GO

UPDATE pl
SET PriceType = CASE WHEN EXISTS (SELECT 1 FROM dbo.ProductPlanSeatPrices sp WHERE sp.PlanId = pl.Id) THEN 'SeatRanges'
                     WHEN pl.IncludedUnits IS NOT NULL THEN 'BasePlusExtra'
                     WHEN pl.Price = 0 THEN 'Open'
                     ELSE 'Fixed' END
FROM dbo.ProductPlans pl
WHERE pl.PriceType = 'Fixed';
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'DDL/040_Alter_ProductPlans_PriceType.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'DDL/040_Alter_ProductPlans_PriceType.sql', '6db133a5ea282e2862a08cdd592bd7fa6166ece568553b3ffe20b458e77de726');
GO

-- ---- DDL/041_Alter_Products_OrderWording.sql ----
-- 041: A product's own standard order form wording (Admin > Product Catalog > product > Order form wording).
--   JSON with any of: signReturnLine, signReturnInstruction, orderNotes, freeMonthNote, taxInformation,
--   signatureClauses, footer. A section that is missing or empty uses the general text of Settings (OrderForm.*).
--   The New order form starts from this text; the seller can still change it for one order.
IF COL_LENGTH(N'dbo.Products', N'OrderWording') IS NULL
    ALTER TABLE dbo.Products ADD OrderWording NVARCHAR(MAX) NULL
        CONSTRAINT CK_Products_OrderWording_Json CHECK (OrderWording IS NULL OR ISJSON(OrderWording) = 1);
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'DDL/041_Alter_Products_OrderWording.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'DDL/041_Alter_Products_OrderWording.sql', '9a5724a7e7be87a64e718b29c8bfed5daaf2cfff0cb9a5fe1c24e377454f0285');
GO

-- ---- DDL/042_Alter_Products_UnitName.sql ----
-- 042: What a product is counted in on the order form, singular (e.g. greytHR "Employee", Freshworks / Zoho "User").
--   Shown as the quantity label ("Employees"), in "per employee" and in the base + extra price note. NULL = "Seat".
IF COL_LENGTH(N'dbo.Products', N'UnitName') IS NULL
    ALTER TABLE dbo.Products ADD UnitName NVARCHAR(30) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'DDL/042_Alter_Products_UnitName.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'DDL/042_Alter_Products_UnitName.sql', 'f8c5829eebb589178d7a0653715bf0bcb2e6f8e4ac818240ac6db6045cdf41bc');
GO

-- ---- StoredProcedures/usp_ProductModule_Save.sql ----
-- Admin > Product Catalog: adds (@Id NULL) or changes a Module / Solutions of a product (DDL 037).
-- A module is only chosen and shown on orders; the product's plans and prices apply to every module.
-- Raises 50404 (product or module not found) or 50409 (name already used in the product). Returns the module's Id.
CREATE OR ALTER PROCEDURE dbo.usp_ProductModule_Save
    @Id          BIGINT        = NULL,
    @ProductId   BIGINT,
    @Name        NVARCHAR(100),
    @SortOrder   INT           = 0,
    @IsActive    BIT           = 1,
    @ActorUserId BIGINT        = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRAN;

    IF NOT EXISTS (SELECT 1 FROM dbo.Products WITH (HOLDLOCK) WHERE Id = @ProductId)
        THROW 50404, 'Product not found', 1;
    IF @Id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.ProductModules WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id AND ProductId = @ProductId)
        THROW 50404, 'Module not found', 1;
    IF EXISTS (SELECT 1 FROM dbo.ProductModules WITH (UPDLOCK, HOLDLOCK) WHERE ProductId = @ProductId AND Name = @Name AND (@Id IS NULL OR Id <> @Id))
        THROW 50409, 'A module with this name already exists in the product', 1;

    IF @Id IS NULL
    BEGIN
        INSERT dbo.ProductModules (ProductId, Name, SortOrder, IsActive, CreatedBy)
        VALUES (@ProductId, @Name, ISNULL(@SortOrder, 0), ISNULL(@IsActive, 1), @ActorUserId);
        SET @Id = SCOPE_IDENTITY();
    END
    ELSE
        UPDATE dbo.ProductModules
        SET Name = @Name, SortOrder = ISNULL(@SortOrder, 0), IsActive = ISNULL(@IsActive, 1),
            UpdatedAtUtc = SYSUTCDATETIME(), UpdatedBy = @ActorUserId
        WHERE Id = @Id;

    COMMIT;

    SELECT CAST(@Id AS BIGINT);
END
GO

-- ---- StoredProcedures/usp_Product_Create.sql ----
-- Creates a product in a category. Raises 50404 (category not found), 50400 (category inactive) or
-- 50409 (code taken, or name taken within the category). Returns the new Id.
CREATE OR ALTER PROCEDURE dbo.usp_Product_Create
    @CategoryId  BIGINT,
    @Code        VARCHAR(50),
    @Name        NVARCHAR(100),
    @Description NVARCHAR(500) = NULL,
    @SortOrder   INT           = 0,
    @ActorUserId BIGINT        = NULL,
    @UnitName    NVARCHAR(30)  = NULL   -- what it is counted in, singular (DDL 042); NULL = Seat
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRAN;

    DECLARE @categoryActive BIT;
    SELECT @categoryActive = IsActive FROM dbo.ProductCategories WITH (HOLDLOCK) WHERE Id = @CategoryId;
    IF @categoryActive IS NULL
        THROW 50404, 'Category not found', 1;
    IF @categoryActive = 0
        THROW 50400, 'Products cannot be added to an inactive category', 1;

    IF EXISTS (SELECT 1 FROM dbo.Products WITH (UPDLOCK, HOLDLOCK) WHERE Code = @Code)
        THROW 50409, 'A product with this code already exists', 1;
    IF EXISTS (SELECT 1 FROM dbo.Products WITH (UPDLOCK, HOLDLOCK) WHERE CategoryId = @CategoryId AND Name = @Name)
        THROW 50409, 'A product with this name already exists in the category', 1;

    INSERT dbo.Products (CategoryId, Code, Name, Description, SortOrder, IsActive, CreatedBy, UnitName)
    VALUES (@CategoryId, @Code, @Name, @Description, @SortOrder, 1, @ActorUserId, NULLIF(LTRIM(RTRIM(@UnitName)), N''));

    DECLARE @newId BIGINT = SCOPE_IDENTITY();

    COMMIT;

    SELECT @newId;
END
GO

-- ---- StoredProcedures/usp_Product_Update.sql ----
-- Updates a product (the code never changes). The product may move to another category, but not into an inactive one.
-- Raises 50404 (product or category not found), 50400 (target category inactive) or 50409 (name taken in the category).
CREATE OR ALTER PROCEDURE dbo.usp_Product_Update
    @Id          BIGINT,
    @CategoryId  BIGINT,
    @Name        NVARCHAR(100),
    @Description NVARCHAR(500) = NULL,
    @SortOrder   INT,
    @IsActive    BIT,
    @ActorUserId BIGINT        = NULL,
    @UnitName    NVARCHAR(30)  = NULL   -- what it is counted in, singular (DDL 042); NULL = Seat
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRAN;

    DECLARE @oldCategoryId BIGINT;
    SELECT @oldCategoryId = CategoryId FROM dbo.Products WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id;
    IF @oldCategoryId IS NULL
        THROW 50404, 'Product not found', 1;

    DECLARE @categoryActive BIT;
    SELECT @categoryActive = IsActive FROM dbo.ProductCategories WITH (HOLDLOCK) WHERE Id = @CategoryId;
    IF @categoryActive IS NULL
        THROW 50404, 'Category not found', 1;
    IF @categoryActive = 0 AND @CategoryId <> @oldCategoryId
        THROW 50400, 'Products cannot be moved into an inactive category', 1;

    IF EXISTS (SELECT 1 FROM dbo.Products WITH (UPDLOCK, HOLDLOCK) WHERE CategoryId = @CategoryId AND Name = @Name AND Id <> @Id)
        THROW 50409, 'A product with this name already exists in the category', 1;

    UPDATE dbo.Products
    SET CategoryId = @CategoryId, Name = @Name, Description = @Description, SortOrder = @SortOrder, IsActive = @IsActive,
        UnitName = NULLIF(LTRIM(RTRIM(@UnitName)), N''),
        UpdatedAtUtc = SYSUTCDATETIME(), UpdatedBy = @ActorUserId
    WHERE Id = @Id;

    COMMIT;

    SELECT CAST(1 AS BIGINT);
END
GO

-- ---- StoredProcedures/usp_ProductPlan_Create.sql ----
-- Creates a plan (price-list entry) for a product. Raises 50404 (product not found), 50400 (product inactive)
-- or 50409 (plan name taken for the product). Returns the new Id.
CREATE OR ALTER PROCEDURE dbo.usp_ProductPlan_Create
    @ProductId     BIGINT,
    @Name          NVARCHAR(100),
    @Description   NVARCHAR(1000) = NULL,
    @IncludedItemTitle       NVARCHAR(200)  = NULL,
    @IncludedItemDescription NVARCHAR(1000) = NULL,
    @IncludedItemQuantity    INT            = NULL,
    @DurationUnit  VARCHAR(10),
    @DurationCount INT,
    @Price         DECIMAL(18,2),
    @Cost          DECIMAL(18,2),
    @SortOrder     INT           = 0,
    @ActorUserId   BIGINT        = NULL,
    @IncludedUnits  INT           = NULL,   -- base + extra (DDL 038): Price covers this many units
    @ExtraUnitPrice DECIMAL(18,2) = NULL,   -- price of each unit above IncludedUnits
    @ExtraUnitCost  DECIMAL(18,2) = NULL,
    @PriceType      VARCHAR(20)   = NULL    -- Fixed | SeatRanges | Open | BasePlusExtra (DDL 040)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- Price type (DDL 040). NULL = worked out from the values (as before 040): base + extra, price 0 = open, else fixed.
    SET @PriceType = ISNULL(@PriceType, CASE WHEN @IncludedUnits IS NOT NULL THEN 'BasePlusExtra' WHEN @Price = 0 THEN 'Open' ELSE 'Fixed' END);
    IF @PriceType NOT IN ('Fixed', 'SeatRanges', 'Open', 'BasePlusExtra')
        THROW 50400, 'Choose the price type: Fixed, Seat ranges, No fixed price or Base + extra', 1;
    IF @PriceType = 'Fixed' AND @Price <= 0
        THROW 50400, 'A fixed price must be above 0 (or choose No fixed price)', 1;
    IF @PriceType = 'Open' SET @Price = 0;
    IF @PriceType <> 'BasePlusExtra' SELECT @IncludedUnits = NULL, @ExtraUnitPrice = NULL, @ExtraUnitCost = NULL;
    IF @PriceType = 'BasePlusExtra' AND @IncludedUnits IS NULL
        THROW 50400, 'For a base + extra price enter the units the price covers (1 or more) and the price per extra unit', 1;
    IF @IncludedUnits IS NOT NULL AND (@IncludedUnits < 1 OR @IncludedUnits > 100000 OR @ExtraUnitPrice IS NULL OR @ExtraUnitPrice < 0 OR ISNULL(@ExtraUnitCost, 0) < 0)
        THROW 50400, 'For a base + extra price enter the units the price covers (1 or more) and the price per extra unit', 1;
    IF @IncludedUnits IS NOT NULL AND @Price <= 0
        THROW 50400, 'A base + extra price needs a base price above 0', 1;

    BEGIN TRAN;

    DECLARE @productActive BIT;
    SELECT @productActive = IsActive FROM dbo.Products WITH (HOLDLOCK) WHERE Id = @ProductId;
    IF @productActive IS NULL
        THROW 50404, 'Product not found', 1;
    IF @productActive = 0
        THROW 50400, 'Plans cannot be added to an inactive product', 1;

    IF EXISTS (SELECT 1 FROM dbo.ProductPlans WITH (UPDLOCK, HOLDLOCK) WHERE ProductId = @ProductId AND Name = @Name)
        THROW 50409, 'A plan with this name already exists for the product', 1;

    INSERT dbo.ProductPlans (ProductId, Name, Description, IncludedItemTitle, IncludedItemDescription, IncludedItemQuantity, DurationUnit, DurationCount, Price, Cost, SortOrder, IsActive, CreatedBy,
                             IncludedUnits, ExtraUnitPrice, ExtraUnitCost, PriceType)
    VALUES (@ProductId, @Name, @Description, @IncludedItemTitle, @IncludedItemDescription, @IncludedItemQuantity, @DurationUnit, @DurationCount, @Price, @Cost, @SortOrder, 1, @ActorUserId,
            @IncludedUnits, CASE WHEN @IncludedUnits IS NULL THEN NULL ELSE @ExtraUnitPrice END, CASE WHEN @IncludedUnits IS NULL THEN NULL ELSE ISNULL(@ExtraUnitCost, 0) END, @PriceType);

    DECLARE @newId BIGINT = SCOPE_IDENTITY();

    COMMIT;

    SELECT @newId;
END
GO

-- ---- StoredProcedures/usp_ProductPlan_Update.sql ----
-- Updates a plan (its product never changes). Price and cost changes affect future sales only: a sale keeps the
-- price and cost it was saved with. Raises 50404 (not found) or 50409 (name taken for the product).
CREATE OR ALTER PROCEDURE dbo.usp_ProductPlan_Update
    @Id            BIGINT,
    @Name          NVARCHAR(100),
    @Description   NVARCHAR(1000) = NULL,
    @IncludedItemTitle       NVARCHAR(200)  = NULL,
    @IncludedItemDescription NVARCHAR(1000) = NULL,
    @IncludedItemQuantity    INT            = NULL,
    @DurationUnit  VARCHAR(10),
    @DurationCount INT,
    @Price         DECIMAL(18,2),
    @Cost          DECIMAL(18,2),
    @SortOrder     INT,
    @IsActive      BIT,
    @ActorUserId   BIGINT        = NULL,
    @IncludedUnits  INT           = NULL,   -- base + extra (DDL 038): Price covers this many units
    @ExtraUnitPrice DECIMAL(18,2) = NULL,   -- price of each unit above IncludedUnits
    @ExtraUnitCost  DECIMAL(18,2) = NULL,
    @PriceType      VARCHAR(20)   = NULL    -- Fixed | SeatRanges | Open | BasePlusExtra (DDL 040)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- Price type (DDL 040). NULL = worked out from the values (as before 040): base + extra, price 0 = open, else fixed.
    SET @PriceType = ISNULL(@PriceType, CASE WHEN @IncludedUnits IS NOT NULL THEN 'BasePlusExtra' WHEN @Price = 0 THEN 'Open' ELSE 'Fixed' END);
    IF @PriceType NOT IN ('Fixed', 'SeatRanges', 'Open', 'BasePlusExtra')
        THROW 50400, 'Choose the price type: Fixed, Seat ranges, No fixed price or Base + extra', 1;
    IF @PriceType = 'Fixed' AND @Price <= 0
        THROW 50400, 'A fixed price must be above 0 (or choose No fixed price)', 1;
    IF @PriceType = 'Open' SET @Price = 0;
    IF @PriceType <> 'BasePlusExtra' SELECT @IncludedUnits = NULL, @ExtraUnitPrice = NULL, @ExtraUnitCost = NULL;
    IF @PriceType = 'BasePlusExtra' AND @IncludedUnits IS NULL
        THROW 50400, 'For a base + extra price enter the units the price covers (1 or more) and the price per extra unit', 1;
    IF @IncludedUnits IS NOT NULL AND (@IncludedUnits < 1 OR @IncludedUnits > 100000 OR @ExtraUnitPrice IS NULL OR @ExtraUnitPrice < 0 OR ISNULL(@ExtraUnitCost, 0) < 0)
        THROW 50400, 'For a base + extra price enter the units the price covers (1 or more) and the price per extra unit', 1;
    IF @IncludedUnits IS NOT NULL AND @Price <= 0
        THROW 50400, 'A base + extra price needs a base price above 0', 1;

    BEGIN TRAN;

    DECLARE @productId BIGINT;
    SELECT @productId = ProductId FROM dbo.ProductPlans WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id;
    IF @productId IS NULL
        THROW 50404, 'Plan not found', 1;
    IF EXISTS (SELECT 1 FROM dbo.ProductPlans WITH (UPDLOCK, HOLDLOCK) WHERE ProductId = @productId AND Name = @Name AND Id <> @Id)
        THROW 50409, 'A plan with this name already exists for the product', 1;

    UPDATE dbo.ProductPlans
    SET Name = @Name, Description = @Description, IncludedItemTitle = @IncludedItemTitle, IncludedItemDescription = @IncludedItemDescription,
        IncludedItemQuantity = @IncludedItemQuantity,
        DurationUnit = @DurationUnit, DurationCount = @DurationCount,
        Price = @Price, Cost = @Cost, SortOrder = @SortOrder, IsActive = @IsActive,
        IncludedUnits = @IncludedUnits,
        ExtraUnitPrice = CASE WHEN @IncludedUnits IS NULL THEN NULL ELSE @ExtraUnitPrice END,
        ExtraUnitCost = CASE WHEN @IncludedUnits IS NULL THEN NULL ELSE ISNULL(@ExtraUnitCost, 0) END,
        PriceType = @PriceType,
        UpdatedAtUtc = SYSUTCDATETIME(), UpdatedBy = @ActorUserId
    WHERE Id = @Id;

    COMMIT;

    SELECT CAST(1 AS BIGINT);
END
GO

-- ---- StoredProcedures/usp_ProductPlanSeatPrice_SaveYear.sql ----
-- Admin Panel > Products > plan > Seat prices: replaces ALL seat ranges of one plan for one financial year.
-- @Ranges is a JSON array: [{"minSeats":1,"maxSeats":9,"price":111578,"cost":null}, ...] (maxSeats null = and above).
-- Rules: the first range starts at 1 seat; each next range starts right after the previous one ends (no gaps, no
-- overlaps); only the last range may be open-ended; prices and costs are not negative. An empty array removes that
-- year's seat prices. Raises 50404 (plan not found) or 50400 (ranges not valid). Returns the number of ranges saved.
CREATE OR ALTER PROCEDURE dbo.usp_ProductPlanSeatPrice_SaveYear
    @PlanId       BIGINT,
    @FiscalYear   INT,
    @Ranges       NVARCHAR(MAX),
    @ActorUserId  BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.ProductPlans WHERE Id = @PlanId)
        THROW 50404, 'Plan not found', 1;
    IF @FiscalYear IS NULL OR @FiscalYear < 2000 OR @FiscalYear > 2100
        THROW 50400, 'Choose a financial year', 1;
    IF @Ranges IS NULL OR ISJSON(@Ranges) = 0
        THROW 50400, 'The seat ranges are not valid', 1;

    DECLARE @rows TABLE (RowNo INT IDENTITY(1,1) PRIMARY KEY, MinSeats INT, MaxSeats INT, Price DECIMAL(18,2), Cost DECIMAL(18,2));
    INSERT @rows (MinSeats, MaxSeats, Price, Cost)
    SELECT MinSeats, MaxSeats, Price, Cost
    FROM OPENJSON(@Ranges) WITH (MinSeats INT '$.minSeats', MaxSeats INT '$.maxSeats', Price DECIMAL(18,2) '$.price', Cost DECIMAL(18,2) '$.cost')
    ORDER BY MinSeats;

    DECLARE @count INT = (SELECT COUNT(*) FROM @rows);
    IF @count > 0
    BEGIN
        IF EXISTS (SELECT 1 FROM @rows WHERE MinSeats IS NULL OR Price IS NULL)
            THROW 50400, 'Every range needs its first seat and a price', 1;
        IF (SELECT MinSeats FROM @rows WHERE RowNo = 1) <> 1
            THROW 50400, 'The first range must start at 1 seat', 1;
        IF EXISTS (SELECT 1 FROM @rows WHERE MaxSeats IS NOT NULL AND MaxSeats < MinSeats)
            THROW 50400, 'A range cannot end before it starts', 1;
        IF EXISTS (SELECT 1 FROM @rows WHERE MaxSeats IS NULL AND RowNo < @count)
            THROW 50400, 'Only the last range can be open-ended (and above)', 1;
        IF EXISTS (SELECT 1 FROM @rows a JOIN @rows b ON b.RowNo = a.RowNo + 1 WHERE b.MinSeats <> a.MaxSeats + 1)
            THROW 50400, 'Each range must start right after the previous one ends (no gaps or overlaps)', 1;
        IF EXISTS (SELECT 1 FROM @rows WHERE Price < 0 OR Cost < 0)
            THROW 50400, 'Prices and costs cannot be negative', 1;
    END

    BEGIN TRAN;

    DELETE dbo.ProductPlanSeatPrices WHERE PlanId = @PlanId AND FiscalYear = @FiscalYear;
    INSERT dbo.ProductPlanSeatPrices (PlanId, FiscalYear, MinSeats, MaxSeats, Price, Cost, CreatedBy)
    SELECT @PlanId, @FiscalYear, MinSeats, MaxSeats, Price, Cost, @ActorUserId FROM @rows;

    -- Seat ranges saved: the plan is priced by them (DDL 040).
    IF EXISTS (SELECT 1 FROM @rows)
        UPDATE dbo.ProductPlans SET PriceType = 'SeatRanges' WHERE Id = @PlanId AND PriceType <> 'SeatRanges';

    COMMIT;

    SELECT CAST(@count AS BIGINT);
END
GO

-- ---- StoredProcedures/usp_SaleOrder_Create.sql ----
-- User Panel "New order form": records the sale through dbo.usp_Sale_Create (same price-list rules, same Sales row) and,
-- in the same transaction, adds the order-form details (DDL 029):
--   @GstPercent 0-28 -> TaxAmount = SaleAmount x GST.   @FreeMonths 0 to Settings Sales.MaxFreeMonths: added to the
--   renewal date at the same price (unless @RenewalDate is given).   Billing frequency / method and payment method / term:
--   (and currency) active values of the right list in dbo.MasterValues.   Contacts and bill-to address are stored as given (the API
--   checks their format).
-- Price: one plan term per unit = the seat range's price for seat-priced plans (DDL 032: every seat at the price of the
--   range the quantity falls in, financial year of the order date) or the plan's own price; times the number of plan
--   terms paid for (24 paid months of a 1-year plan = x2). The sale/discount and the company discount limit are checked
--   against that list amount. UnitPrice / UnitCost are stored for the whole paid term.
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
    @EnteredUnitPrice           DECIMAL(18,2)  = NULL   -- price of one plan term per unit, only for open-price plans (price 0)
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
    SET UnitPrice = @unitPrice, UnitCost = @unitCost, ListAmount = @list, SaleAmount = @sale,
        DiscountAmount = @list - @sale, CostAmount = @costAmount,
        PriceFiscalYear = CASE WHEN @seatPriced = 1 THEN @fiscalYear END, PriceSeatRange = @seatRange,
        PriceNote = @priceNote   -- in this statement: the amount checks allow base + extra amounts only with a note (DDL 039)
    WHERE PublicId = @publicId;

    UPDATE dbo.Sales
    SET GstPercent = @GstPercent,
        TaxAmount = ROUND(SaleAmount * @GstPercent / 100, 2),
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
    @EnteredUnitPrice           DECIMAL(18,2)  = NULL   -- price of one plan term per unit, only for open-price plans (price 0)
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
        UnitPrice = @unitPrice, UnitCost = @unitCost, ListAmount = @list, SaleAmount = @sale,
        DiscountAmount = @list - @sale, CostAmount = @costAmount,
        PriceFiscalYear = CASE WHEN @seatPriced = 1 THEN @fiscalYear END, PriceSeatRange = @seatRange,
        DurationUnit = @unit, DurationCount = @count, StartDate = @StartDate, RenewalDate = @renewal, Notes = @Notes,
        GstPercent = @GstPercent, TaxAmount = ROUND(@sale * @GstPercent / 100, 2), FreeMonths = @free,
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

-- ---- StoredProcedures/usp_Sale_GetPaged.sql ----
-- One page of sales for a sales user, plus totals.
--   @Scope 'mine': sales made by @SalesUserId.
--   @Scope 'team': sales made by the people @SalesUserId manages (the sale's ManagerId); @SellerPublicId narrows to one person.
-- @Search is a ready LIKE pattern ('\' escape) matched against sale number, company, product and the lead number the
-- order was made from; @Status is Active / Cancelled / NULL.
-- @SoldFrom / @SoldTo filter on the date the sale was recorded (UTC). @SortBy: soldAt, saleNumber, customer, product, saleAmount, renewalDate.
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
      AND (@Status IS NULL OR s.Status = @Status)
      AND (@fromUtc IS NULL OR s.CreatedAtUtc >= @fromUtc)
      AND (@toUtc IS NULL OR s.CreatedAtUtc < @toUtc)
      AND (@Search IS NULL OR s.SaleNumber LIKE @Search ESCAPE '\' OR cu.Name LIKE @Search ESCAPE '\' OR p.Name LIKE @Search ESCAPE '\'
           OR EXISTS (SELECT 1 FROM dbo.Leads l WHERE l.SaleId = s.Id AND l.LeadNumber LIKE @Search ESCAPE '\'))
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
           s.FreeMonths, s.TotalAmount, ld.LeadNumber, ld.PublicId AS LeadPublicId
    FROM dbo.Sales s
    LEFT JOIN dbo.OrderTrackingStatuses ts ON ts.Id = s.TrackingStatusId
    OUTER APPLY (SELECT TOP 1 l.LeadNumber, l.PublicId FROM dbo.Leads l WHERE l.SaleId = s.Id) ld
    JOIN dbo.Customers cu ON cu.Id = s.CustomerId
    JOIN dbo.ProductCategories c ON c.Id = s.CategoryId
    JOIN dbo.Products p ON p.Id = s.ProductId
    JOIN dbo.ProductPlans pl ON pl.Id = s.PlanId
    LEFT JOIN dbo.ProductModules pm ON pm.Id = s.ModuleId
    JOIN dbo.SalesUsers su ON su.Id = s.SalesUserId
    LEFT JOIN dbo.SalesUsers cb ON cb.Id = s.CancelledBySalesUserId
    WHERE ((@team = 0 AND s.SalesUserId = @SalesUserId) OR (@team = 1 AND s.ManagerId = @SalesUserId))
      AND (@sellerId IS NULL OR s.SalesUserId = @sellerId)
      AND (@Status IS NULL OR s.Status = @Status)
      AND (@fromUtc IS NULL OR s.CreatedAtUtc >= @fromUtc)
      AND (@toUtc IS NULL OR s.CreatedAtUtc < @toUtc)
      AND (@Search IS NULL OR s.SaleNumber LIKE @Search ESCAPE '\' OR cu.Name LIKE @Search ESCAPE '\' OR p.Name LIKE @Search ESCAPE '\'
           OR EXISTS (SELECT 1 FROM dbo.Leads l WHERE l.SaleId = s.Id AND l.LeadNumber LIKE @Search ESCAPE '\'))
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

-- ---- SeedData/015_Seed_SaaS_Products.sql (runs once) ----
IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'SeedData/015_Seed_SaaS_Products.sql')
BEGIN
-- 015: SaaS products from "Product Line" (Product / OEM -> Module / Solutions -> Plan -> Standard price).
--   Freshworks (code Freshworks; the earlier Freshdesk / FreshDesk product is renamed, code and name): modules IT Service,
--     Customer Service, CRM;
--     plans Growth 749, Pro 3,239, Enterprise 4,899 per user per month.
--   Zoho (new, code Zoho): modules Zoho Assist, Bigin, CRM, Directory, Mail, One, Workplace; plans Standard,
--     Professional, Enterprise, Ultimate with price 0 = no fixed price (Pre-Sales gives the price; the seller enters it
--     on the order form).
--   greytHR (code GreytHR, display name fixed): no modules; plans Growth and Premium with price 0 for now (Growth is
--     4,495 per month for the first 50 employees + 85 per additional employee; Premium is a custom price).
--   Costs are 0: set them in Admin > Product Catalog to see the margin. Logos are uploaded in the Admin Panel.
-- Safe to run again: only adds or renames what is missing / still has the old name.


DECLARE @saas BIGINT = (SELECT Id FROM dbo.ProductCategories WHERE Code = 'SaaS');
IF @saas IS NULL
BEGIN
    INSERT dbo.ProductCategories (Code, Name, Description, SortOrder) VALUES ('SaaS', N'SaaS', N'Software as a Service subscriptions', 1);
    SET @saas = SCOPE_IDENTITY();
END

-- ---- Products ----
UPDATE dbo.Products SET Code = 'Freshworks', Name = N'Freshworks', UpdatedAtUtc = SYSUTCDATETIME()
WHERE Code = 'FreshDesk' AND NOT EXISTS (SELECT 1 FROM dbo.Products WHERE Code = 'Freshworks');
IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE Code = 'Freshworks')
    INSERT dbo.Products (CategoryId, Code, Name, SortOrder) VALUES (@saas, 'Freshworks', N'Freshworks', 20);

UPDATE dbo.Products SET Name = N'greytHR', UpdatedAtUtc = SYSUTCDATETIME() WHERE Code = 'GreytHR' AND Name = N'GreytHR';
IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE Code = 'GreytHR')
    INSERT dbo.Products (CategoryId, Code, Name, SortOrder) VALUES (@saas, 'GreytHR', N'greytHR', 40);

IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE Code = 'Zoho')
    INSERT dbo.Products (CategoryId, Code, Name, SortOrder) VALUES (@saas, 'Zoho', N'Zoho', 30);

DECLARE @freshworks BIGINT = (SELECT Id FROM dbo.Products WHERE Code = 'Freshworks');
DECLARE @zoho BIGINT = (SELECT Id FROM dbo.Products WHERE Code = 'Zoho');
DECLARE @greythr BIGINT = (SELECT Id FROM dbo.Products WHERE Code = 'GreytHR');

-- ---- Plans (per user / employee for one month) ----
INSERT dbo.ProductPlans (ProductId, Name, Description, DurationUnit, DurationCount, Price, Cost, SortOrder)
SELECT v.ProductId, v.Name, v.Description, 'Month', 1, v.Price, 0, v.SortOrder
FROM (VALUES
        (@freshworks, N'Growth',       CAST(NULL AS NVARCHAR(1000)),                                            CAST(749  AS DECIMAL(18,2)), 1),
        (@freshworks, N'Pro',          NULL,                                                                     3239, 2),
        (@freshworks, N'Enterprise',   NULL,                                                                     4899, 3),
        (@zoho,       N'Standard',     N'Price from Pre-Sales as per actual cost.',                              0,    1),
        (@zoho,       N'Professional', N'Price from Pre-Sales as per actual cost.',                              0,    2),
        (@zoho,       N'Enterprise',   N'Price from Pre-Sales as per actual cost.',                              0,    3),
        (@zoho,       N'Ultimate',     N'Price from Pre-Sales as per actual cost.',                              0,    4),
        (@greythr,    N'Growth',       N'Rs. 4,495 per month for the first 50 employees; Rs. 85 per additional employee per month.', 0, 1),
        (@greythr,    N'Premium',      N'Custom price.',                                                         0,    2)
     ) AS v (ProductId, Name, Description, Price, SortOrder)
WHERE NOT EXISTS (SELECT 1 FROM dbo.ProductPlans pl WHERE pl.ProductId = v.ProductId AND pl.Name = v.Name);

-- ---- Module / Solutions ----
INSERT dbo.ProductModules (ProductId, Name, SortOrder)
SELECT v.ProductId, v.Name, v.SortOrder
FROM (VALUES
        (@freshworks, N'IT Service',        10),
        (@freshworks, N'Customer Service',  20),
        (@freshworks, N'CRM',               30),
        (@zoho,       N'Zoho Assist',       10),
        (@zoho,       N'Zoho Bigin',        20),
        (@zoho,       N'Zoho CRM',          30),
        (@zoho,       N'Zoho Directory',    40),
        (@zoho,       N'Zoho Mail',         50),
        (@zoho,       N'Zoho One',          60),
        (@zoho,       N'Zoho Workplace',    70)
     ) AS v (ProductId, Name, SortOrder)
WHERE NOT EXISTS (SELECT 1 FROM dbo.ProductModules m WHERE m.ProductId = v.ProductId AND m.Name = v.Name);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'SeedData/015_Seed_SaaS_Products.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'SeedData/015_Seed_SaaS_Products.sql', '87bbaee8ac0ed205ffc54e841144c59f43372ac15bac877e426c28a9a56ad188');
GO

-- ---- SeedData/016_Seed_GreytHR_Growth_Price.sql (runs once) ----
IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'SeedData/016_Seed_GreytHR_Growth_Price.sql')
BEGIN
-- 016: greytHR Growth gets its "base + extra" price (DDL 038): Rs. 4,495 per month for the first 50 employees and
--   Rs. 85 per month for each additional employee. Only changes the plan while it is still the open price (0) of 015.
UPDATE pl
SET Price = 4495, IncludedUnits = 50, ExtraUnitPrice = 85, ExtraUnitCost = ISNULL(pl.ExtraUnitCost, 0),
    Description = N'Rs. 4,495 per month for the first 50 employees; Rs. 85 per additional employee per month.',
    UpdatedAtUtc = SYSUTCDATETIME()
FROM dbo.ProductPlans pl
JOIN dbo.Products p ON p.Id = pl.ProductId
WHERE p.Code = 'GreytHR' AND pl.Name = N'Growth' AND pl.Price = 0 AND pl.IncludedUnits IS NULL;
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'SeedData/016_Seed_GreytHR_Growth_Price.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'SeedData/016_Seed_GreytHR_Growth_Price.sql', '36c001fac10a24a258977e17c5b6f80518645afa898ef4440368e9a080e920d3');
GO

-- ---- SeedData/017_Set_Plan_PriceTypes.sql (runs once) ----
IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'SeedData/017_Set_Plan_PriceTypes.sql')
BEGIN
-- 017: Price types (DDL 040) for plans added by seeds that run after DDL 040 (015 SaaS products, 016 greytHR Growth):
--   they were inserted with the default 'Fixed'. Same rule as DDL 040: seat ranges > base + extra > price 0 = open.
--   Only plans still marked 'Fixed' whose data says otherwise are changed.
UPDATE pl
SET PriceType = CASE WHEN EXISTS (SELECT 1 FROM dbo.ProductPlanSeatPrices sp WHERE sp.PlanId = pl.Id) THEN 'SeatRanges'
                     WHEN pl.IncludedUnits IS NOT NULL THEN 'BasePlusExtra'
                     ELSE 'Open' END
FROM dbo.ProductPlans pl
WHERE pl.PriceType = 'Fixed'
  AND (pl.Price = 0 OR pl.IncludedUnits IS NOT NULL OR EXISTS (SELECT 1 FROM dbo.ProductPlanSeatPrices sp WHERE sp.PlanId = pl.Id));
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'SeedData/017_Set_Plan_PriceTypes.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'SeedData/017_Set_Plan_PriceTypes.sql', '08a77b7194f49f7322373ada3e6c5a0af9ddec83bb04558c883228f973ade43b');
GO

-- ---- SeedData/018_Seed_Product_UnitNames.sql (runs once) ----
IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'SeedData/018_Seed_Product_UnitNames.sql')
BEGIN
-- 018: Unit names (DDL 042) from the Product Line price list: greytHR per employee, Freshworks and Zoho per user.
--   Other products keep the default "Seat". Only products without a unit name yet are changed.
UPDATE dbo.Products SET UnitName = N'Employee' WHERE Code = 'GreytHR' AND UnitName IS NULL;
UPDATE dbo.Products SET UnitName = N'User' WHERE Code IN ('Freshworks', 'Zoho') AND UnitName IS NULL;
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'SeedData/018_Seed_Product_UnitNames.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'SeedData/018_Seed_Product_UnitNames.sql', 'ecfc6ddae275466c0c508f7bba8930e0a7302159be47442da2d3236ca134774c');
GO

PRINT 'Release 2026-11-27 (modules, logos, open price, base + extra, SaaS products) applied.';
GO
