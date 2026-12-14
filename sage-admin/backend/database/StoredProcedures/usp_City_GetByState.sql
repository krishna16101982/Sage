-- The User Panel's City drop-down: the active cities of one active state (DDL 059), by name.
CREATE OR ALTER PROCEDURE dbo.usp_City_GetByState
    @StateId  INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT c.Id, c.Name
    FROM dbo.Cities c
    JOIN dbo.States s ON s.Id = c.StateId
    WHERE c.StateId = @StateId AND c.IsActive = 1 AND s.IsActive = 1
    ORDER BY c.Name;
END
GO
