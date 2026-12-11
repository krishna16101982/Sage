-- 050: the order form's "Paid months" drop-down comes from a list in dbo.MasterValues (Admin Panel > Settings > Lists),
--   MasterType 'PaidMonths': Code = the number of months (1 to 120), Name = what the drop-down shows, e.g.
--   "3 months (Quarterly)". Starting values: SeedData/020_Seed_PaidMonths.sql.
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_MasterValues_Type' AND definition NOT LIKE '%PaidMonths%')
BEGIN
    ALTER TABLE dbo.MasterValues DROP CONSTRAINT CK_MasterValues_Type;
    ALTER TABLE dbo.MasterValues ADD CONSTRAINT CK_MasterValues_Type
        CHECK (MasterType IN ('BillingFrequency', 'BillingMethod', 'PaymentMethod', 'PaymentTerm', 'Currency',
                              'CompanyFor', 'ClientType', 'Distributor', 'Industry', 'BusinessType', 'CustomerType',
                              'PaidMonths'));
END
GO
