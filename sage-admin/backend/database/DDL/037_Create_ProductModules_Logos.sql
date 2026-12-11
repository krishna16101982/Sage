-- 037: Module / Solutions of a product, and logos for the order form.
--   ProductModules: e.g. Freshworks -> IT Service / Customer Service / CRM; Zoho -> Assist, Bigin, CRM, Mail ...
--     A module is only chosen and shown on the order (order form, lists, PDF / Word title). Plans and prices stay with
--     the product: every module of a product has the same plans. A product without modules works as before.
--   Products.Logo / ProductModules.Logo: PNG (max 1 MB, checked by the Admin API) printed at the top of the order form
--     PDF / Word. Module logo first, else the product's, else the file Assets/OrderForm/product-{Code}.png (as before).
--     Kept in the database so IIS and Docker see the same logos.
--   Sales.ModuleId: the module the order is for (NULL for products without modules and for older sales).
IF OBJECT_ID(N'dbo.ProductModules', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ProductModules
    (
        Id                BIGINT IDENTITY(1,1) NOT NULL,
        ProductId         BIGINT           NOT NULL,
        Name              NVARCHAR(100)    NOT NULL,
        SortOrder         INT              NOT NULL CONSTRAINT DF_ProductModules_SortOrder DEFAULT 0,
        IsActive          BIT              NOT NULL CONSTRAINT DF_ProductModules_IsActive DEFAULT 1,
        Logo              VARBINARY(MAX)   NULL,
        LogoUpdatedAtUtc  DATETIME2(3)     NULL,
        CreatedAtUtc      DATETIME2(3)     NOT NULL CONSTRAINT DF_ProductModules_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
        CreatedBy         BIGINT           NULL,
        UpdatedAtUtc      DATETIME2(3)     NULL,
        UpdatedBy         BIGINT           NULL,
        CONSTRAINT PK_ProductModules PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ProductModules_Products FOREIGN KEY (ProductId) REFERENCES dbo.Products (Id),
        CONSTRAINT FK_ProductModules_CreatedBy FOREIGN KEY (CreatedBy) REFERENCES dbo.AdminUsers (Id),
        CONSTRAINT FK_ProductModules_UpdatedBy FOREIGN KEY (UpdatedBy) REFERENCES dbo.AdminUsers (Id),
        CONSTRAINT UQ_ProductModules_Product_Name UNIQUE (ProductId, Name)
    );
END
GO

IF COL_LENGTH(N'dbo.Products', N'Logo') IS NULL
    ALTER TABLE dbo.Products ADD Logo VARBINARY(MAX) NULL, LogoUpdatedAtUtc DATETIME2(3) NULL;
GO

IF COL_LENGTH(N'dbo.Sales', N'ModuleId') IS NULL
    ALTER TABLE dbo.Sales ADD ModuleId BIGINT NULL CONSTRAINT FK_Sales_ProductModules REFERENCES dbo.ProductModules (Id);
GO
