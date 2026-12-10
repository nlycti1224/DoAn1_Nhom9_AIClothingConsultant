-- File: 01_Database/seed.sql
-- Mô tả: Tự động nạp dữ liệu sản phẩm từ file CSV vào bảng Products

USE [ClothingDB];
GO

-- 1. Gỡ bỏ rào chắn Size cũ để nhận đủ các size từ CSV
IF EXISTS (SELECT * FROM sys.check_constraints WHERE name = 'CK_Products_Size')
BEGIN
    ALTER TABLE dbo.Products DROP CONSTRAINT CK_Products_Size;
END
GO

ALTER TABLE dbo.Products ADD CONSTRAINT CK_Products_Size 
CHECK (Size IN ('XS', 'S', 'M', 'L', 'XL', '2XL', '3XL', '4XL', 'FreeSize', 'Freesize', 'Free Size', ''));
GO

-- 2. Tạo bảng tạm (Staging) hứng dữ liệu từ file CSV
IF OBJECT_ID('dbo.Products_Staging', 'U') IS NOT NULL DROP TABLE dbo.Products_Staging;
CREATE TABLE dbo.Products_Staging (
    SKU NVARCHAR(50), ProductId NVARCHAR(50), Name NVARCHAR(400), Category NVARCHAR(100), 
    Gender NVARCHAR(20), Color NVARCHAR(100), Size NVARCHAR(10), Price INT, 
    FitType NVARCHAR(50), SuitableBody NVARCHAR(500), Style NVARCHAR(100), 
    Occasion NVARCHAR(100), Description NVARCHAR(2000), ImageUrl NVARCHAR(500)
);
GO

-- 3. Nạp file CSV (Lưu ý: Nếu chạy ở máy khác, giảng viên cần sửa lại đường dẫn file CSV cho đúng)
BULK INSERT dbo.Products_Staging
FROM 'C:\products_canifa.csv' 
WITH (FORMAT = 'CSV', FIRSTROW = 2, CODEPAGE = '65001', FIELDQUOTE = '"', ROWTERMINATOR = '0x0a');
GO

-- 4. Thêm danh mục nếu thiếu (Tự động map chữ sang số)
INSERT INTO dbo.Categories (CategoryName)
SELECT DISTINCT TRIM(s.Category) FROM dbo.Products_Staging s
LEFT JOIN dbo.Categories c ON TRIM(c.CategoryName) = TRIM(s.Category)
WHERE c.CategoryId IS NULL AND s.Category IS NOT NULL AND TRIM(s.Category) <> '';
GO

-- 5. Đẩy dữ liệu vào bảng chính
INSERT INTO dbo.Products (Name, CategoryId, Price, Size, Color, Description, ImageUrl, Gender, ProductUrl)
SELECT TRIM(s.Name), c.CategoryId, s.Price, TRIM(s.Size), TRIM(s.Color), TRIM(s.Description), TRIM(s.ImageUrl), TRIM(s.Gender), TRIM(s.ImageUrl)              
FROM dbo.Products_Staging s
JOIN dbo.Categories c ON TRIM(c.CategoryName) = TRIM(s.Category);
GO

-- 6. Dọn dẹp bảng tạm
DROP TABLE dbo.Products_Staging;
GO