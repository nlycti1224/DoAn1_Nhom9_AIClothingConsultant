using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

namespace AIClothingConsultant.Web.Services;

public record KnowledgeChunk(
    string SectionId,
    string MetadataId,
    string Title,
    string SourceLabel,
    string Content,
    HashSet<string> Keywords,
    HashSet<string> KeywordsFolded);

/// <summary>
/// RAG service đọc & cắt đoạn (chunking) Cẩm nang VELOUR/Canifa (02_Data/clean/cam_nang_canifa_clean.md)
/// Hỗ trợ 2 chế độ:
/// - coarse (v0/v1): chunk theo mục lớn ##, topK=4, không bỏ dấu
/// - optimized (v2+): tách tiểu mục ### + matching cả có dấu & không dấu + metadata ID chuẩn (kb_muc_*)
/// </summary>
public class KnowledgeRagService
{
    private readonly List<KnowledgeChunk> _coarseChunks = new();
    private readonly List<KnowledgeChunk> _fineChunks = new();
    private readonly ILogger<KnowledgeRagService> _logger;

    private static readonly string[] HandbookSignals =
    {
        "size", "cỡ", "co ", "bảng size", "bang size", "chiều cao", "chieu cao", "cân nặng", "can nang",
        "1m", "cm", "kg", "trẻ em", "tre em", "bé gái", "be gai", "bé trai", "be trai", "người lớn", "nguoi lon",
        "đổi trả", "doi tra", "đổi hàng", "doi hang", "hoàn tiền", "hoan tien", "30 ngày", "30 ngay", "180 ngày", "180 ngay",
        "ship", "freeship", "giao hàng", "giao hang", "vận chuyển", "van chuyen", "phí ship", "phi ship",
        "miễn phí", "mien phi", "đồng kiểm", "dong kiem", "mã giảm", "ma giam", "voucher", "khuyến mãi", "khuyen mai",
        "giặt", "giat", "bảo quản", "bao quan", "ủi", "ui ", "phơi", "phoi", "sấy", "say ", "nước xả", "nuoc xa",
        "chính sách", "chinh sach", "điều kiện đổi", "dieu kien doi", "cotton", "len", "wool", "dạ", "phao", "trượt nước", "truot nuoc", "kaki", "jeans", "denim", "nỉ", "fleece"
    };

    public KnowledgeRagService(IWebHostEnvironment env, ILogger<KnowledgeRagService> logger)
    {
        _logger = logger;
        LoadHandbook(env.ContentRootPath);
    }

    public bool IsLoaded => _coarseChunks.Count > 0;

    public bool IsHandbookIntent(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return false;
        string lower = query.ToLowerInvariant();
        if (HandbookSignals.Any(s => lower.Contains(s))) return true;
        return Regex.IsMatch(lower, @"\b\d\s*m\s*\d{1,2}\b|\b1[0-8]\d\s*cm\b|\b\d{2}\s*kg\b");
    }

    public List<KnowledgeChunk> Search(string query, int topK = 2, bool optimizedChunking = true)
    {
        var pool = optimizedChunking && _fineChunks.Count > 0 ? _fineChunks : _coarseChunks;
        if (pool.Count == 0 || string.IsNullOrWhiteSpace(query))
            return new List<KnowledgeChunk>();

        string lower = query.ToLowerInvariant();
        string folded = RemoveDiacritics(lower);
        var qTokens = Tokenize(lower);
        var qFolded = Tokenize(folded);

        var scored = new List<(KnowledgeChunk Chunk, double Score)>();
        foreach (var chunk in pool)
        {
            double score = 0;
            foreach (var tok in qTokens)
            {
                if (chunk.Keywords.Contains(tok)) score += 2.0;
                if (chunk.Title.ToLowerInvariant().Contains(tok)) score += 1.5;
            }

            if (optimizedChunking)
            {
                foreach (var tok in qFolded)
                {
                    if (chunk.KeywordsFolded.Contains(tok)) score += 1.2;
                }
            }

            string titleLower = chunk.Title.ToLowerInvariant();
            if (chunk.SectionId == "Mục 1" && (folded.Contains("nguoi lon") || folded.Contains("nam") || folded.Contains("nu") || folded.Contains("size") || folded.Contains("kg") || folded.Contains("cm")))
            {
                score += 3.0;
                if (optimizedChunking)
                {
                    if (folded.Contains("nu") && titleLower.Contains("nữ")) score += 3.5;
                    if (folded.Contains("nam") && titleLower.Contains("nam")) score += 3.5;
                }
            }
            if (chunk.SectionId == "Mục 2" && (folded.Contains("be") || folded.Contains("tre em") || folded.Contains("con") || folded.Contains("tuoi") || folded.Contains("164") || folded.Contains("92")))
                score += 5.0;
            if (chunk.SectionId == "Mục 3" && (folded.Contains("doi") || folded.Contains("tra") || folded.Contains("ship") || folded.Contains("freeship") || folded.Contains("van chuyen") || folded.Contains("giao hang") || folded.Contains("chinh sach") || folded.Contains("30 ngay") || folded.Contains("180 ngay") || folded.Contains("mien phi") || folded.Contains("dieu kien")))
                score += 5.5;
            if (chunk.SectionId == "Mục 4" && (folded.Contains("giat") || folded.Contains("bao quan") || folded.Contains("phoi") || folded.Contains("ui") || folded.Contains("say") || folded.Contains("nuoc xa") || folded.Contains("cotton") || folded.Contains("len") || folded.Contains("da") || folded.Contains("phao") || folded.Contains("kaki") || folded.Contains("jeans")))
                score += 5.0;

            double minThreshold = optimizedChunking ? 3.5 : 1.0;
            if (score >= minThreshold)
                scored.Add((chunk, score));
        }

        return scored
            .OrderByDescending(x => x.Score)
            .Take(topK)
            .Select(x => x.Chunk)
            .ToList();
    }

    private void LoadHandbook(string contentRoot)
    {
        string cleanPath = Path.Combine(contentRoot, "02_Data", "clean", "cam_nang_canifa_clean.md");
        string legacyPath = Path.Combine(contentRoot, "02_Data", "cam_nang_canifa.md");
        string mdPath = File.Exists(cleanPath) ? cleanPath : legacyPath;

        if (!File.Exists(mdPath))
        {
            _logger.LogWarning("RAG handbook not found at {Path}", mdPath);
            return;
        }

        string raw = File.ReadAllText(mdPath, Encoding.UTF8);
        var parts = Regex.Split(raw, @"(?m)^##\s+");
        int idx = 0;
        foreach (var part in parts.Skip(1))
        {
            idx++;
            string trimmed = part.Trim();
            if (string.IsNullOrWhiteSpace(trimmed)) continue;
            int nl = trimmed.IndexOf('\n');
            string title = nl >= 0 ? trimmed[..nl].Trim() : trimmed;
            string body = nl >= 0 ? trimmed[(nl + 1)..].Trim() : "";

            var secMatch = Regex.Match(title, @"^(Mục\s*\d+)");
            string sectionId = secMatch.Success ? secMatch.Groups[1].Value : $"Mục {idx}";
            string metaId = MapMetadataId(sectionId);
            string sourceLabel = metaId;

            _coarseChunks.Add(new KnowledgeChunk(
                sectionId,
                metaId,
                title,
                sourceLabel,
                $"[{metaId}] {title}\n{body}",
                Tokenize(title + " " + body),
                Tokenize(RemoveDiacritics(title + " " + body))));

            // Fine-grained chunking: split subsections ### for better token efficiency (v2+)
            var subParts = Regex.Split(body, @"(?m)^###\s+");
            if (subParts.Length > 1)
            {
                string intro = subParts[0].Trim();
                foreach (var sp in subParts.Skip(1))
                {
                    string st = sp.Trim();
                    if (string.IsNullOrWhiteSpace(st)) continue;
                    int snl = st.IndexOf('\n');
                    string subTitle = snl >= 0 ? st[..snl].Trim() : st;
                    string subBody = snl >= 0 ? st[(snl + 1)..].Trim() : "";
                    string fullTitle = $"{title} — {subTitle}";
                    string content = string.IsNullOrWhiteSpace(intro)
                        ? $"[{metaId}] {fullTitle}\n{subBody}"
                        : $"[{metaId}] {fullTitle}\n{intro}\n{subBody}";

                    _fineChunks.Add(new KnowledgeChunk(
                        sectionId,
                        metaId,
                        fullTitle,
                        sourceLabel,
                        content,
                        Tokenize(fullTitle + " " + intro + " " + subBody),
                        Tokenize(RemoveDiacritics(fullTitle + " " + intro + " " + subBody))));
                }
            }
            else
            {
                _fineChunks.Add(new KnowledgeChunk(
                    sectionId,
                    metaId,
                    title,
                    sourceLabel,
                    $"[{metaId}] {title}\n{body}",
                    Tokenize(title + " " + body),
                    Tokenize(RemoveDiacritics(title + " " + body))));
            }
        }

        _logger.LogInformation(
            "[VELOUR RAG] Loaded {Coarse} coarse & {Fine} fine chunks from {Path}",
            _coarseChunks.Count, _fineChunks.Count, Path.GetFileName(mdPath));
    }

    private static string MapMetadataId(string sectionId) => sectionId switch
    {
        "Mục 1" => "kb_muc_1_size_nl",
        "Mục 2" => "kb_muc_2_size_te",
        "Mục 3" => "kb_muc_3_policy",
        "Mục 4" => "kb_muc_4_care",
        _ => "kb_cam_nang_all"
    };

    private static HashSet<string> Tokenize(string text)
    {
        var matches = Regex.Matches(text.ToLowerInvariant(), @"[\p{L}\p{N}]{2,}");
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match m in matches)
            set.Add(m.Value);
        return set;
    }

    public static string RemoveDiacritics(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        string normalized = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalized.Length);
        foreach (char c in normalized)
        {
            var cat = CharUnicodeInfo.GetUnicodeCategory(c);
            if (cat != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        }
        return sb.ToString().Normalize(NormalizationForm.FormC).Replace('đ', 'd').Replace('Đ', 'D');
    }
}
