-- 043: The designation of a company's contact person (User Panel > Companies > Add / Edit, Admin Panel > Companies).
--   Choosing the company on the order form or a lead fills the contact's designation from it.
IF COL_LENGTH(N'dbo.Customers', N'ContactDesignation') IS NULL
    ALTER TABLE dbo.Customers ADD ContactDesignation NVARCHAR(100) NULL;
GO
