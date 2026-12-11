-- 049: The order form's Sale Price and One Time Charge (OTC).
--   PriceListUnitPrice  the price list's unit price for the paid term, shown only. UnitPrice now holds the Sale Price
--                       (the price list's by default, the seller may change it, never 0): ListAmount = UnitPrice x
--                       Quantity and the discount applies to it. NULL (orders saved before this) = UnitPrice.
--   OtcAmount           one amount per order, added before GST: TaxAmount = (SaleAmount + OtcAmount) x GST.
--   TotalAmount         recomputed: SaleAmount + OtcAmount + TaxAmount (was SaleAmount + TaxAmount).
IF COL_LENGTH(N'dbo.Sales', N'PriceListUnitPrice') IS NULL
    ALTER TABLE dbo.Sales ADD PriceListUnitPrice DECIMAL(18,2) NULL;
GO

IF COL_LENGTH(N'dbo.Sales', N'OtcAmount') IS NULL
    ALTER TABLE dbo.Sales ADD OtcAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Sales_OtcAmount DEFAULT 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Sales_OtcAmount')
    ALTER TABLE dbo.Sales ADD CONSTRAINT CK_Sales_OtcAmount CHECK (OtcAmount >= 0);
GO

IF NOT EXISTS (SELECT 1 FROM sys.computed_columns
               WHERE object_id = OBJECT_ID(N'dbo.Sales') AND name = N'TotalAmount' AND definition LIKE N'%OtcAmount%')
BEGIN
    ALTER TABLE dbo.Sales DROP COLUMN TotalAmount;
    ALTER TABLE dbo.Sales ADD TotalAmount AS (SaleAmount + OtcAmount + TaxAmount) PERSISTED;
END
GO
