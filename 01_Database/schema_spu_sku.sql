/* =====================================================================
   01_Database/schema_spu_sku.sql
   Chuẩn 2 bảng SPU-SKU (khớp Q-55) — VELOUR (Nhóm 9 · 75DCTT26)
   Chạy F5 trong SSMS (an toàn khi chạy lặp nhiều lần).
   ===================================================================== */

IF DB_ID(N'ClothingDB') IS NULL
    CREATE DATABASE ClothingDB;
GO

USE ClothingDB;
GO

-- Xóa bảng con trước, bảng cha sau để chạy lặp không lỗi FK
IF OBJECT_ID(N'dbo.ProductVariants', N'U') IS NOT NULL
    DROP TABLE dbo.ProductVariants;
IF OBJECT_ID(N'dbo.Products', N'U') IS NOT NULL
    DROP TABLE dbo.Products;
GO

-- =====================================================================
-- 1. Bảng cha: Products (SPU — 13 cột khớp products_spu.csv)
-- =====================================================================
CREATE TABLE dbo.Products (
    ProductId    NVARCHAR(64)   NOT NULL,
    Name         NVARCHAR(250)  NOT NULL,
    Category     NVARCHAR(100)  NOT NULL,
    Gender       NVARCHAR(30)   NOT NULL,
    BasePrice    DECIMAL(18, 0) NOT NULL,
    FitType      NVARCHAR(100)  NULL,
    SuitableBody NVARCHAR(250)  NULL,
    Style        NVARCHAR(150)  NULL,
    Occasion     NVARCHAR(200)  NULL,
    Description  NVARCHAR(MAX)  NULL,
    ImageUrl     NVARCHAR(500)  NULL,
    SourceUrl    NVARCHAR(500)  NULL,
    UpdatedAt    DATETIME2      NULL DEFAULT SYSUTCDATETIME(),

    CONSTRAINT PK_Products PRIMARY KEY (ProductId),
    CONSTRAINT CK_Products_BasePrice CHECK (BasePrice >= 0)
);
GO

-- =====================================================================
-- 2. Bảng con: ProductVariants (SKU — 6 cột khớp product_variants_sku.csv)
-- =====================================================================
CREATE TABLE dbo.ProductVariants (
    SKU       NVARCHAR(64)   NOT NULL,
    ProductId NVARCHAR(64)   NOT NULL,
    Color     NVARCHAR(100)  NOT NULL,
    Size      NVARCHAR(50)   NOT NULL,
    Price     DECIMAL(18, 0) NOT NULL,
    Stock     INT            NOT NULL DEFAULT 0,

    CONSTRAINT PK_ProductVariants PRIMARY KEY (SKU),
    CONSTRAINT FK_ProductVariants_Products
        FOREIGN KEY (ProductId) REFERENCES dbo.Products (ProductId)
        ON DELETE CASCADE,
    CONSTRAINT CK_ProductVariants_Price CHECK (Price >= 0),
    CONSTRAINT CK_ProductVariants_Stock CHECK (Stock >= 0)
);
GO

-- =====================================================================
-- 3. Chỉ mục (Index) tối thiểu theo yêu cầu
-- =====================================================================
CREATE INDEX IX_Products_Gender_Category_Price
    ON dbo.Products (Gender, Category, BasePrice);

CREATE INDEX IX_Variants_ProductId_Size_Color
    ON dbo.ProductVariants (ProductId, Size, Color)
    INCLUDE (Price, Stock);
GO

PRINT N'Khởi tạo schema SPU-SKU thành công (Products & ProductVariants).';
GO