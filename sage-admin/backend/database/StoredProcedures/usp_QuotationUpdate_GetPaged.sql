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
