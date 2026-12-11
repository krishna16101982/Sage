-- 048: The order form's "Your i2k2 Networks POC", kept with the order when it is saved, so the PDF and Word file show the
--   same POC whoever downloads them later. Filled when the User API signs in through i2k2 (AuthSettings:LoginSource =
--   CompanyApi): the i2k2 manager's name and email when the i2k2 login gives them, else the signed-in user's own.
--   NULL (orders saved before this, or with Sage passwords): the seller's Sage manager, else the seller, as before.
IF COL_LENGTH(N'dbo.Sales', N'PocName') IS NULL
    ALTER TABLE dbo.Sales ADD PocName NVARCHAR(200) NULL;
GO

IF COL_LENGTH(N'dbo.Sales', N'PocEmail') IS NULL
    ALTER TABLE dbo.Sales ADD PocEmail NVARCHAR(256) NULL;
GO
