-- 042: What a product is counted in on the order form, singular (e.g. greytHR "Employee", Freshworks / Zoho "User").
--   Shown as the quantity label ("Employees"), in "per employee" and in the base + extra price note. NULL = "Seat".
IF COL_LENGTH(N'dbo.Products', N'UnitName') IS NULL
    ALTER TABLE dbo.Products ADD UnitName NVARCHAR(30) NULL;
GO
