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
