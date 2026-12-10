-- File: seed_6000_sku.sql
-- Mô tả: Script tự động nạp 6000 sản phẩm từ file CSV vào bảng Products

USE [ClothingDB];
GO

-- 1. Thêm các cột cần thiết nếu chưa có
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Products') AND name = 'SKU')
    ALTER TABLE dbo.Products ADD SKU NVARCHAR(50) NULL;
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Products') AND name = 'FitType')
    ALTER TABLE dbo.Products ADD FitType NVARCHAR(50) NULL;
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Products') AND name = 'SuitableBody')
    ALTER TABLE dbo.Products ADD SuitableBody NVARCHAR(500) NULL;
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Products') AND name = 'Style')
    ALTER TABLE dbo.Products ADD Style NVARCHAR(100) NULL;
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Products') AND name = 'Occasion')
    ALTER TABLE dbo.Products ADD Occasion NVARCHAR(100) NULL;
GO

-- 2. Nạp dữ liệu từ file CSV
TRUNCATE TABLE dbo.Products;
IF OBJECT_ID('dbo.Products_Staging', 'U') IS NOT NULL DROP TABLE dbo.Products_Staging;
CREATE TABLE dbo.Products_Staging (
    SKU NVARCHAR(50), ProductId NVARCHAR(50), Name NVARCHAR(400), Category NVARCHAR(100), 
    Gender NVARCHAR(20), Color NVARCHAR(100), Size NVARCHAR(10), Price INT, 
    FitType NVARCHAR(50), SuitableBody NVARCHAR(500), Style NVARCHAR(100), 
    Occasion NVARCHAR(100), Description NVARCHAR(2000), ImageUrl NVARCHAR(500)
);
GO

BULK INSERT dbo.Products_Staging
FROM 'E:\products_6000_sku.csv' 
WITH (FORMAT = 'CSV', FIRSTROW = 2, CODEPAGE = '65001', FIELDQUOTE = '"', ROWTERMINATOR = '0x0a');
GO

-- 3. Map dữ liệu vào bảng chính
INSERT INTO dbo.Categories (CategoryName)
SELECT DISTINCT TRIM(s.Category) FROM dbo.Products_Staging s
LEFT JOIN dbo.Categories c ON TRIM(c.CategoryName) = TRIM(s.Category)
WHERE c.CategoryId IS NULL AND s.Category IS NOT NULL AND TRIM(s.Category) <> '';
GO

INSERT INTO dbo.Products (SKU, Name, CategoryId, Price, Size, Color, Description, ImageUrl, Gender, FitType, SuitableBody, Style, Occasion)
SELECT 
    TRIM(s.SKU), TRIM(s.Name), c.CategoryId, s.Price, TRIM(s.Size), TRIM(s.Color), 
    TRIM(s.Description), TRIM(s.ImageUrl), TRIM(s.Gender), TRIM(s.FitType), 
    TRIM(s.SuitableBody), TRIM(s.Style), TRIM(s.Occasion)              
FROM dbo.Products_Staging s
JOIN dbo.Categories c ON TRIM(c.CategoryName) = TRIM(s.Category);
GO

DROP TABLE dbo.Products_Staging;
GO