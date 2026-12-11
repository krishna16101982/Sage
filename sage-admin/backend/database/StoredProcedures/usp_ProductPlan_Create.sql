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
