-- 040: How a plan is priced, chosen in Admin > Product Catalog (every product's price list can work differently):
--   Fixed          Price per unit for one plan term (e.g. Freshworks Growth Rs. 749 per user per month).
--   SeatRanges     The price per seat depends on how many seats, per Indian financial year (dbo.ProductPlanSeatPrices,
--                  e.g. LinkedIn Sales Navigator). Saving seat ranges sets this type.
--   Open           No fixed price: the seller enters the price on the order form (e.g. Zoho from Pre-Sales, greytHR Premium).
--   BasePlusExtra  Price for the first IncludedUnits units + ExtraUnitPrice for each unit above (DDL 038, greytHR Growth).
-- Existing plans get the type their data already means: seat ranges > base + extra > price 0 = open > fixed.
IF COL_LENGTH(N'dbo.ProductPlans', N'PriceType') IS NULL
BEGIN
    ALTER TABLE dbo.ProductPlans ADD PriceType VARCHAR(20) NOT NULL CONSTRAINT DF_ProductPlans_PriceType DEFAULT 'Fixed'
        CONSTRAINT CK_ProductPlans_PriceType CHECK (PriceType IN ('Fixed', 'SeatRanges', 'Open', 'BasePlusExtra'));
END
GO

UPDATE pl
SET PriceType = CASE WHEN EXISTS (SELECT 1 FROM dbo.ProductPlanSeatPrices sp WHERE sp.PlanId = pl.Id) THEN 'SeatRanges'
                     WHEN pl.IncludedUnits IS NOT NULL THEN 'BasePlusExtra'
                     WHEN pl.Price = 0 THEN 'Open'
                     ELSE 'Fixed' END
FROM dbo.ProductPlans pl
WHERE pl.PriceType = 'Fixed';
GO
