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
