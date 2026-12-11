-- Every company with the names of its list values and people: one place for the columns the Admin and User APIs read
-- (the company list, usp_Customer_GetPaged, and one company by PublicId). Ids of list values are MasterValues.Id;
-- people are given by their PublicId, as the APIs show them.
CREATE OR ALTER VIEW dbo.vw_CustomerDetails
AS
SELECT c.Id, c.PublicId, c.IsActive, c.Name, c.ContactPerson, c.ContactDesignation, c.Email, c.Phone, c.GSTIN,
       c.Address, c.City, c.State, c.Country, c.Pincode, c.PAN, c.CIN, c.TAN,
       c.IndustryId, ind.Name AS IndustryName, c.BusinessTypeId, bt.Name AS BusinessTypeName, c.CustomerTypeId, ct.Name AS CustomerTypeName,
       c.ItContactName, c.ItContactEmail, c.ItContactPhone, c.FinanceContactName, c.FinanceContactEmail, c.FinanceContactPhone, c.MonitoringContact,
       c.CompanyForId, cf.Name AS CompanyForName, c.ClientTypeId, cl.Name AS ClientTypeName, c.DistributorId, d.Name AS DistributorName,
       kam.PublicId AS KeyAccountManagerId, CASE WHEN kam.Id IS NOT NULL THEN CONCAT(kam.FirstName, N' ', kam.LastName) END AS KeyAccountManagerName,
       am.PublicId AS AccountManagerId, CASE WHEN am.Id IS NOT NULL THEN CONCAT(am.FirstName, N' ', am.LastName) END AS AccountManagerName,
       c.I2k2CompanyId,
       c.CreatedAtUtc,
       CASE WHEN u.Id IS NOT NULL THEN CONCAT(u.FirstName, N' ', u.LastName)
            WHEN a.Id IS NOT NULL THEN CONCAT(a.FirstName, N' ', a.LastName, N' (Admin)') END AS CreatedByName,
       (SELECT COUNT(*) FROM dbo.Sales s WHERE s.CustomerId = c.Id AND s.Status = 'Active' AND (s.QuoteStatus IS NULL OR s.QuoteStatus = 'Approved')) AS SaleCount
FROM dbo.Customers c
LEFT JOIN dbo.SalesUsers u    ON u.Id = c.CreatedBySalesUserId
LEFT JOIN dbo.AdminUsers a    ON a.Id = c.CreatedByAdminUserId
LEFT JOIN dbo.MasterValues ind ON ind.Id = c.IndustryId
LEFT JOIN dbo.MasterValues bt  ON bt.Id = c.BusinessTypeId
LEFT JOIN dbo.MasterValues ct  ON ct.Id = c.CustomerTypeId
LEFT JOIN dbo.MasterValues cf  ON cf.Id = c.CompanyForId
LEFT JOIN dbo.MasterValues cl  ON cl.Id = c.ClientTypeId
LEFT JOIN dbo.MasterValues d   ON d.Id = c.DistributorId
LEFT JOIN dbo.SalesUsers kam   ON kam.Id = c.KeyAccountManagerId
LEFT JOIN dbo.SalesUsers am    ON am.Id = c.AccountManagerId;
GO
