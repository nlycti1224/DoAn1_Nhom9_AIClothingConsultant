# Hướng dẫn chạy web
Vào Terminal hoặc Command Prompt(cmd) (sau đây sẽ gọi chung là terminal), gõ lệnh sau và ấn enter:
```
git clone https://github.com/nlycti1224/DoAn1_Nhom9_AIClothingConsultant.git
```
Trỏ Terminal đến thư mục bạn lưu project bằng cách:
```
cd <đường dẫn của folder project>
```
Ví dụ:
```
cd C:\Users\shiina\DoAn1_Nhom9_AIClothingConsultant
```
Gõ tiếp trong terminal và enter để chạy:
```
dotnet run
```
Mở địa chỉ http://localhost:... hoặc https://localhost:... mà terminal hiện ra.
Để dùng tính năng chatbot AI, máy cần cài Ollama: (truy cập link sau và cài đặt ứng dụng Ollama)
```
https://ollama.com/download
```
Cài đặt model tui đang dùng để chạy chatbot AI (gõ trong terminal):
```
ollama pull qwen2.5:3b
```
Sau đó vào terminal (cửa sổ bạn dùng để khởi chạy web ở bước trên), nhấn Ctrl + C để tắt web cũ, rồi cd <đường dẫn> (nếu terminal chưa trỏ vào đúng đường dẫn của repo), gõ dotnet run rồi chạy, ctrl + click vào link http://localhost:.... rồi thử chat.

---

## Cấu hình CSDL SQL Server (tuỳ chọn — có tự động fallback CSV nếu chưa cài)
1. Mở **SQL Server Management Studio (SSMS)** kết nối tới `.\SQLEXPRESS`, tạo database `ClothingDB` rồi lần lượt chạy:
   - `01_Database/schema.sql` (tạo bảng `Categories`, `Products`)
   - `01_Database/seed.sql` (nạp đủ 60 sản phẩm mẫu)
2. Copy file `appsettings.example.json` thành `appsettings.Development.json` và điền chuỗi kết nối:
```json
"ConnectionStrings": {
  "DefaultConnection": "Server=.\\SQLEXPRESS;Database=ClothingDB;Trusted_Connection=True;TrustServerCertificate=True;"
}
```
3. Nếu máy chưa cài SQL Server, web sẽ tự động đọc dự phòng từ `02_Data/products.csv` để vẫn chạy bình thường.

## Rà soát hiển thị & Clean-Run (Q-31)
Xem kết quả kiểm tra 60 sản phẩm, ảnh hiển thị và quy trình chạy thực tế tại `04_Q31_Check/BAO_CAO_Q31.md` và `04_Q31_Check/CHECKLIST_Q31.md`.
