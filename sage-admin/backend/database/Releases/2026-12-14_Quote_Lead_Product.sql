-- =====================================================================================================
-- Sage release 2026-12-14: a quotation saved with "No lead" gives its new Proposal lead the quotation's product.
--   Proc      usp_LeadProduct_ForSale: the lead product (Lead lists) with the same name as the quotation's
--             price-list product.
--   Seed 025  leads made that way before today, still without a product, get it now (with a "View All Updates" line).
-- Run on the server's database after 2026-12-14_States_Cities.sql (BACK IT UP FIRST), then deploy the User API.
-- Safe to run twice: the fix runs only while it is not recorded in dbo.SchemaVersions.
-- =====================================================================================================
SET XACT_ABORT ON;
GO
-- ---- StoredProcedures/usp_LeadProduct_ForSale.sql ----
-- A quotation saved with "No lead" (User API, LeadFunctions.CreateForQuoteAsync) makes a Proposal lead: its product is
-- the lead product (dbo.LeadProducts, Admin Panel > Settings > Lead lists) with the same name as the quotation's
-- price-list product (dbo.Products). Names are compared without case. Returns its Id, or no row when there is none.
CREATE OR ALTER PROCEDURE dbo.usp_LeadProduct_ForSale
    @SalePublicId  UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1) lp.Id
    FROM dbo.Sales s
    JOIN dbo.Products p ON p.Id = COALESCE(s.ProductId, (SELECT pl.ProductId FROM dbo.ProductPlans pl WHERE pl.Id = s.PlanId))
    JOIN dbo.LeadProducts lp ON lp.Name = LTRIM(RTRIM(p.Name)) AND lp.IsActive = 1
    WHERE s.PublicId = @SalePublicId
    ORDER BY lp.Id;
END
GO

-- ---- SeedData/025_Fix_QuoteLeads_Product.sql (only once) ----
IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'SeedData/025_Fix_QuoteLeads_Product.sql')
BEGIN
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

    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'SeedData/025_Fix_QuoteLeads_Product.sql', '6212879b775e1517b0c003fc5bfe72986afa59281aa1ffbff1ef1269d518f470');
END
GO

SELECT l.LeadNumber, lp.Name AS Product FROM dbo.Leads l JOIN dbo.LeadProducts lp ON lp.Id = l.ProductId
WHERE EXISTS (SELECT 1 FROM dbo.Sales s WHERE s.QuoteLeadId = l.Id) ORDER BY l.LeadNumber;
PRINT 'Release 2026-12-14_Quote_Lead_Product applied.';
GO
