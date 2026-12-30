# Báo cáo Rà soát Giao diện, Ảnh & Clean-Run — Q-59 (Tuần 9)

- **Ngày kiểm tra:** 30/12/2026
- **Công cụ kiểm thử:** Chrome Headless CDP tự động (`1366×768` & `1440×900`) + kiểm tra trực quan 6 ảnh thật tại `03_Docs/demo_screenshots/`
- **Dữ liệu kết nối thực tế:** SQL Server `ClothingDB` (**1.049 SPU** + **16.406 SKU** thật Canifa)

## 1. Kết quả kiểm thử Clean-Run

| Hạng mục | Kết quả | Ghi chú |
| :--- | :---: | :--- |
| `dotnet build --no-restore` | **Đạt** | `0 Warning(s), 0 Error(s)` (.NET 10) |
| `dotnet run` (cổng `5099`) | **Đạt** | Khởi động nhanh, không crash, đọc đủ `1049 sản phẩm` từ SQL Server |
| Console errors (JS / Runtime) | **0 lỗi** | Không phát hiện ngoại lệ hay lỗi script |
| Kiểm tra tràn ngang `1366×768` | **Đạt** | `scrollWidth = 1351 ≤ clientWidth = 1351` |
| Kiểm tra tràn ngang `1440×900` | **Đạt** | `scrollWidth = 1425 ≤ clientWidth = 1425` |

## 2. Kết quả kiểm tra Ảnh, Font & Chức năng chính

| Màn hình / Thành phần | Trạng thái | Ghi chú kiểm tra |
| :--- | :---: | :--- |
| **Font tiếng Việt (`Be Vietnam Pro`)** | **Đạt** | Dấu tiếng Việt sắc nét, không lỗi glyph ở tiêu đề, giá tiền, nút lọc và khung chat |
| **Ảnh sản phẩm Canifa (CDN + `loading="lazy"`)** | **Đạt** | `0` ảnh lỗi (`brokenSample = []`) trong toàn bộ vùng đã tải; có cơ chế fallback `prod_1.jpg` nếu mất mạng |
| **Bộ lọc đa tiêu chí (Nam + Áo + `"polo"`)** | **Đạt** | Lọc nhanh, cập nhật đúng danh sách thẻ sản phẩm, giá và nhãn size |
| **Chi tiết SPU (`showProductModal`)** | **Đạt** | Mở modal rõ nét, hiển thị đầy đủ tên, giá, mô tả SPU (`8TP26S015`), nút chọn size và hỏi AI |
| **Chat RAG (Freeship & Đổi trả)** | **Đạt** | Trả lời chính xác ngưỡng `599.000 ₫` và đổi trả `30 ngày` kèm điều kiện |
| **Chat đa lượt (`SessionId`)** | **Đạt** | Qua 3 lượt liên tiếp nhớ đúng `Áo polo nam cotton USA dài tay` và nhắc lại nguyên vẹn nhu cầu ban đầu |
| **Chat ngoài phạm vi (`Q20` — AirPure X9)** | **Đạt** | Từ chối lịch sự, không bịa giá hay thông số |

## 3. Bộ ảnh minh chứng thực tế (`03_Docs/demo_screenshots/`)

1. `01_home_spu.png` — Trang chủ & danh mục 1.049 SPU thật.
2. `02_filter.png` — Bộ lọc đa tiêu chí (Nam + Áo + từ khóa `polo`).
3. `03_sku_variants.png` — Modal chi tiết sản phẩm `Áo polo nam cotton basic` (`8TP26S015`).
4. `04_chat_rag_source.png` — Trả lời chính sách giao hàng & đổi trả từ RAG Cẩm nang.
5. `05_chat_multiturn_context.png` — Hội thoại 3 lượt giữ nguyên ngữ cảnh theo `SessionId`.
6. `06_chat_refusal_q20.png` — Từ chối lịch sự câu hỏi ngoài dữ liệu (`AirPure X9`).

## 4. Điểm cần lưu ý khi demo thực tế

- Ảnh sản phẩm dùng URL CDN của Canifa kèm `loading="lazy"` → khi demo cần mạng Internet ổn định (hoặc dùng video dự phòng `Demo_DuPhong.mp4`).
- `appsettings.Development.json` đã nằm trong `.gitignore`, tuyệt đối không commit API key lên GitHub.
