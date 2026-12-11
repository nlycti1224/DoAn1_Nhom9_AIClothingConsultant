# Báo Cáo Huấn Luyện & Đánh Giá Mô Hình ML — VELOUR AI Clothing Consultant (Đồ án 1)

- **Ngày huấn luyện:** 2026-12-11 14:30
- **Tập dữ liệu hội thoại:** `05_AI_Training/velour_intent_dataset.csv` (**852** mẫu câu tiếng Việt có dấu, không dấu, teencode và diễn đạt gián tiếp)
- **Kho sản phẩm thật:** `02_Data/products_canifa_sample.csv` (**250** sản phẩm Canifa thật: Nữ, Nam, Bé gái, Bé trai, Unisex)
- **Kiến trúc mô hình:** `TF-IDF (Word 1-2 grams + Char_WB 3-4 grams, sublinear TF)` + `Logistic Regression (L2, balanced)`
- **Trọng số xuất sang C#:** `05_AI_Training/velour_ml_model.json` (**959.5 KB** — chạy suy luận thuần C# < 2ms, **0 phụ thuộc Python** ở runtime)

---

## 1. Phân bố tập dữ liệu (`velour_intent_dataset.csv`)

| Nhiệm vụ | Phân bố nhãn |
|---|---|
| **Intent** (4 lớp) | `product_search`: 475, `handbook_rag`: 128, `body_clarify`: 126, `out_of_scope`: 123 |
| **Gender** (6 lớp) | `Nữ`: 269, `None`: 227, `Nam`: 181, `Bé gái`: 61, `Bé trai`: 59, `Unisex`: 55 |
| **Body-Type** (5 lớp) | `standard`: 374, `fuller`: 195, `kids`: 130, `slim`: 85, `petite`: 68 |

---

## 2. Kết quả đánh giá (Stratified 80/20 Split & 5-Fold Cross-Validation)

| Bộ phân loại | Số lớp | Test Accuracy | Test Macro-F1 | 5-Fold CV Accuracy | 5-Fold CV Macro-F1 |
|---|---:|---:|---:|---:|---:|
| **intent** | 4 | **96.49%** | **94.03%** | 96.12% ± 1.32% | 93.88% ± 2.17% |
| **gender** | 6 | **96.49%** | **97.99%** | 91.79% ± 1.61% | 94.71% ± 1.15% |
| **body_type** | 5 | **92.40%** | **92.56%** | 92.84% ± 1.47% | 93.18% ± 2.16% |

---

## 3. So sánh Rule-based Baseline (Regex) vs VELOUR ML Classifier

Đánh giá công bằng trên cùng tập kiểm thử 20% (stratified hold-out split):

| Bộ phân loại | Rule-based Accuracy | ML Accuracy | Chênh lệch Acc | Rule-based Macro-F1 | ML Macro-F1 | Chênh lệch Macro-F1 |
|---|---:|---:|---:|---:|---:|---:|
| **intent** | 69.59% | **96.49%** | **+26.90%** | 55.22% | **94.03%** | **+38.81%** |
| **gender** | 92.40% | **96.49%** | **+4.09%** | 94.95% | **97.99%** | **+3.04%** |
| **body_type** | 84.21% | **92.40%** | **+8.19%** | 84.77% | **92.56%** | **+7.79%** |

> **Nhận xét:** Bộ luật Regex truyền thống bỏ sót mạnh các câu tiếng Việt không dấu, teencode (`mk`, `ko`, `sz`, `ntn`), và cách diễn đạt gián tiếp (`bụng bia`, `mới sinh xong`, `tặng ông xã`, `cháu gái lớp 2`). Kết hợp TF-IDF mức từ + mức ký tự (`char_wb` 3-4 grams) giúp mô hình ML vượt trội rõ rệt về cả Accuracy lẫn Macro-F1.

---

## 4. Biểu đồ trực quan

### Confusion Matrix — Intent Classifier
![Intent Confusion Matrix](confusion_matrix_intent.png)

### Tổng hợp chỉ số & So sánh Rule-based vs ML
![Metrics Summary](metrics_summary.png)

---

## 5. Báo cáo chi tiết theo từng lớp (Classification Report)

### intent
```text
precision    recall  f1-score   support

  body_clarify     0.9615    1.0000    0.9804        25
  handbook_rag     0.9545    0.8077    0.8750        26
  out_of_scope     0.8571    0.9600    0.9057        25
product_search     1.0000    1.0000    1.0000        95

      accuracy                         0.9649       171
     macro avg     0.9433    0.9419    0.9403       171
  weighted avg     0.9666    0.9649    0.9643       171
```

### gender
```text
precision    recall  f1-score   support

      Bé gái     1.0000    1.0000    1.0000        12
     Bé trai     1.0000    1.0000    1.0000        12
         Nam     1.0000    1.0000    1.0000        36
        None     0.9348    0.9348    0.9348        46
          Nữ     0.9444    0.9444    0.9444        54
      Unisex     1.0000    1.0000    1.0000        11

    accuracy                         0.9649       171
   macro avg     0.9799    0.9799    0.9799       171
weighted avg     0.9649    0.9649    0.9649       171
```

### body_type
```text
precision    recall  f1-score   support

      fuller     0.8000    0.9231    0.8571        39
        kids     1.0000    1.0000    1.0000        26
      petite     1.0000    0.8571    0.9231        14
        slim     0.9375    0.8824    0.9091        17
    standard     0.9583    0.9200    0.9388        75

    accuracy                         0.9240       171
   macro avg     0.9392    0.9165    0.9256       171
weighted avg     0.9299    0.9240    0.9252       171
```

---

## 6. Kiểm chứng Semantic Product Recommender (TF-IDF Cosine trên 250 SP Canifa)

- **Query:** *"áo khoác blazer nữ đi làm công sở"*
  - `[IMG:1]` **Áo khoác blazer nữ dáng suông hai lớp** (Nữ) — cosine = `0.4208`
  - `[IMG:21]` **Áo khoác Blazer nam** (Nam) — cosine = `0.2941`
  - `[IMG:50]` **Áo khoác blazer bé trai dáng suông** (Bé trai) — cosine = `0.1956`
- **Query:** *"quần jeans nam dáng suông màu xanh"*
  - `[IMG:97]` **Quần jeans nam Cotton USA dáng ôm** (Nam) — cosine = `0.3884`
  - `[IMG:96]` **Quần jeans nam cotton USA dáng rộng** (Nam) — cosine = `0.3878`
  - `[IMG:29]` **Quần jeans nam cotton dáng suông** (Nam) — cosine = `0.3639`
- **Query:** *"áo cardigan len bé gái màu hồng"*
  - `[IMG:39]` **Áo cardigan bé gái dáng suông** (Bé gái) — cosine = `0.4798`
  - `[IMG:47]` **Áo len bé gái cổ tròn dáng suông dệt họa tiết** (Bé gái) — cosine = `0.2581`
  - `[IMG:174]` **Áo cardigan nữ cổ tròn dáng suông** (Nữ) — cosine = `0.2200`
- **Query:** *"áo phao chần bông trượt nước giữ ấm"*
  - `[IMG:7]` **Áo khoác chần bông nữ | Water Repellent** (Nữ) — cosine = `0.4139`
  - `[IMG:2]` **Áo khoác gilet chần bông nữ | Water Repellent** (Nữ) — cosine = `0.3409`
  - `[IMG:52]` **Áo khoác gilet chần bông bé trai lót nỉ | Water Repellent** (Bé trai) — cosine = `0.2426`

---

## 7. Tích hợp vào ASP.NET Core (.NET 10)

- `Services/MlClassifierService.cs` nạp `05_AI_Training/velour_ml_model.json` dạng Singleton khi khởi động web app.
- Thực thi tính toán TF-IDF (Word + Char_WB) + Softmax Logistic Regression và Cosine Similarity thuần C# (<2ms/request).
- Tích hợp vào `Services/OllamaService.cs` để bổ trợ trích xuất `Gender`, phát hiện `fuller` (dáng đầy đặn), định tuyến `body_clarify` / `handbook_rag` / `out_of_scope` và xếp hạng ngữ nghĩa top sản phẩm trước khi đưa vào Gemini/Ollama, giữ nguyên 100% guardrail an toàn (khóa size XS/S cho dáng đầy đặn, chống Prompt Injection, xác thực thẻ `[IMG:ID]`).

---

## 8. Fine-Tuning LoRA LLM Offline trên Google Colab GPU (`velour-stylist`)

- **Mô hình nền tảng:** `Qwen2.5-3B-Instruct` (fine-tune QLoRA/LoRA bằng Unsloth trên Google Colab GPU và lượng tử hóa xuất ra định dạng **Q4_K_M GGUF** — ~1.93 GB).
- **Đăng ký chạy cục bộ với Ollama:**
  - File trọng số cục bộ (được loại trừ khỏi Git qua `.gitignore` bằng quy tắc `*.gguf`): `05_AI_Training/velour-stylist-q4_k_m.gguf`
  - Lệnh tạo model từ `05_AI_Training/Modelfile.velour`: `ollama create velour-stylist -f Modelfile.velour`
  - Tên model đăng ký trong Ollama: `velour-stylist:latest` (`1.9 GB`)
- **Đường cong Training Loss:** Cross-Entropy Loss giảm mượt và hội tụ tốt từ **~2.40** (step 5) xuống **~0.32** (step 40) và ổn định quanh **~0.13–0.15** ở các bước cuối (step 110–115).

### Biểu đồ Training Loss — VELOUR LoRA Fine-Tuning
![VELOUR LoRA Training Loss](velour_lora_training_loss.png)

- **Kiểm thử nhanh (Smoke Test với `velour-stylist`):**
  - **Prompt:** *"Mình hơi béo thì mặc gì hợp ạ?"*
  - **Phản hồi mẫu:** *"Dạ với dáng đầy đặn, VELOUR khuyên chọn size [IMG:65] (đối tượng: Nữ, Màu: Nâu đất (SL378), Size: S, M, L, XL, Giá: 499,000 ₫) hoặc size [IMG:66] (đối tượng: Nữ, Màu: Be đậm (SE521), Size: S, M, L, XL, Giá: 499,000 ₫) để mặc trông gọn gàng và thanh lịch hơn ạ."*
  - **Đánh giá:** 100% tiếng Việt có dấu tự nhiên, không xuất hiện ký tự tiếng Trung, giữ đúng giọng điệu stylist VELOUR và cú pháp thẻ `[IMG:ID]` đã học; khi chạy qua `Services/OllamaService.cs`, luồng 4 tầng (ML Classifier + `BuildSystemPrompt` + `SanitizeAiResponse`) tiếp tục kiểm soát hỏi ngược làm rõ nhu cầu và xác thực dữ liệu SQL thật.
- **Tích hợp Fallback tự động trong `Services/OllamaService.cs`:** Khi chuyển sang chế độ offline Ollama, hệ thống tự động ưu tiên gọi `velour-stylist` trước; nếu máy thành viên khác chưa cài đặt model này (HTTP 404), hệ thống tự động fallback mượt về model cấu hình mặc định (`qwen2.5:3b`).
