-- File: Q-50/AdvancedSearch_Week7.sql (Đồng bộ 250 SP thật Canifa & 6.000 SKU)
USE [ClothingDB];
GO

-- Bật đo tốc độ thực thi (ms) để so sánh TRƯỚC và SAU khi đánh Index
SET STATISTICS TIME ON;
GO

-- =========================================================
-- CÂU 1: Lọc đa tiêu chí (Dùng tham số để Backend .NET 10 truyền vào)
-- =========================================================
DECLARE @Gender   NVARCHAR(20)  = N'Nữ',
        @Category NVARCHAR(100) = N'Áo khoác',
        @Color    NVARCHAR(100) = NULL,      -- Để NULL nghĩa là tìm mọi màu
        @Size     NVARCHAR(50)  = N'M',      -- Hỗ trợ cả S..2XL và size trẻ em 104..152
        @MinPrice INT           = 300000,
        @MaxPrice INT           = 1000000,
        @Keyword  NVARCHAR(200) = NULL;      -- Từ khóa tìm kiếm trong tên/mô tả

SELECT TOP 20
       p.Id, p.SKU, p.Name, p.Price, p.Size, p.Color, p.Gender,
       p.FitType, p.SuitableBody, c.CategoryName, p.ImageUrl, p.ProductUrl
FROM dbo.Products p
JOIN dbo.Categories c ON p.CategoryId = c.CategoryId
WHERE (@Gender   IS NULL OR p.Gender = @Gender)
  AND (@Category IS NULL OR c.CategoryName = @Category)
  AND (@Color    IS NULL OR p.Color LIKE N'%' + @Color + N'%')
  AND (@Size     IS NULL OR p.Size = @Size)
  AND (@MinPrice IS NULL OR p.Price >= @MinPrice)
  AND (@MaxPrice IS NULL OR p.Price <= @MaxPrice)
  AND (@Keyword  IS NULL OR p.Name LIKE N'%' + @Keyword + N'%' OR p.Description LIKE N'%' + @Keyword + N'%')
ORDER BY p.Price ASC;
GO

-- =========================================================
-- CÂU 2: Gợi ý món phối kèm (Cross-selling cùng giới tính)
-- Ví dụ: Khách đang xem "Áo khoác" Nữ -> gợi ý "Chân váy" / "Đầm" / "Quần" Nữ
-- =========================================================
DECLARE @CurrentGender   NVARCHAR(20)  = N'Nữ';
DECLARE @CurrentCategory NVARCHAR(100) = N'Áo khoác';

SELECT TOP 10
       p.Id, p.SKU, p.Name, p.Price, p.Size, p.Color, c.CategoryName, p.ImageUrl
FROM dbo.Products p
JOIN dbo.Categories c ON p.CategoryId = c.CategoryId
WHERE p.Gender = @CurrentGender
  AND c.CategoryName <> @CurrentCategory
  AND c.CategoryName IN (N'Chân váy', N'Đầm', N'Váy', N'Quần');
GO

-- =========================================================
-- CÂU 3: Thống kê số SKU & giá trung bình theo từng giới tính (6.000 SKU)
-- =========================================================
SELECT Gender AS GioiTinh,
       COUNT(Id) AS TongSoSKU,
       COUNT(DISTINCT ProductId) AS SoSanPhamGoc,
       AVG(CAST(Price AS BIGINT)) AS GiaTrungBinh
FROM dbo.Products
GROUP BY Gender
ORDER BY TongSoSKU DESC;
GO

-- =========================================================
-- CÂU 4: Đánh chỉ mục tối ưu lọc đa tiêu chí (nếu chưa tồn tại)
-- =========================================================
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = 'IX_Products_Hybrid' AND object_id = OBJECT_ID('dbo.Products')
)
BEGIN
    CREATE INDEX IX_Products_Hybrid ON dbo.Products (Gender, CategoryId, Price, Size);
END
GO
