-- The sales users whose leads @ActorSalesUserId sees in the User Panel: themselves, and for a sales manager every sales
-- person whose manager they are (SalesUsers.ManagerId, as it is now). A lead is seen when one of these people created
-- it, generated it or is assigned to it (usp_Lead_GetPaged, usp_Lead_Summary).
CREATE OR ALTER FUNCTION dbo.fn_SalesUserCircle (@ActorSalesUserId BIGINT)
RETURNS TABLE
AS
RETURN
    SELECT u.Id FROM dbo.SalesUsers u WHERE u.Id = @ActorSalesUserId OR u.ManagerId = @ActorSalesUserId;
GO
