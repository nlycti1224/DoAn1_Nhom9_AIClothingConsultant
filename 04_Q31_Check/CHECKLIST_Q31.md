# Checklist nghiệm thu Q-31 trên máy Windows (Đã chạy kiểm tra thực tế)

## 1. Kiểm tra Website & Hiển thị 60 sản phẩm
- [x] Chạy `dotnet restore` & `dotnet build` thành công (0 Error, 0 Warning).
- [x] Chạy `dotnet run` thành công trên localhost.
- [x] Xác nhận dữ liệu trả về đủ **60 sản phẩm** (khớp 100% giữa `ClothingDB` và `02_Data/products.csv`).
- [x] Kiểm tra ảnh sản phẩm: đủ 8/8 file cục bộ `wwwroot/images/prod_1.jpg` → `prod_8.jpg`, không có ảnh bị broken.
- [x] Kiểm tra mô tả tiếng Việt: 60/60 sản phẩm có mô tả đầy đủ, không lỗi font UTF-8, hiển thị đúng trong modal chi tiết (`pmDesc`).
- [x] Đối chiếu giá hiển thị: 60/60 giá là số nguyên hợp lệ, khớp `02_Data/products.csv`.

## 2. Kiểm tra CSDL SQL Server
- [x] Xác nhận SQL Server (`.\SQLEXPRESS`) đang chạy và đã nạp `01_Database/schema.sql` + `seed.sql`.
- [x] Xác nhận `SELECT COUNT(*) FROM dbo.Products` trả về chính xác **60 bản ghi**.
- [x] Kiểm tra API lọc SQL tham số hóa `GET /api/products/search?category=Áo&color=Trắng&maxPrice=250000` trả đúng 2 SP (`ID 6`, `ID 1`).
- [x] Kiểm tra cơ chế fallback đọc `02_Data/products.csv` hoạt động an toàn khi máy chưa cấu hình SQL Server.

## 3. Kiểm tra Ollama AI (`qwen2.5:3b`)
- [x] Xác nhận `ollama list` có sẵn model `qwen2.5:3b` và dịch vụ lắng nghe tại `127.0.0.1:11434`.
- [x] Test `POST /api/chat` tìm áo trắng dưới 250k → AI trả lời tiếng Việt kèm đúng thẻ `[IMG:1]` và giá thật.
- [x] Test `POST /api/chat` hỏi ngoài lĩnh vực (`iPhone 16`) → AI từ chối lịch sự, không bịa sản phẩm.

## 4. Cập nhật tài liệu & Nộp bài
- [x] Cập nhật bổ sung bước nạp SQL Server & `appsettings.Development.json` vào `README.md`.
- [x] Commit `04_Q31_Check/` và `README.md` lên repo GitHub `DoAn1_Nhom9_AIClothingConsultant`.
- [x] Dán link commit vào Quest **Q-31**.
