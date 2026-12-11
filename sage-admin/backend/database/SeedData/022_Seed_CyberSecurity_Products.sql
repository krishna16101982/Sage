-- Cyber Security (category CyberSecurity, SeedData/002): the solution areas (DDL 054), the distributor iValue, and one
-- product per OEM / technology partner with its solution area, distributor and sales positioning (Description).
-- Added only when missing (by code), so what an admin changed later is kept. Plans and prices are added in
-- Admin Panel > Products. The OEMs are added to the lead page's product list too (dbo.LeadProducts).
MERGE dbo.MasterValues AS t
USING (VALUES
    ('SolutionArea', 'ENDPOINT_SECURITY', N'Endpoint Security',                 10),
    ('SolutionArea', 'SIEM_SOAR',         N'SIEM & SOAR',                       20),
    ('SolutionArea', 'DLP',               N'Data Loss Prevention (DLP)',        30),
    ('SolutionArea', 'ZTNA',              N'Zero Trust Network Access (ZTNA)',  40),
    ('SolutionArea', 'WAF_DDOS',          N'WAF, DDoS Protection',              50),
    ('SolutionArea', 'DPDP_PRIVACY',      N'DPDP / Data Privacy',               60),
    ('SolutionArea', 'TDMARC_TLMS_TSAT',  N'TDMARC, TLMS, TSAT',                70),
    ('Distributor',  'IVALUE',            N'iValue',                            20)
) AS s (MasterType, Code, Name, SortOrder)
ON t.MasterType = s.MasterType AND (t.Code = s.Code OR t.Name = s.Name)
WHEN NOT MATCHED THEN
    INSERT (MasterType, Code, Name, SortOrder) VALUES (s.MasterType, s.Code, s.Name, s.SortOrder);
GO

DECLARE @categoryId BIGINT = (SELECT Id FROM dbo.ProductCategories WHERE Code = 'CyberSecurity');
IF @categoryId IS NOT NULL
    MERGE dbo.Products AS t
    USING (
        SELECT s.Code, s.Name, s.Description, s.SortOrder, sa.Id AS SolutionAreaId, d.Id AS DistributorId
        FROM (VALUES
            ('CrowdStrike', N'CrowdStrike', N'Secure users, workloads and endpoints across hybrid environments.',                10, 'ENDPOINT_SECURITY', NULL),
            ('Checkpoint',  N'Checkpoint',  N'Centralize security telemetry and automate investigation and response.',           20, 'SIEM_SOAR',         'IVALUE'),
            ('Proofpoint',  N'Proofpoint',  N'Protect sensitive information and support data-loss and privacy requirements.',    30, 'DLP',               'IVALUE'),
            ('Netskope',    N'Netskope',    N'Strengthen network controls and move toward identity-aware access.',               40, 'ZTNA',              'IVALUE'),
            ('HALTDOS',     N'HALTDOS',     NULL,                                                                               50, 'WAF_DDOS',          NULL),
            ('TTBS',        N'TTBS',        N'Protect sensitive information and support data-loss and privacy requirements.',    60, 'DPDP_PRIVACY',      NULL),
            ('Threatcop',   N'Threatcop',   N'Protect email from phishing and sensitive information through DMARC services.',     70, 'TDMARC_TLMS_TSAT',  NULL)
        ) AS s (Code, Name, Description, SortOrder, AreaCode, DistiCode)
        LEFT JOIN dbo.MasterValues sa ON sa.MasterType = 'SolutionArea' AND sa.Code = s.AreaCode
        LEFT JOIN dbo.MasterValues d  ON d.MasterType = 'Distributor'  AND d.Code = s.DistiCode
    ) AS s
    ON t.Code = s.Code
    WHEN NOT MATCHED THEN
        INSERT (CategoryId, Code, Name, Description, SortOrder, IsActive, SolutionAreaId, DistributorId)
        VALUES (@categoryId, s.Code, s.Name, s.Description, s.SortOrder, 1, s.SolutionAreaId, s.DistributorId);
GO

MERGE dbo.LeadProducts AS t
USING (VALUES (N'CrowdStrike', 10), (N'Checkpoint', 11), (N'Proofpoint', 12), (N'Netskope', 13), (N'HALTDOS', 14), (N'TTBS', 15), (N'Threatcop', 16))
    AS s (Name, SortOrder)
ON t.Name = s.Name
WHEN NOT MATCHED THEN
    INSERT (Name, SortOrder) VALUES (s.Name, s.SortOrder);
GO
