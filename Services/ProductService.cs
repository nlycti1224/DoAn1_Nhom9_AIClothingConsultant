using Microsoft.Data.SqlClient;
using AIClothingConsultant.Web.Models;

namespace AIClothingConsultant.Web.Services;

public class ProductService
{
    private readonly string? _connStr;
    private readonly string _contentRoot;
    private readonly ILogger<ProductService> _logger;

    public ProductService(
        IConfiguration config,
        IWebHostEnvironment env,
        ILogger<ProductService> logger)
    {
        _connStr = config.GetConnectionString("DefaultConnection");
        _contentRoot = env.ContentRootPath;
        _logger = logger;

        if (string.IsNullOrWhiteSpace(_connStr))
        {
            _logger.LogWarning("ConnectionStrings:DefaultConnection is not configured. Falling back to 02_Data/products.csv.");
        }
    }

    // === Method Ly đã dùng sẵn trong Index.cshtml.cs / OllamaService.cs / Program.cs ===
    public List<Product> GetAllProducts()
        => GetAllProductsAsync().GetAwaiter().GetResult();

    public async Task<List<Product>> GetAllProductsAsync()
    {
        if (string.IsNullOrWhiteSpace(_connStr))
            return LoadFallbackFromCsv();

        try
        {
            const string sql = @"
                SELECT p.Id, p.Name, c.CategoryName AS Category, p.Price,
                       p.Size, p.Color, p.Description, p.ImageUrl, p.Gender
                FROM dbo.Products p
                JOIN dbo.Categories c ON c.CategoryId = p.CategoryId
                ORDER BY p.Id;";

            await using var conn = new SqlConnection(_connStr);
            await using var cmd  = new SqlCommand(sql, conn);
            return await ReadAllAsync(cmd);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SQL Server unavailable. Falling back to 02_Data/products.csv.");
            return LoadFallbackFromCsv();
        }
    }

    // (1) Lọc theo danh mục + giá tối đa
    public async Task<List<Product>> FilterByCategoryAsync(string category, int maxPrice)
    {
        if (string.IsNullOrWhiteSpace(_connStr))
            return LoadFallbackFromCsv()
                .Where(p => string.Equals(p.Category, category, StringComparison.OrdinalIgnoreCase) && p.Price <= maxPrice)
                .OrderBy(p => p.Price)
                .ToList();

        const string sql = @"
            SELECT p.Id, p.Name, c.CategoryName AS Category, p.Price,
                   p.Size, p.Color, p.Description, p.ImageUrl
            FROM dbo.Products p
            JOIN dbo.Categories c ON c.CategoryId = p.CategoryId
            WHERE c.CategoryName = @Cat AND p.Price <= @MaxPrice
            ORDER BY p.Price;";

        await using var conn = new SqlConnection(_connStr);
        await using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Cat",      category);
        cmd.Parameters.AddWithValue("@MaxPrice", maxPrice);
        return await ReadAllAsync(cmd);
    }

    // (2) Lọc theo màu + size
    public async Task<List<Product>> FilterByColorSizeAsync(string color, string size)
    {
        if (string.IsNullOrWhiteSpace(_connStr))
            return LoadFallbackFromCsv()
                .Where(p => string.Equals(p.Color, color, StringComparison.OrdinalIgnoreCase)
                         && string.Equals(p.Size, size, StringComparison.OrdinalIgnoreCase))
                .ToList();

        const string sql = @"
            SELECT p.Id, p.Name, c.CategoryName AS Category, p.Price,
                   p.Size, p.Color, p.Description, p.ImageUrl
            FROM dbo.Products p
            JOIN dbo.Categories c ON c.CategoryId = p.CategoryId
            WHERE p.Color = @Color AND p.Size = @Size;";

        await using var conn = new SqlConnection(_connStr);
        await using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Color", color);
        cmd.Parameters.AddWithValue("@Size",  size);
        return await ReadAllAsync(cmd);
    }

    // (3) Kết hợp nhiều tiêu chí bằng SQL tham số hóa (chống SQL Injection), NULL = bỏ qua
    public async Task<List<Product>> SearchAsync(
        string? category, string? color, string? size, int? maxPrice, int? minPrice = null, string? keyword = null, string? gender = null)
    {
        if (string.IsNullOrWhiteSpace(_connStr))
            return FilterInMemory(LoadFallbackFromCsv(), category, color, size, maxPrice, minPrice, keyword, gender);

        try
        {
            const string sql = @"
                SELECT p.Id, p.Name, c.CategoryName AS Category, p.Price,
                       p.Size, p.Color, p.Description, p.ImageUrl, p.Gender
                FROM dbo.Products p
                JOIN dbo.Categories c ON c.CategoryId = p.CategoryId
                WHERE (@Cat      IS NULL OR c.CategoryName LIKE N'%' + @Cat + N'%')
                  AND (@Color    IS NULL OR p.Color        LIKE N'%' + @Color + N'%')
                  AND (@Size     IS NULL OR UPPER(p.Size)  LIKE N'%' + UPPER(@Size) + N'%')
                  AND (@MaxPrice IS NULL OR p.Price       <= @MaxPrice)
                  AND (@MinPrice IS NULL OR p.Price       >= @MinPrice)
                  AND (@Keyword  IS NULL OR p.Name         LIKE N'%' + @Keyword + N'%'
                                         OR p.Description  LIKE N'%' + @Keyword + N'%')
                  AND (@Gender   IS NULL OR p.Gender = @Gender
                                         OR (@Gender IN (N'Nữ', N'Nam') AND p.Gender = N'Unisex'))
                ORDER BY p.Price ASC, p.Id ASC;";

            await using var conn = new SqlConnection(_connStr);
            await using var cmd  = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@Cat",      System.Data.SqlDbType.NVarChar, 100).Value = string.IsNullOrWhiteSpace(category) ? DBNull.Value : category.Trim();
            cmd.Parameters.Add("@Color",    System.Data.SqlDbType.NVarChar, 50 ).Value = string.IsNullOrWhiteSpace(color)    ? DBNull.Value : color.Trim();
            cmd.Parameters.Add("@Size",     System.Data.SqlDbType.NVarChar, 10 ).Value = string.IsNullOrWhiteSpace(size)     ? DBNull.Value : size.Trim();
            cmd.Parameters.Add("@MaxPrice", System.Data.SqlDbType.Int          ).Value = maxPrice.HasValue ? maxPrice.Value : DBNull.Value;
            cmd.Parameters.Add("@MinPrice", System.Data.SqlDbType.Int          ).Value = minPrice.HasValue ? minPrice.Value : DBNull.Value;
            cmd.Parameters.Add("@Keyword",  System.Data.SqlDbType.NVarChar, 100).Value = string.IsNullOrWhiteSpace(keyword)  ? DBNull.Value : keyword.Trim();
            cmd.Parameters.Add("@Gender",   System.Data.SqlDbType.NVarChar, 30 ).Value = string.IsNullOrWhiteSpace(gender)   ? DBNull.Value : gender.Trim();
            return await ReadAllAsync(cmd);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SQL SearchAsync unavailable. Falling back to Canifa CSV.");
            return FilterInMemory(LoadFallbackFromCsv(), category, color, size, maxPrice, minPrice, keyword, gender);
        }
    }

    private static List<Product> FilterInMemory(
        List<Product> source, string? category, string? color, string? size, int? maxPrice, int? minPrice, string? keyword, string? gender = null)
    {
        return source
            .Where(p => (string.IsNullOrWhiteSpace(category) || p.Category.Contains(category, StringComparison.OrdinalIgnoreCase))
                     && (string.IsNullOrWhiteSpace(color)    || p.Color.Contains(color, StringComparison.OrdinalIgnoreCase))
                     && (string.IsNullOrWhiteSpace(size)     || p.Size.Split(',', StringSplitOptions.TrimEntries).Any(s => string.Equals(s, size, StringComparison.OrdinalIgnoreCase)))
                     && (!maxPrice.HasValue                  || p.Price <= maxPrice.Value)
                     && (!minPrice.HasValue                  || p.Price >= minPrice.Value)
                     && (string.IsNullOrWhiteSpace(keyword)  || p.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                                                             || p.Description.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                     && (string.IsNullOrWhiteSpace(gender)
                         || string.Equals(p.Gender, gender, StringComparison.OrdinalIgnoreCase)
                         || ((string.Equals(gender, "Nữ", StringComparison.OrdinalIgnoreCase) || string.Equals(gender, "Nam", StringComparison.OrdinalIgnoreCase))
                             && string.Equals(p.Gender, "Unisex", StringComparison.OrdinalIgnoreCase))))
            .OrderBy(p => p.Price)
            .ThenBy(p => p.Id)
            .ToList();
    }

    // === Helper map SqlDataReader → Product (khớp model thật của Ly) ===
    private static async Task<List<Product>> ReadAllAsync(SqlCommand cmd)
    {
        var list = new List<Product>();
        await cmd.Connection!.OpenAsync();
        await using var rd = await cmd.ExecuteReaderAsync();
        while (await rd.ReadAsync())
        {
            int id = rd.GetInt32(rd.GetOrdinal("Id"));
            string rawImg = rd.IsDBNull(rd.GetOrdinal("ImageUrl")) ? "" : rd.GetString(rd.GetOrdinal("ImageUrl"));
            list.Add(new Product
            {
                Id            = id,
                Name          = rd.GetString(rd.GetOrdinal("Name")),
                Category      = rd.GetString(rd.GetOrdinal("Category")),
                Price         = rd.GetInt32(rd.GetOrdinal("Price")),
                Size          = rd.IsDBNull(rd.GetOrdinal("Size"))  ? "" : rd.GetString(rd.GetOrdinal("Size")),
                Color         = rd.IsDBNull(rd.GetOrdinal("Color")) ? "" : rd.GetString(rd.GetOrdinal("Color")),
                Description   = rd.IsDBNull(rd.GetOrdinal("Description")) ? "" : rd.GetString(rd.GetOrdinal("Description")),
                ImageFileName = ResolveImageFileName(rawImg, id),
                Gender        = InferGender(
                    rd.GetString(rd.GetOrdinal("Name")),
                    rd.GetString(rd.GetOrdinal("Category")),
                    rd.IsDBNull(rd.GetOrdinal("Description")) ? "" : rd.GetString(rd.GetOrdinal("Description")),
                    TryGetStringColumn(rd, "Gender"))
            });
        }
        return list;
    }

    private static string ResolveImageFileName(string rawImg, int id)
    {
        if (!string.IsNullOrWhiteSpace(rawImg)
            && !rawImg.Contains("example.com", StringComparison.OrdinalIgnoreCase))
        {
            string trimmed = rawImg.Trim();
            if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith("/"))
            {
                return trimmed;
            }
            return Path.GetFileName(trimmed);
        }
        return $"prod_{((Math.Max(id, 1) - 1) % 8) + 1}.jpg";
    }

    private static string? TryGetStringColumn(SqlDataReader rd, string colName)
    {
        for (int i = 0; i < rd.FieldCount; i++)
        {
            if (string.Equals(rd.GetName(i), colName, StringComparison.OrdinalIgnoreCase))
                return rd.IsDBNull(i) ? null : rd.GetString(i);
        }
        return null;
    }

    private static string InferGender(string name, string category, string desc, string? explicitGender = null)
    {
        if (!string.IsNullOrWhiteSpace(explicitGender)) return explicitGender.Trim();
        string text = $"{name} {category} {desc}".ToLowerInvariant();
        if (text.Contains("bé gái") || text.Contains("be gai")) return "Bé gái";
        if (text.Contains("bé trai") || text.Contains("be trai")) return "Bé trai";
        if (text.Contains("trẻ em") || text.Contains("tre em") || text.Contains("kids")) return "Bé gái";
        if (text.Contains("nam") && !text.Contains("nữ")) return "Nam";
        if (text.Contains("đầm") || text.Contains("váy") || text.Contains("vay") || text.Contains("nữ") || text.Contains("croptop")) return "Nữ";
        if (text.Contains("polo") || text.Contains("kaki") || text.Contains("sơ mi") || text.Contains("hoodie") || text.Contains("jeans") || text.Contains("thun")) return "Unisex";
        return "Unisex";
    }

    private List<Product> LoadFallbackFromCsv()
    {
        var list = new List<Product>();
        string canifaPath = Path.Combine(_contentRoot, "02_Data", "products_canifa_sample.csv");
        string legacyPath = Path.Combine(_contentRoot, "02_Data", "products.csv");
        string csvPath = File.Exists(canifaPath) ? canifaPath : legacyPath;
        if (!File.Exists(csvPath))
            return list;

        var lines = File.ReadAllLines(csvPath);
        for (int i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            var cols = ParseCsvLine(lines[i]);
            if (cols.Count < 8) continue;
            if (!int.TryParse(cols[0].Trim(), out int id)) id = i;
            if (!int.TryParse(cols[3].Trim(), out int price)) price = 0;
            list.Add(new Product
            {
                Id            = id,
                Name          = cols[1].Trim(),
                Category      = cols[2].Trim(),
                Price         = price,
                Size          = cols[4].Trim(),
                Color         = cols[5].Trim(),
                Description   = cols[6].Trim(),
                ImageFileName = ResolveImageFileName(cols[7], id),
                Gender        = InferGender(cols[1], cols[2], cols[6], cols.Count > 8 ? cols[8] : null),
                ProductUrl    = cols.Count > 9 ? cols[9].Trim() : ""
            });
        }
        return list;
    }

    private static List<string> ParseCsvLine(string line)
    {
        var result = new List<string>();
        bool inQuotes = false;
        var current = new System.Text.StringBuilder();
        foreach (char c in line)
        {
            if (c == '"') { inQuotes = !inQuotes; continue; }
            if (c == ',' && !inQuotes)
            {
                result.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }
        result.Add(current.ToString());
        return result;
    }
}