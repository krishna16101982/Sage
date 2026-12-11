-- 051: company names up to 255 characters (was 200). The two indexes on Name are dropped and created again around the
--   change, exactly as before (IX_Customers_Name from DDL 020, IX_Customers_City from DDL 027).
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Customers') AND name = N'Name' AND max_length < 510)
BEGIN
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Customers') AND name = N'IX_Customers_Name')
        DROP INDEX IX_Customers_Name ON dbo.Customers;
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Customers') AND name = N'IX_Customers_City')
        DROP INDEX IX_Customers_City ON dbo.Customers;
    ALTER TABLE dbo.Customers ALTER COLUMN Name NVARCHAR(255) NOT NULL;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Customers') AND name = N'IX_Customers_Name')
    CREATE NONCLUSTERED INDEX IX_Customers_Name ON dbo.Customers (Name);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Customers') AND name = N'IX_Customers_City')
    CREATE NONCLUSTERED INDEX IX_Customers_City ON dbo.Customers (City, Name) WHERE IsActive = 1;
GO
