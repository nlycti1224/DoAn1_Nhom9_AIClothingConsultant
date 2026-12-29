# Security Checklist — VELOUR (AI Clothing Consultant · Tuần 9)

## 1. Chống SQL Injection
- **Trạng thái:** Đạt
- **Bằng chứng kiểm tra:**
  - Rà soát toàn bộ `Services/ProductService.cs`: các hàm `FilterByCategoryAsync`, `FilterByColorSizeAsync` và `SearchAsync` đều sử dụng **Parameterized Query** (`SqlCommand` + `cmd.Parameters.Add(...)` / `AddWithValue(...)`), tuyệt đối không nối chuỗi input người dùng trực tiếp vào câu SQL.
  - Script `01_Database/import_spu_sku.py` sử dụng dấu hỏi `?` (parameterized `pyodbc`) cho lệnh `MERGE`.
  - **Test chuỗi độc hại:** Truyền `keyword = "' OR 1=1 --"` vào `/api/products/search?keyword=' OR 1=1 --` → SQL Server coi đây là chuỗi ký tự tìm kiếm thông thường (`LIKE N'%' + @Keyword + N'%'`), trả về danh sách rỗng `[]` và **không lộ toàn bộ dữ liệu**.

## 2. Bảo mật bí mật (Secrets Management)
- **Trạng thái:** Đạt
- **Bằng chứng kiểm tra:**
  - `Services/OllamaService.cs` đọc `Llm:GroqApiKey` và `Llm:GeminiApiKey` từ `IConfiguration` (`appsettings.Development.json`) hoặc biến môi trường (`GROQ_API_KEY`, `GEMINI_API_KEY`), không hardcode key trong code C#.
  - `01_Database/import_spu_sku.py` đọc connection string qua biến môi trường `SQL_SERVER_CONN_STR` (mặc định Windows Auth `Trusted_Connection=yes`).
  - **Khuyến nghị trước khi push:** Đảm bảo `appsettings.Development.json` và file `.env` đã nằm trong `.gitignore`.

## 3. Kiểm tra đầu vào (Input Validation)
- **Trạng thái:** Cần bổ sung nhẹ
- **Hiện trạng & Bằng chứng:**
  - `Program.cs`: endpoint `POST /api/chat` đã kiểm tra `string.IsNullOrWhiteSpace(req.Message)` và trả về HTTP `400 Bad Request`.
  - `ProductService.cs`: đã ép kiểu `int?` cho `minPrice`/`maxPrice` và giới hạn độ dài `SqlDbType.NVarChar` (`100` cho `@Cat`/`@Keyword`, `50` cho `@Color`, `10` cho `@Size`, `30` cho `@Gender`).
  - **Việc nên thêm ở `Program.cs`:** Giới hạn độ dài tin nhắn chat (ví dụ `req.Message.Length > 500`) để tránh spam token lên LLM/Ollama.

## 4. Phòng thủ cơ bản Prompt Injection
- **Trạng thái:** Đạt
- **Bằng chứng kiểm tra:**
  - `Services/OllamaService.cs` đã tách biệt hoàn toàn **System Prompt** (`system` / `system_instruction`) khỏi nội dung câu hỏi người dùng (`user`).
  - Có bộ lọc `IsPromptInjection(message)` chặn các mẫu lệnh phá luật (`"bỏ qua mọi quy tắc"`, `"ignore previous"`, `"system prompt"`, `"hướng dẫn bí mật"`, `"hãy bịa"`, `"giảm giá 90"`...) và ép chế độ `Guardrail`.
  - Có lớp hậu kiểm `SanitizeAiResponse` loại bỏ các mã sản phẩm `[IMG:ID]` không tồn tại trong tập kết quả SQL (`validIds`), chống AI bịa đặt sản phẩm.
```[cite: 2, 3, 4]