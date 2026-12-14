-- Leads made automatically for a quotation saved with "No lead" (before 2026-12-14) got no product. Each lead with no
-- product and a quotation gets the lead product with the same name as the quotation's price-list product (the same rule
-- as usp_LeadProduct_ForSale), with a line in its "View All Updates" (by the lead's creator). Leads with a product are not touched.
SET NOCOUNT ON;

DECLARE @fix TABLE (LeadId BIGINT PRIMARY KEY, LeadProductId INT NOT NULL, ProductName NVARCHAR(100) NOT NULL, SalesUserId BIGINT NOT NULL);

INSERT @fix (LeadId, LeadProductId, ProductName, SalesUserId)
SELECT l.Id, m.LeadProductId, m.ProductName, COALESCE(l.CreatedBySalesUserId, l.GeneratedBySalesUserId)
FROM dbo.Leads l
CROSS APPLY (
    SELECT TOP (1) lp.Id AS LeadProductId, lp.Name AS ProductName
    FROM dbo.Sales s
    JOIN dbo.Products p ON p.Id = COALESCE(s.ProductId, (SELECT pl.ProductId FROM dbo.ProductPlans pl WHERE pl.Id = s.PlanId))
    JOIN dbo.LeadProducts lp ON lp.Name = LTRIM(RTRIM(p.Name)) AND lp.IsActive = 1
    WHERE s.QuoteLeadId = l.Id
    ORDER BY s.Id DESC, lp.Id
) m
WHERE l.ProductId IS NULL
  AND COALESCE(l.CreatedBySalesUserId, l.GeneratedBySalesUserId) IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.LeadProductLinks k WHERE k.LeadId = l.Id);

INSERT dbo.LeadProductLinks (LeadId, LeadProductId) SELECT LeadId, LeadProductId FROM @fix;

UPDATE l SET ProductId = f.LeadProductId FROM dbo.Leads l JOIN @fix f ON f.LeadId = l.Id;

INSERT dbo.LeadUpdates (LeadId, Kind, Field, OldValue, NewValue, SalesUserId)
SELECT f.LeadId, 'Changed', N'Products', NULL, f.ProductName, f.SalesUserId FROM @fix f;
GO
