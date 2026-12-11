-- Sign-in through i2k2: brings a sales user's record in line with i2k2's login answer.
--   I2k2UserId    i2k2's user_id (one Sage sales user per i2k2 user; left as is when another sales user already has it).
--   Name          i2k2's name: first word = FirstName, the rest = LastName (an empty name changes nothing).
--   Role          is_manager Yes = SalesManager (no manager), No = SalesPerson; a manager who still has active team
--                 members in Sage stays a manager (Admin Panel moves the team first).
--   Manager       manager_id = the Sage sales manager with that i2k2 user id; "0" / empty = no manager; an i2k2 id no
--                 Sage manager has yet (that manager has not signed in) leaves the manager as it is.
-- When anything changes, the old and new values go to dbo.AuditLogs (Action I2k2Sync, shown in Admin Panel > Sales
-- users > History) and PermissionVersion goes up so other sessions pick up the new role. Returns Changed and Notes.
CREATE OR ALTER PROCEDURE dbo.usp_SalesUser_SyncI2k2
    @SalesUserId    BIGINT,
    @I2k2UserId     BIGINT,
    @Name           NVARCHAR(200) = NULL,
    @IsManager      BIT,
    @ManagerI2k2Id  BIGINT        = NULL,   -- NULL or 0 = no manager in i2k2
    @IpAddress      VARCHAR(45)   = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRAN;

    DECLARE @first NVARCHAR(100), @last NVARCHAR(100), @email NVARCHAR(256), @role VARCHAR(20), @managerId BIGINT, @i2k2 BIGINT, @publicId UNIQUEIDENTIFIER;
    SELECT @first = FirstName, @last = LastName, @email = Email, @role = Role, @managerId = ManagerId, @i2k2 = I2k2UserId, @publicId = PublicId
    FROM dbo.SalesUsers WITH (UPDLOCK, HOLDLOCK) WHERE Id = @SalesUserId AND IsDeleted = 0;
    IF @publicId IS NULL
        THROW 50404, 'Sales user not found', 1;

    DECLARE @notes NVARCHAR(400) = N'';

    -- i2k2 user id.
    DECLARE @newI2k2 BIGINT = @i2k2;
    IF @I2k2UserId IS NOT NULL AND @I2k2UserId > 0
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.SalesUsers WITH (UPDLOCK, HOLDLOCK) WHERE I2k2UserId = @I2k2UserId AND Id <> @SalesUserId)
            SET @notes += N'i2k2 user ' + CAST(@I2k2UserId AS NVARCHAR(20)) + N' is already another sales user''s. ';
        ELSE
            SET @newI2k2 = @I2k2UserId;
    END

    -- Name.
    DECLARE @newFirst NVARCHAR(100) = @first, @newLast NVARCHAR(100) = @last;
    DECLARE @n NVARCHAR(200) = LTRIM(RTRIM(REPLACE(REPLACE(ISNULL(@Name, N''), CHAR(9), N' '), N'  ', N' ')));
    IF @n <> N''
    BEGIN
        DECLARE @space INT = CHARINDEX(N' ', @n);
        SET @newFirst = LEFT(CASE WHEN @space = 0 THEN @n ELSE LEFT(@n, @space - 1) END, 100);
        SET @newLast  = LEFT(CASE WHEN @space = 0 THEN N'' ELSE LTRIM(SUBSTRING(@n, @space + 1, 200)) END, 100);
    END

    -- Role and manager.
    DECLARE @newRole VARCHAR(20) = @role, @newManagerId BIGINT = @managerId;
    IF @IsManager = 1
        SELECT @newRole = 'SalesManager', @newManagerId = NULL;
    ELSE
    BEGIN
        IF @role = 'SalesManager' AND EXISTS (SELECT 1 FROM dbo.SalesUsers WHERE ManagerId = @SalesUserId AND IsDeleted = 0 AND Status = 'Active')
            SET @notes += N'i2k2 says not a manager, but the sales user still has a team in Sage: kept as a manager. ';
        ELSE
        BEGIN
            SET @newRole = 'SalesPerson';
            IF ISNULL(@ManagerI2k2Id, 0) = 0
                SET @newManagerId = NULL;
            ELSE
            BEGIN
                DECLARE @found BIGINT = (SELECT Id FROM dbo.SalesUsers WHERE I2k2UserId = @ManagerI2k2Id AND IsDeleted = 0 AND Role = 'SalesManager' AND Id <> @SalesUserId);
                IF @found IS NOT NULL SET @newManagerId = @found;
                ELSE SET @notes += N'i2k2 manager ' + CAST(@ManagerI2k2Id AS NVARCHAR(20)) + N' is not a Sage sales manager yet: manager kept. ';
            END
        END
    END

    DECLARE @changed BIT = CASE WHEN
            ISNULL(@newI2k2, -1) <> ISNULL(@i2k2, -1)
         OR CAST(@newFirst AS VARBINARY(200)) <> CAST(@first AS VARBINARY(200))
         OR CAST(@newLast AS VARBINARY(200)) <> CAST(@last AS VARBINARY(200))
         OR @newRole <> @role
         OR ISNULL(@newManagerId, -1) <> ISNULL(@managerId, -1)
        THEN 1 ELSE 0 END;

    IF @changed = 1
    BEGIN
        DECLARE @old NVARCHAR(MAX) = (
            SELECT @first AS FirstName, @last AS LastName, @email AS Email, @role AS Role, @i2k2 AS I2k2UserId,
                   (SELECT CONCAT(m.FirstName, N' ', m.LastName) FROM dbo.SalesUsers m WHERE m.Id = @managerId) AS ManagerName
            FOR JSON PATH, WITHOUT_ARRAY_WRAPPER, INCLUDE_NULL_VALUES);

        UPDATE dbo.SalesUsers
        SET I2k2UserId = @newI2k2, FirstName = @newFirst, LastName = @newLast, Role = @newRole, ManagerId = @newManagerId,
            PermissionVersion = PermissionVersion + CASE WHEN @newRole <> @role OR ISNULL(@newManagerId, -1) <> ISNULL(@managerId, -1) THEN 1 ELSE 0 END,
            UpdatedAtUtc = SYSUTCDATETIME()
        WHERE Id = @SalesUserId;

        DECLARE @new NVARCHAR(MAX) = (
            SELECT @newFirst AS FirstName, @newLast AS LastName, @email AS Email, @newRole AS Role, @newI2k2 AS I2k2UserId,
                   (SELECT CONCAT(m.FirstName, N' ', m.LastName) FROM dbo.SalesUsers m WHERE m.Id = @newManagerId) AS ManagerName,
                   N'i2k2 sign-in' AS SalesUserName
            FOR JSON PATH, WITHOUT_ARRAY_WRAPPER, INCLUDE_NULL_VALUES);

        INSERT dbo.AuditLogs (ActorUserId, Action, EntityType, EntityId, OldValues, NewValues, IpAddress)
        VALUES (NULL, 'I2k2Sync', 'SalesUser', CAST(@publicId AS NVARCHAR(100)), @old, @new, @IpAddress);
    END

    COMMIT;

    SELECT @changed AS Changed, NULLIF(RTRIM(@notes), N'') AS Notes;
END
GO
