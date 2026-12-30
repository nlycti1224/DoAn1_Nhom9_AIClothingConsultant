# VELOUR — AI Clothing Consultant (Đồ án 1 · Nhóm 9 · 75DCTT26)

Ứng dụng web tư vấn thời trang đa giới tính (**Nữ, Nam, Bé gái, Bé trai, Unisex**) xây dựng trên **ASP.NET Core (.NET 10)**, kết hợp **SQL Server** (**1.049 SPU / 16.406 SKU** dữ liệu thật Canifa), **ML Classifier thuần C#** (`TF-IDF + Logistic Regression`), **RAG Cẩm nang**, và quản lý **ngữ cảnh đa lượt theo `SessionId`**.

---

## 1. Yêu cầu môi trường

- **.NET 10 SDK** (`dotnet --version` ≥ 10.0)
- **Microsoft SQL Server** (Local/SQLEXPRESS) + **SSMS** hoặc `sqlcmd`
- **Python 3.10+** (chỉ dùng cho script nạp dữ liệu, benchmark và vẽ biểu đồ — web runtime **không** phụ thuộc Python)
- **AI Provider (chọn ít nhất 1):**
  - Cloud API key miễn phí (khuyên dùng cho tốc độ ~1–3s): **Gemini** (`gemini-flash-lite-latest`) hoặc **Groq** (`qwen/qwen3.8-27b`)
  - Hoặc chạy offline 100% qua **Ollama** (`velour-stylist` hoặc `qwen2.5:3b`)

---

## 2. Cấu trúc thư mục chính

| Thư mục | Nội dung |
| :--- | :--- |
| `01_Database/` | Schema 2 bảng SPU–SKU (`schema_spu_sku.sql`), script import & ERD (`erd_spu_sku.png`) |
| `02_Data/` | Dữ liệu thật Canifa (`clean/products_spu.csv`, `clean/product_variants_sku.csv`, `clean/cam_nang_canifa_clean.md`, `testset_v1.json`, `system_prompt_v1.md`) |
| `03_Docs/` | Báo cáo dự toán chi phí API (`DuToan_ChiPhi_API_Tuan9.xlsx`), độ phủ 30 câu, Security Checklist, `UI_Check_Tuan9.md`, ảnh `demo_screenshots/` |
| `04_Benchmark/` | Dữ liệu thực đo 180 lượt `log.csv` (`v0 → v5`), `ch4_raw.json`, `ch4_comparisons.md`, biểu đồ `charts/` |
| `05_AI_Training/` | Notebook & báo cáo huấn luyện ML Classifier + LoRA `velour-stylist` |
| `scripts/` | `run_benchmark_v0_v5.py` (benchmark có kiểm soát `temp=0`), `plot_charts_tuan9.py` (xuất 4 biểu đồ PNG 300 DPI) |
| `Services/` | `ProductService.cs` (SQL SPU–SKU), `KnowledgeRagService.cs`, `MlClassifierService.cs`, `OllamaService.cs` (`SessionId` + Rolling Summary + Query Rewrite) |

---

## 3. Khởi tạo CSDL SQL Server (`ClothingDB`)

1. Mở **SSMS** hoặc dùng `sqlcmd` chạy file schema:
   ```powershell
   sqlcmd -S localhost -E -f 65001 -i 01_Database\schema_spu_sku.sql
   ```
2. Nạp 1.049 SPU (`02_Data/clean/products_spu.csv`) và 16.406 SKU (`02_Data/clean/product_variants_sku.csv`):
   ```powershell
   python 01_Database\import_spu_sku.py
   ```
3. Kiểm tra lại số dòng: `dbo.Products` = **1.049**, `dbo.ProductVariants` = **16.406**.
   *(Nếu máy chưa cài SQL Server, ứng dụng tự động fallback đọc từ `02_Data/clean/*.csv`.)*

---

## 4. Cấu hình bí mật & chạy Web App

1. Clone repo và tạo file cấu hình local từ file mẫu:
   ```powershell
   git clone https://github.com/nlycti1224/DoAn1_Nhom9_AIClothingConsultant.git
   cd DoAn1_Nhom9_AIClothingConsultant
   Copy-Item appsettings.example.json appsettings.Development.json
   ```
2. Mở `appsettings.Development.json` và điền:
   - `ConnectionStrings:DefaultConnection` (đổi `Server=localhost` hoặc `Server=.\SQLEXPRESS` cho đúng máy bạn).
   - `Llm:GeminiApiKey` và/hoặc `Llm:GroqApiKey` (để trống nếu chỉ dùng Ollama local).
   - **Quan trọng:** `appsettings.Development.json` đã nằm trong `.gitignore` — **TUYỆT ĐỐI KHÔNG commit API key thật lên GitHub**.
3. Biên dịch và chạy web:
   ```powershell
   dotnet build
   dotnet run
   ```
4. Mở trình duyệt tại URL in ra trong terminal (mặc định `http://localhost:5179` hoặc `http://localhost:5099`).

---

## 5. Xử lý lỗi thường gặp (Troubleshooting)

| Triệu chứng / Lỗi | Nguyên nhân | Cách khắc phục |
| :--- | :--- | :--- |
| `Cannot connect to SQL Server` | Sai tên instance hoặc SQL chưa bật | Kiểm tra service SQL Server; đổi `Server=localhost` hoặc `Server=.\SQLEXPRESS` trong `appsettings.Development.json` |
| `Address already in use` | Cổng mặc định đang bị ứng dụng khác chiếm | Chạy `dotnet run --urls "http://127.0.0.1:5099"` |
| `AI phản hồi quá lâu` / `HTTP 429` | Free tier Groq/Gemini chạm giới hạn tốc độ | Dùng provider `gemini` (`gemini-flash-lite-latest`) hoặc chờ vài giây / chuyển sang Ollama offline |
| `Ollama model 'velour-stylist' not found` | Máy chưa import model LoRA local | Chạy `ollama pull qwen2.5:3b` (hệ thống tự fallback về model mặc định) |
| Lỗi dấu tiếng Việt khi nạp CSV | Đọc CSV không đúng mã hóa UTF-8 | Luôn dùng `encoding="utf-8-sig"` trong Python và cờ `-f 65001` khi dùng `sqlcmd` |

---

## 6. Demo, Thực nghiệm & Hồ sơ chốt cuối (Q-58 · Q-59 · Q-61 · Q-62 · Q-63)

- **Ảnh chụp thực tế (6 màn hình chuẩn 1440×900):** xem trong [`03_Docs/demo_screenshots/`](03_Docs/demo_screenshots/)
  - `01_home_spu.png` · `02_filter.png` · `03_sku_variants.png` · `04_chat_rag_source.png` · `05_chat_multiturn_context.png` · `06_chat_refusal_q20.png`
- **Báo cáo kiểm tra UI/ảnh:** [`03_Docs/UI_Check_Tuan9.md`](03_Docs/UI_Check_Tuan9.md)
- **Video Demo dự phòng (3–5 phút):** [Demo_DuPhong.mp4 (Google Drive)](https://drive.google.com/file/d/1FgniaD0vPltOa7P-PSzF1_ppZKS4upho/view?usp=drivesdk)
- **Benchmark & Chấm điểm độc lập (`v0 → v5`, 180 lượt thật, `temp=0`):**
  - Log gốc: [`04_Benchmark/log.csv`](04_Benchmark/log.csv) · Tổng hợp Mục 4.1–4.4: [`04_Benchmark/ch4_comparisons.md`](04_Benchmark/ch4_comparisons.md)
  - Giám khảo #2 (`Q-61`, Mạnh Linh): [`04_Benchmark/cham_diem_mlinh.xlsx`](04_Benchmark/cham_diem_mlinh.xlsx)
  - Đối chiếu & điểm cuối (`Q-63`, Ngọc Ly): [`04_Benchmark/doi_chieu_cham_diem.xlsx`](04_Benchmark/doi_chieu_cham_diem.xlsx) · [`04_Benchmark/cham_diem_final.csv`](04_Benchmark/cham_diem_final.csv)
  - **5 biểu đồ 300 DPI:** [`04_Benchmark/charts/`](04_Benchmark/charts/) (`chart1_tokens_stacked.png` · `chart2_latency.png` · `chart3_accuracy_context.png` · `chart4_heatmap_30q.png` · `chart5_pareto_token_accuracy.png`)
- **Báo cáo Word 5 Chương & Slide thuyết trình (`Q-63`, tag `v1.0-final`):**
  - Báo cáo `.docx`: [`03_Docs/BaoCao_DoAn1_Nhom9_VELOUR.docx`](03_Docs/BaoCao_DoAn1_Nhom9_VELOUR.docx) · [Google Drive](https://docs.google.com/document/d/1H2L6TylmY4ScV9SOoZmBTnuRwF5XipSc/edit?usp=drivesdk&ouid=107571936231715550727&rtpof=true&sd=true)
  - Báo cáo `.pdf` (24 trang): [`03_Docs/BaoCao_DoAn1_Nhom9_VELOUR.pdf`](03_Docs/BaoCao_DoAn1_Nhom9_VELOUR.pdf) · [Google Drive](https://drive.google.com/file/d/1__ex732x8iWcs--nfkjn67aKp-L4EIr5/view?usp=drivesdk)
  - Slide bảo vệ `.pptx` (12 slide): [`03_Docs/Slide_BaoVe_DoAn1_Nhom9_VELOUR.pptx`](03_Docs/Slide_BaoVe_DoAn1_Nhom9_VELOUR.pptx) · [Google Drive](https://docs.google.com/presentation/d/1o6330xsaVSoLDjUDQFyidcwLMP-gZ9Jf/edit?usp=drivesdk&ouid=107571936231715550727&rtpof=true&sd=true)
