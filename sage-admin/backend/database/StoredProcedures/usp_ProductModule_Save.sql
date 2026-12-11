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
