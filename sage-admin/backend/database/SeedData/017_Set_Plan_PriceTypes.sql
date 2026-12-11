-- 017: Price types (DDL 040) for plans added by seeds that run after DDL 040 (015 SaaS products, 016 greytHR Growth):
--   they were inserted with the default 'Fixed'. Same rule as DDL 040: seat ranges > base + extra > price 0 = open.
--   Only plans still marked 'Fixed' whose data says otherwise are changed.
UPDATE pl
SET PriceType = CASE WHEN EXISTS (SELECT 1 FROM dbo.ProductPlanSeatPrices sp WHERE sp.PlanId = pl.Id) THEN 'SeatRanges'
                     WHEN pl.IncludedUnits IS NOT NULL THEN 'BasePlusExtra'
                     ELSE 'Open' END
FROM dbo.ProductPlans pl
WHERE pl.PriceType = 'Fixed'
  AND (pl.Price = 0 OR pl.IncludedUnits IS NOT NULL OR EXISTS (SELECT 1 FROM dbo.ProductPlanSeatPrices sp WHERE sp.PlanId = pl.Id));
GO
