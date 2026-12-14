-- Admin Panel > Settings > States and cities: adds (@Id NULL) or changes one state / union territory (DDL 059).
-- A state is turned off rather than deleted: companies keep its name, and its cities are no longer offered.
-- Raises 50404 (not found), 50409 (same name already in the list) or 50400. Returns the state's Id.
CREATE OR ALTER PROCEDURE dbo.usp_State_Save
    @Id           INT            = NULL,
    @Name         NVARCHAR(100),
    @SortOrder    INT            = 0,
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

    IF @Id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.States WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id)
        THROW 50404, 'State not found', 1;
    IF EXISTS (SELECT 1 FROM dbo.States WITH (UPDLOCK, HOLDLOCK) WHERE Name = @Name AND (@Id IS NULL OR Id <> @Id))
        THROW 50409, 'A state with this name already exists', 1;

    IF @Id IS NULL
    BEGIN
        INSERT dbo.States (Name, SortOrder, IsActive, UpdatedBy) VALUES (@Name, @SortOrder, @IsActive, @ActorUserId);
        SET @Id = SCOPE_IDENTITY();
    END
    ELSE
        UPDATE dbo.States SET Name = @Name, SortOrder = @SortOrder, IsActive = @IsActive,
            UpdatedAtUtc = SYSUTCDATETIME(), UpdatedBy = @ActorUserId
        WHERE Id = @Id;

    COMMIT;

    SELECT CAST(@Id AS BIGINT);
END
GO
