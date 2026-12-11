-- 045: the full company page (as on the old portal).
--   Add company: pin code, PAN / CIN / TAN, industry, business type, type of customer, and the IT and finance contacts
--     (the primary contact / CEO stays in ContactPerson, ContactDesignation, Email and Phone).
--   Edit company only: company for (our selling company), client type, distributor, key account manager and account manager.
--   MonitoringContact: which contact gets the monitoring (Cacti / Zabbix) login: Primary, IT or Finance.
--   Every drop-down is a list in dbo.MasterValues (Admin Panel > Settings > Lists), so six new list types.
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_MasterValues_Type' AND definition NOT LIKE '%CustomerType%')
BEGIN
    ALTER TABLE dbo.MasterValues DROP CONSTRAINT CK_MasterValues_Type;
    ALTER TABLE dbo.MasterValues ADD CONSTRAINT CK_MasterValues_Type
        CHECK (MasterType IN ('BillingFrequency', 'BillingMethod', 'PaymentMethod', 'PaymentTerm', 'Currency',
                              'CompanyFor', 'ClientType', 'Distributor', 'Industry', 'BusinessType', 'CustomerType'));
END
GO

IF COL_LENGTH(N'dbo.Customers', N'Pincode') IS NULL
BEGIN
    ALTER TABLE dbo.Customers ADD
        Pincode                NVARCHAR(10)   NULL,
        PAN                    VARCHAR(10)    NULL,
        CIN                    VARCHAR(21)    NULL,
        TAN                    VARCHAR(10)    NULL,
        IndustryId             INT            NULL CONSTRAINT FK_Customers_Industry REFERENCES dbo.MasterValues (Id),
        BusinessTypeId         INT            NULL CONSTRAINT FK_Customers_BusinessType REFERENCES dbo.MasterValues (Id),
        CustomerTypeId         INT            NULL CONSTRAINT FK_Customers_CustomerType REFERENCES dbo.MasterValues (Id),
        ItContactName          NVARCHAR(150)  NULL,
        ItContactEmail         NVARCHAR(256)  NULL,
        ItContactPhone         NVARCHAR(20)   NULL,
        FinanceContactName     NVARCHAR(150)  NULL,
        FinanceContactEmail    NVARCHAR(256)  NULL,
        FinanceContactPhone    NVARCHAR(20)   NULL,
        MonitoringContact      VARCHAR(10)    NULL CONSTRAINT CK_Customers_MonitoringContact CHECK (MonitoringContact IN ('Primary', 'IT', 'Finance')),
        CompanyForId           INT            NULL CONSTRAINT FK_Customers_CompanyFor REFERENCES dbo.MasterValues (Id),
        ClientTypeId           INT            NULL CONSTRAINT FK_Customers_ClientType REFERENCES dbo.MasterValues (Id),
        DistributorId          INT            NULL CONSTRAINT FK_Customers_Distributor REFERENCES dbo.MasterValues (Id),
        KeyAccountManagerId    BIGINT         NULL CONSTRAINT FK_Customers_KeyAccountManager REFERENCES dbo.SalesUsers (Id),
        AccountManagerId       BIGINT         NULL CONSTRAINT FK_Customers_AccountManager REFERENCES dbo.SalesUsers (Id);
END
GO

-- PAN: 5 letters, 4 digits, 1 letter. TAN: 4 letters, 5 digits, 1 letter.
-- CIN: L/U, 5 digits (industry), 2 letters (state), 4 digits (year), 3 letters (company type), 6 digits.
IF OBJECT_ID(N'dbo.CK_Customers_PAN', N'C') IS NULL
    ALTER TABLE dbo.Customers ADD CONSTRAINT CK_Customers_PAN
        CHECK (PAN IS NULL OR PAN LIKE '[A-Z][A-Z][A-Z][A-Z][A-Z][0-9][0-9][0-9][0-9][A-Z]');
GO
IF OBJECT_ID(N'dbo.CK_Customers_TAN', N'C') IS NULL
    ALTER TABLE dbo.Customers ADD CONSTRAINT CK_Customers_TAN
        CHECK (TAN IS NULL OR TAN LIKE '[A-Z][A-Z][A-Z][A-Z][0-9][0-9][0-9][0-9][0-9][A-Z]');
GO
IF OBJECT_ID(N'dbo.CK_Customers_CIN', N'C') IS NULL
    ALTER TABLE dbo.Customers ADD CONSTRAINT CK_Customers_CIN
        CHECK (CIN IS NULL OR CIN LIKE '[LU][0-9][0-9][0-9][0-9][0-9][A-Z][A-Z][0-9][0-9][0-9][0-9][A-Z][A-Z][A-Z][0-9][0-9][0-9][0-9][0-9][0-9]');
GO
