-- One setting's value (dbo.Settings), e.g. Auth.LoginSource: where the User Panel signs in, searches companies and adds
-- them (Admin Panel > Settings > User Panel). No row when the key does not exist.
CREATE OR ALTER PROCEDURE dbo.usp_Setting_GetValue
    @SettingKey  VARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT SettingValue FROM dbo.Settings WHERE SettingKey = @SettingKey;
END
GO
