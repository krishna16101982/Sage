-- User Panel > lead details page > "View All Updates": one page of a lead's history, newest first, one row per change
-- (Kind Created / Changed / Comment / Order; Field, OldValue and NewValue as people see them).
-- Raises 50404 when the lead is not found (or deleted).
CREATE OR ALTER PROCEDURE dbo.usp_LeadUpdate_GetPaged
    @LeadPublicId  UNIQUEIDENTIFIER,
    @Offset        INT = 0,
    @PageSize      INT = 20,
    @TotalCount    INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @leadId BIGINT = (SELECT Id FROM dbo.Leads WHERE PublicId = @LeadPublicId AND IsDeleted = 0);
    IF @leadId IS NULL
        THROW 50404, 'Lead not found', 1;

    SELECT @TotalCount = COUNT(*) FROM dbo.LeadUpdates WHERE LeadId = @leadId;

    SELECT u.Id, u.Kind, u.Field, u.OldValue, u.NewValue, u.CreatedAtUtc,
           su.PublicId AS ByPublicId, CONCAT(su.FirstName, N' ', su.LastName) AS ByName
    FROM dbo.LeadUpdates u
    JOIN dbo.SalesUsers su ON su.Id = u.SalesUserId
    WHERE u.LeadId = @leadId
    ORDER BY u.Id DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO
