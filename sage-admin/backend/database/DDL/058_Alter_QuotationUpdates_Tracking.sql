-- Quotation / order log (DDL 056): tracking status changes are recorded too (Kind 'Tracking': OldValue -> NewValue, the
-- status names), so "View all updates" shows Draft -> Sent to DocuSign -> Signed with who and when.
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_QuotationUpdates_Kind'
           AND definition NOT LIKE N'%Tracking%')
    ALTER TABLE dbo.QuotationUpdates DROP CONSTRAINT CK_QuotationUpdates_Kind;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_QuotationUpdates_Kind')
    ALTER TABLE dbo.QuotationUpdates ADD CONSTRAINT CK_QuotationUpdates_Kind CHECK (Kind IN ('Created', 'Status', 'Comment', 'Tracking'));
GO
