using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using AIClothingConsultant.Web.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace AIClothingConsultant.Web.Services
{
    public class OllamaService
    {
        private readonly HttpClient _httpClient;
        private readonly ProductService _productService;
        private readonly ILogger<OllamaService> _logger;
        private readonly string _model;
        private readonly int _numThread;
        private readonly int _numCtx;
        private readonly int _numPredict;
        private static readonly List<ChatTurn> _history = new();
        private static readonly object _historyLock = new();

        private record ChatTurn(string Role, string Content);
        private record SearchCriteria(string? Category, string? Color, string? Size, int? MaxPrice, int? MinPrice, string? Keyword);

        public OllamaService(
            HttpClient httpClient,
            ProductService productService,
            IConfiguration configuration,
            ILogger<OllamaService> logger)
        {
            _httpClient = httpClient;
            _productService = productService;
            _logger = logger;

            string baseUrl = configuration["Ollama:BaseUrl"] ?? "http://localhost:11434/";
            if (!baseUrl.EndsWith('/')) baseUrl += "/";
            _model = configuration["Ollama:Model"] ?? "qwen2.5:3b";
            int timeoutSeconds = int.TryParse(configuration["Ollama:TimeoutSeconds"], out int sec) && sec > 0 ? sec : 150;

            // Auto-detect hardware specs (CPU logical threads & total RAM) to self-tune performance
            int logicalCores = Environment.ProcessorCount;
            double totalRamGb = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / (1024.0 * 1024.0 * 1024.0);

            int autoThreads;
            int autoCtx;
            int autoPredict;
            string profile;

            if (logicalCores >= 12 && totalRamGb >= 12)
            {
                // High-spec demo machine (e.g. Core i7 8C/16T, 16GB+ RAM)
                autoThreads = Math.Min(12, logicalCores - 2);
                autoCtx = 3072;
                autoPredict = 280;
                profile = "High-Performance";
            }
            else if (logicalCores >= 6 && totalRamGb >= 10)
            {
                // Mid-range machine (6-8 threads, 12-16GB RAM)
                autoThreads = Math.Max(4, logicalCores - 2);
                autoCtx = 2048;
                autoPredict = 220;
                profile = "Balanced";
            }
            else
            {
                // Low-spec laptop (e.g. 2C/4T, 8GB RAM): keep 1 thread free so Windows/Alt+Tab stays smooth
                autoThreads = Math.Max(2, logicalCores - 1);
                autoCtx = 1536;
                autoPredict = 150;
                profile = "Eco-Smooth";
            }

            // Allow manual override via appsettings if explicitly configured
            _numThread = int.TryParse(configuration["Ollama:NumThread"], out int th) && th > 0 ? th : autoThreads;
            _numCtx = int.TryParse(configuration["Ollama:NumCtx"], out int ctx) && ctx >= 512 ? ctx : autoCtx;
            _numPredict = int.TryParse(configuration["Ollama:NumPredict"], out int pred) && pred >= 64 ? pred : autoPredict;

            logger.LogInformation(
                "[Velour AI Auto-Tune] Profile={Profile} | Hardware: {Cores} threads, {Ram:F1} GB RAM -> num_thread={Threads}, num_ctx={Ctx}, num_predict={Predict}",
                profile, logicalCores, totalRamGb, _numThread, _numCtx, _numPredict);

            _httpClient.BaseAddress = new Uri(baseUrl);
            _httpClient.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
        }

        public void ResetSystemPrompt()
        {
            lock (_historyLock)
            {
                _history.Clear();
            }
        }

        /// <summary>
        /// Luồng 4 tầng (Mốc 4): Phân tích tiêu chí từ câu hỏi khách -> Lọc SQL tham số hóa -> Nhúng ngữ cảnh sản phẩm thật vào System Prompt -> Gọi Ollama Qwen2.5 -> Chuẩn hóa & kiểm chứng thẻ [IMG:id].
        /// </summary>
        public async Task<string> SendMessageAsync(string message, CancellationToken cancellationToken = default)
        {
            // Tầng 2 -> Tầng 3: Trích xuất điều kiện lọc & truy vấn SQL Server tham số hóa (KHÔNG để AI tự sinh SQL)
            var criteria = ExtractCriteria(message);
            bool hasFilter = criteria.Category != null || criteria.Color != null || criteria.Size != null
                          || criteria.MaxPrice.HasValue || criteria.MinPrice.HasValue || criteria.Keyword != null;

            List<Product> matched = hasFilter
                ? await _productService.SearchAsync(criteria.Category, criteria.Color, criteria.Size, criteria.MaxPrice, criteria.MinPrice, criteria.Keyword)
                : await _productService.GetAllProductsAsync();

            List<Product> contextProducts;
            string contextNote;

            if (hasFilter && matched.Count > 0)
            {
                contextProducts = matched.Take(6).ToList();
                contextNote = $"KẾT QUẢ LỌC SQL ({matched.Count} SP khớp, top {contextProducts.Count}):";
            }
            else if (hasFilter && matched.Count == 0)
            {
                // Không có SP khớp toàn bộ tiêu chí -> lấy tối đa 3 mẫu gần nhất cùng danh mục (nếu có)
                var near = criteria.Category != null
                    ? (await _productService.SearchAsync(criteria.Category, null, null, null)).Take(3).ToList()
                    : new List<Product>();
                contextProducts = near;
                contextNote = near.Count > 0
                    ? "KẾT QUẢ LỌC SQL: Không khớp đủ tiêu chí. Báo rõ và chỉ gợi ý mẫu gần nhất sau:"
                    : "KẾT QUẢ LỌC SQL: Trống. Từ chối lịch sự, không bịa sản phẩm.";
            }
            else if (IsClearlyOutOfScope(message))
            {
                contextProducts = new List<Product>();
                contextNote = "KHÁCH HỎI NGOÀI LĨNH VỰC THỜI TRANG (VELOUR chỉ bán áo, quần, váy, áo khoác). Hãy từ chối lịch sự trong 2 câu.";
            }
            else
            {
                // Câu hỏi chung chung -> truyền 6 mẫu tiêu biểu đủ danh mục để prompt gọn nhanh (~300 tokens)
                contextProducts = matched
                    .GroupBy(p => p.Category)
                    .SelectMany(g => g.Take(2))
                    .Take(6)
                    .ToList();
                contextNote = "SẢN PHẨM TIÊU BIỂU VELOUR:";
            }

            _logger.LogInformation(
                "[4-Layer SQL->AI] Criteria=(Cat={Cat}, Color={Color}, Size={Size}, Max={Max}, Kw={Kw}) -> Matched={Count}, Injected={Injected}",
                criteria.Category ?? "-", criteria.Color ?? "-", criteria.Size ?? "-",
                criteria.MaxPrice?.ToString() ?? "-", criteria.Keyword ?? "-", matched.Count, contextProducts.Count);

            var validIds = new HashSet<int>(contextProducts.Select(p => p.Id));
            string systemPrompt = BuildSystemPrompt(contextNote, contextProducts);

            var payloadMessages = new List<object>
            {
                new { role = "system", content = systemPrompt }
            };

            // Giữ tối đa 6 lượt hội thoại gần nhất để tiết kiệm token trên máy cấu hình vừa/yếu
            lock (_historyLock)
            {
                foreach (var turn in _history.TakeLast(6))
                {
                    payloadMessages.Add(new { role = turn.Role, content = turn.Content });
                }
            }
            payloadMessages.Add(new { role = "user", content = message });

            var request = new
            {
                model = _model,
                messages = payloadMessages,
                stream = false,
                keep_alive = "10m",
                options = new
                {
                    num_thread = _numThread,
                    num_ctx = _numCtx,
                    num_predict = _numPredict,
                    temperature = 0.5
                }
            };

            string json = JsonSerializer.Serialize(request);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            using HttpResponseMessage response =
                await _httpClient.PostAsync("api/chat", content, cancellationToken);

            response.EnsureSuccessStatusCode();

            string result = await response.Content.ReadAsStringAsync(cancellationToken);
            using JsonDocument document = JsonDocument.Parse(result);

            if (!document.RootElement.TryGetProperty("message", out var msgEl) ||
                !msgEl.TryGetProperty("content", out var contentEl))
            {
                throw new InvalidOperationException("Phản hồi từ Ollama không đúng định dạng mong đợi.");
            }

            string rawAnswer = contentEl.GetString() ?? "";
            string answer = SanitizeAiResponse(rawAnswer, validIds);

            lock (_historyLock)
            {
                _history.Add(new ChatTurn("user", message));
                _history.Add(new ChatTurn("assistant", answer));
                if (_history.Count > 12)
                    _history.RemoveRange(0, _history.Count - 12);
            }

            return answer;
        }

        private static bool IsClearlyOutOfScope(string message)
        {
            string lower = (message ?? "").ToLowerInvariant();
            var oos = new[] { "iphone", "samsung", "điện thoại", "dien thoai", "laptop", "máy tính", "giày", "giay", "sneaker", "dép", "túi xách", "đồng hồ", "son môi", "nước hoa", "giải toán", "viết code" };
            return oos.Any(k => lower.Contains(k));
        }

        private static string BuildSystemPrompt(string contextNote, List<Product> products)
        {
            if (products.Count == 0)
            {
                return $"""
                Bạn là Stylist của shop thời trang VELOUR (chỉ bán áo, quần, váy, áo khoác).
                {contextNote}
                Trả lời 100% tiếng Việt (cấm chữ Hán), 2 câu lịch sự báo shop hiện chưa có sản phẩm này và mời khách xem các mẫu thời trang khác. Tuyệt đối không bịa sản phẩm hay ID.
                """;
            }

            var sb = new StringBuilder();
            sb.AppendLine(contextNote);
            foreach (var p in products)
            {
                sb.AppendLine($"- {p.Name} [IMG:{p.Id}] (Màu: {p.Color}, Size: {p.Size}, Giá: {p.FormattedPrice})");
            }

            return $"""
            Bạn là Stylist thân thiện của shop thời trang VELOUR. Trả lời 100% tiếng Việt (cấm chữ Hán), gọn 2-4 câu.
            Các sản phẩm dưới đây ĐÃ ĐƯỢC LỌC ĐÚNG THEO YÊU CẦU CỦA KHÁCH từ CSDL SQL:
            {sb}
            Hãy giới thiệu trực tiếp các sản phẩm trên cho khách, giữ nguyên đúng tên, giá và bắt buộc gắn thẻ [IMG:ID] ngay cạnh tên từng sản phẩm (không bịa thêm sản phẩm khác).
            """;
        }

        private static SearchCriteria ExtractCriteria(string message)
        {
            string lower = (message ?? "").ToLowerInvariant();

            string? category = null;
            if (lower.Contains("áo khoác") || lower.Contains("ao khoac") || lower.Contains("hoodie") || lower.Contains("blazer") || lower.Contains("cardigan") || lower.Contains("jacket"))
                category = "Áo khoác";
            else if (lower.Contains("váy") || lower.Contains("vay") || lower.Contains("đầm") || lower.Contains("dam"))
                category = "Váy";
            else if (lower.Contains("quần") || lower.Contains("quan") || lower.Contains("jeans") || lower.Contains("jean") || lower.Contains("short"))
                category = "Quần";
            else if (lower.Contains("áo") || lower.Contains("ao"))
                category = "Áo";

            string? color = null;
            var colorMap = new (string key, string val)[]
            {
                ("trắng", "Trắng"), ("trang", "Trắng"),
                ("đen", "Đen"), ("den", "Đen"),
                ("be", "Be"), ("kem", "Kem"),
                ("xanh", "Xanh"), ("xám", "Xám"), ("xam", "Xám"),
                ("nâu", "Nâu"), ("nau", "Nâu"),
                ("hồng", "Hồng"), ("hong", "Hồng"),
                ("đỏ", "Đỏ"), ("vàng", "Vàng"), ("tím", "Tím")
            };
            foreach (var (key, val) in colorMap)
            {
                if (Regex.IsMatch(lower, $@"(?<!\p{{L}}){Regex.Escape(key)}(?!\p{{L}})"))
                {
                    color = val;
                    break;
                }
            }

            string? size = null;
            var sizeMatch = Regex.Match(lower, @"(?:size|cỡ|co)\s*(xxl|xl|xs|s|m|l)\b");
            if (sizeMatch.Success)
                size = sizeMatch.Groups[1].Value.ToUpperInvariant();

            int? maxPrice = null;
            int? minPrice = null;
            var rangeMatch = Regex.Match(lower, @"(\d{2,4})\s*k\s*(?:-|đến|tới|den|toi)\s*(\d{2,4})\s*k");
            if (rangeMatch.Success)
            {
                minPrice = int.Parse(rangeMatch.Groups[1].Value) * 1000;
                maxPrice = int.Parse(rangeMatch.Groups[2].Value) * 1000;
            }
            else
            {
                var underK = Regex.Match(lower, @"(?:dưới|duoi|<|<=|tối đa|toi da|tầm|tam|khoảng|khoang)\s*(\d{2,4})\s*k");
                if (underK.Success)
                {
                    maxPrice = int.Parse(underK.Groups[1].Value) * 1000;
                }
                else
                {
                    var underVnd = Regex.Match(lower, @"(?:dưới|duoi|<|<=)\s*(\d{1,3}(?:[.,]\d{3})+)");
                    if (underVnd.Success)
                    {
                        string digits = Regex.Replace(underVnd.Groups[1].Value, @"[.,]", "");
                        if (int.TryParse(digits, out int v)) maxPrice = v;
                    }
                }
            }

            string? keyword = null;
            var kwList = new[] { "thun", "sơ mi", "polo", "len", "hoodie", "blazer", "cardigan", "jeans", "kaki", "đi tiệc", "đi làm", "công sở", "đi chơi" };
            foreach (var kw in kwList)
            {
                if (lower.Contains(kw)) { keyword = kw; break; }
            }

            return new SearchCriteria(category, color, size, maxPrice, minPrice, keyword);
        }

        /// <summary>
        /// Post-processing guard for small local models (qwen2.5:3b):
        /// normalizes product image tags to [IMG:id], strips hallucinated IDs not in SQL results, and strips stray Chinese characters.
        /// </summary>
        private static string SanitizeAiResponse(string raw, HashSet<int> validIds)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";

            // 1. Normalize malformed product tags like [ID 1], [Mã: 1], [MID:1] -> [IMG:1] and drop non-existent IDs
            string text = Regex.Replace(
                raw,
                @"\[(?:ID|Mã|Ma|MID|IMG|IMAGE)\s*:?\s*(\d+)\]",
                m => int.TryParse(m.Groups[1].Value, out int id) && validIds.Contains(id) ? $"[IMG:{id}]" : "",
                RegexOptions.IgnoreCase);

            // 2. Replace Chinese punctuation with standard Vietnamese punctuation
            text = text.Replace("。", ".").Replace("，", ",").Replace("！", "!").Replace("？", "?");

            // 3. Remove any stray CJK Unified Ideographs (Chinese characters)
            text = Regex.Replace(text, @"[\u4E00-\u9FFF\u3400-\u4DBF]+", "");

            // 4. Tidy extra spaces before punctuation
            text = Regex.Replace(text, @"[ \t]{2,}", " ");
            text = Regex.Replace(text, @" +([.,!?])", "$1");

            return text.Trim();
        }
    }
}

