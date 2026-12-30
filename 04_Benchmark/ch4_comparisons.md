# Tổng hợp Thực nghiệm Đối chiếu Chương 4 — Q-60 (Tuần 9)

- **Ngày chạy benchmark:** 30/12/2026
- **Bộ câu hỏi đóng băng:** `02_Data/testset_v1.json` (30 câu: `Q1–Q10` dễ, `Q11–Q20` trung bình, `Q21–Q30` chuỗi hội thoại liên tục 10 lượt cùng 1 `SessionId`)
- **Dữ liệu thật SQL Server (`ClothingDB`):** **1.049 SPU** (`dbo.Products`) + **16.406 SKU** (`dbo.ProductVariants`)
- **Cố định tham số kiểm soát biến (`v0 → v5`):** `temperature = 0.0`, provider `gemini` (`gemini-flash-lite-latest`), **180/180 lượt thật (0 fallback)** lưu tại `04_Benchmark/log.csv` (9 cột, `score` và `ctx` để trống cho bước chấm độc lập `Q-61` & `Q-63`).

---

## 4.1. Trước & sau huấn luyện mô hình (ML Classifier & LoRA `velour-stylist`)

Nguồn số liệu thực nghiệm: `05_AI_Training/ML_Training_Report.md` (Stratified 80/20 split trên `852` mẫu câu tiếng Việt có dấu, không dấu, teencode).

### A. Bộ phân loại ML (`TF-IDF Word + Char_WB` + `Logistic Regression`) vs Rule-based Regex

| Bộ phân loại | Số lớp | Rule-based Acc | ML Acc | Chênh lệch Acc | Rule-based Macro-F1 | ML Macro-F1 | Chênh lệch F1 |
| :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| **Intent** | 4 | 69.59% | **96.49%** | **+26.90%** | 55.22% | **94.03%** | **+38.81%** |
| **Gender** | 6 | 92.40% | **96.49%** | **+4.09%** | 94.95% | **97.99%** | **+3.04%** |
| **Body-Type** | 5 | 84.21% | **92.40%** | **+8.19%** | 84.77% | **92.56%** | **+7.79%** |

- Chạy suy luận thuần C# (`Services/MlClassifierService.cs`) với file trọng số `959.5 KB`, độ trễ `< 2 ms/request`, **không phụ thuộc Python lúc runtime**.

### B. Fine-tuning LoRA offline (`Qwen2.5-3B-Instruct` → `velour-stylist`)

- Lượng tử hóa **Q4_K_M GGUF** (~1.93 GB), đăng ký chạy cục bộ qua Ollama (`Modelfile.velour`).
- Cross-Entropy **Training Loss** giảm từ **~2.40** (step 5) xuống **~0.32** (step 40) và ổn định quanh **~0.13–0.15** (step 110–115).
- Smoke test thực tế: trả lời 100% tiếng Việt có dấu tự nhiên, giữ đúng giọng điệu stylist và cú pháp thẻ `[IMG:ID]`, không lẫn ký tự tiếng Trung.

---

## 4.2. So sánh phương pháp truy xuất: Chỉ SQL vs Chỉ RAG vs Hybrid (cấu hình `v5`, `temp = 0.0`)

Đánh giá trên 10 câu đại diện (`Q1, Q5, Q8, Q12, Q13, Q16, Q17, Q19, Q20, Q21`), dữ liệu thô tại `04_Benchmark/ch4_raw.json`.

| Phương pháp | `tin` TB | `tout` TB | `t_ret` TB (ms) | `t_total` TB (ms) | `t_total` Trung vị (ms) | Nhận xét kỹ thuật |
| :--- | ---: | ---: | ---: | ---: | ---: | :--- |
| **Chỉ SQL** | 1,664.2 | 79.1 | 95.8 | 2,534.8 | 2,846.8 | Chính xác giá/mã/size sản phẩm nhưng **thiếu thông tin cẩm nang** (đổi trả 30 ngày, freeship 599k, bảng size). |
| **Chỉ RAG** | **1,079.9** | 101.5 | **0.8** | **1,499.6** | **979.0** | Rất nhanh và ít token nhất, mạnh về chính sách/bảo quản nhưng **không lọc được trực tiếp 1.049 SPU / 16.406 SKU**. |
| **Hybrid (SQL + RAG)** | 1,884.1 | 115.3 | 72.7 | 3,243.1 | 3,607.5 | Bao phủ cả dữ liệu sản phẩm thật lẫn chính sách/bảng size kèm trích dẫn `Nguồn: <id>`; `t_ret` vẫn chỉ ~73 ms. |

---

## 4.3. So sánh nhiều mô hình / nhà cung cấp LLM (5 câu đại diện: `Q1, Q5, Q13, Q20, Q21`)

| Mô hình / Provider | `tin` TB | `tout` TB | `t_ret` TB (ms) | `t_total` TB (ms) | `t_total` Trung vị (ms) | Độ ổn định & ghi chú |
| :--- | ---: | ---: | ---: | ---: | ---: | :--- |
| **Gemini** (`gemini-flash-lite-latest`) | 1,560.6 | **90.8** | 57.5 | 3,028.9 | 1,671.2 | Ổn định nhất khi chạy 180 lượt liên tục (0 fallback), câu trả lời ngắn gọn, bám sát yêu cầu `Nguồn: <id>`. |
| **Groq** (`qwen/qwen3.8-27b`) | **1,459.8** | 212.0 | 54.1 | **1,466.8** | **905.5** | Tốc độ nhanh hơn ~2× trên mẫu nhỏ 5 câu nhưng hay trả lời dài hơn (`tout = 212`); free tier dễ chạm giới hạn TPM (HTTP 429) khi chạy dồn 180 lượt. |
| **Ollama Local** (`velour-stylist`, Q4_K_M) | *N/A (offline)* | *N/A* | *< 100* | *Phụ thuộc CPU/RAM* | *N/A* | Dùng làm tầng fallback offline bảo mật 100% nội bộ (tham khảo kết quả train & smoke test tại `05_AI_Training/ML_Training_Report.md`). |

---

## 4.4. Tổng hợp hiệu năng thực đo `v0 → v5` (`04_Benchmark/log.csv`, 180 dòng)

Mỗi phiên bản đổi đúng **1 yếu tố** kiểm soát (tất cả chạy `temperature = 0.0`, `gemini-flash-lite-latest`):

- `v0`: Baseline prompt dài, RAG chunk lớn (`topK=4`, không bỏ dấu), SQL cơ bản, không có lịch sử `SessionId`.
- `v1`: Chỉ thay prompt sang `02_Data/system_prompt_v1.md` gọn hơn.
- `v2`: Tối ưu chunking RAG (tách tiểu mục `###`, khớp có dấu + không dấu, `topK=2`).
- `v3`: Bật lọc đa tiêu chí SQL SPU–SKU (`Products` + `ProductVariants`, tra mã SPU/SKU) + Hybrid Routing bằng `MlClassifierService`.
- `v4`: Bật quản lý ngữ cảnh đa lượt theo `SessionId` (`ConcurrentDictionary`) + Rolling Summary + Query Rewriting.
- `v5`: Bật xếp hạng ngữ nghĩa TF-IDF Cosine rerank + bổ sung tóm tắt biến thể màu/giá từ `ProductVariants`.

### A. Toàn bộ 30 câu (`Q1–Q30`)

| Phiên bản | `tin` TB | `tout` TB | Tổng token TB | `t_ret` TB (ms) | `t_ret` Trung vị (ms) | `t_total` TB (ms) | `t_total` Trung vị (ms) |
| :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| **v0** | 2,586.8 | 521.5 | 3,108.4 | 6,418.1* | 139.4 | 11,289.3* | 4,105.8 |
| **v1** | 2,599.1 | 167.4 | 2,766.5 | 88.3 | 88.3 | 3,457.4 | 1,630.7 |
| **v2** | 1,543.3 | 147.2 | 1,690.5 | **67.2** | 77.2 | **3,021.0** | 1,461.1 |
| **v3** | **1,313.5** | 118.7 | **1,432.1** | 96.0 | 76.6 | 3,130.5 | **1,410.6** |
| **v4** | 1,553.4 | **109.6** | 1,663.0 | 74.0 | 61.9 | 3,582.2 | 1,476.5 |
| **v5** | 2,087.1 | 109.7 | 2,196.7 | 70.5 | **59.9** | 3,203.1 | 1,621.0 |

*\*Ghi chú minh bạch: `t_ret` trung bình của `v0` bị kéo lên bởi 4 lượt SQL nghẽn tạm thời (~35–51 s) trước khi khởi động lại máy chủ SQL; giá trị trung vị phản ánh tốc độ thực ổn định của `v0` là `139.4 ms` (`t_total` trung vị `4,105.8 ms`).*

### B. Riêng chuỗi hội thoại đa lượt (`Q21–Q30`, cùng 1 `SessionId`)

| Phiên bản | `tin` TB | `tout` TB | `t_ret` Trung vị (ms) | `t_total` TB (ms) |
| :--- | ---: | ---: | ---: | ---: |
| **v0** (stateless) | 2,194.1 | 435.2 | 96.5 | 3,443.9 |
| **v1** (stateless) | 2,212.1 | 162.0 | 88.3 | 3,157.7 |
| **v2** (stateless) | 1,512.3 | 135.7 | **75.8** | 3,177.8 |
| **v3** (stateless) | **1,416.8** | 145.5 | 113.6 | 4,888.7 |
| **v4** (`SessionId` + summary) | 2,031.4 | **110.7** | 109.5 | 2,870.8 |
| **v5** (`SessionId` + SKU variants) | 2,978.3 | 119.4 | 109.0 | **2,555.9** |

### C. Nhận xét nổi bật (phục vụ Slide & Báo cáo Chương 4)

1. **`v0 → v1` (`system_prompt_v1.md`):** Giảm **67.9%** token đầu ra (`521.5 → 167.4`) và giảm thời gian phản hồi trung vị từ `4.11 s → 1.63 s` nhờ ép ngắn gọn, đi thẳng dữ liệu.
2. **`v1 → v2` (Chunking RAG tối ưu `###` + `topK=2`):** Giảm **40.6%** token đầu vào (`2,599.1 → 1,543.3`), tiết kiệm trực tiếp chi phí API.
3. **`v2 → v3` (SQL SPU–SKU + ML Routing):** Đạt mức tổng token thấp nhất toàn bộ thí nghiệm (**`1,432.1` tokens/lượt**, giảm **53.9%** so với `v0`).
4. **`v3 → v4 → v5` (`SessionId` đa lượt + SKU variants):** Tăng có chủ đích `tin` ở chuỗi 10 lượt `Q21–Q30` để giữ nguyên vẹn ngữ cảnh, mã sản phẩm và giá từng biến thể màu sắc/size, trong khi `tout` vẫn giữ rất gọn (`109.7` tokens).
5. **Điểm chất lượng (`score`, `ctx`):** Sẽ được chấm độc lập bởi Mạnh Linh (`Q-61`) và Ngọc Ly (`Q-63`), sau đó chạy lại `scripts/plot_charts_tuan9.py --input 04_Benchmark/cham_diem_final.csv` để xuất tiếp `chart3_accuracy_context.png` và `chart4_heatmap_30q.png`.
