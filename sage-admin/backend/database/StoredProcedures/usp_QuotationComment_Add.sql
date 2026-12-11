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
