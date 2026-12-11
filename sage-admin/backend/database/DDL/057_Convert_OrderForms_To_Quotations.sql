-- Quotations (DDL 056): every order form is a quotation until it is approved. Order forms saved before that (active, saved
-- with the order form, no quotation status) become Pending quotations once:
--   * a QT number (QT-yyyy-nnnnnn, dbo.QuoteNumberSequence) as SaleNumber and QuoteNumber; the old S number is noted in
--     the quotation's log. Approving it gives it a new order number (usp_Quotation_SetStatus).
--   * its tracking status is kept (a Signed one can be approved straight away).
--   * the lead it was linked to (Leads.SaleId) becomes the quotation's lead (QuoteLeadId) with no order yet, in Proposal
--     (Won when approved), with "View All Updates" lines for the status change and the quotation.
-- Left as they are: cancelled sales, and sales with a cancellation request waiting (a quotation cannot be cancelled).
-- The order form PDF is made again under the new number when it is next opened.
SET XACT_ABORT ON;
BEGIN TRAN;

DECLARE @proposal INT = (SELECT Id FROM dbo.LeadStatuses WHERE Code = 'PROPOSAL');
DECLARE @year VARCHAR(4) = CAST(YEAR(SYSUTCDATETIME()) AS VARCHAR(4));

DECLARE @convert TABLE (SaleId BIGINT PRIMARY KEY, OldNumber VARCHAR(20), N BIGINT, SalesUserId BIGINT, LeadId BIGINT NULL);
INSERT @convert (SaleId, OldNumber, N, SalesUserId, LeadId)
SELECT s.Id, s.SaleNumber, NEXT VALUE FOR dbo.QuoteNumberSequence OVER (ORDER BY s.Id), s.SalesUserId,
       (SELECT TOP (1) l.Id FROM dbo.Leads l WHERE l.SaleId = s.Id ORDER BY l.Id)
FROM dbo.Sales s
WHERE s.BillingFrequencyId IS NOT NULL AND s.QuoteStatus IS NULL AND s.Status = 'Active'
  AND NOT EXISTS (SELECT 1 FROM dbo.SaleCancelRequests r WHERE r.SaleId = s.Id AND r.Status = 'Pending');

DECLARE @numbered TABLE (SaleId BIGINT PRIMARY KEY, QuoteNumber VARCHAR(20));
INSERT @numbered (SaleId, QuoteNumber)
SELECT SaleId, CONCAT('QT-', @year, '-', CASE WHEN LEN(CAST(N AS VARCHAR(20))) < 6 THEN RIGHT('000000' + CAST(N AS VARCHAR(20)), 6) ELSE CAST(N AS VARCHAR(20)) END)
FROM @convert;

UPDATE s
SET QuoteStatus = 'Pending', QuoteNumber = n.QuoteNumber, SaleNumber = n.QuoteNumber, QuoteLeadId = c.LeadId
FROM dbo.Sales s
JOIN @convert c ON c.SaleId = s.Id
JOIN @numbered n ON n.SaleId = s.Id;

INSERT dbo.QuotationUpdates (SaleId, Kind, NewValue, Note, SalesUserId)
SELECT c.SaleId, 'Created', n.QuoteNumber, CONCAT('Was order ', c.OldNumber), c.SalesUserId
FROM @convert c JOIN @numbered n ON n.SaleId = c.SaleId;

-- The leads: no order yet, in Proposal, and their history says why.
INSERT dbo.LeadUpdates (LeadId, Kind, Field, OldValue, NewValue, SalesUserId)
SELECT c.LeadId, 'Changed', N'Lead status', o.Name, p.Name, c.SalesUserId
FROM @convert c
JOIN dbo.Leads l ON l.Id = c.LeadId
JOIN dbo.LeadStatuses o ON o.Id = l.StatusId
JOIN dbo.LeadStatuses p ON p.Id = @proposal
WHERE l.StatusId <> @proposal;

INSERT dbo.LeadUpdates (LeadId, Kind, Field, NewValue, SalesUserId)
SELECT c.LeadId, 'Quote', N'Generated', n.QuoteNumber, c.SalesUserId
FROM @convert c JOIN @numbered n ON n.SaleId = c.SaleId
WHERE c.LeadId IS NOT NULL;

UPDATE l SET SaleId = NULL, StatusId = @proposal, UpdatedAtUtc = SYSUTCDATETIME()
FROM dbo.Leads l JOIN @convert c ON c.LeadId = l.Id;

COMMIT;
GO
