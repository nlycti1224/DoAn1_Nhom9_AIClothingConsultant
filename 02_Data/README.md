# Dữ liệu Canifa thật — Tuần 9 (Q-55)

Tài liệu mô tả bộ dữ liệu thời trang thật thu thập từ [Canifa.com](https://canifa.com/) ngày **29/12/2026**, chuẩn hóa cấu trúc tách bảng **SPU – SKU**, phục vụ nạp SQL Server (`Q-56`), RAG (`Q-60`) và báo cáo Chương 1–2.

> **Lưu ý vị trí file:** File này nằm tại `02_Data/README.md`, tách biệt hoàn toàn với `README.md` ở thư mục gốc của repo (thuộc `Q-59`).

## 1. Cấu trúc thư mục

- `02_Data/raw/` — Dữ liệu thô gốc thu thập ngày 29/12/2026:
  - `canifa_pages/` — Toàn bộ 2.892 bản ghi sản phẩm thô dạng JSON (28 trang × 100 SP + 92 SP trang 7) thu thập từ catalog `canifa.com`.
  - `canifa_aggregations.json` & `color_code_mapping.json` — Bảng thuộc tính tổng hợp từ Canifa và bảng ánh xạ 964 mã màu theo chuẩn tiền tố SKU Canifa.
  - `sitemap_products.xml`, `sitemap_categories.xml` — Sitemap gốc của `canifa.com`.
  - `cam_nang_canifa.md` — Bản sao cẩm nang gốc trước chuẩn hóa.
- `02_Data/clean/` — Dữ liệu đã làm sạch & chuẩn hóa (`UTF-8 with BOM / utf-8-sig`):
  - `products_spu.csv` (**1.049 SPU**, 13 cột): `ProductId, Name, Category, Gender, BasePrice, FitType, SuitableBody, Style, Occasion, Description, ImageUrl, SourceUrl, UpdatedAt`
  - `product_variants_sku.csv` (**16.406 SKU**, 6 cột): `SKU, ProductId, Color, Size, Price, Stock`
  - `metadata.csv` (**12 dòng**, 6 cột): `id, title, source_url, topic, year, updated_at`
  - `cam_nang_canifa_clean.md` — Cẩm nang chuẩn hóa heading `## Mục 1..4` phục vụ RAG chunking (4 chunks, 1.118 từ, ~1.567 tokens).
- `02_Data/ThongKe_DuLieu_Tuan9.xlsx` — Bảng thống kê 4 sheet (`TongQuan_LamSach`, `PhanBo_GioiTinh_DanhMuc`, `ThongKe_RAG_CamNang`, `Metadata_TepClean`).

## 2. Tóm tắt số liệu trước & sau làm sạch

| Chỉ tiêu | Số liệu | Ghi chú đối soát |
| --- | ---: | --- |
| Bản ghi sản phẩm niêm yết thô (`raw/`) | **2.892** | `2.892 / 2.893` niêm yết theo màu trên catalog |
| (−) Dòng bị loại do thiếu `Name` / `Price <= 0` / lỗi | 0 | Kiểm tra toàn vẹn trường bắt buộc |
| (−) Dòng bị loại do phi thời trang | 351 | Đồ gia dụng, tất, nội y, túi/ba lô/khăn/mũ/đai |
| (−) Dòng biến thể màu được gộp về mã SPU 9 ký tự | 1.492 | Gộp nhiều trang màu cùng 1 SPU về 1 dòng SPU |
| (−) SPU bị loại do thiếu biến thể size hợp lệ | 0 | Mọi SPU quần áo đều có biến thể size chuẩn |
| **(=) Số SPU quần áo sạch duy nhất (`products_spu.csv`)** | **1.049** | `2.892 − 0 − 351 − 1.492 − 0 = 1.049` |
| Biến thể SKU thô (`raw variants`) | 52.795 | Tổng biến thể trong các file raw |
| (−) Biến thể SKU trùng lặp / thuộc nhóm phi thời trang đã loại | 36.389 | Khử trùng lặp khi gộp trang màu + lọc non-clothing |
| **(=) Số biến thể SKU sạch duy nhất (`product_variants_sku.csv`)** | **16.406** | `52.795 − 36.389 = 16.406` (TB **15,64 SKU/SPU**) |

### Phân bổ SPU theo giới tính (`Gender`)
- **Nữ:** 277 SPU
- **Bé gái:** 225 SPU
- **Nam:** 197 SPU
- **Bé trai:** 184 SPU
- **Unisex:** 166 SPU

### Phân bổ SPU theo danh mục (`Category`)
- **Áo:** 514 SPU
- **Quần:** 214 SPU
- **Áo khoác:** 125 SPU
- **Đồ mặc nhà:** 122 SPU
- **Chân váy:** 37 SPU
- **Đầm:** 37 SPU

## 3. Lưu ý chuẩn hóa & tích hợp cho SQL Server (`Q-56`) & RAG (`Q-60`)
- Toàn bộ CSV dùng mã hóa `UTF-8 with BOM (utf-8-sig)`, tương thích trực tiếp `BULK INSERT ... CODEPAGE = '65001'` trong SQL Server và mở không lỗi font trên Excel.
- `ProductId` là số nguyên (`1..1049`), mọi `ProductId` trong `product_variants_sku.csv` đều khớp 100% với `products_spu.csv`.
- **Tồn kho (`Stock`):** Chuẩn hóa tồn kho mặc định `= 20` cho các SKU `IN_STOCK` (do API công khai của Canifa chỉ trả trạng thái `IN_STOCK` / `OUT_OF_STOCK`, không công khai số lượng tồn kho chi tiết).
- **Màu sắc (`Color`):** Chuẩn hóa theo mã màu từng SKU của Canifa (ví dụ `Đen (SK010)`, `Trắng (SW001)`, `Xanh navy (SB246)`, `Xanh dương (SL267)`, `Xám (SA014)`, `Đỏ (SR072)`, `Hồng (SM200)`, `Tím (SP072)`, `Be (SE114)`, `Nâu (SN035)`, `Vàng (SY336)`, `Cam (SO267)`, `Xanh lá (SG749)`, `Xanh jeans (SJ911)`, `Hoạ tiết`, `Kẻ`, `Caro`, `Chấm`).
- **Kích cỡ (`Size`):** Đã chuẩn hóa `XXL -> 2XL`, `XXXL -> 3XL`, `0000 -> Freesize`; đồng thời dữ liệu quần jeans/âu thật có thêm size số (`26`–`33`) và trẻ em (`86`–`164` cm).
- **Ảnh (`ImageUrl`):** Trỏ trực tiếp CDN `https://2885371169.e.cdneverest.net/catalog/product/cache/500_750/...webp`.
