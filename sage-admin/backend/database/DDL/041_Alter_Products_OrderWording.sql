-- 041: A product's own standard order form wording (Admin > Product Catalog > product > Order form wording).
--   JSON with any of: signReturnLine, signReturnInstruction, orderNotes, freeMonthNote, taxInformation,
--   signatureClauses, footer. A section that is missing or empty uses the general text of Settings (OrderForm.*).
--   The New order form starts from this text; the seller can still change it for one order.
IF COL_LENGTH(N'dbo.Products', N'OrderWording') IS NULL
    ALTER TABLE dbo.Products ADD OrderWording NVARCHAR(MAX) NULL
        CONSTRAINT CK_Products_OrderWording_Json CHECK (OrderWording IS NULL OR ISJSON(OrderWording) = 1);
GO
