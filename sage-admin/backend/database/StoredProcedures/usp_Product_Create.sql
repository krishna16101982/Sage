-- Creates a product in a category. Raises 50404 (category not found), 50400 (category inactive) or
-- 50409 (code taken, or name taken within the category). Returns the new Id. Solution area and distributor (DDL 054) are
-- optional active list values; 50400 otherwise.
CREATE OR ALTER PROCEDURE dbo.usp_Product_Create
    @CategoryId  BIGINT,
    @Code        VARCHAR(50),
    @Name        NVARCHAR(100),
    @Description NVARCHAR(500) = NULL,
    @SortOrder   INT           = 0,
    @ActorUserId BIGINT        = NULL,
    @UnitName    NVARCHAR(30)  = NULL,  -- what it is counted in, singular (DDL 042); NULL = Seat
    @SolutionAreaId INT        = NULL,  -- MasterValues 'SolutionArea' (DDL 054)
    @DistributorId  INT        = NULL   -- MasterValues 'Distributor' (DDL 054)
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

    DECLARE @oldSolutionAreaId INT = NULL, @oldDistributorId INT = NULL;
    -- Solution area and distributor (DDL 054): optional; a value from its own list, and active unless the product
    -- already had it.
    IF @SolutionAreaId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.MasterValues WHERE Id = @SolutionAreaId AND MasterType = 'SolutionArea'
            AND (IsActive = 1 OR @SolutionAreaId = @oldSolutionAreaId))
        THROW 50400, 'Choose an active solution area', 1;
    IF @DistributorId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.MasterValues WHERE Id = @DistributorId AND MasterType = 'Distributor'
            AND (IsActive = 1 OR @DistributorId = @oldDistributorId))
        THROW 50400, 'Choose an active distributor', 1;

    INSERT dbo.Products (CategoryId, Code, Name, Description, SortOrder, IsActive, CreatedBy, UnitName, SolutionAreaId, DistributorId)
    VALUES (@CategoryId, @Code, @Name, @Description, @SortOrder, 1, @ActorUserId, NULLIF(LTRIM(RTRIM(@UnitName)), N''), @SolutionAreaId, @DistributorId);

    DECLARE @newId BIGINT = SCOPE_IDENTITY();

    COMMIT;

    SELECT @newId;
END
GO
