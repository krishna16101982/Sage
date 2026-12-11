-- =====================================================================================================
-- Sage release 2026-12-10: sales users kept in line with i2k2 at sign-in.
--   DDL 053  dbo.SalesUsers.I2k2UserId BIGINT NULL (unique when set): i2k2's user_id, saved at each sign-in through i2k2.
--   Proc     dbo.usp_SalesUser_SyncI2k2: saves the i2k2 user id and brings the name, role and manager in line with
--            i2k2's login answer; the old values go to dbo.AuditLogs (Action I2k2Sync).
--   Proc     dbo.usp_SalesUserHistory_GetPaged: Admin Panel > Sales users > History shows those changes.
-- Run once on the staging database (BACK IT UP FIRST), then deploy the User API and the Admin API.
-- Safe to run twice: the DDL checks before changing and is recorded in dbo.SchemaVersions so Deploy-Database.ps1 skips it.
-- =====================================================================================================
SET XACT_ABORT ON;
GO
-- ---- DDL/053_Alter_SalesUsers_I2k2UserId.sql ----
-- 053: The i2k2 user id of a sales user (user_id from i2k2's login, AuthenticationUserLogin.php), saved at each sign-in
--   through i2k2 (AuthSettings:LoginSource = CompanyApi). One Sage sales user per i2k2 user. Lets i2k2's manager_id be
--   matched to the Sage manager. NULL until the person signs in through i2k2.
IF COL_LENGTH(N'dbo.SalesUsers', N'I2k2UserId') IS NULL
    ALTER TABLE dbo.SalesUsers ADD I2k2UserId BIGINT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_SalesUsers_I2k2UserId' AND object_id = OBJECT_ID(N'dbo.SalesUsers'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_SalesUsers_I2k2UserId ON dbo.SalesUsers (I2k2UserId) WHERE I2k2UserId IS NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'DDL/053_Alter_SalesUsers_I2k2UserId.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'DDL/053_Alter_SalesUsers_I2k2UserId.sql', '79ac91ff0ab2063f93d9d1ddd07a89c1b79d0703b368559774651e9e14d83d8d');
GO

-- ---- StoredProcedures/usp_SalesUser_SyncI2k2.sql ----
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

-- ---- StoredProcedures/usp_SalesUserHistory_GetPaged.sql ----
-- Admin Panel > Sales users > History: one page of the audit rows about sales users (dbo.AuditLogs, EntityType SalesUser),
-- newest first, for one person (@SalesUserPublicId) or everyone. Paging happens here, never in the browser; the API turns
-- each row into the changes it records. Sign-ins and password changes are left out.
CREATE OR ALTER PROCEDURE dbo.usp_SalesUserHistory_GetPaged
    @SalesUserPublicId  UNIQUEIDENTIFIER = NULL,
    @Offset             INT              = 0,
    @PageSize           INT              = 20,
    @TotalCount         INT              OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @entityId NVARCHAR(100) = CASE WHEN @SalesUserPublicId IS NULL THEN NULL ELSE CAST(@SalesUserPublicId AS NVARCHAR(100)) END;

    SELECT @TotalCount = COUNT(*)
    FROM dbo.AuditLogs a
    WHERE a.EntityType = 'SalesUser'
      AND a.Action IN ('Create', 'Update', 'StatusChange', 'CreateTeamMember', 'TeamMemberStatus', 'CancelPermission', 'I2k2Sync')
      AND (@entityId IS NULL OR a.EntityId = @entityId)
    OPTION (RECOMPILE);

    SELECT a.CreatedAtUtc, a.Action, a.EntityId, a.OldValues, a.NewValues, a.ActorUserId,
           CONCAT(au.FirstName, N' ', au.LastName) AS AdminName,
           su.PublicId AS SalesUserId, CONCAT(su.FirstName, N' ', su.LastName) AS SalesUserName, su.Username
    FROM dbo.AuditLogs a
    LEFT JOIN dbo.AdminUsers au ON au.Id = a.ActorUserId
    LEFT JOIN dbo.SalesUsers su ON su.PublicId = TRY_CAST(a.EntityId AS UNIQUEIDENTIFIER)
    WHERE a.EntityType = 'SalesUser'
      AND a.Action IN ('Create', 'Update', 'StatusChange', 'CreateTeamMember', 'TeamMemberStatus', 'CancelPermission', 'I2k2Sync')
      AND (@entityId IS NULL OR a.EntityId = @entityId)
    ORDER BY a.Id DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
    OPTION (RECOMPILE);
END
GO

PRINT 'Release 2026-12-10_SalesUser_I2k2UserId applied.';
GO
