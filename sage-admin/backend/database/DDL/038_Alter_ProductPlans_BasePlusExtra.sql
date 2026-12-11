-- 038: "Base + extra" price for a plan, e.g. greytHR Growth: Rs. 4,495 per month for the first 50 employees and
--   Rs. 85 per month for each additional employee.
--   ProductPlans.IncludedUnits   the plan's Price covers this many units (50); NULL = a normal per-unit price.
--   ProductPlans.ExtraUnitPrice  price of each unit above IncludedUnits (85), for one plan term.
--   ProductPlans.ExtraUnitCost   cost of each extra unit (the plan's Cost is the cost of the base block).
--   One plan term for Q units = Price + MAX(0, Q - IncludedUnits) x ExtraUnitPrice.
--   Sales.PriceNote: how an order's price was worked out, printed on the order form PDF / Word in place of a single unit
--   price ("Rs. 4,495 for the first 50 + Rs. 85 per additional unit, per 1 month"). NULL for normal prices.
IF COL_LENGTH(N'dbo.ProductPlans', N'IncludedUnits') IS NULL
    ALTER TABLE dbo.ProductPlans ADD IncludedUnits INT NULL, ExtraUnitPrice DECIMAL(18,2) NULL, ExtraUnitCost DECIMAL(18,2) NULL;
GO

IF COL_LENGTH(N'dbo.Sales', N'PriceNote') IS NULL
    ALTER TABLE dbo.Sales ADD PriceNote NVARCHAR(300) NULL;
GO
