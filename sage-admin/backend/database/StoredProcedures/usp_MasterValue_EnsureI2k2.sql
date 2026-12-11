-- The Sage list value (dbo.MasterValues) for a value chosen from an i2k2 list on the Add company page (industry,
-- business type, type of customer), so the company keeps using Sage's lists (the Edit page, reports).
--   Found by its code (I2K2-<i2k2 id>), else by its name (a value an admin already added), else added at the end of
--   the list. A value found turned off is turned on again: i2k2 offers it, so it can be chosen.
-- Returns the MasterValues Id.
CREATE OR ALTER PROCEDURE dbo.usp_MasterValue_EnsureI2k2
    @MasterType  VARCHAR(30),
    @I2k2Id      NVARCHAR(20),
    @Name        NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @MasterType NOT IN ('Industry', 'BusinessType', 'CustomerType')
        THROW 50400, 'Only industry, business type and type of customer come from i2k2', 1;
    SET @Name = LTRIM(RTRIM(@Name));
    IF ISNULL(@Name, N'') = N'' OR ISNULL(LTRIM(RTRIM(@I2k2Id)), N'') = N''
        THROW 50400, 'The i2k2 list value has no id or name', 1;

    DECLARE @code VARCHAR(30) = LEFT(CONCAT('I2K2-', LTRIM(RTRIM(@I2k2Id))), 30);
    DECLARE @id INT;

    BEGIN TRAN;

    SELECT @id = Id FROM dbo.MasterValues WITH (UPDLOCK, HOLDLOCK) WHERE MasterType = @MasterType AND Code = @code;
    IF @id IS NULL
        SELECT @id = Id FROM dbo.MasterValues WITH (UPDLOCK, HOLDLOCK) WHERE MasterType = @MasterType AND Name = @Name;

    IF @id IS NULL
    BEGIN
        INSERT dbo.MasterValues (MasterType, Code, Name, SortOrder, IsDefault, IsActive)
        VALUES (@MasterType, @code, @Name,
                (SELECT ISNULL(MAX(SortOrder), 0) + 1 FROM dbo.MasterValues WITH (UPDLOCK, HOLDLOCK) WHERE MasterType = @MasterType),
                0, 1);
        SET @id = SCOPE_IDENTITY();
    END
    ELSE
        UPDATE dbo.MasterValues SET IsActive = 1, UpdatedAtUtc = SYSUTCDATETIME() WHERE Id = @id AND IsActive = 0;

    COMMIT;

    SELECT @id;
END
GO
