/* =====================================================================
   seed.sql - Q-44 (Nạp 6.000 SKU thật Canifa từ products_canifa_6000_sku.csv)
   VELOUR DESIGN - AI Clothing Consultant (Nhóm 9 · 75DCTT26)
   Lưu ý: Chạy Q-44/schema.sql trước, rồi sửa đường dẫn file CSV bên dưới
          khớp vị trí trên máy của bạn và bấm F5 trong SSMS.
   ===================================================================== */

USE [ClothingDB];
GO

-- 1. Tạo bảng tạm (Staging) khớp đúng 15 cột của 02_Data/products_canifa_6000_sku.csv
IF OBJECT_ID(N'dbo.Products_Staging', N'U') IS NOT NULL
    DROP TABLE dbo.Products_Staging;
GO

CREATE TABLE dbo.Products_Staging (
    SKU          NVARCHAR(50),
    ProductId    INT,
    Name         NVARCHAR(250),
    Category     NVARCHAR(100),
    Gender       NVARCHAR(20),
    Color        NVARCHAR(100),
    Size         NVARCHAR(50),
    Price        INT,
    FitType      NVARCHAR(50),
    SuitableBody NVARCHAR(200),
    Style        NVARCHAR(100),
    Occasion     NVARCHAR(150),
    Description  NVARCHAR(1000),
    ImageUrl     NVARCHAR(500),
    ProductUrl   NVARCHAR(500)
);
GO

-- 2. Nạp 6.000 SKU từ file CSV (Sửa đường dẫn nếu lưu ở thư mục khác)
BULK INSERT dbo.Products_Staging
FROM 'C:\Users\shiina\DoAn1_Nhom9_AIClothingConsultant\02_Data\products_canifa_6000_sku.csv'
WITH (
    FORMAT = 'CSV',
    FIRSTROW = 2,
    CODEPAGE = '65001',
    FIELDQUOTE = '"',
    ROWTERMINATOR = '0x0a'
);
GO

-- 3. Tự động thêm danh mục nếu chưa có
INSERT INTO dbo.Categories (CategoryName)
SELECT DISTINCT TRIM(s.Category)
FROM dbo.Products_Staging s
LEFT JOIN dbo.Categories c ON TRIM(c.CategoryName) = TRIM(s.Category)
WHERE c.CategoryId IS NULL
  AND s.Category IS NOT NULL
  AND TRIM(s.Category) <> N'';
GO

-- 4. Đẩy toàn bộ 6.000 SKU vào bảng chính Products
INSERT INTO dbo.Products (
    SKU, ProductId, Name, CategoryId, Gender, Price, Size, Color,
    FitType, SuitableBody, Style, Occasion, Description, ImageUrl, ProductUrl
)
SELECT
    TRIM(s.SKU),
    s.ProductId,
    TRIM(s.Name),
    c.CategoryId,
    TRIM(s.Gender),
    s.Price,
    TRIM(s.Size),
    TRIM(s.Color),
    TRIM(s.FitType),
    TRIM(s.SuitableBody),
    TRIM(s.Style),
    TRIM(s.Occasion),
    TRIM(s.Description),
    TRIM(s.ImageUrl),
    TRIM(s.ProductUrl)
FROM dbo.Products_Staging s
JOIN dbo.Categories c ON TRIM(c.CategoryName) = TRIM(s.Category);
GO

-- 5. Dọn bảng tạm & kiểm tra số lượng theo giới tính (phải đủ 6.000 SKU)
DROP TABLE dbo.Products_Staging;
GO

SELECT Gender AS GioiTinh, COUNT(*) AS SoLuongSKU
FROM dbo.Products
GROUP BY Gender
ORDER BY SoLuongSKU DESC;
GO

SELECT COUNT(*) AS TongSoSKU FROM dbo.Products;
GO
