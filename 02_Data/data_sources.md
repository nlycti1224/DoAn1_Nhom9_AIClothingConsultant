# Nguồn dữ liệu — Bộ sản phẩm thời trang đa giới tính VELOUR (Canifa)

## 1. Thông tin chung
- **Dự án:** VELOUR AI Clothing Consultant — Đồ án 1 · Nhóm 9 (75DCTT26)
- **Các tệp dữ liệu chính:**
  - `02_Data/products_canifa_sample.csv` — **250 sản phẩm gốc thật** từ Canifa (10 cột).
  - `02_Data/products_canifa_6000_sku.csv` — **6.000 dòng SKU mở rộng** (`250 sản phẩm × 4 màu × 6 kích cỡ`, 15 cột).
  - `02_Data/products.csv` — Bộ 60 sản phẩm mẫu ban đầu (Tuần 1–4, lưu trữ đối chiếu).
- **Định dạng:** CSV chuẩn **UTF-8 có BOM (`utf-8-sig`)** hiển thị đúng tiếng Việt có dấu trên Microsoft Excel và SQL Server (SSMS).
- **Ngày cập nhật:** 11/12/2026
- **Phụ trách:** Nguyễn Khắc Trọng & Nhóm 9

---

## 2. Nguồn gốc & Điều kiện sử dụng
- **Nguồn dữ liệu thật:** Thu thập trực tiếp từ trang thương mại điện tử chính thức **Canifa** ([https://canifa.com/](https://canifa.com/)) trong tháng 12/2026.
- **Đường dẫn ảnh & sản phẩm:**
  - Ảnh sản phẩm thật tải trực tiếp từ CDN của Canifa (`https://2885371169.e.cdneverest.net/catalog/product/...`).
  - Mỗi sản phẩm đều gắn kèm đường dẫn gốc (`ProductUrl`) trỏ về đúng trang sản phẩm trên `canifa.com`.
- **Mục đích sử dụng:** Phục vụ **100% cho mục đích học tập, nghiên cứu và xây dựng demo môn Đồ án 1** (không sử dụng cho mục đích thương mại).

---

## 3. Thống kê độ phủ đa giới tính (250 sản phẩm gốc / 6.000 SKU)

| Nhóm đối tượng (`Gender`) | Số sản phẩm gốc (`products_canifa_sample.csv`) | Số dòng SKU (`products_canifa_6000_sku.csv`) | Hệ kích cỡ (`Size`) |
| :--- | :---: | :---: | :--- |
| **Nữ** | 70 | 1.680 | `XS, S, M, L, XL, 2XL` |
| **Nam** | 70 | 1.680 | `XS, S, M, L, XL, 2XL` |
| **Bé gái** | 45 | 1.080 | `104, 110, 122, 134, 140, 152` (cm) |
| **Bé trai** | 45 | 1.080 | `104, 110, 122, 134, 140, 152` (cm) |
| **Unisex** | 20 | 480 | `XS, S, M, L, XL, 2XL` |
| **Tổng cộng** | **250** | **6.000** | Đủ người lớn & trẻ em |

---

## 4. Cấu trúc cột dữ liệu

### 4.1. `02_Data/products_canifa_sample.csv` (250 sản phẩm gốc — 10 cột)
| STT | Tên cột | Kiểu SQL dự kiến | Ý nghĩa |
| ---: | :--- | :--- | :--- |
| 1 | `Id` | `INT` | Mã sản phẩm duy nhất (`1..250`) |
| 2 | `Name` | `NVARCHAR(200)` | Tên sản phẩm thật từ Canifa |
| 3 | `Category` | `NVARCHAR(50)` | Danh mục (`Áo`, `Quần`, `Áo khoác`, `Chân váy`, `Đầm`) |
| 4 | `Price` | `DECIMAL(12,0)` | Giá bán nguyên VNĐ (không dấu chấm/ký hiệu tiền) |
| 5 | `Size` | `NVARCHAR(50)` | Danh sách kích cỡ có sẵn |
| 6 | `Color` | `NVARCHAR(100)` | Màu sắc kèm mã màu Canifa |
| 7 | `Description` | `NVARCHAR(500)` | Mô tả ngắn & chất liệu (Water Repellent, Cotton USA, OEKO-TEX...) |
| 8 | `ImageUrl` | `NVARCHAR(500)` | Đường dẫn ảnh thật trên CDN Canifa |
| 9 | `Gender` | `NVARCHAR(20)` | Nhóm giới tính (`Nữ`, `Nam`, `Bé gái`, `Bé trai`, `Unisex`) |
| 10 | `ProductUrl` | `NVARCHAR(500)` | Đường dẫn trang sản phẩm gốc trên `canifa.com` |

### 4.2. `02_Data/products_canifa_6000_sku.csv` (6.000 SKU — 15 cột)
Bổ sung thêm các cột phục vụ lọc dáng người & truy vấn SQL nâng cao:
`SKU`, `ProductId`, `Name`, `Category`, `Gender`, `Color`, `Size`, `Price`, `FitType` (*Form rộng / Form vừa*), `SuitableBody` (*Đầy đặn / Cân đối / Gầy / Trẻ em*), `Style`, `Occasion`, `Description`, `ImageUrl`, `ProductUrl`.

---

## 5. Kiểm tra chất lượng dữ liệu trước khi nạp SQL Server
- [x] Mã hóa chuẩn `UTF-8 with BOM`, mở trên Excel & SSMS hiển thị tiếng Việt có dấu rõ nét.
- [x] Không trùng đường dẫn sản phẩm (`ProductUrl`), không trùng ảnh (`ImageUrl`), không trùng mã `SKU`.
- [x] Không có ô trống ở các cột bắt buộc (`Name`, `Category`, `Price`, `Gender`, `ImageUrl`).
- [x] Cột `Price` là số nguyên dương (VNĐ), sẵn sàng lọc ngưỡng `MinPrice` / `MaxPrice`.
- [x] Đã đồng bộ sẵn sàng cho Mạnh Linh (`Q-44`), Quang Khánh (`Q-45`), Diệu Linh (`Q-46`) và Hoàng Văn Anh (`Q-48`).
