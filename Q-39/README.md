# Q-39 (Tuần 5) — Kiểm thử File 6.000 SKU, 10 Câu Hỏi Dáng Người & Nhật Ký Sửa Lỗi

> **Trạng thái:** Hoàn thành (Admin Nguyễn Ngọc Ly chạy QA hỗ trợ chốt Mốc 5).

## Kết quả tóm tắt
- **Kiểm tra `products_6000_sku.csv`:** 6.000/6.000 dòng hợp lệ, **0 ô trống** trên toàn bộ 14 cột (`Price, Size, Color, ImageUrl...`), **0 mã SKU trùng lặp**, khoảng giá 150.000đ – 850.000đ.
- **Kiểm tra ảnh Q-41 (`Q-41/images_products/`):** 30/30 ảnh `.webp` dung lượng chuẩn, hiển thị rõ nét.
- **Chạy thử 10 kịch bản dáng người (`02_Data/KichBan_DangNguoi_10Cau.xlsx`):** **10/10 Đạt (100%)** — không body-shaming, hỏi ngược gọn ở lượt 1, lọc đúng SP thật kèm `[IMG:id]` ở lượt 2.
- **Nhật ký sửa lỗi:** Ghi nhận 3 lỗi thực tế (`BUG-01` nhận diện "vùng bụng", `BUG-02` auto-detect cổng 5179, `BUG-03` fallback CSV khi SQL local thiếu cột `Gender`) kèm bằng chứng commit.

## Tài liệu nộp
- [`MVP_Debug_Log.docx`](MVP_Debug_Log.docx)
- [`Q39_QA_Results.xlsx`](Q39_QA_Results.xlsx)
