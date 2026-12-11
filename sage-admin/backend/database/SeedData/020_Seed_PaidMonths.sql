-- Starting values for the order form's "Paid months" drop-down (DDL 050). Code = number of months. Admins add, rename,
-- reorder and turn off values in Admin Panel > Settings > Lists. Added only when missing, so admin changes are kept.
MERGE dbo.MasterValues AS t
USING (VALUES
    ('PaidMonths', '1',  N'1 month',                10),
    ('PaidMonths', '3',  N'3 months (Quarterly)',   20),
    ('PaidMonths', '6',  N'6 months (Half Yearly)', 30),
    ('PaidMonths', '12', N'12 months',              40),
    ('PaidMonths', '24', N'24 months',              50),
    ('PaidMonths', '36', N'36 months',              60)
) AS s (MasterType, Code, Name, SortOrder)
ON t.MasterType = s.MasterType AND t.Code = s.Code
WHEN NOT MATCHED THEN
    INSERT (MasterType, Code, Name, SortOrder) VALUES (s.MasterType, s.Code, s.Name, s.SortOrder);
GO
