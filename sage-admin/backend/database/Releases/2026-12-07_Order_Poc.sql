-- =====================================================================================================
-- Sage release 2026-12-07: the order form's POC kept with the order.
--   DDL 048  dbo.Sales.PocName NVARCHAR(200) NULL, dbo.Sales.PocEmail NVARCHAR(256) NULL: "Your i2k2 Networks POC" on
--            the order form, saved with the order when the User API signs in through i2k2 (the i2k2 manager, else the
--            signed-in user). NULL = as before (the seller's Sage manager, else the seller).
-- Run once on the staging database (BACK IT UP FIRST), after 2026-12-04_I2k2_Companies.sql, then deploy the User API.
-- Safe to run twice: the DDL checks before changing and is recorded in dbo.SchemaVersions so Deploy-Database.ps1 skips it.
-- =====================================================================================================
SET XACT_ABORT ON;
GO
-- ---- DDL/048_Alter_Sales_Poc.sql ----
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

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'DDL/048_Alter_Sales_Poc.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'DDL/048_Alter_Sales_Poc.sql', '22ec6b477a7cb2d93dd3c3bfde4519b51ea8275edc4a69fbc482a0261d478be9');
GO

PRINT 'Release 2026-12-07_Order_Poc applied.';
GO
