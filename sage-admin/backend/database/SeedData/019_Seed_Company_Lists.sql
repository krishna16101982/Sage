-- Starting values for the company page's drop-downs (DDL 045). Admins add, rename and turn off values in
-- Admin Panel > Settings > Lists. Added only when missing, so values changed by an admin are kept.
MERGE dbo.MasterValues AS t
USING (VALUES
    ('CompanyFor',   'I2K2',               N'i2k2',                10),
    ('ClientType',   'DIRECT',             N'Direct',              10),
    ('ClientType',   'DISTRIBUTOR',        N'Distributor',         20),
    ('Distributor',  'I2K2_INTERNAL',      N'i2k2 internal',       10),
    ('Industry',     'IT_SOFTWARE',        N'IT / Software',       10),
    ('Industry',     'MANUFACTURING',      N'Manufacturing',       20),
    ('Industry',     'HEALTHCARE',         N'Healthcare',          30),
    ('Industry',     'EDUCATION',          N'Education',           40),
    ('Industry',     'BFSI',               N'Banking / Finance',   50),
    ('Industry',     'RETAIL',             N'Retail / E-commerce', 60),
    ('Industry',     'OTHER',              N'Other',               1000),
    ('BusinessType', 'COMMERCIAL',         N'Commercial Business', 10),
    ('BusinessType', 'GOVERNMENT',         N'Government',          20),
    ('BusinessType', 'NON_PROFIT',         N'Non-Profit',          30),
    ('CustomerType', 'SMB',                N'SMB',                 10),
    ('CustomerType', 'ENTERPRISE',         N'Enterprise',          20)
) AS s (MasterType, Code, Name, SortOrder)
ON t.MasterType = s.MasterType AND t.Code = s.Code
WHEN NOT MATCHED THEN
    INSERT (MasterType, Code, Name, SortOrder) VALUES (s.MasterType, s.Code, s.Name, s.SortOrder);
GO
