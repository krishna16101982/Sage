-- 018: Unit names (DDL 042) from the Product Line price list: greytHR per employee, Freshworks and Zoho per user.
--   Other products keep the default "Seat". Only products without a unit name yet are changed.
UPDATE dbo.Products SET UnitName = N'Employee' WHERE Code = 'GreytHR' AND UnitName IS NULL;
UPDATE dbo.Products SET UnitName = N'User' WHERE Code IN ('Freshworks', 'Zoho') AND UnitName IS NULL;
GO
