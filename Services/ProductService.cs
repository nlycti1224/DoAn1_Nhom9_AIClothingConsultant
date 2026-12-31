using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using AIClothingConsultant.Web.Models;

namespace AIClothingConsultant.Web.Services;

public class ProductService
{
    private readonly string? _connStr;
    private readonly string _contentRoot;
    private readonly ILogger<ProductService> _logger;

    private static List<Product>? _csvCache;
    private static Dictionary<int, List<ProductVariant>>? _csvVariantsCache;
    private static readonly object _csvLock = new();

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
            _logger.LogWarning("ConnectionStrings:DefaultConnection is not configured. Falling back to 02_Data/clean/products_spu.csv.");
        }
    }

    public List<Product> GetAllProducts()
        => GetAllProductsAsync().GetAwaiter().GetResult();

    public async Task<List<Product>> GetAllProductsAsync()
    {
        if (string.IsNullOrWhiteSpace(_connStr))
            return LoadFallbackFromCsv();

        try
        {
            const string spuSql = @"
                SELECT
                    ProductId, Name, Category, Gender,
                    CAST(BasePrice AS INT) AS Price,
                    FitType, Style, Occasion, Description, ImageUrl, SourceUrl,
                    N'' AS Color, N'' AS Size, N'' AS SampleSku
                FROM dbo.Products
                ORDER BY TRY_CAST(ProductId AS INT), ProductId;";

            const string varSql = @"
                SELECT ProductId, Color, Size, SKU
                FROM dbo.ProductVariants
                ORDER BY ProductId, SKU;";

            await using var conn = new SqlConnection(_connStr);
            await conn.OpenAsync();

            var colorsByPid = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
            var sizesByPid = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
            var firstSkuByPid = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            await using (var vcmd = new SqlCommand(varSql, conn))
            await using (var vrd = await vcmd.ExecuteReaderAsync())
            {
                while (await vrd.ReadAsync())
                {
                    string pid = vrd.GetString(0);
                    string col = vrd.GetString(1);
                    string sz = vrd.GetString(2);
                    string sku = vrd.GetString(3);

                    if (!colorsByPid.TryGetValue(pid, out var cset))
                        colorsByPid[pid] = cset = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    cset.Add(col);

                    if (!sizesByPid.TryGetValue(pid, out var sset))
                        sizesByPid[pid] = sset = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    sset.Add(sz);

                    firstSkuByPid.TryAdd(pid, sku);
                }
            }

            await using var cmd = new SqlCommand(spuSql, conn);
            var list = await ReadSpuAllAsync(cmd, closeConnection: false);
            foreach (var p in list)
            {
                string key = p.Id.ToString();
                if (colorsByPid.TryGetValue(key, out var cs))
                    p.Color = string.Join(", ", cs.OrderBy(x => x));
                if (sizesByPid.TryGetValue(key, out var ss))
                    p.Size = string.Join(", ", ss.OrderBy(x => x));
                if (firstSkuByPid.TryGetValue(key, out var sku))
                {
                    int dash = sku.LastIndexOf('-');
                    p.SkuCode = dash > 0 ? sku[..dash] : sku;
                }
            }
            return list;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SQL Server SPU-SKU query unavailable. Falling back to 02_Data/clean CSV.");
            return LoadFallbackFromCsv();
        }
    }

    public async Task<List<Product>> FilterByCategoryAsync(string category, int maxPrice)
        => await SearchAsync(category, null, null, maxPrice);

    public async Task<List<Product>> FilterByColorSizeAsync(string color, string size)
        => await SearchAsync(null, color, size, null);

    /// <summary>
    /// Lọc đa tiêu chí tham số hóa trên schema 2 bảng SPU-SKU (dbo.Products + dbo.ProductVariants).
    /// Chống SQL Injection tuyệt đối; tham số NULL = bỏ qua.
    /// </summary>
    public async Task<List<Product>> SearchAsync(
        string? category, string? color, string? size, int? maxPrice, int? minPrice = null, string? keyword = null, string? gender = null, bool excludeKids = false, bool sortPriceDesc = false)
    {
        if (string.IsNullOrWhiteSpace(_connStr))
            return FilterInMemory(LoadFallbackFromCsv(), category, color, size, maxPrice, minPrice, keyword, gender, excludeKids, sortPriceDesc);

        string? keywordAlt = null;
        if (string.Equals(keyword?.Trim(), "thun", StringComparison.OrdinalIgnoreCase)) keywordAlt = "phông";
        else if (string.Equals(keyword?.Trim(), "phông", StringComparison.OrdinalIgnoreCase)) keywordAlt = "thun";

        try
        {
            const string sql = @"
                SELECT TOP 200
                    p.ProductId,
                    p.Name,
                    p.Category,
                    p.Gender,
                    CAST(p.BasePrice AS INT) AS Price,
                    p.FitType,
                    p.Style,
                    p.Occasion,
                    p.Description,
                    p.ImageUrl,
                    p.SourceUrl,
                    ISNULL(v.Colors, N'') AS Color,
                    ISNULL(v.Sizes, N'') AS Size,
                    ISNULL(v.SampleSku, N'') AS SampleSku
                FROM dbo.Products p
                OUTER APPLY (
                    SELECT
                        STRING_AGG(c.Color, N', ') AS Colors,
                        (SELECT STRING_AGG(s.Size, N', ')
                         FROM (SELECT DISTINCT Size FROM dbo.ProductVariants WHERE ProductId = p.ProductId) s) AS Sizes,
                        (SELECT TOP 1 SKU FROM dbo.ProductVariants WHERE ProductId = p.ProductId ORDER BY SKU) AS SampleSku
                    FROM (SELECT DISTINCT Color FROM dbo.ProductVariants WHERE ProductId = p.ProductId) c
                ) v
                WHERE (@Cat      IS NULL OR p.Category LIKE N'%' + @Cat + N'%')
                  AND (@MaxPrice IS NULL OR p.BasePrice <= @MaxPrice)
                  AND (@MinPrice IS NULL OR p.BasePrice >= @MinPrice)
                  AND (@Keyword  IS NULL OR p.Name LIKE N'%' + @Keyword + N'%'
                                         OR p.Description LIKE N'%' + @Keyword + N'%'
                                         OR p.SourceUrl LIKE N'%' + @Keyword + N'%'
                                         OR (@KeywordAlt IS NOT NULL AND (
                                                p.Name LIKE N'%' + @KeywordAlt + N'%'
                                             OR p.Description LIKE N'%' + @KeywordAlt + N'%'
                                             OR p.SourceUrl LIKE N'%' + @KeywordAlt + N'%')))
                  AND (@Gender   IS NULL OR p.Gender = @Gender
                                         OR (@Gender IN (N'Nữ', N'Nam') AND p.Gender = N'Unisex'))
                  AND (@ExcludeKids = 0 OR (p.Gender NOT IN (N'Bé gái', N'Bé trai')
                                            AND p.Name NOT LIKE N'%bé gái%'
                                            AND p.Name NOT LIKE N'%bé trai%'
                                            AND p.Name NOT LIKE N'%trẻ em%'))
                  AND ((@Color IS NULL AND @Size IS NULL)
                       OR EXISTS (
                           SELECT 1 FROM dbo.ProductVariants pv
                           WHERE pv.ProductId = p.ProductId
                             AND (@Color IS NULL OR pv.Color LIKE N'%' + @Color + N'%')
                             AND (@Size  IS NULL OR UPPER(pv.Size) = UPPER(@Size)
                                                 OR (UPPER(@Size) = N'XXL' AND UPPER(pv.Size) = N'2XL')
                                                 OR (UPPER(@Size) = N'2XL' AND UPPER(pv.Size) = N'XXL'))
                       ))
                ORDER BY
                    CASE WHEN @SortPriceDesc = 1 THEN p.BasePrice ELSE 0 END DESC,
                    CASE WHEN @SortPriceDesc = 0 THEN p.BasePrice ELSE 0 END ASC,
                    TRY_CAST(p.ProductId AS INT), p.ProductId;";

            await using var conn = new SqlConnection(_connStr);
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@Cat", System.Data.SqlDbType.NVarChar, 100).Value = string.IsNullOrWhiteSpace(category) ? DBNull.Value : category.Trim();
            cmd.Parameters.Add("@Color", System.Data.SqlDbType.NVarChar, 50).Value = string.IsNullOrWhiteSpace(color) ? DBNull.Value : color.Trim();
            cmd.Parameters.Add("@Size", System.Data.SqlDbType.NVarChar, 15).Value = string.IsNullOrWhiteSpace(size) ? DBNull.Value : size.Trim();
            cmd.Parameters.Add("@MaxPrice", System.Data.SqlDbType.Int).Value = maxPrice.HasValue ? maxPrice.Value : DBNull.Value;
            cmd.Parameters.Add("@MinPrice", System.Data.SqlDbType.Int).Value = minPrice.HasValue ? minPrice.Value : DBNull.Value;
            cmd.Parameters.Add("@Keyword", System.Data.SqlDbType.NVarChar, 100).Value = string.IsNullOrWhiteSpace(keyword) ? DBNull.Value : keyword.Trim();
            cmd.Parameters.Add("@KeywordAlt", System.Data.SqlDbType.NVarChar, 100).Value = string.IsNullOrWhiteSpace(keywordAlt) ? DBNull.Value : keywordAlt;
            cmd.Parameters.Add("@Gender", System.Data.SqlDbType.NVarChar, 30).Value = string.IsNullOrWhiteSpace(gender) ? DBNull.Value : gender.Trim();
            cmd.Parameters.Add("@ExcludeKids", System.Data.SqlDbType.Bit).Value = excludeKids;
            cmd.Parameters.Add("@SortPriceDesc", System.Data.SqlDbType.Bit).Value = sortPriceDesc;
            return await ReadSpuAllAsync(cmd);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SQL SPU-SKU SearchAsync unavailable. Falling back to Canifa CSV.");
            return FilterInMemory(LoadFallbackFromCsv(), category, color, size, maxPrice, minPrice, keyword, gender, excludeKids, sortPriceDesc);
        }
    }

    /// <summary>
    /// Tra cứu chính xác theo danh sách mã SPU/SKU (ví dụ: 8TP26S015-SB001, 8TP26A001-SK010, 1ST26S001).
    /// </summary>
    public async Task<List<Product>> SearchByCodesAsync(IEnumerable<string> codes)
    {
        var normalized = codes
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim().ToUpperInvariant())
            .Distinct()
            .Take(5)
            .ToList();

        if (normalized.Count == 0)
            return new List<Product>();

        var results = new List<Product>();
        var seen = new HashSet<int>();

        if (!string.IsNullOrWhiteSpace(_connStr))
        {
            try
            {
                await using var conn = new SqlConnection(_connStr);
                await conn.OpenAsync();
                foreach (var code in normalized)
                {
                    string spuPrefix = code.Contains('-') ? code.Split('-')[0] : code;
                    const string sql = @"
                        SELECT TOP 3
                            p.ProductId,
                            p.Name,
                            p.Category,
                            p.Gender,
                            CAST(p.BasePrice AS INT) AS Price,
                            p.FitType,
                            p.Style,
                            p.Occasion,
                            p.Description,
                            p.ImageUrl,
                            p.SourceUrl,
                            ISNULL(v.Colors, N'') AS Color,
                            ISNULL(v.Sizes, N'') AS Size,
                            ISNULL(v.SampleSku, N'') AS SampleSku
                        FROM dbo.Products p
                        OUTER APPLY (
                            SELECT
                                STRING_AGG(c.Color, N', ') AS Colors,
                                (SELECT STRING_AGG(s.Size, N', ')
                                 FROM (SELECT DISTINCT Size FROM dbo.ProductVariants WHERE ProductId = p.ProductId) s) AS Sizes,
                                (SELECT TOP 1 SKU FROM dbo.ProductVariants WHERE ProductId = p.ProductId ORDER BY SKU) AS SampleSku
                            FROM (SELECT DISTINCT Color FROM dbo.ProductVariants WHERE ProductId = p.ProductId) c
                        ) v
                        WHERE EXISTS (
                            SELECT 1 FROM dbo.ProductVariants pv
                            WHERE pv.ProductId = p.ProductId AND pv.SKU LIKE @CodePrefix
                        )
                        OR p.Description LIKE N'%' + @SpuPrefix + N'%'
                        OR p.SourceUrl LIKE N'%' + @SpuPrefix + N'%'
                        ORDER BY TRY_CAST(p.ProductId AS INT), p.ProductId;";

                    await using var cmd = new SqlCommand(sql, conn);
                    cmd.Parameters.Add("@CodePrefix", System.Data.SqlDbType.NVarChar, 70).Value = code + "%";
                    cmd.Parameters.Add("@SpuPrefix", System.Data.SqlDbType.NVarChar, 40).Value = spuPrefix;

                    var found = await ReadSpuAllAsync(cmd, closeConnection: false);
                    foreach (var p in found)
                    {
                        if (seen.Add(p.Id))
                            results.Add(p);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "SearchByCodesAsync SQL failed; falling back to CSV.");
            }
        }

        if (results.Count == 0)
        {
            var all = LoadFallbackFromCsv();
            foreach (var code in normalized)
            {
                string spuPrefix = code.Contains('-') ? code.Split('-')[0] : code;
                foreach (var p in all.Where(x =>
                    x.SkuCode.StartsWith(code, StringComparison.OrdinalIgnoreCase)
                    || x.Description.Contains(spuPrefix, StringComparison.OrdinalIgnoreCase)
                    || x.ProductUrl.Contains(spuPrefix, StringComparison.OrdinalIgnoreCase)))
                {
                    if (seen.Add(p.Id))
                        results.Add(p);
                }
            }
        }

        await EnrichVariantSummariesAsync(results);
        return results;
    }

    public async Task<List<ProductVariant>> GetVariantsByProductIdAsync(int productId)
    {
        string pid = productId.ToString();
        if (!string.IsNullOrWhiteSpace(_connStr))
        {
            try
            {
                const string sql = @"
                    SELECT SKU, ProductId, Color, Size, CAST(Price AS INT) AS Price, Stock
                    FROM dbo.ProductVariants
                    WHERE ProductId = @Pid
                    ORDER BY Color, Size;";

                var list = new List<ProductVariant>();
                await using var conn = new SqlConnection(_connStr);
                await conn.OpenAsync();
                await using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.Add("@Pid", System.Data.SqlDbType.NVarChar, 64).Value = pid;
                await using var rd = await cmd.ExecuteReaderAsync();
                while (await rd.ReadAsync())
                {
                    list.Add(new ProductVariant
                    {
                        Sku = rd.GetString(0),
                        ProductId = rd.GetString(1),
                        Color = rd.GetString(2),
                        Size = rd.GetString(3),
                        Price = rd.GetInt32(4),
                        Stock = rd.GetInt32(5)
                    });
                }
                if (list.Count > 0) return list;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "GetVariantsByProductIdAsync failed for {Pid}", pid);
            }
        }

        LoadFallbackFromCsv();
        return _csvVariantsCache != null && _csvVariantsCache.TryGetValue(productId, out var vars)
            ? vars
            : new List<ProductVariant>();
    }

    public async Task EnrichVariantSummariesAsync(List<Product> products)
    {
        foreach (var p in products)
        {
            var vars = await GetVariantsByProductIdAsync(p.Id);
            if (vars.Count == 0) continue;

            var colorGroups = vars
                .GroupBy(v => v.Color)
                .Select(g =>
                {
                    string prefix = g.First().Sku;
                    int lastDash = prefix.LastIndexOf('-');
                    string colorSku = lastDash > 0 ? prefix[..lastDash] : prefix;
                    var prices = g.Select(x => x.Price).Distinct().OrderBy(x => x).ToList();
                    string priceText = prices.Count == 1 ? $"{prices[0]:N0} ₫" : $"{prices.First():N0}–{prices.Last():N0} ₫";
                    string sizes = string.Join(", ", g.Select(x => x.Size).Distinct());
                    return $"{g.Key} [SKU:{colorSku}, Giá niêm yết SKU:{priceText}, Size:{sizes}]";
                })
                .Take(5);

            p.VariantsSummary = string.Join("; ", colorGroups);
        }
    }

    private static List<Product> FilterInMemory(
        List<Product> source, string? category, string? color, string? size, int? maxPrice, int? minPrice, string? keyword, string? gender = null, bool excludeKids = false, bool sortPriceDesc = false)
    {
        string? keywordAlt = null;
        if (string.Equals(keyword?.Trim(), "thun", StringComparison.OrdinalIgnoreCase)) keywordAlt = "phông";
        else if (string.Equals(keyword?.Trim(), "phông", StringComparison.OrdinalIgnoreCase)) keywordAlt = "thun";

        var filtered = source
            .Where(p => (string.IsNullOrWhiteSpace(category) || p.Category.Contains(category, StringComparison.OrdinalIgnoreCase))
                     && (string.IsNullOrWhiteSpace(color) || p.Color.Contains(color, StringComparison.OrdinalIgnoreCase))
                     && (string.IsNullOrWhiteSpace(size) || p.Size.Split(',', StringSplitOptions.TrimEntries).Any(s => string.Equals(s, size, StringComparison.OrdinalIgnoreCase)))
                     && (!maxPrice.HasValue || p.Price <= maxPrice.Value)
                     && (!minPrice.HasValue || p.Price >= minPrice.Value)
                     && (string.IsNullOrWhiteSpace(keyword) || p.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                                                             || p.Description.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                                                             || p.ProductUrl.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                                                             || (!string.IsNullOrWhiteSpace(keywordAlt) && (
                                                                    p.Name.Contains(keywordAlt, StringComparison.OrdinalIgnoreCase)
                                                                 || p.Description.Contains(keywordAlt, StringComparison.OrdinalIgnoreCase)
                                                                 || p.ProductUrl.Contains(keywordAlt, StringComparison.OrdinalIgnoreCase))))
                     && (string.IsNullOrWhiteSpace(gender)
                         || string.Equals(p.Gender, gender, StringComparison.OrdinalIgnoreCase)
                         || ((string.Equals(gender, "Nữ", StringComparison.OrdinalIgnoreCase) || string.Equals(gender, "Nam", StringComparison.OrdinalIgnoreCase))
                             && string.Equals(p.Gender, "Unisex", StringComparison.OrdinalIgnoreCase)))
                     && (!excludeKids
                         || (!string.Equals(p.Gender, "Bé gái", StringComparison.OrdinalIgnoreCase)
                             && !string.Equals(p.Gender, "Bé trai", StringComparison.OrdinalIgnoreCase)
                             && !p.Name.Contains("bé gái", StringComparison.OrdinalIgnoreCase)
                             && !p.Name.Contains("bé trai", StringComparison.OrdinalIgnoreCase)
                             && !p.Name.Contains("trẻ em", StringComparison.OrdinalIgnoreCase))));

        return (sortPriceDesc ? filtered.OrderByDescending(p => p.Price) : filtered.OrderBy(p => p.Price))
            .ThenBy(p => p.Id)
            .ToList();
    }

    private static async Task<List<Product>> ReadSpuAllAsync(SqlCommand cmd, bool closeConnection = true)
    {
        var list = new List<Product>();
        if (closeConnection)
            await cmd.Connection!.OpenAsync();

        await using var rd = await cmd.ExecuteReaderAsync();
        while (await rd.ReadAsync())
        {
            string pidStr = rd.GetString(rd.GetOrdinal("ProductId"));
            if (!int.TryParse(pidStr, out int id)) id = Math.Abs(pidStr.GetHashCode());
            string rawImg = rd.IsDBNull(rd.GetOrdinal("ImageUrl")) ? "" : rd.GetString(rd.GetOrdinal("ImageUrl"));
            string desc = rd.IsDBNull(rd.GetOrdinal("Description")) ? "" : rd.GetString(rd.GetOrdinal("Description"));
            string sampleSku = rd.IsDBNull(rd.GetOrdinal("SampleSku")) ? "" : rd.GetString(rd.GetOrdinal("SampleSku"));
            string spuCode = ExtractSpuCode(desc, sampleSku);

            list.Add(new Product
            {
                Id = id,
                Name = rd.GetString(rd.GetOrdinal("Name")),
                Category = rd.GetString(rd.GetOrdinal("Category")),
                Price = rd.GetInt32(rd.GetOrdinal("Price")),
                Size = rd.IsDBNull(rd.GetOrdinal("Size")) ? "" : rd.GetString(rd.GetOrdinal("Size")),
                Color = rd.IsDBNull(rd.GetOrdinal("Color")) ? "" : rd.GetString(rd.GetOrdinal("Color")),
                Description = desc,
                ImageFileName = ResolveImageFileName(rawImg, id),
                Gender = rd.IsDBNull(rd.GetOrdinal("Gender")) ? "Unisex" : rd.GetString(rd.GetOrdinal("Gender")),
                ProductUrl = rd.IsDBNull(rd.GetOrdinal("SourceUrl")) ? "" : rd.GetString(rd.GetOrdinal("SourceUrl")),
                FitType = rd.IsDBNull(rd.GetOrdinal("FitType")) ? "" : rd.GetString(rd.GetOrdinal("FitType")),
                Style = rd.IsDBNull(rd.GetOrdinal("Style")) ? "" : rd.GetString(rd.GetOrdinal("Style")),
                Occasion = rd.IsDBNull(rd.GetOrdinal("Occasion")) ? "" : rd.GetString(rd.GetOrdinal("Occasion")),
                SkuCode = spuCode
            });
        }
        return list;
    }

    private static string ExtractSpuCode(string desc, string sampleSku)
    {
        if (!string.IsNullOrWhiteSpace(sampleSku))
        {
            int dash = sampleSku.LastIndexOf('-');
            if (dash > 0) return sampleSku[..dash];
            return sampleSku;
        }
        var m = Regex.Match(desc ?? "", @"SPU\s+([A-Z0-9]+)", RegexOptions.IgnoreCase);
        return m.Success ? m.Groups[1].Value.ToUpperInvariant() : "";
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

    private List<Product> LoadFallbackFromCsv()
    {
        lock (_csvLock)
        {
            if (_csvCache != null) return _csvCache;

            var spuPath = Path.Combine(_contentRoot, "02_Data", "clean", "products_spu.csv");
            var skuPath = Path.Combine(_contentRoot, "02_Data", "clean", "product_variants_sku.csv");
            var list = new List<Product>();
            var variantsByPid = new Dictionary<int, List<ProductVariant>>();

            if (File.Exists(skuPath))
            {
                var skuLines = File.ReadAllLines(skuPath, Encoding.UTF8);
                for (int i = 1; i < skuLines.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(skuLines[i])) continue;
                    var cols = ParseCsvLine(skuLines[i]);
                    if (cols.Count < 6) continue;
                    if (!int.TryParse(cols[1].Trim(), out int pid)) continue;
                    int.TryParse(cols[4].Trim(), out int pr);
                    int.TryParse(cols[5].Trim(), out int st);
                    if (!variantsByPid.TryGetValue(pid, out var vlist))
                    {
                        vlist = new List<ProductVariant>();
                        variantsByPid[pid] = vlist;
                    }
                    vlist.Add(new ProductVariant
                    {
                        Sku = cols[0].Trim(),
                        ProductId = cols[1].Trim(),
                        Color = cols[2].Trim(),
                        Size = cols[3].Trim(),
                        Price = pr,
                        Stock = st
                    });
                }
            }

            if (File.Exists(spuPath))
            {
                var lines = File.ReadAllLines(spuPath, Encoding.UTF8);
                for (int i = 1; i < lines.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(lines[i])) continue;
                    var cols = ParseCsvLine(lines[i]);
                    if (cols.Count < 12) continue;
                    if (!int.TryParse(cols[0].Trim(), out int id)) id = i;
                    int.TryParse(cols[4].Trim(), out int price);
                    variantsByPid.TryGetValue(id, out var vars);
                    string colors = vars != null ? string.Join(", ", vars.Select(v => v.Color).Distinct()) : "";
                    string sizes = vars != null ? string.Join(", ", vars.Select(v => v.Size).Distinct()) : "";
                    string sampleSku = vars != null && vars.Count > 0 ? vars[0].Sku : "";

                    list.Add(new Product
                    {
                        Id = id,
                        Name = cols[1].Trim(),
                        Category = cols[2].Trim(),
                        Gender = cols[3].Trim(),
                        Price = price,
                        FitType = cols[5].Trim(),
                        Style = cols[7].Trim(),
                        Occasion = cols[8].Trim(),
                        Description = cols[9].Trim(),
                        ImageFileName = ResolveImageFileName(cols[10], id),
                        ProductUrl = cols[11].Trim(),
                        Color = colors,
                        Size = sizes,
                        SkuCode = ExtractSpuCode(cols[9], sampleSku)
                    });
                }
            }

            _csvCache = list;
            _csvVariantsCache = variantsByPid;
            return _csvCache;
        }
    }

    private static List<string> ParseCsvLine(string line)
    {
        var result = new List<string>();
        bool inQuotes = false;
        var current = new StringBuilder();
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
