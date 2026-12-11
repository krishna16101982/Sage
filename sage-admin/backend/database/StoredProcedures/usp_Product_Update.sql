-- Updates a product (the code never changes). The product may move to another category, but not into an inactive one.
-- Raises 50404 (product or category not found), 50400 (target category inactive) or 50409 (name taken in the category).
-- Solution area and distributor (DDL 054) are optional list values (an inactive one only if the product already had it).
CREATE OR ALTER PROCEDURE dbo.usp_Product_Update
    @Id          BIGINT,
    @CategoryId  BIGINT,
    @Name        NVARCHAR(100),
    @Description NVARCHAR(500) = NULL,
    @SortOrder   INT,
    @IsActive    BIT,
    @ActorUserId BIGINT        = NULL,
    @UnitName    NVARCHAR(30)  = NULL,  -- what it is counted in, singular (DDL 042); NULL = Seat
    @SolutionAreaId INT        = NULL,  -- MasterValues 'SolutionArea' (DDL 054)
    @DistributorId  INT        = NULL   -- MasterValues 'Distributor' (DDL 054)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRAN;

    DECLARE @oldCategoryId BIGINT, @oldSolutionAreaId INT, @oldDistributorId INT;
    SELECT @oldCategoryId = CategoryId, @oldSolutionAreaId = SolutionAreaId, @oldDistributorId = DistributorId
    FROM dbo.Products WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id;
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

    -- Solution area and distributor (DDL 054): optional; a value from its own list, and active unless the product
    -- already had it.
    IF @SolutionAreaId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.MasterValues WHERE Id = @SolutionAreaId AND MasterType = 'SolutionArea'
            AND (IsActive = 1 OR @SolutionAreaId = @oldSolutionAreaId))
        THROW 50400, 'Choose an active solution area', 1;
    IF @DistributorId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.MasterValues WHERE Id = @DistributorId AND MasterType = 'Distributor'
            AND (IsActive = 1 OR @DistributorId = @oldDistributorId))
        THROW 50400, 'Choose an active distributor', 1;

    UPDATE dbo.Products
    SET CategoryId = @CategoryId, Name = @Name, Description = @Description, SortOrder = @SortOrder, IsActive = @IsActive,
        UnitName = NULLIF(LTRIM(RTRIM(@UnitName)), N''), SolutionAreaId = @SolutionAreaId, DistributorId = @DistributorId,
        UpdatedAtUtc = SYSUTCDATETIME(), UpdatedBy = @ActorUserId
    WHERE Id = @Id;

    COMMIT;

    SELECT CAST(1 AS BIGINT);
END
GO
