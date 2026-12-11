-- 039: Base + extra prices (DDL 038). Such an order's list / cost amount is exact (e.g. 4,495 + 20 x 85) while its
--   UnitPrice / UnitCost is the average per unit rounded to paise, so "amount = unit x quantity" can be off by a few
--   paise. The two checks keep that rule for every other order and allow it for orders with a PriceNote.
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Sales_ListAmount' AND parent_object_id = OBJECT_ID(N'dbo.Sales')
           AND definition NOT LIKE N'%PriceNote%')
BEGIN
    ALTER TABLE dbo.Sales DROP CONSTRAINT CK_Sales_ListAmount;
    ALTER TABLE dbo.Sales WITH CHECK ADD CONSTRAINT CK_Sales_ListAmount CHECK (ListAmount = UnitPrice * Quantity OR PriceNote IS NOT NULL);
END
GO

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Sales_CostAmount' AND parent_object_id = OBJECT_ID(N'dbo.Sales')
           AND definition NOT LIKE N'%PriceNote%')
BEGIN
    ALTER TABLE dbo.Sales DROP CONSTRAINT CK_Sales_CostAmount;
    ALTER TABLE dbo.Sales WITH CHECK ADD CONSTRAINT CK_Sales_CostAmount CHECK (CostAmount = UnitCost * Quantity OR PriceNote IS NOT NULL);
END
GO
