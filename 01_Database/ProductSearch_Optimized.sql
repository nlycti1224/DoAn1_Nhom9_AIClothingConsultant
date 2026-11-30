USE ClothingDB;
GO

-- Kịch bản Test 5 bộ tham số (Q-28)
-- Tối ưu hóa: Dùng Parameterized Query, chống SQL Injection, xử lý NULL động
DECLARE @Category NVARCHAR(50) = NULL; 
DECLARE @Color NVARCHAR(50) = NULL;   
DECLARE @Size VARCHAR(10) = NULL;         
DECLARE @MinPrice INT = NULL;             
DECLARE @MaxPrice INT = NULL;           

-- Test 1: Áo + Trắng + < 250k
-- SET @Category = N'Áo'; SET @Color = N'Trắng'; SET @MaxPrice = 250000;

-- Test 2: Váy + Kem + Size M
-- SET @Category = N'Váy'; SET @Color = N'Kem'; SET @Size = 'M';

-- Test 3: Giá 300k - 600k (Không lọc loại/màu/size)
-- SET @MinPrice = 300000; SET @MaxPrice = 600000;

-- Test 4: Quần + Size L
-- SET @Category = N'Quần'; SET @Size = 'L';

-- Test 5: Không điều kiện (Lấy tất cả)

SELECT 
    p.Id, 
    p.Name, 
    c.CategoryName AS Category, 
    p.Price, 
    p.Size, 
    p.Color, 
    p.Description
FROM dbo.Products p
INNER JOIN dbo.Categories c ON p.CategoryId = c.CategoryId
WHERE 
    (@Category IS NULL OR c.CategoryName = @Category) AND
    (@Color IS NULL OR p.Color LIKE '%' + @Color + '%') AND
    (@Size IS NULL OR p.Size = @Size) AND
    (@MinPrice IS NULL OR p.Price >= @MinPrice) AND
    (@MaxPrice IS NULL OR p.Price <= @MaxPrice)
ORDER BY p.Price ASC;