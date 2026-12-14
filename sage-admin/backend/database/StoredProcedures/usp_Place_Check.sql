-- User Panel > Add company (sign-in from Sage's own database): is this state / city pair in the lists (DDL 059)?
-- Names are compared without case. Returns one row: StateName and CityName as the lists spell them (NULL = not an
-- active value; the city must be an active city of that state).
CREATE OR ALTER PROCEDURE dbo.usp_Place_Check
    @State  NVARCHAR(100),
    @City   NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @stateId INT, @stateName NVARCHAR(100), @cityName NVARCHAR(100);

    SELECT TOP (1) @stateId = s.Id, @stateName = s.Name
    FROM dbo.States s
    WHERE s.IsActive = 1 AND s.Name = LTRIM(RTRIM(@State));

    IF @stateId IS NOT NULL
        SELECT TOP (1) @cityName = c.Name
        FROM dbo.Cities c
        WHERE c.StateId = @stateId AND c.IsActive = 1 AND c.Name = LTRIM(RTRIM(@City));

    SELECT @stateName AS StateName, @cityName AS CityName;
END
GO
