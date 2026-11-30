# Q-31 – Báo cáo Rà soát hiển thị 60 sản phẩm & Quy trình Clean-Run (Nhóm 9)

**Ngày kiểm tra:** 30/11/2026  
**Môi trường kiểm thử thực tế:** Windows · .NET 9 SDK · SQL Server Express (`.\SQLEXPRESS`, DB `ClothingDB`) · Ollama (`qwen2.5:3b`)

---

## 1. Kết quả kiểm tra dữ liệu 60 sản phẩm (`02_Data/products.csv` & SQL Server)
| Hạng mục kiểm tra | Kết quả thực tế | Trạng thái |
|---|---|---|
| Số bản ghi trong `02_Data/products.csv` | **60 bản ghi** (`Id, Name, Category, Price, Size, Color, Description, ImageUrl`) | ✅ Đạt |
| Số bản ghi trong SQL Server (`dbo.Products`) | **60 bản ghi** (`SELECT COUNT(*) FROM dbo.Products = 60`) | ✅ Đạt |
| Trùng lặp `Id` hoặc `Name` | **0 lỗi trùng lặp** | ✅ Đạt |
| Thiếu tên / thiếu mô tả tiếng Việt / sai định dạng giá | `MISSING_NAME = 0`, `MISSING_DESC = 0`, `BAD_PRICE = 0` | ✅ Đạt |
| Ảnh hiển thị sản phẩm (`wwwroot/images/prod_1.jpg` – `prod_8.jpg`) | Đủ **8/8 file ảnh cục bộ**, tự động map theo `Id` khi `ImageUrl` là URL mẫu `example.com` (0 ảnh vỡ) | ✅ Đạt |
| Hiển thị chi tiết & mô tả sản phẩm trên Web (`Pages/Index.cshtml`, `wwwroot/js/site.js`) | Lặp đủ 60 thẻ sản phẩm, modal chi tiết gán đầy đủ mô tả (`pmDesc`), tên, giá, size, màu | ✅ Đạt |

## 2. Kết quả kiểm tra quy trình Clean-Run theo `README.md`
1. **Build & Run (.NET 9):** `dotnet restore` & `dotnet build` thành công (**0 Error, 0 Warning**), `dotnet run` khởi chạy mượt trên `http://localhost:5299`.
2. **Truy vấn SQL tham số hóa (`GET /api/products/search`):**
   - Test lọc `category=Áo`, `color=Trắng`, `maxPrice=250000` trả đúng **2 sản phẩm thật** từ `ClothingDB`:
     - `[ID 6]` Áo croptop gân (Trắng · L · `189.000đ`)
     - `[ID 1]` Áo thun basic (Trắng · S · `199.000đ`)
3. **Chatbot AI Stylist (`POST /api/chat` + Ollama `qwen2.5:3b`):**
   - Câu hỏi tìm đồ khớp SQL: trả lời 100% tiếng Việt, kèm đúng thẻ ảnh `[IMG:1]` và giá thật (`199k`), không bịa sản phẩm.
   - Câu hỏi ngoài phạm vi thời trang (`iPhone 16`): từ chối lịch sự, không gợi ý sai.
4. **Cập nhật `README.md`:** Đã bổ sung đầy đủ bước dựng CSDL SQL Server (`01_Database/schema.sql` + `01_Database/seed.sql` + cấu hình `appsettings.Development.json` từ `appsettings.example.json`) để bất kỳ máy demo nào cũng chạy sạch từ đầu không lỗi.

## 3. Kết luận
Hệ thống **VELOUR AI Clothing Consultant** đã đạt chuẩn **Q-31**: đủ 60 sản phẩm hiển thị đúng ảnh/giá/mô tả trên cả SQL Server lẫn CSV fallback, và quy trình cài đặt/chạy demo theo `README.md` hoạt động ổn định.
