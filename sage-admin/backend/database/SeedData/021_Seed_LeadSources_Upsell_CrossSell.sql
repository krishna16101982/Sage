-- Two more lead sources for the lead form's "Lead Source" drop-down (dbo.LeadSources, DDL 035), after the starting values
-- of 013. Admins rename, reorder and turn them off in Admin Panel > Settings > Lead lists. Added only when missing.
MERGE dbo.LeadSources AS t
USING (VALUES (N'Upsell', 8), (N'Cross-sell', 9)) AS s (Name, SortOrder)
    ON t.Name = s.Name
WHEN NOT MATCHED THEN INSERT (Name, SortOrder) VALUES (s.Name, s.SortOrder);
GO
