-- 015: SaaS products from "Product Line" (Product / OEM -> Module / Solutions -> Plan -> Standard price).
--   Freshworks (code Freshworks; the earlier Freshdesk / FreshDesk product is renamed, code and name): modules IT Service,
--     Customer Service, CRM;
--     plans Growth 749, Pro 3,239, Enterprise 4,899 per user per month.
--   Zoho (new, code Zoho): modules Zoho Assist, Bigin, CRM, Directory, Mail, One, Workplace; plans Standard,
--     Professional, Enterprise, Ultimate with price 0 = no fixed price (Pre-Sales gives the price; the seller enters it
--     on the order form).
--   greytHR (code GreytHR, display name fixed): no modules; plans Growth and Premium with price 0 for now (Growth is
--     4,495 per month for the first 50 employees + 85 per additional employee; Premium is a custom price).
--   Costs are 0: set them in Admin > Product Catalog to see the margin. Logos are uploaded in the Admin Panel.
-- Safe to run again: only adds or renames what is missing / still has the old name.
SET NOCOUNT ON;

DECLARE @saas BIGINT = (SELECT Id FROM dbo.ProductCategories WHERE Code = 'SaaS');
IF @saas IS NULL
BEGIN
    INSERT dbo.ProductCategories (Code, Name, Description, SortOrder) VALUES ('SaaS', N'SaaS', N'Software as a Service subscriptions', 1);
    SET @saas = SCOPE_IDENTITY();
END

-- ---- Products ----
UPDATE dbo.Products SET Code = 'Freshworks', Name = N'Freshworks', UpdatedAtUtc = SYSUTCDATETIME()
WHERE Code = 'FreshDesk' AND NOT EXISTS (SELECT 1 FROM dbo.Products WHERE Code = 'Freshworks');
IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE Code = 'Freshworks')
    INSERT dbo.Products (CategoryId, Code, Name, SortOrder) VALUES (@saas, 'Freshworks', N'Freshworks', 20);

UPDATE dbo.Products SET Name = N'greytHR', UpdatedAtUtc = SYSUTCDATETIME() WHERE Code = 'GreytHR' AND Name = N'GreytHR';
IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE Code = 'GreytHR')
    INSERT dbo.Products (CategoryId, Code, Name, SortOrder) VALUES (@saas, 'GreytHR', N'greytHR', 40);

IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE Code = 'Zoho')
    INSERT dbo.Products (CategoryId, Code, Name, SortOrder) VALUES (@saas, 'Zoho', N'Zoho', 30);

DECLARE @freshworks BIGINT = (SELECT Id FROM dbo.Products WHERE Code = 'Freshworks');
DECLARE @zoho BIGINT = (SELECT Id FROM dbo.Products WHERE Code = 'Zoho');
DECLARE @greythr BIGINT = (SELECT Id FROM dbo.Products WHERE Code = 'GreytHR');

-- ---- Plans (per user / employee for one month) ----
INSERT dbo.ProductPlans (ProductId, Name, Description, DurationUnit, DurationCount, Price, Cost, SortOrder)
SELECT v.ProductId, v.Name, v.Description, 'Month', 1, v.Price, 0, v.SortOrder
FROM (VALUES
        (@freshworks, N'Growth',       CAST(NULL AS NVARCHAR(1000)),                                            CAST(749  AS DECIMAL(18,2)), 1),
        (@freshworks, N'Pro',          NULL,                                                                     3239, 2),
        (@freshworks, N'Enterprise',   NULL,                                                                     4899, 3),
        (@zoho,       N'Standard',     N'Price from Pre-Sales as per actual cost.',                              0,    1),
        (@zoho,       N'Professional', N'Price from Pre-Sales as per actual cost.',                              0,    2),
        (@zoho,       N'Enterprise',   N'Price from Pre-Sales as per actual cost.',                              0,    3),
        (@zoho,       N'Ultimate',     N'Price from Pre-Sales as per actual cost.',                              0,    4),
        (@greythr,    N'Growth',       N'Rs. 4,495 per month for the first 50 employees; Rs. 85 per additional employee per month.', 0, 1),
        (@greythr,    N'Premium',      N'Custom price.',                                                         0,    2)
     ) AS v (ProductId, Name, Description, Price, SortOrder)
WHERE NOT EXISTS (SELECT 1 FROM dbo.ProductPlans pl WHERE pl.ProductId = v.ProductId AND pl.Name = v.Name);

-- ---- Module / Solutions ----
INSERT dbo.ProductModules (ProductId, Name, SortOrder)
SELECT v.ProductId, v.Name, v.SortOrder
FROM (VALUES
        (@freshworks, N'IT Service',        10),
        (@freshworks, N'Customer Service',  20),
        (@freshworks, N'CRM',               30),
        (@zoho,       N'Zoho Assist',       10),
        (@zoho,       N'Zoho Bigin',        20),
        (@zoho,       N'Zoho CRM',          30),
        (@zoho,       N'Zoho Directory',    40),
        (@zoho,       N'Zoho Mail',         50),
        (@zoho,       N'Zoho One',          60),
        (@zoho,       N'Zoho Workplace',    70)
     ) AS v (ProductId, Name, SortOrder)
WHERE NOT EXISTS (SELECT 1 FROM dbo.ProductModules m WHERE m.ProductId = v.ProductId AND m.Name = v.Name);
GO
