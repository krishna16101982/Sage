-- 016: greytHR Growth gets its "base + extra" price (DDL 038): Rs. 4,495 per month for the first 50 employees and
--   Rs. 85 per month for each additional employee. Only changes the plan while it is still the open price (0) of 015.
UPDATE pl
SET Price = 4495, IncludedUnits = 50, ExtraUnitPrice = 85, ExtraUnitCost = ISNULL(pl.ExtraUnitCost, 0),
    Description = N'Rs. 4,495 per month for the first 50 employees; Rs. 85 per additional employee per month.',
    UpdatedAtUtc = SYSUTCDATETIME()
FROM dbo.ProductPlans pl
JOIN dbo.Products p ON p.Id = pl.ProductId
WHERE p.Code = 'GreytHR' AND pl.Name = N'Growth' AND pl.Price = 0 AND pl.IncludedUnits IS NULL;
GO
