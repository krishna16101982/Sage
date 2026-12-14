-- States and union territories (DDL 059). Admin Panel > Settings > States and cities (@ActiveOnly = 0: every state, with
-- how many cities it has and how many companies use it) and the User Panel's State drop-down (@ActiveOnly = 1).
CREATE OR ALTER PROCEDURE dbo.usp_State_GetAll
    @ActiveOnly  BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    SELECT s.Id, s.Name, s.SortOrder, s.IsActive, s.UpdatedAtUtc,
           (SELECT COUNT(*) FROM dbo.Cities c WHERE c.StateId = s.Id) AS CityCount,
           (SELECT COUNT(*) FROM dbo.Cities c WHERE c.StateId = s.Id AND c.IsActive = 1) AS ActiveCityCount,
           (SELECT COUNT(*) FROM dbo.Customers cu WHERE cu.State = s.Name) AS UsedBy
    FROM dbo.States s
    WHERE @ActiveOnly = 0 OR s.IsActive = 1
    ORDER BY s.SortOrder, s.Name;
END
GO
