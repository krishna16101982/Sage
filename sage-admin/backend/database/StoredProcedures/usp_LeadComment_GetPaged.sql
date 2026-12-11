-- User Panel > lead details page > Comments: one page of a lead's comments, newest first.
-- Raises 50404 when the lead is not found (or deleted).
CREATE OR ALTER PROCEDURE dbo.usp_LeadComment_GetPaged
    @LeadPublicId  UNIQUEIDENTIFIER,
    @Offset        INT = 0,
    @PageSize      INT = 10,
    @TotalCount    INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @leadId BIGINT = (SELECT Id FROM dbo.Leads WHERE PublicId = @LeadPublicId AND IsDeleted = 0);
    IF @leadId IS NULL
        THROW 50404, 'Lead not found', 1;

    SELECT @TotalCount = COUNT(*) FROM dbo.LeadComments WHERE LeadId = @leadId;

    SELECT c.Id, c.Comment, c.CreatedAtUtc, su.PublicId AS ByPublicId, CONCAT(su.FirstName, N' ', su.LastName) AS ByName
    FROM dbo.LeadComments c
    JOIN dbo.SalesUsers su ON su.Id = c.SalesUserId
    WHERE c.LeadId = @leadId
    ORDER BY c.Id DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO
