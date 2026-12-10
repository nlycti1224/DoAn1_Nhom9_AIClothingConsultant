-- File: AdvancedSearch_Week7.sql
USE [ClothingDB];
GO

-- =========================================================
-- CÂU 1: Lọc đa tiêu chí (Dùng tham số để web truyền vào)
-- =========================================================
DECLARE @Gender NVARCHAR(20) = N'Nữ',
        @Category NVARCHAR(100) = N'Áo khoác',
        @Color NVARCHAR(100) = NULL,       -- Để NULL nghĩa là tìm mọi màu
        @Size NVARCHAR(10) = 'M',
        @MinPrice INT = 300000,
        @MaxPrice INT = 1000000,
        @Keyword NVARCHAR(200) = NULL;     -- Từ khóa tìm kiếm trong tên/mô tả

SELECT p.Id, p.Name, p.Price, p.Size, p.Color, p.Gender, c.CategoryName
FROM dbo.Products p
JOIN dbo.Categories c ON p.CategoryId = c.CategoryId
WHERE (@Gender IS NULL OR p.Gender = @Gender)
  AND (@Category IS NULL OR c.CategoryName = @Category)
  AND (@Color IS NULL OR p.Color = @Color)
  AND (@Size IS NULL OR p.Size = @Size)
  AND (@MinPrice IS NULL OR p.Price >= @MinPrice)
  AND (@MaxPrice IS NULL OR p.Price <= @MaxPrice)
  AND (@Keyword IS NULL OR p.Name LIKE N'%' + @Keyword + N'%' OR p.Description LIKE N'%' + @Keyword + N'%');
GO

-- =========================================================
-- CÂU 2: Gợi ý món phối kèm (Cross-selling)
-- Ví dụ: Khách đang xem "Áo khoác", gợi ý "Chân váy" hoặc "Đầm" cùng giới tính Nữ
-- =========================================================
DECLARE @CurrentGender NVARCHAR(20) = N'Nữ';
DECLARE @CurrentCategory NVARCHAR(100) = N'Áo khoác';

SELECT TOP 10 p.Id, p.Name, p.Price, c.CategoryName
FROM dbo.Products p
JOIN dbo.Categories c ON p.CategoryId = c.CategoryId
WHERE p.Gender = @CurrentGender
  AND c.CategoryName != @CurrentCategory
  AND c.CategoryName IN (N'Chân váy', N'Đầm', N'Váy', N'Quần'); -- Gợi ý đồ mặc kèm
GO

-- =========================================================
-- CÂU 3: Thống kê số sản phẩm & giá trung bình theo giới tính
-- =========================================================
SELECT Gender AS GioiTinh,
       COUNT(Id) AS TongSoSanPham,
       AVG(Price) AS GiaTrungBinh
FROM dbo.Products
GROUP BY Gender;
GO