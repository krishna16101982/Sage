-- =====================================================================================================
-- Sage release 2026-12-07: who sees which lead, and the Admin Panel's Sales > Leads page.
--   User Panel: a sales user sees the leads they created, generated or are assigned to; a sales manager also sees
--   their team's (Lead Records, the Home lead dashboard, a lead's page, comments and updates, the order form's lead
--   picker). Generate Quote shows on every lead with no order yet (the order makes it Won). Admin Panel: Sales > Leads lists every lead (read-only); the dashboard's "all leads" figures stay all.
--   Function:   fn_SalesUserCircle (new).
--   Procedures: usp_Lead_GetPaged (@SeeAll), usp_Lead_Summary (@SeeAll).
-- No table changes. Run once on the staging database (BACK IT UP FIRST), after 2026-12-07_Company_Name_Length.sql,
-- then deploy both APIs, the User Panel and the Admin Panel. Safe to run twice: everything is CREATE OR ALTER.
-- =====================================================================================================
SET XACT_ABORT ON;
GO
-- ---- Functions/fn_SalesUserCircle.sql ----
-- The sales users whose leads @ActorSalesUserId sees in the User Panel: themselves, and for a sales manager every sales
-- person whose manager they are (SalesUsers.ManagerId, as it is now). A lead is seen when one of these people created
-- it, generated it or is assigned to it (usp_Lead_GetPaged, usp_Lead_Summary).
CREATE OR ALTER FUNCTION dbo.fn_SalesUserCircle (@ActorSalesUserId BIGINT)
RETURNS TABLE
AS
RETURN
    SELECT u.Id FROM dbo.SalesUsers u WHERE u.Id = @ActorSalesUserId OR u.ManagerId = @ActorSalesUserId;
GO

-- ---- StoredProcedures/usp_Lead_GetPaged.sql ----
-- User Panel > Lead Records: one page of leads, or one lead (@LeadPublicId). Paging, filters and sorting all happen here,
-- never in the browser. Who sees a lead (deleted leads never): the sales user who created it, generated it or is assigned
-- to it, and that person's sales manager (dbo.fn_SalesUserCircle). @SeeAll = 1: every lead (Admin Panel > Sales > Leads,
-- with @ActorSalesUserId NULL, so nothing can be edited or ordered).
--   @Search: a ready LIKE pattern ('\' escape) matched against lead number, company, client names and people's names.
--   @StatusId / @ProductId / @AssignedPublicId / @GeneratedByPublicId: exact filters (NULL = all); @ProductId matches any
--   of the lead's products (dbo.LeadProductLinks). ProductIds / ProductNames: all of them, comma-separated.
--   @Aging: days since the lead's created date (India time): 'lt7' (< 7), '7to30', '31to60', 'gt60' (> 60).
--   @From / @To: the lead's created date. @SortBy: leadNumber (default), leadDate, company, revenue, aging.
-- For @ActorSalesUserId each row also says what that person may do:
--   CanEdit   the creator or the creator's manager;   CanDelete   CanEdit and a sales manager;
--   CanOrder  no order made from the lead yet (Generate Quote opens the order form; the order makes the lead Won).
CREATE OR ALTER PROCEDURE dbo.usp_Lead_GetPaged
    @ActorSalesUserId     BIGINT,
    @LeadPublicId         UNIQUEIDENTIFIER = NULL,
    @Search               NVARCHAR(210)    = NULL,
    @StatusId             INT              = NULL,
    @ProductId            INT              = NULL,
    @AssignedPublicId     UNIQUEIDENTIFIER = NULL,
    @GeneratedByPublicId  UNIQUEIDENTIFIER = NULL,
    @Aging                VARCHAR(10)      = NULL,
    @From                 DATE             = NULL,
    @To                   DATE             = NULL,
    @WithoutOrder         BIT              = 0,      -- 1: only leads no order was made from yet (the order form's lead picker)
    @SeeAll               BIT              = 0,      -- 1: every lead, whoever's (Admin Panel)
    @SortBy               VARCHAR(20)      = 'leadNumber',
    @SortDirection        VARCHAR(4)       = 'DESC',
    @Offset               INT              = 0,
    @PageSize             INT              = 20,
    @TotalCount           INT              OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @desc BIT = CASE WHEN @SortDirection = 'DESC' THEN 1 ELSE 0 END;
    DECLARE @today DATE = CAST(SWITCHOFFSET(SYSDATETIMEOFFSET(), '+05:30') AS DATE);
    DECLARE @isManager BIT = CASE WHEN EXISTS (SELECT 1 FROM dbo.SalesUsers WHERE Id = @ActorSalesUserId AND Role = 'SalesManager') THEN 1 ELSE 0 END;
    DECLARE @assignedId BIGINT = NULL, @generatedById BIGINT = NULL;
    IF @AssignedPublicId IS NOT NULL
        SET @assignedId = ISNULL((SELECT Id FROM dbo.SalesUsers WHERE PublicId = @AssignedPublicId), -1);      -- unknown: empty result
    IF @GeneratedByPublicId IS NOT NULL
        SET @generatedById = ISNULL((SELECT Id FROM dbo.SalesUsers WHERE PublicId = @GeneratedByPublicId), -1);
    -- Aging bucket as a range of created dates.
    DECLARE @agingFrom DATE = CASE @Aging WHEN 'lt7' THEN DATEADD(DAY, -6, @today) WHEN '7to30' THEN DATEADD(DAY, -30, @today)
                                          WHEN '31to60' THEN DATEADD(DAY, -60, @today) END;
    DECLARE @agingTo DATE = CASE @Aging WHEN '7to30' THEN DATEADD(DAY, -7, @today) WHEN '31to60' THEN DATEADD(DAY, -31, @today)
                                        WHEN 'gt60' THEN DATEADD(DAY, -61, @today) END;

    ;WITH matching AS
    (
        SELECT l.Id
        FROM dbo.Leads l
        JOIN dbo.Customers cu ON cu.Id = l.CustomerId
        JOIN dbo.SalesUsers gb ON gb.Id = l.GeneratedBySalesUserId
        JOIN dbo.SalesUsers asg ON asg.Id = l.AssignedSalesUserId
        WHERE l.IsDeleted = 0
          AND (ISNULL(@SeeAll, 0) = 1 OR EXISTS (SELECT 1 FROM dbo.fn_SalesUserCircle(@ActorSalesUserId) c
                                                 WHERE c.Id IN (l.CreatedBySalesUserId, l.GeneratedBySalesUserId, l.AssignedSalesUserId)))
          AND (@LeadPublicId IS NULL OR l.PublicId = @LeadPublicId)
          AND (@StatusId IS NULL OR l.StatusId = @StatusId)
          AND (@ProductId IS NULL OR EXISTS (SELECT 1 FROM dbo.LeadProductLinks k WHERE k.LeadId = l.Id AND k.LeadProductId = @ProductId))
          AND (@assignedId IS NULL OR l.AssignedSalesUserId = @assignedId)
          AND (@generatedById IS NULL OR l.GeneratedBySalesUserId = @generatedById)
          AND (@agingFrom IS NULL OR l.LeadDate >= @agingFrom)
          AND (@agingTo IS NULL OR l.LeadDate <= @agingTo)
          AND (@From IS NULL OR l.LeadDate >= @From)
          AND (@To IS NULL OR l.LeadDate <= @To)
          AND (ISNULL(@WithoutOrder, 0) = 0 OR l.SaleId IS NULL)
          AND (@Search IS NULL OR l.LeadNumber LIKE @Search ESCAPE '\' OR cu.Name LIKE @Search ESCAPE '\'
               OR l.ClientName LIKE @Search ESCAPE '\' OR l.SecondaryClientName LIKE @Search ESCAPE '\'
               OR CONCAT(gb.FirstName, N' ', gb.LastName) LIKE @Search ESCAPE '\'
               OR CONCAT(asg.FirstName, N' ', asg.LastName) LIKE @Search ESCAPE '\')
    )
    SELECT @TotalCount = COUNT(*) FROM matching
    OPTION (RECOMPILE);

    SELECT l.PublicId, l.LeadNumber, cu.PublicId AS CustomerPublicId, cu.Name AS CompanyName,
           l.ClientName, l.ClientDesignation, l.ClientEmail, l.ClientPhone,
           l.SecondaryClientName, l.SecondaryClientDesignation, l.SecondaryClientEmail, l.SecondaryClientPhone,
           l.ProductId, pr.Name AS ProductName, lp.ProductIds, lp.ProductNames, l.SourceId, so.Name AS SourceName, l.Requirement,
           l.StatusId, st.Code AS StatusCode, st.Name AS StatusName, l.TypeId, ty.Name AS TypeName,
           gb.PublicId AS GeneratedByPublicId, CONCAT(gb.FirstName, N' ', gb.LastName) AS GeneratedByName,
           asg.PublicId AS AssignedPublicId, CONCAT(asg.FirstName, N' ', asg.LastName) AS AssignedName,
           l.MonthlyExpectedRevenue, l.BillingCycleId, bc.Name AS BillingCycleName,
           l.NextFollowUpDate, l.LeadDate, l.ClosingDate, l.Remarks,
           l.ClientAddress, l.ClientCity, l.ClientState, l.ClientCountry, l.Website, l.FollowUpTime, l.StatusReason,
           DATEDIFF(DAY, l.LeadDate, @today) AS AgingDays,
           s.PublicId AS SalePublicId, s.SaleNumber,
           CONCAT(cb.FirstName, N' ', cb.LastName) AS CreatedByName, l.CreatedAtUtc, l.UpdatedAtUtc,
           CAST(x.CanEdit AS BIT) AS CanEdit,
           CAST(CASE WHEN x.CanEdit = 1 AND @isManager = 1 THEN 1 ELSE 0 END AS BIT) AS CanDelete,
           CAST(CASE WHEN l.SaleId IS NULL AND @ActorSalesUserId IS NOT NULL THEN 1 ELSE 0 END AS BIT) AS CanOrder
    FROM dbo.Leads l
    JOIN dbo.Customers cu ON cu.Id = l.CustomerId
    JOIN dbo.SalesUsers gb ON gb.Id = l.GeneratedBySalesUserId
    JOIN dbo.SalesUsers asg ON asg.Id = l.AssignedSalesUserId
    JOIN dbo.SalesUsers cb ON cb.Id = l.CreatedBySalesUserId
    JOIN dbo.LeadStatuses st ON st.Id = l.StatusId
    JOIN dbo.LeadTypes ty ON ty.Id = l.TypeId
    LEFT JOIN dbo.LeadProducts pr ON pr.Id = l.ProductId
    LEFT JOIN dbo.LeadSources so ON so.Id = l.SourceId
    LEFT JOIN dbo.LeadBillingCycles bc ON bc.Id = l.BillingCycleId
    LEFT JOIN dbo.Sales s ON s.Id = l.SaleId
    OUTER APPLY (SELECT STRING_AGG(CAST(p.Id AS VARCHAR(12)), ',') WITHIN GROUP (ORDER BY p.SortOrder, p.Name) AS ProductIds,
                        STRING_AGG(p.Name, N', ') WITHIN GROUP (ORDER BY p.SortOrder, p.Name) AS ProductNames
                 FROM dbo.LeadProductLinks k JOIN dbo.LeadProducts p ON p.Id = k.LeadProductId
                 WHERE k.LeadId = l.Id) lp
    CROSS APPLY (SELECT CASE WHEN l.CreatedBySalesUserId = @ActorSalesUserId OR cb.ManagerId = @ActorSalesUserId THEN 1 ELSE 0 END AS CanEdit) x
    WHERE l.IsDeleted = 0
      AND (ISNULL(@SeeAll, 0) = 1 OR EXISTS (SELECT 1 FROM dbo.fn_SalesUserCircle(@ActorSalesUserId) c
                                             WHERE c.Id IN (l.CreatedBySalesUserId, l.GeneratedBySalesUserId, l.AssignedSalesUserId)))
      AND (@LeadPublicId IS NULL OR l.PublicId = @LeadPublicId)
      AND (@StatusId IS NULL OR l.StatusId = @StatusId)
      AND (@ProductId IS NULL OR EXISTS (SELECT 1 FROM dbo.LeadProductLinks k WHERE k.LeadId = l.Id AND k.LeadProductId = @ProductId))
      AND (@assignedId IS NULL OR l.AssignedSalesUserId = @assignedId)
      AND (@generatedById IS NULL OR l.GeneratedBySalesUserId = @generatedById)
      AND (@agingFrom IS NULL OR l.LeadDate >= @agingFrom)
      AND (@agingTo IS NULL OR l.LeadDate <= @agingTo)
      AND (@From IS NULL OR l.LeadDate >= @From)
      AND (@To IS NULL OR l.LeadDate <= @To)
      AND (ISNULL(@WithoutOrder, 0) = 0 OR l.SaleId IS NULL)
      AND (@Search IS NULL OR l.LeadNumber LIKE @Search ESCAPE '\' OR cu.Name LIKE @Search ESCAPE '\'
           OR l.ClientName LIKE @Search ESCAPE '\' OR l.SecondaryClientName LIKE @Search ESCAPE '\'
           OR CONCAT(gb.FirstName, N' ', gb.LastName) LIKE @Search ESCAPE '\'
           OR CONCAT(asg.FirstName, N' ', asg.LastName) LIKE @Search ESCAPE '\')
    ORDER BY
        CASE WHEN @SortBy = 'leadNumber' AND @desc = 0 THEN l.Id END ASC,
        CASE WHEN @SortBy = 'leadNumber' AND @desc = 1 THEN l.Id END DESC,
        CASE WHEN @SortBy = 'leadDate'   AND @desc = 0 THEN l.LeadDate END ASC,
        CASE WHEN @SortBy = 'leadDate'   AND @desc = 1 THEN l.LeadDate END DESC,
        CASE WHEN @SortBy = 'aging'      AND @desc = 0 THEN l.LeadDate END DESC,
        CASE WHEN @SortBy = 'aging'      AND @desc = 1 THEN l.LeadDate END ASC,
        CASE WHEN @SortBy = 'company'    AND @desc = 0 THEN cu.Name END ASC,
        CASE WHEN @SortBy = 'company'    AND @desc = 1 THEN cu.Name END DESC,
        CASE WHEN @SortBy = 'revenue'    AND @desc = 0 THEN l.MonthlyExpectedRevenue END ASC,
        CASE WHEN @SortBy = 'revenue'    AND @desc = 1 THEN l.MonthlyExpectedRevenue END DESC,
        l.Id DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
    OPTION (RECOMPILE);
END
GO

-- ---- StoredProcedures/usp_Lead_Summary.sql ----
-- User Panel > Home (lead dashboard): every figure in one pass over the leads that are not deleted.
-- @Mine = 1 counts only the leads @ActorSalesUserId created, generated or is assigned to; 0 = every lead they see in Lead
-- Records (theirs, and for a sales manager their team's too: dbo.fn_SalesUserCircle).
-- @SeeAll = 1 (Admin dashboard, with @Mine = 0) counts every lead.
-- One row per figure: Section, Id / Code / Name, SortOrder, Total (leads), Won (leads), Revenue (monthly expected revenue
-- of the Won leads, INR).
--   Total    one row: all leads, won leads, won revenue.
--   Status   one row per status (fixed list), zero rows included.
--   Source   one row per lead source with leads, plus "Not set".
--   Aging    < 7, 7-30, 31-60, > 60 days since the created date (India time).
--   Type     one row per lead type: total and won (win %).
--   Product  one row per product with won leads: won count and won revenue (the "product breakdown").
CREATE OR ALTER PROCEDURE dbo.usp_Lead_Summary
    @ActorSalesUserId  BIGINT,
    @Mine              BIT = 0,
    @SeeAll            BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @today DATE = CAST(SWITCHOFFSET(SYSDATETIMEOFFSET(), '+05:30') AS DATE);
    DECLARE @won INT = (SELECT Id FROM dbo.LeadStatuses WHERE Code = 'WON');

    ;WITH l AS
    (
        SELECT ld.StatusId, ld.SourceId, ld.TypeId, ld.ProductId,
               CASE WHEN ld.StatusId = @won THEN 1 ELSE 0 END AS IsWon,
               CASE WHEN ld.StatusId = @won THEN ISNULL(ld.MonthlyExpectedRevenue, 0) ELSE 0 END AS WonRevenue,
               DATEDIFF(DAY, ld.LeadDate, @today) AS AgingDays
        FROM dbo.Leads ld
        WHERE ld.IsDeleted = 0
          AND (ISNULL(@Mine, 0) = 0 OR @ActorSalesUserId IN (ld.CreatedBySalesUserId, ld.GeneratedBySalesUserId, ld.AssignedSalesUserId))
          AND (ISNULL(@SeeAll, 0) = 1 OR EXISTS (SELECT 1 FROM dbo.fn_SalesUserCircle(@ActorSalesUserId) c
                      WHERE c.Id IN (ld.CreatedBySalesUserId, ld.GeneratedBySalesUserId, ld.AssignedSalesUserId)))
    )
    SELECT 'Total' AS Section, 0 AS Id, CAST(NULL AS VARCHAR(20)) AS Code, N'All leads' AS Name, 0 AS SortOrder,
           COUNT(*) AS Total, ISNULL(SUM(IsWon), 0) AS Won, ISNULL(SUM(WonRevenue), 0) AS Revenue
    FROM l
    UNION ALL
    SELECT 'Status', s.Id, s.Code, s.Name, s.SortOrder, COUNT(l.StatusId), ISNULL(SUM(l.IsWon), 0), ISNULL(SUM(l.WonRevenue), 0)
    FROM dbo.LeadStatuses s LEFT JOIN l ON l.StatusId = s.Id
    GROUP BY s.Id, s.Code, s.Name, s.SortOrder
    UNION ALL
    SELECT 'Source', ISNULL(src.Id, 0), NULL, ISNULL(src.Name, N'Not set'), ISNULL(src.SortOrder, 100000), COUNT(*), SUM(l.IsWon), SUM(l.WonRevenue)
    FROM l LEFT JOIN dbo.LeadSources src ON src.Id = l.SourceId
    GROUP BY src.Id, src.Name, src.SortOrder
    UNION ALL
    SELECT 'Aging', b.Id, b.Code, b.Name, b.Id, COUNT(l.AgingDays), ISNULL(SUM(l.IsWon), 0), ISNULL(SUM(l.WonRevenue), 0)
    FROM (VALUES (1, 'lt7', N'< 7 days', -100000, 6), (2, '7to30', N'7-30 days', 7, 30),
                 (3, '31to60', N'31-60 days', 31, 60), (4, 'gt60', N'> 60 days', 61, 100000)) AS b (Id, Code, Name, MinDays, MaxDays)
    LEFT JOIN l ON l.AgingDays BETWEEN b.MinDays AND b.MaxDays
    GROUP BY b.Id, b.Code, b.Name
    UNION ALL
    SELECT 'Type', t.Id, t.Code, t.Name, t.SortOrder, COUNT(l.TypeId), ISNULL(SUM(l.IsWon), 0), ISNULL(SUM(l.WonRevenue), 0)
    FROM dbo.LeadTypes t LEFT JOIN l ON l.TypeId = t.Id
    GROUP BY t.Id, t.Code, t.Name, t.SortOrder
    UNION ALL
    SELECT 'Product', ISNULL(p.Id, 0), NULL, ISNULL(p.Name, N'Not set'), ISNULL(p.SortOrder, 100000), SUM(l.IsWon), SUM(l.IsWon), SUM(l.WonRevenue)
    FROM l LEFT JOIN dbo.LeadProducts p ON p.Id = l.ProductId
    WHERE l.IsWon = 1
    GROUP BY p.Id, p.Name, p.SortOrder
    ORDER BY Section, SortOrder, Name;
END
GO
