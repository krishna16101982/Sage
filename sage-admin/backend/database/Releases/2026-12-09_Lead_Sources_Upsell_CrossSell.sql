-- =====================================================================================================
-- Sage release 2026-12-09: two more lead sources, "Upsell" and "Cross-sell" (the lead form's Lead Source drop-down).
--   SeedData 021  adds them to dbo.LeadSources (sort order 8 and 9, after Website), only when missing.
-- No table or procedure changes. Run once on the staging database (BACK IT UP FIRST); nothing else to deploy: the
-- lead form reads the list from the database. Safe to run twice, and the seed is recorded in dbo.SchemaVersions so
-- Deploy-Database.ps1 skips it later.
-- =====================================================================================================
SET XACT_ABORT ON;
GO
-- ---- SeedData/021_Seed_LeadSources_Upsell_CrossSell.sql ----
-- Two more lead sources for the lead form's "Lead Source" drop-down (dbo.LeadSources, DDL 035), after the starting values
-- of 013. Admins rename, reorder and turn them off in Admin Panel > Settings > Lead lists. Added only when missing.
MERGE dbo.LeadSources AS t
USING (VALUES (N'Upsell', 8), (N'Cross-sell', 9)) AS s (Name, SortOrder)
    ON t.Name = s.Name
WHEN NOT MATCHED THEN INSERT (Name, SortOrder) VALUES (s.Name, s.SortOrder);
GO
IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'SeedData/021_Seed_LeadSources_Upsell_CrossSell.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'SeedData/021_Seed_LeadSources_Upsell_CrossSell.sql', '89a33391c4d4b1db377ac921c65ad9cdea49e19f08fe241e1bb1103a6522b629');
GO
SELECT Id, Name, SortOrder, IsActive FROM dbo.LeadSources ORDER BY SortOrder, Name;
GO
