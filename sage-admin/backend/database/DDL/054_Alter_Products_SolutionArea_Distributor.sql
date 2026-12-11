-- 054: Cyber Security products (one per OEM / technology partner, e.g. CrowdStrike) carry two optional list values:
--   SolutionAreaId  the cybersecurity solution area (Endpoint Security, SIEM & SOAR, ...): a new list in dbo.MasterValues,
--                   MasterType 'SolutionArea' (Admin Panel > Settings > Lists). Starting values: SeedData/022.
--   DistributorId   the distributor ("Disti", e.g. iValue): the existing 'Distributor' list.
--   The product's Description holds its enterprise sales positioning. Products of other categories leave both empty.
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_MasterValues_Type' AND definition NOT LIKE '%SolutionArea%')
BEGIN
    ALTER TABLE dbo.MasterValues DROP CONSTRAINT CK_MasterValues_Type;
    ALTER TABLE dbo.MasterValues ADD CONSTRAINT CK_MasterValues_Type
        CHECK (MasterType IN ('BillingFrequency', 'BillingMethod', 'PaymentMethod', 'PaymentTerm', 'Currency',
                              'CompanyFor', 'ClientType', 'Distributor', 'Industry', 'BusinessType', 'CustomerType',
                              'PaidMonths', 'SolutionArea'));
END
GO

IF COL_LENGTH(N'dbo.Products', N'SolutionAreaId') IS NULL
    ALTER TABLE dbo.Products ADD SolutionAreaId INT NULL
        CONSTRAINT FK_Products_SolutionArea FOREIGN KEY REFERENCES dbo.MasterValues (Id);
GO

IF COL_LENGTH(N'dbo.Products', N'DistributorId') IS NULL
    ALTER TABLE dbo.Products ADD DistributorId INT NULL
        CONSTRAINT FK_Products_Distributor FOREIGN KEY REFERENCES dbo.MasterValues (Id);
GO
