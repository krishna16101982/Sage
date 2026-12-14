-- =====================================================================================================
-- Sage release 2026-12-14: Admin Panel > Settings > User Panel > "User Panel sign-in" (Sage database or i2k2 company
-- API), changeable any time; the User API reads it within 30 seconds.
--   Proc      usp_Setting_GetValue.
--   Seed 026  the setting Auth.LoginSource, starting as Database.
-- Run on the server's database after the other 2026-12-14 scripts (BACK IT UP FIRST), then deploy the User API and both
-- panels. Remove "LoginSource" from the User API's appsettings.Local.json, or it keeps overriding this setting.
-- Safe to run twice: recorded in dbo.SchemaVersions, and the setting is added only when missing.
-- =====================================================================================================
SET XACT_ABORT ON;
GO
-- ---- StoredProcedures/usp_Setting_GetValue.sql ----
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

-- ---- SeedData/026_Seed_LoginSource_Setting.sql ----
-- Admin Panel > Settings > User Panel: where the User Panel signs in, searches companies and adds them. "Database" =
-- Sage's own (sales users' Sage passwords, Sage's company list, State / City from Settings > States and cities);
-- "CompanyApi" = the i2k2 company API (needs the CompanyApi settings in the User API's appsettings.Local.json and
-- companyapi-endpoints.json). The User API reads it again within 30 seconds of a change; a User API whose settings file
-- sets AuthSettings:LoginSource uses that instead. The Settings page shows the Pattern's two values as a drop-down.
-- Starts as Database (what the server uses on 2026-12-14). Added only when missing.
IF NOT EXISTS (SELECT 1 FROM dbo.Settings WHERE SettingKey = 'Auth.LoginSource')
    INSERT dbo.Settings (SettingKey, SettingValue, ValueType, Description, Category, Label, SortOrder, MaxLength, Pattern)
    VALUES ('Auth.LoginSource', N'Database', 'string',
            N'Where sales users sign in, search companies and add them: Sage database, or the i2k2 company API. A change applies within a minute; people signed in now should sign out and in again.',
            N'User Panel', N'User Panel sign-in', 10, 20, N'^(Database|CompanyApi)$');
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'SeedData/026_Seed_LoginSource_Setting.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'SeedData/026_Seed_LoginSource_Setting.sql', 'dd3f611715d03118037d952add04e774786db493a9d7a9239cdf94ceabcd58cc');
GO

SELECT SettingKey, SettingValue, Category, Label FROM dbo.Settings WHERE SettingKey = 'Auth.LoginSource';
PRINT 'Release 2026-12-14_LoginSource_Setting applied.';
GO
