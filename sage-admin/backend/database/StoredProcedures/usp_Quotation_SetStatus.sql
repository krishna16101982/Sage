-- Quotations (DDL 056): the seller or their manager sets a waiting (Pending) quotation to Approved or Rejected, once.
--   Approved or Rejected only once its document is Signed (tracking status, DDL 036).
--   Approved: the quotation gets an order number (SaleNumber S-yyyy-nnnnnn, the QT number is kept in QuoteNumber) and is
--   an order from now on (Order forms, totals, reports). It becomes its lead's order (Leads.SaleId) and the lead is Won.
--   Rejected: kept as a record; the lead can get a new quotation.
-- Logged in dbo.QuotationUpdates (who and when) and on the lead; @Comment (optional) is added as a comment.
-- Raises 50404 (not found / not yours) or 50400. Returns the sale's PublicId.
CREATE OR ALTER PROCEDURE dbo.usp_Quotation_SetStatus
    @SalePublicId      UNIQUEIDENTIFIER,
    @Status            VARCHAR(20),
    @ActorSalesUserId  BIGINT,
    @Comment           NVARCHAR(2000) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Status NOT IN ('Approved', 'Rejected')
        THROW 50400, 'Choose Approved or Rejected', 1;

    BEGIN TRAN;

    DECLARE @saleId BIGINT, @quoteStatus VARCHAR(20), @leadId BIGINT, @quoteNumber VARCHAR(20), @saleStatus VARCHAR(20), @trackingId INT;
    SELECT @saleId = Id, @quoteStatus = QuoteStatus, @leadId = QuoteLeadId, @quoteNumber = QuoteNumber, @saleStatus = Status, @trackingId = TrackingStatusId
    FROM dbo.Sales WITH (UPDLOCK, HOLDLOCK)
    WHERE PublicId = @SalePublicId AND (SalesUserId = @ActorSalesUserId OR ManagerId = @ActorSalesUserId);
    IF @saleId IS NULL
        THROW 50404, 'Quotation not found', 1;
    IF @quoteStatus IS NULL
        THROW 50400, 'This is an order, not a quotation', 1;
    IF @quoteStatus <> 'Pending'
        THROW 50400, 'This quotation was already approved or rejected', 1;
    IF @saleStatus <> 'Active'
        THROW 50400, 'This quotation is cancelled', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.OrderTrackingStatuses WHERE Id = @trackingId AND Code = 'SIGNED')
        THROW 50400, 'Approve or reject the quotation once its document is Signed (set its tracking status to Signed first)', 1;

    DECLARE @orderNumber VARCHAR(20) = NULL;
    IF @Status = 'Approved'
    BEGIN
        -- The order number, exactly as usp_Sale_Create makes it.
        DECLARE @n BIGINT = NEXT VALUE FOR dbo.SaleNumberSequence;
        DECLARE @digits VARCHAR(20) = CAST(@n AS VARCHAR(20));
        DECLARE @prefix VARCHAR(5) = (SELECT CAST(SettingValue AS VARCHAR(5)) FROM dbo.Settings WHERE SettingKey = 'Sales.SaleNumberPrefix');
        IF @prefix IS NULL OR @prefix = '' OR @prefix LIKE '%[^A-Z]%' COLLATE Latin1_General_CS_AS OR @prefix = 'QT' SET @prefix = 'S';
        SET @orderNumber = CONCAT(@prefix, '-', YEAR(SYSUTCDATETIME()), '-', CASE WHEN LEN(@digits) < 6 THEN RIGHT('000000' + @digits, 6) ELSE @digits END);
    END

    UPDATE dbo.Sales
    SET QuoteStatus = @Status, SaleNumber = ISNULL(@orderNumber, SaleNumber),
        QuoteDecidedAtUtc = SYSUTCDATETIME(), QuoteDecidedBySalesUserId = @ActorSalesUserId
    WHERE Id = @saleId;

    INSERT dbo.QuotationUpdates (SaleId, Kind, OldValue, NewValue, Note, SalesUserId)
    VALUES (@saleId, 'Status', 'Pending', @Status, @orderNumber, @ActorSalesUserId);
    DECLARE @clean NVARCHAR(2000) = NULLIF(LTRIM(RTRIM(@Comment)), N'');
    IF @clean IS NOT NULL
        INSERT dbo.QuotationUpdates (SaleId, Kind, NewValue, SalesUserId) VALUES (@saleId, 'Comment', @clean, @ActorSalesUserId);

    IF @leadId IS NOT NULL
    BEGIN
        INSERT dbo.LeadUpdates (LeadId, Kind, Field, NewValue, SalesUserId)
        VALUES (@leadId, 'Quote', CAST(@Status AS NVARCHAR(50)), @quoteNumber, @ActorSalesUserId);

        -- Approved: the lead's order, and the lead is Won (as when an order is made from a lead; both in "View All Updates").
        IF @Status = 'Approved'
        BEGIN
            UPDATE dbo.Leads SET SaleId = @saleId, UpdatedBySalesUserId = @ActorSalesUserId, UpdatedAtUtc = SYSUTCDATETIME()
            WHERE Id = @leadId AND SaleId IS NULL AND IsDeleted = 0;
            IF @@ROWCOUNT > 0
            BEGIN
                INSERT dbo.LeadUpdates (LeadId, Kind, NewValue, SalesUserId) VALUES (@leadId, 'Order', @orderNumber, @ActorSalesUserId);
                DECLARE @won INT = (SELECT Id FROM dbo.LeadStatuses WHERE Code = 'WON');
                DECLARE @oldStatusId INT = (SELECT StatusId FROM dbo.Leads WHERE Id = @leadId);
                IF @oldStatusId <> @won
                BEGIN
                    UPDATE dbo.Leads SET StatusId = @won WHERE Id = @leadId;
                    INSERT dbo.LeadUpdates (LeadId, Kind, Field, OldValue, NewValue, SalesUserId)
                    SELECT @leadId, 'Changed', N'Lead status', o.Name, w.Name, @ActorSalesUserId
                    FROM dbo.LeadStatuses o JOIN dbo.LeadStatuses w ON w.Id = @won
                    WHERE o.Id = @oldStatusId;
                END
            END
        END
    END

    COMMIT;

    SELECT @SalePublicId;
END
GO
