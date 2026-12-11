-- Order forms list: changes an order's tracking status (Draft, Sent to DocuSign, Signed; DDL 036) without opening it.
-- The seller or the seller's manager, for an active order saved with the order form. Cancelled is not set here: the API
-- cancels the sale (manager) or sends a cancellation request (sales person) instead. A quotation waiting for approval
-- is tracked the same way (its document is sent and signed, then approved); a rejected one is not, nor an approved one
-- (it stays Signed; only comments are added after that, or the order is cancelled).
-- Raises 50404 (not found) or 50400. Returns the sale's PublicId.
CREATE OR ALTER PROCEDURE dbo.usp_SaleOrder_SetTracking
    @SalePublicId      UNIQUEIDENTIFIER,
    @SalesUserId       BIGINT,
    @TrackingStatusId  INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @saleId BIGINT, @status VARCHAR(20), @hasOrderForm BIT;
    SELECT @saleId = Id, @status = Status, @hasOrderForm = CASE WHEN BillingFrequencyId IS NOT NULL THEN 1 ELSE 0 END
    FROM dbo.Sales
    WHERE PublicId = @SalePublicId AND (SalesUserId = @SalesUserId OR ManagerId = @SalesUserId);
    IF @saleId IS NULL
        THROW 50404, 'Sale not found', 1;
    IF @hasOrderForm = 0
        THROW 50400, 'Only orders saved with the New order form have a tracking status', 1;
    IF @status <> 'Active'
        THROW 50400, 'A cancelled order cannot change its tracking status', 1;
    IF EXISTS (SELECT 1 FROM dbo.Sales WHERE Id = @saleId AND QuoteStatus = 'Rejected')
        THROW 50400, 'A rejected quotation cannot change its tracking status', 1;
    IF EXISTS (SELECT 1 FROM dbo.Sales WHERE Id = @saleId AND QuoteStatus = 'Approved')
        THROW 50400, 'An approved quotation stays Signed: add a comment instead', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.OrderTrackingStatuses WHERE Id = @TrackingStatusId AND Code <> 'CANCELLED')
        THROW 50400, 'Choose Draft, Sent to DocuSign or Signed', 1;

    DECLARE @oldTracking INT = (SELECT TrackingStatusId FROM dbo.Sales WHERE Id = @saleId);
    UPDATE dbo.Sales SET TrackingStatusId = @TrackingStatusId WHERE Id = @saleId;
    -- "View all updates": who changed it and when (DDL 058).
    IF ISNULL(@oldTracking, 0) <> @TrackingStatusId
        INSERT dbo.QuotationUpdates (SaleId, Kind, OldValue, NewValue, SalesUserId)
        SELECT @saleId, 'Tracking', o.Name, n.Name, @SalesUserId
        FROM dbo.OrderTrackingStatuses n LEFT JOIN dbo.OrderTrackingStatuses o ON o.Id = @oldTracking
        WHERE n.Id = @TrackingStatusId;
    SELECT @SalePublicId;
END
GO
