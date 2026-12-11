-- 053: The i2k2 user id of a sales user (user_id from i2k2's login, AuthenticationUserLogin.php), saved at each sign-in
--   through i2k2 (AuthSettings:LoginSource = CompanyApi). One Sage sales user per i2k2 user. Lets i2k2's manager_id be
--   matched to the Sage manager. NULL until the person signs in through i2k2.
IF COL_LENGTH(N'dbo.SalesUsers', N'I2k2UserId') IS NULL
    ALTER TABLE dbo.SalesUsers ADD I2k2UserId BIGINT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_SalesUsers_I2k2UserId' AND object_id = OBJECT_ID(N'dbo.SalesUsers'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_SalesUsers_I2k2UserId ON dbo.SalesUsers (I2k2UserId) WHERE I2k2UserId IS NOT NULL;
GO
