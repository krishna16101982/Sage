-- Admin Panel > Settings > States and cities: one page of cities (DDL 059), by state then name. Filters: one state,
-- a name search (@Search is a LIKE pattern, already escaped), Active / Inactive. Paging happens here, never in the browser.
-- UsedBy = companies whose saved state and city are this one's names. @Id: just that city (the API reads a saved one back).
CREATE OR ALTER PROCEDURE dbo.usp_City_GetPaged
    @Id          INT            = NULL,
    @StateId     INT            = NULL,
    @Search      NVARCHAR(210)  = NULL,
    @Status      VARCHAR(10)    = NULL,
    @Offset      INT            = 0,
    @PageSize    INT            = 20,
    @TotalCount  INT            OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT @TotalCount = COUNT(*)
    FROM dbo.Cities c
    WHERE (@Id IS NULL OR c.Id = @Id)
      AND (@StateId IS NULL OR c.StateId = @StateId)
      AND (@Search IS NULL OR c.Name LIKE @Search ESCAPE '\')
      AND (@Status IS NULL OR c.IsActive = CASE WHEN @Status = 'Active' THEN 1 ELSE 0 END)
    OPTION (RECOMPILE);

    SELECT c.Id, c.StateId, s.Name AS StateName, s.IsActive AS StateIsActive, c.Name, c.IsActive, c.UpdatedAtUtc,
           (SELECT COUNT(*) FROM dbo.Customers cu WHERE cu.State = s.Name AND cu.City = c.Name) AS UsedBy
    FROM dbo.Cities c
    JOIN dbo.States s ON s.Id = c.StateId
    WHERE (@Id IS NULL OR c.Id = @Id)
      AND (@StateId IS NULL OR c.StateId = @StateId)
      AND (@Search IS NULL OR c.Name LIKE @Search ESCAPE '\')
      AND (@Status IS NULL OR c.IsActive = CASE WHEN @Status = 'Active' THEN 1 ELSE 0 END)
    ORDER BY s.Name, c.Name, c.Id
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
    OPTION (RECOMPILE);
END
GO
