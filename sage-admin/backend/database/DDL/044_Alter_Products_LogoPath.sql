-- 044: Logos are files, not database data. The Admin Panel saves a product's or module's logo as a PNG file in the
--   logo folder (appsettings OrderFormPdf:LogoPath, the same folder in both APIs, e.g. storage/assets/logos) and
--   keeps its path here, relative to that folder (e.g. product-12.png). The PDF / Word read the file from that path.
--   The Logo column (DDL 037) stays for logos uploaded before this change; uploading again moves them to a file.
IF COL_LENGTH(N'dbo.Products', N'LogoPath') IS NULL
    ALTER TABLE dbo.Products ADD LogoPath NVARCHAR(260) NULL;
GO
IF COL_LENGTH(N'dbo.ProductModules', N'LogoPath') IS NULL
    ALTER TABLE dbo.ProductModules ADD LogoPath NVARCHAR(260) NULL;
GO
