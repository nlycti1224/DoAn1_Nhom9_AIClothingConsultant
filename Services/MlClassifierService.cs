using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

namespace AIClothingConsultant.Web.Services
{
    public record MlPrediction(string Label, double Confidence);

    public record MlAnalysisResult(
        MlPrediction Intent,
        MlPrediction Gender,
        MlPrediction BodyType,
        double LatencyMs);

    /// <summary>
    /// Pure-C# ML inference engine (<2ms, zero Python runtime dependency).
    /// Loads TF-IDF (Word 1-2 grams + Char_WB 3-4 grams) + Logistic Regression weights
    /// and 250 Canifa sparse product vectors from 05_AI_Training/velour_ml_model.json.
    /// </summary>
    public class MlClassifierService
    {
        private static readonly Regex WordTokenRegex = new(@"\b[\p{L}\p{N}_]+\b", RegexOptions.Compiled);

        private readonly ILogger<MlClassifierService> _logger;
        private readonly ModelData? _model;

        public bool IsLoaded => _model != null;

        public MlClassifierService(IWebHostEnvironment env, ILogger<MlClassifierService> logger)
        {
            _logger = logger;
            string modelPath = Path.Combine(env.ContentRootPath, "05_AI_Training", "velour_ml_model.json");

            if (!File.Exists(modelPath))
            {
                _logger.LogWarning("[Velour ML] Model file not found at {Path}. Running in rule-based fallback mode.", modelPath);
                return;
            }

            try
            {
                var sw = Stopwatch.StartNew();
                using var stream = File.OpenRead(modelPath);
                using var doc = JsonDocument.Parse(stream);
                _model = ParseModel(doc.RootElement);
                sw.Stop();
                _logger.LogInformation(
                    "[Velour ML] Loaded {Path} in {Ms}ms (WordVocab={W}, CharVocab={C}, Products={P})",
                    modelPath, sw.ElapsedMilliseconds, _model.WordVocab.Count, _model.CharVocab.Count, _model.Products.Count);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "[Velour ML] Failed to load {Path}. Falling back to rule-based mode.", modelPath);
                _model = null;
            }
        }

        public MlPrediction PredictIntent(string text)
        {
            if (_model == null || string.IsNullOrWhiteSpace(text))
                return new MlPrediction("product_search", 0.0);

            var (wordVec, charVec) = VectorizeShared(text, _model);
            return PredictLinear(wordVec, charVec, _model.WordVocab.Count, _model.IntentClf);
        }

        public MlPrediction PredictGender(string text)
        {
            if (_model == null || string.IsNullOrWhiteSpace(text))
                return new MlPrediction("None", 0.0);

            var (wordVec, charVec) = VectorizeShared(text, _model);
            return PredictLinear(wordVec, charVec, _model.WordVocab.Count, _model.GenderClf);
        }

        public MlPrediction PredictBodyType(string text)
        {
            if (_model == null || string.IsNullOrWhiteSpace(text))
                return new MlPrediction("standard", 0.0);

            var (wordVec, charVec) = VectorizeShared(text, _model);
            return PredictLinear(wordVec, charVec, _model.WordVocab.Count, _model.BodyTypeClf);
        }

        public MlAnalysisResult AnalyzeQuery(string text)
        {
            if (_model == null || string.IsNullOrWhiteSpace(text))
            {
                return new MlAnalysisResult(
                    new MlPrediction("product_search", 0.0),
                    new MlPrediction("None", 0.0),
                    new MlPrediction("standard", 0.0),
                    0.0);
            }

            var sw = Stopwatch.StartNew();
            var (wordVec, charVec) = VectorizeShared(text, _model);
            int wOffset = _model.WordVocab.Count;
            var intent = PredictLinear(wordVec, charVec, wOffset, _model.IntentClf);
            var gender = PredictLinear(wordVec, charVec, wOffset, _model.GenderClf);
            var body = PredictLinear(wordVec, charVec, wOffset, _model.BodyTypeClf);
            sw.Stop();

            return new MlAnalysisResult(intent, gender, body, sw.Elapsed.TotalMilliseconds);
        }

        /// <summary>
        /// Computes cosine similarity scores between user query and all 250 Canifa products.
        /// </summary>
        public Dictionary<int, double> RankProducts(string query)
        {
            var scores = new Dictionary<int, double>();
            if (_model == null || string.IsNullOrWhiteSpace(query) || _model.Products.Count == 0)
                return scores;

            string augmented = $"{query} {StripAccents(query)}";
            var qVec = VectorizeWordNgrams(augmented, _model.ProductVocab, _model.ProductIdf);
            if (qVec.Count == 0)
                return scores;

            foreach (var prod in _model.Products)
            {
                double dot = 0.0;
                foreach (var (idx, val) in prod.Vec)
                {
                    if (qVec.TryGetValue(idx, out double qv))
                        dot += qv * val;
                }
                if (dot > 0.0)
                    scores[prod.Id] = dot;
            }

            return scores;
        }

        private static (Dictionary<int, double> wordVec, Dictionary<int, double> charVec) VectorizeShared(string text, ModelData model)
        {
            var wordVec = VectorizeWordNgrams(text, model.WordVocab, model.WordIdf);
            var charVec = VectorizeCharWbNgrams(text, model.CharVocab, model.CharIdf);
            return (wordVec, charVec);
        }

        private static Dictionary<int, double> VectorizeWordNgrams(
            string text,
            Dictionary<string, int> vocab,
            double[] idf)
        {
            string lower = text.ToLowerInvariant();
            var matches = WordTokenRegex.Matches(lower);
            if (matches.Count == 0)
                return new Dictionary<int, double>();

            var tokens = new string[matches.Count];
            for (int i = 0; i < matches.Count; i++)
                tokens[i] = matches[i].Value;

            var counts = new Dictionary<int, int>();

            // Unigrams
            for (int i = 0; i < tokens.Length; i++)
            {
                if (vocab.TryGetValue(tokens[i], out int idx))
                    counts[idx] = counts.TryGetValue(idx, out int c) ? c + 1 : 1;
            }

            // Bigrams
            for (int i = 0; i < tokens.Length - 1; i++)
            {
                string bi = tokens[i] + " " + tokens[i + 1];
                if (vocab.TryGetValue(bi, out int idx))
                    counts[idx] = counts.TryGetValue(idx, out int c) ? c + 1 : 1;
            }

            return SublinearTfIdfL2(counts, idf);
        }

        private static Dictionary<int, double> VectorizeCharWbNgrams(
            string text,
            Dictionary<string, int> vocab,
            double[] idf)
        {
            string lower = text.ToLowerInvariant();
            var words = lower.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0)
                return new Dictionary<int, double>();

            var counts = new Dictionary<int, int>();

            foreach (string w in words)
            {
                string padded = " " + w + " ";
                int len = padded.Length;
                for (int n = 3; n <= 4; n++)
                {
                    if (len < n) continue;
                    for (int i = 0; i <= len - n; i++)
                    {
                        string gram = padded.Substring(i, n);
                        if (vocab.TryGetValue(gram, out int idx))
                            counts[idx] = counts.TryGetValue(idx, out int c) ? c + 1 : 1;
                    }
                }
            }

            return SublinearTfIdfL2(counts, idf);
        }

        private static Dictionary<int, double> SublinearTfIdfL2(Dictionary<int, int> counts, double[] idf)
        {
            var vec = new Dictionary<int, double>(counts.Count);
            if (counts.Count == 0) return vec;

            double sumSq = 0.0;
            foreach (var kv in counts)
            {
                double tf = 1.0 + Math.Log(kv.Value);
                double w = tf * idf[kv.Key];
                vec[kv.Key] = w;
                sumSq += w * w;
            }

            double norm = Math.Sqrt(sumSq);
            if (norm > 0.0)
            {
                var keys = vec.Keys.ToList();
                foreach (int k in keys)
                    vec[k] /= norm;
            }

            return vec;
        }

        private static MlPrediction PredictLinear(
            Dictionary<int, double> wordVec,
            Dictionary<int, double> charVec,
            int wordFeatureCount,
            LinearClassifier clf)
        {
            int numClasses = clf.Classes.Length;
            var logits = new double[numClasses];

            for (int c = 0; c < numClasses; c++)
            {
                double z = clf.Intercept[c];
                double[] weights = clf.Coef[c];

                foreach (var kv in wordVec)
                    z += kv.Value * weights[kv.Key];

                foreach (var kv in charVec)
                    z += kv.Value * weights[wordFeatureCount + kv.Key];

                logits[c] = z;
            }

            // Softmax
            double maxLogit = logits.Max();
            double sumExp = 0.0;
            var probs = new double[numClasses];
            for (int c = 0; c < numClasses; c++)
            {
                probs[c] = Math.Exp(logits[c] - maxLogit);
                sumExp += probs[c];
            }

            int bestIdx = 0;
            double bestProb = 0.0;
            for (int c = 0; c < numClasses; c++)
            {
                double p = probs[c] / sumExp;
                if (p > bestProb)
                {
                    bestProb = p;
                    bestIdx = c;
                }
            }

            return new MlPrediction(clf.Classes[bestIdx], bestProb);
        }

        private static string StripAccents(string text)
        {
            string normalized = text.Replace('đ', 'd').Replace('Đ', 'D').Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(normalized.Length);
            foreach (char ch in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                    sb.Append(ch);
            }
            return sb.ToString();
        }

        private static ModelData ParseModel(JsonElement root)
        {
            var sv = root.GetProperty("shared_vectorizer");
            var wordVocab = ReadVocab(sv.GetProperty("word_vocab"));
            var wordIdf = ReadDoubleArray(sv.GetProperty("word_idf"));
            var charVocab = ReadVocab(sv.GetProperty("char_vocab"));
            var charIdf = ReadDoubleArray(sv.GetProperty("char_idf"));

            var clfs = root.GetProperty("classifiers");
            var intentClf = ReadClassifier(clfs.GetProperty("intent"));
            var genderClf = ReadClassifier(clfs.GetProperty("gender"));
            var bodyClf = ReadClassifier(clfs.GetProperty("body_type"));

            var rec = root.GetProperty("product_recommender");
            var prodVocab = ReadVocab(rec.GetProperty("vocab"));
            var prodIdf = ReadDoubleArray(rec.GetProperty("idf"));
            var products = new List<ProductVector>();
            foreach (var item in rec.GetProperty("products").EnumerateArray())
            {
                int id = item.GetProperty("id").GetInt32();
                var pairs = new List<(int, double)>();
                foreach (var pair in item.GetProperty("vec").EnumerateArray())
                {
                    pairs.Add((pair[0].GetInt32(), pair[1].GetDouble()));
                }
                products.Add(new ProductVector(id, pairs));
            }

            return new ModelData(
                wordVocab, wordIdf, charVocab, charIdf,
                intentClf, genderClf, bodyClf,
                prodVocab, prodIdf, products);
        }

        private static Dictionary<string, int> ReadVocab(JsonElement el)
        {
            var dict = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var prop in el.EnumerateObject())
                dict[prop.Name] = prop.Value.GetInt32();
            return dict;
        }

        private static double[] ReadDoubleArray(JsonElement el)
        {
            var arr = new double[el.GetArrayLength()];
            int i = 0;
            foreach (var v in el.EnumerateArray())
                arr[i++] = v.GetDouble();
            return arr;
        }

        private static LinearClassifier ReadClassifier(JsonElement el)
        {
            var classes = el.GetProperty("classes").EnumerateArray().Select(x => x.GetString() ?? "").ToArray();
            var intercept = ReadDoubleArray(el.GetProperty("intercept"));
            var coefEl = el.GetProperty("coef");
            var coef = new double[coefEl.GetArrayLength()][];
            int i = 0;
            foreach (var row in coefEl.EnumerateArray())
                coef[i++] = ReadDoubleArray(row);
            return new LinearClassifier(classes, coef, intercept);
        }

        private sealed record LinearClassifier(string[] Classes, double[][] Coef, double[] Intercept);
        private sealed record ProductVector(int Id, List<(int Idx, double Val)> Vec);

        private sealed record ModelData(
            Dictionary<string, int> WordVocab,
            double[] WordIdf,
            Dictionary<string, int> CharVocab,
            double[] CharIdf,
            LinearClassifier IntentClf,
            LinearClassifier GenderClf,
            LinearClassifier BodyTypeClf,
            Dictionary<string, int> ProductVocab,
            double[] ProductIdf,
            List<ProductVector> Products);
    }
}
