-- The category of each lead product (DDL 055), by name: the SaaS products and the Cyber Security OEMs (SeedData/022).
-- Only lead products with no category yet, so a category an admin chose later is kept.
UPDATE lp
SET CategoryId = c.Id
FROM dbo.LeadProducts lp
JOIN (VALUES
    (N'LinkedIn Sales Nav', 'SaaS'), (N'greytHR', 'SaaS'), (N'Freshworks', 'SaaS'), (N'Zoho', 'SaaS'),
    (N'CrowdStrike', 'CyberSecurity'), (N'Checkpoint', 'CyberSecurity'), (N'Proofpoint', 'CyberSecurity'), (N'Netskope', 'CyberSecurity'),
    (N'HALTDOS', 'CyberSecurity'), (N'TTBS', 'CyberSecurity'), (N'Threatcop', 'CyberSecurity')
) AS s (Name, CategoryCode) ON s.Name = lp.Name
JOIN dbo.ProductCategories c ON c.Code = s.CategoryCode
WHERE lp.CategoryId IS NULL;
GO
