-- User Panel > lead details page > Comments: any active sales user can comment on a lead that is not deleted (every
-- sales user sees every lead). The comment is also listed in "View All Updates" (dbo.LeadUpdates, Kind 'Comment').
-- Raises 50404 (lead not found) or 50400. Returns the new comment's Id.
CREATE OR ALTER PROCEDURE dbo.usp_LeadComment_Add
    @LeadPublicId      UNIQUEIDENTIFIER,
    @ActorSalesUserId  BIGINT,
    @Comment           NVARCHAR(2000)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.SalesUsers WHERE Id = @ActorSalesUserId AND IsDeleted = 0 AND Status = 'Active')
        THROW 50400, 'Your account is not active', 1;
    DECLARE @leadId BIGINT = (SELECT Id FROM dbo.Leads WHERE PublicId = @LeadPublicId AND IsDeleted = 0);
    IF @leadId IS NULL
        THROW 50404, 'Lead not found', 1;
    SET @Comment = NULLIF(LTRIM(RTRIM(@Comment)), N'');
    IF @Comment IS NULL
        THROW 50400, 'Write a comment', 1;

    BEGIN TRAN;
    INSERT dbo.LeadComments (LeadId, Comment, SalesUserId) VALUES (@leadId, @Comment, @ActorSalesUserId);
    DECLARE @id BIGINT = SCOPE_IDENTITY();
    INSERT dbo.LeadUpdates (LeadId, Kind, NewValue, SalesUserId) VALUES (@leadId, 'Comment', @Comment, @ActorSalesUserId);
    UPDATE dbo.Leads SET UpdatedBySalesUserId = @ActorSalesUserId, UpdatedAtUtc = SYSUTCDATETIME() WHERE Id = @leadId;
    COMMIT;

    SELECT @id;
END
GO
