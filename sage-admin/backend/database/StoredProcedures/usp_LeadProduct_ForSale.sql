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
