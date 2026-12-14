-- Admin Panel > Settings > States and cities: adds (@Id NULL) or changes one city (DDL 059). The state must be active,
-- or the one the city already has. A city is turned off rather than deleted: companies keep its name.
-- Raises 50404 (not found), 50409 (the state already has a city with this name) or 50400. Returns the city's Id.
CREATE OR ALTER PROCEDURE dbo.usp_City_Save
    @Id           INT            = NULL,
    @StateId      INT,
    @Name         NVARCHAR(100),
    @IsActive     BIT            = 1,
    @ActorUserId  BIGINT         = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @Name = NULLIF(LTRIM(RTRIM(@Name)), N'');
    IF @Name IS NULL
        THROW 50400, 'Name is required', 1;

    BEGIN TRAN;

    IF @Id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Cities WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id)
        THROW 50404, 'City not found', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.States s WHERE s.Id = @StateId
            AND (s.IsActive = 1 OR EXISTS (SELECT 1 FROM dbo.Cities c WHERE c.Id = @Id AND c.StateId = @StateId)))
        THROW 50400, 'Choose an active state', 1;
    IF EXISTS (SELECT 1 FROM dbo.Cities WITH (UPDLOCK, HOLDLOCK) WHERE StateId = @StateId AND Name = @Name AND (@Id IS NULL OR Id <> @Id))
        THROW 50409, 'This state already has a city with this name', 1;

    IF @Id IS NULL
    BEGIN
        INSERT dbo.Cities (StateId, Name, IsActive, UpdatedBy) VALUES (@StateId, @Name, @IsActive, @ActorUserId);
        SET @Id = SCOPE_IDENTITY();
    END
    ELSE
        UPDATE dbo.Cities SET StateId = @StateId, Name = @Name, IsActive = @IsActive,
            UpdatedAtUtc = SYSUTCDATETIME(), UpdatedBy = @ActorUserId
        WHERE Id = @Id;

    COMMIT;

    SELECT CAST(@Id AS BIGINT);
END
GO
