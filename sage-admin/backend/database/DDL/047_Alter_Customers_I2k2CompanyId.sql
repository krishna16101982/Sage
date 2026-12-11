-- 047: A company added in the User Panel is created in i2k2 first (addCompanyDetails.php), then saved in Sage with the
--   company id i2k2 gave it (last_insert_companyid). One Sage company per i2k2 company. Companies added before this, or
--   while the User API signs in with Sage passwords (AuthSettings:LoginSource = Database), have none.
IF COL_LENGTH(N'dbo.Customers', N'I2k2CompanyId') IS NULL
    ALTER TABLE dbo.Customers ADD I2k2CompanyId BIGINT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Customers_I2k2CompanyId' AND object_id = OBJECT_ID(N'dbo.Customers'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_Customers_I2k2CompanyId ON dbo.Customers (I2k2CompanyId) WHERE I2k2CompanyId IS NOT NULL;
GO
