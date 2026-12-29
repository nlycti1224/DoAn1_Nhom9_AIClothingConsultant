/* =====================================================================
   01_Database/Queries_Filter_Tuan9.sql
   Truy vấn lọc đa tiêu chí trên chuẩn 2 bảng SPU-SKU (VELOUR - Tuần 9)
   ===================================================================== */
USE ClothingDB;
GO

-- =========================================================
-- CÂU 1: Lọc đa tiêu chí (Gender, Category, khoảng giá, Size, Color)
-- =========================================================
DECLARE @Gender   NVARCHAR(30)   = N'Nữ',
        @Category NVARCHAR(100)  = N'Áo khoác',
        @MinPrice DECIMAL(18, 0) = 300000,
        @MaxPrice DECIMAL(18, 0) = 1000000,
        @Size     NVARCHAR(50)   = N'M',
        @Color    NVARCHAR(100)  = NULL; -- NULL = mọi màu

SELECT DISTINCT
       p.ProductId, p.Name, p.Category, p.Gender, p.BasePrice,
       p.FitType, p.SuitableBody, p.Style, p.Occasion, p.ImageUrl,
       v.SKU, v.Color, v.Size, v.Price, v.Stock
FROM dbo.Products p
INNER JOIN dbo.ProductVariants v ON v.ProductId = p.ProductId
WHERE (@Gender   IS NULL OR p.Gender   = @Gender)
  AND (@Category IS NULL OR p.Category = @Category)
  AND (@MinPrice IS NULL OR v.Price   >= @MinPrice)
  AND (@MaxPrice IS NULL OR v.Price   <= @MaxPrice)
  AND (@Size     IS NULL OR v.Size     = @Size)
  AND (@Color    IS NULL OR v.Color LIKE N'%' + @Color + N'%')
  AND v.Stock > 0
ORDER BY v.Price ASC, p.ProductId ASC;
GO

-- =========================================================
-- CÂU 2: Tìm chi tiết theo 1 SPU kèm danh sách biến thể còn hàng
-- =========================================================
DECLARE @ProductId NVARCHAR(64) = N'CNF-001';

SELECT p.ProductId, p.Name, p.Category, p.Gender, p.BasePrice,
       p.FitType, p.SuitableBody, p.Description, p.ImageUrl,
       v.SKU, v.Color, v.Size, v.Price, v.Stock
FROM dbo.Products p
INNER JOIN dbo.ProductVariants v ON v.ProductId = p.ProductId
WHERE p.ProductId = @ProductId
  AND v.Stock > 0
ORDER BY v.Color ASC, v.Size ASC;
GO

-- =========================================================
-- CÂU 3: Thống kê số lượng SPU / SKU / tồn kho theo giới tính & danh mục
-- =========================================================
SELECT p.Gender,
       p.Category,
       COUNT(DISTINCT p.ProductId) AS SoLuongSPU,
       COUNT(v.SKU)                AS SoLuongSKU,
       SUM(v.Stock)                AS TongTonKho,
       AVG(v.Price)                AS GiaTrungBinhSKU
FROM dbo.Products p
LEFT JOIN dbo.ProductVariants v ON v.ProductId = p.ProductId
GROUP BY p.Gender, p.Category
ORDER BY p.Gender ASC, SoLuongSKU DESC;
GO