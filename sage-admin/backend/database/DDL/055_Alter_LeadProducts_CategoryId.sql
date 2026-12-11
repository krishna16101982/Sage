-- 055: A lead product (dbo.LeadProducts, Admin Panel > Settings > Lead lists) belongs to a product category
--   (dbo.ProductCategories: SaaS, Cyber Security, ...). The lead page asks for the category first and then lists only
--   its products. NULL = no category (listed under every category). Starting values: SeedData/023.
IF COL_LENGTH(N'dbo.LeadProducts', N'CategoryId') IS NULL
    ALTER TABLE dbo.LeadProducts ADD CategoryId BIGINT NULL
        CONSTRAINT FK_LeadProducts_Category FOREIGN KEY REFERENCES dbo.ProductCategories (Id);
GO
