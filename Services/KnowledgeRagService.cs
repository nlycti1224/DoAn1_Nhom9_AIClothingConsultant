using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

namespace AIClothingConsultant.Web.Services;

public record KnowledgeChunk(
    string SectionId,
    string Title,
    string SourceLabel,
    string Content,
    HashSet<string> Keywords);

/// <summary>
/// RAG service đọc & cắt đoạn (chunking) Cẩm nang VELOUR/Canifa (02_Data/cam_nang_canifa.md)
/// theo từng Mục để AI tra cứu chính xác bảng size, chính sách đổi trả/ship, bảo quản vải và trích dẫn nguồn.
/// </summary>
public class KnowledgeRagService
{
    private readonly List<KnowledgeChunk> _chunks = new();
    private readonly ILogger<KnowledgeRagService> _logger;

    private static readonly string[] HandbookSignals =
    {
        "size", "cỡ", "co ", "bảng size", "bang size", "chiều cao", "chieu cao", "cân nặng", "can nang",
        "1m", "cm", "kg", "trẻ em", "tre em", "bé gái", "be gai", "bé trai", "be trai", "người lớn", "nguoi lon",
        "đổi trả", "doi tra", "đổi hàng", "doi hang", "hoàn tiền", "hoan tien", "30 ngày", "30 ngay",
        "ship", "freeship", "giao hàng", "giao hang", "vận chuyển", "van chuyen", "phí ship", "phi ship",
        "đồng kiểm", "dong kiem", "mã giảm", "ma giam", "voucher", "khuyến mãi", "khuyen mai",
        "giặt", "giat", "bảo quản", "bao quan", "ủi", "ui ", "phơi", "phoi", "nước xả", "nuoc xa",
        "cotton", "len", "wool", "dạ", "phao", "trượt nước", "truot nuoc", "kaki", "jeans", "denim", "nỉ", "fleece"
    };

    public KnowledgeRagService(IWebHostEnvironment env, ILogger<KnowledgeRagService> logger)
    {
        _logger = logger;
        LoadHandbook(env.ContentRootPath);
    }

    public bool IsLoaded => _chunks.Count > 0;

    public bool IsHandbookIntent(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return false;
        string lower = query.ToLowerInvariant();
        if (HandbookSignals.Any(s => lower.Contains(s))) return true;
        return Regex.IsMatch(lower, @"\b\d\s*m\s*\d{1,2}\b|\b1[0-8]\d\s*cm\b|\b\d{2}\s*kg\b");
    }

    public List<KnowledgeChunk> Search(string query, int topK = 2)
    {
        if (_chunks.Count == 0 || string.IsNullOrWhiteSpace(query))
            return new List<KnowledgeChunk>();

        string lower = query.ToLowerInvariant();
        var qTokens = Tokenize(lower);

        var scored = new List<(KnowledgeChunk Chunk, double Score)>();
        foreach (var chunk in _chunks)
        {
            double score = 0;
            foreach (var tok in qTokens)
            {
                if (chunk.Keywords.Contains(tok)) score += 2.0;
                if (chunk.Title.ToLowerInvariant().Contains(tok)) score += 1.5;
            }

            // Domain boost theo từng mục chuẩn xác
            if (chunk.SectionId == "Mục 1" && (lower.Contains("người lớn") || lower.Contains("nam") || lower.Contains("nữ") || lower.Contains("size") || lower.Contains("cỡ") || lower.Contains("kg") || lower.Contains("cm") || lower.Contains("1m6") || lower.Contains("1m7")))
                score += 3.0;
            if (chunk.SectionId == "Mục 2" && (lower.Contains("bé") || lower.Contains("trẻ em") || lower.Contains("con") || lower.Contains("1m1") || lower.Contains("1m2") || lower.Contains("1m3") || lower.Contains("1m4") || lower.Contains("125") || lower.Contains("130") || lower.Contains("tuổi")))
                score += 4.5;
            if (chunk.SectionId == "Mục 3" && (lower.Contains("đổi") || lower.Contains("trả") || lower.Contains("ship") || lower.Contains("freeship") || lower.Contains("giao hàng") || lower.Contains("vận chuyển") || lower.Contains("30 ngày") || lower.Contains("mã") || lower.Contains("giảm")))
                score += 4.5;
            if (chunk.SectionId == "Mục 4" && (lower.Contains("giặt") || lower.Contains("bảo quản") || lower.Contains("phơi") || lower.Contains("ủi") || lower.Contains("nước xả") || lower.Contains("cotton") || lower.Contains("len") || lower.Contains("dạ") || lower.Contains("phao") || lower.Contains("trượt nước") || lower.Contains("kaki") || lower.Contains("jeans")))
                score += 4.5;

            if (score >= 3.0)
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
        string mdPath = Path.Combine(contentRoot, "02_Data", "cam_nang_canifa.md");
        if (!File.Exists(mdPath))
        {
            _logger.LogWarning("RAG handbook not found at {Path}", mdPath);
            return;
        }

        string raw = File.ReadAllText(mdPath);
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
            string sourceLabel = $"Cẩm nang Canifa · {title}";

            _chunks.Add(new KnowledgeChunk(
                sectionId,
                title,
                sourceLabel,
                $"[{sectionId}] {title}\n{body}",
                Tokenize(title + " " + body)));
        }

        _logger.LogInformation("[VELOUR RAG] Loaded {Count} handbook chunks from 02_Data/cam_nang_canifa.md", _chunks.Count);
    }

    private static HashSet<string> Tokenize(string text)
    {
        var matches = Regex.Matches(text.ToLowerInvariant(), @"[\p{L}\p{N}]{2,}");
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match m in matches)
            set.Add(m.Value);
        return set;
    }
}
