/* =====================================================================
   schema.sql - Q-44 (Cập nhật đồng bộ 250 SP thật Canifa & 6.000 SKU)
   VELOUR DESIGN - AI Clothing Consultant (Nhóm 9 · 75DCTT26)
   Chạy 1 lần trong SSMS (F5). Chạy lại nhiều lần vẫn được (tự xóa bảng cũ).
   ===================================================================== */

IF DB_ID(N'ClothingDB') IS NULL
    CREATE DATABASE ClothingDB;
GO

USE ClothingDB;
GO

-- Xóa bảng cũ (con trước, cha sau) để chạy lại không lỗi
IF OBJECT_ID(N'dbo.Products', N'U')   IS NOT NULL DROP TABLE dbo.Products;
IF OBJECT_ID(N'dbo.Categories', N'U') IS NOT NULL DROP TABLE dbo.Categories;
GO

-- ---------------------------------------------------------------------
-- Bảng danh mục (Áo, Quần, Áo khoác, Chân váy, Đầm...)
-- ---------------------------------------------------------------------
CREATE TABLE dbo.Categories (
    CategoryId   INT IDENTITY(1,1) NOT NULL,
    CategoryName NVARCHAR(100)     NOT NULL,
    CONSTRAINT PK_Categories PRIMARY KEY (CategoryId),
    CONSTRAINT UQ_Categories_Name UNIQUE (CategoryName)
);
GO

-- ---------------------------------------------------------------------
-- Bảng sản phẩm đa giới tính Canifa (hỗ trợ cả 250 SP gốc & 6.000 SKU)
-- ---------------------------------------------------------------------
CREATE TABLE dbo.Products (
    Id           INT IDENTITY(1,1) NOT NULL,
    SKU          NVARCHAR(50)      NULL,              -- VD: CNF-001-C1-M
    ProductId    INT               NULL,              -- Mã sản phẩm gốc (1..250)
    Name         NVARCHAR(250)     NOT NULL,
    CategoryId   INT               NOT NULL,
    Gender       NVARCHAR(20)      NOT NULL DEFAULT N'Unisex', -- Nữ, Nam, Bé gái, Bé trai, Unisex
    Price        INT               NOT NULL,          -- VND, số nguyên: 499000
    Size         NVARCHAR(50)      NOT NULL,          -- XS..2XL, Freesize, hoặc 98..152 (cm)
    Color        NVARCHAR(100)     NOT NULL,          -- Đen, Trắng, Xanh navy, Be...
    FitType      NVARCHAR(50)      NULL,              -- Form rộng, Form vừa
    SuitableBody NVARCHAR(200)     NULL,              -- Đầy đặn, Cân đối, Gầy, Trẻ em
    Style        NVARCHAR(100)     NULL,              -- Công sở, Năng động
    Occasion     NVARCHAR(150)     NULL,              -- Đi làm, Đi học, Đi chơi
    Description  NVARCHAR(1000)    NULL,
    ImageUrl     NVARCHAR(500)     NULL,              -- Link ảnh thật CDN Canifa
    ProductUrl   NVARCHAR(500)     NULL,              -- Link trang sản phẩm gốc Canifa.com
    CONSTRAINT PK_Products PRIMARY KEY (Id),
    CONSTRAINT FK_Products_Categories
        FOREIGN KEY (CategoryId) REFERENCES dbo.Categories (CategoryId),
    CONSTRAINT CK_Products_Price CHECK (Price >= 0),
    CONSTRAINT CK_Products_Gender CHECK (Gender IN (N'Nữ', N'Nam', N'Bé gái', N'Bé trai', N'Unisex')),
    CONSTRAINT CK_Products_Size CHECK (
        Size IN (
            'XS', 'S', 'M', 'L', 'XL', '2XL', '3XL', '4XL',
            'Freesize', 'FreeSize', 'Free Size',
            '98', '104', '110', '122', '134', '140', '152'
        )
    )
);
GO

-- Index tối ưu lọc đa tiêu chí (Tuần 6–7)
CREATE INDEX IX_Products_Price      ON dbo.Products (Price);
CREATE INDEX IX_Products_CategoryId ON dbo.Products (CategoryId);
CREATE INDEX IX_Products_Hybrid     ON dbo.Products (Gender, CategoryId, Price, Size);
GO

PRINT N'schema.sql chạy xong: ClothingDB đã sẵn sàng nạp 6.000 SKU Canifa đa giới tính.';
GO
