# Q-41 · Báo cáo Gom bộ ảnh sản phẩm & Kiểm chứng chạy web từ đầu

- **Người thực hiện:** Phạm Quang Khánh (Tuần 5)
- **Mục tiêu:** Gom bộ ảnh sản phẩm gọn đẹp (tên viết thường, không dấu, gạch ngang, không lỗi ảnh) cho đủ các nhóm đồ + kiểm chứng dựng sạch và chạy web theo `README.md`.

## 1. Bộ 30 ảnh sản phẩm chuẩn hóa (`Q-41/images_products/`)

| Tên file | Giới tính | Nhóm đồ | Sản phẩm mẫu | Dung lượng | Trạng thái |
|---|---|---|---|---:|---|
| `ao-khoac-nu-01.webp` | Nữ | Áo khoác | Áo khoác blazer nữ dáng suông hai lớp | 26.4 KB | OK |
| `ao-khoac-nu-02.webp` | Nữ | Áo khoác | Áo khoác gilet chần bông nữ / Water Repellent | 33.9 KB | OK |
| `chan-vay-nu-01.webp` | Nữ | Chân váy | Chân váy dạ nữ dáng ngắn có lót quần | 37.0 KB | OK |
| `chan-vay-nu-02.webp` | Nữ | Chân váy | Chân váy nỉ nữ dáng A ngắn có lót quần | 20.6 KB | OK |
| `dam-nu-01.webp` | Nữ | Đầm | Váy liền nữ dệt sợi dáng A | 21.3 KB | OK |
| `quan-nu-01.webp` | Nữ | Quần | Quần dài nữ dệt sợi dáng suông | 34.2 KB | OK |
| `quan-nu-02.webp` | Nữ | Quần | Quần nỉ nữ dáng suông gấu xẻ tà | 31.4 KB | OK |
| `ao-nu-01.webp` | Nữ | Áo | Áo len nữ cổ polo dáng suông | 60.3 KB | OK |
| `ao-nu-02.webp` | Nữ | Áo | Áo len ngắn tay nữ cổ bẻ | 21.5 KB | OK |
| `ao-nu-03.webp` | Nữ | Áo | Áo len nữ ngắn tay dệt kiểu | 50.9 KB | OK |
| `ao-khoac-nam-01.webp` | Nam | Áo khoác | Áo khoác Blazer nam | 23.9 KB | OK |
| `ao-khoac-nam-02.webp` | Nam | Áo khoác | Áo khoác chần bông nam | 38.9 KB | OK |
| `quan-nam-01.webp` | Nam | Quần | Quần dài nam | 20.1 KB | OK |
| `quan-nam-02.webp` | Nam | Quần | Quần nỉ nam dáng jogger | 24.5 KB | OK |
| `ao-nam-01.webp` | Nam | Áo | Áo len nam dáng suông dệt họa tiết | 51.0 KB | OK |
| `ao-nam-02.webp` | Nam | Áo | Áo len nam cổ polo dáng suông | 30.8 KB | OK |
| `ao-nam-03.webp` | Nam | Áo | Áo len gilet nam dáng suông | 46.7 KB | OK |
| `ao-khoac-be-gai-01.webp` | Bé gái | Áo khoác | Áo cardigan bé gái dáng suông | 48.5 KB | OK |
| `dam-be-gai-01.webp` | Bé gái | Đầm | Váy liền bé gái cổ sen dáng xòe có lớp lót | 56.6 KB | OK |
| `ao-be-gai-01.webp` | Bé gái | Áo | Áo len bé gái dáng suông dệt họa tiết | 81.4 KB | OK |
| `ao-be-gai-02.webp` | Bé gái | Áo | Áo len bé gái cổ tròn dáng suông dệt họa tiết | 31.0 KB | OK |
| `ao-khoac-be-trai-01.webp` | Bé trai | Áo khoác | Áo khoác blazer bé trai dáng suông | 31.3 KB | OK |
| `quan-be-trai-01.webp` | Bé trai | Quần | Quần dài bé trai cạp chun | 25.1 KB | OK |
| `ao-be-trai-01.webp` | Bé trai | Áo | Áo phông dài tay bé trai cotton phối màu dáng rộng | 33.5 KB | OK |
| `ao-unisex-01.webp` | Unisex | Áo | Áo phông dài tay unisex trẻ em in hình Doraemon | 25.6 KB | OK |
| `ao-be-trai-02.webp` | Bé trai | Áo | Áo phông bé trai dài tay có hình in | 36.9 KB | OK |
| `ao-unisex-02.webp` | Unisex | Áo | Áo phông unisex người lớn concert TIX3 | 32.2 KB | OK |
| `dam-nu-02.webp` | Nữ | Đầm | Váy liền nữ dáng suông | 14.3 KB | OK |
| `quan-be-gai-01.webp` | Bé gái | Quần | Quần jeans bé gái cotton dáng jogger | 45.2 KB | OK |
| `ao-khoac-unisex-01.webp` | Unisex | Áo khoác | Áo khoác nỉ unisex người lớn thêu hình Mickey | 28.8 KB | OK |

> Ngoài ra thư mục `wwwroot/images/` có sẵn **16 ảnh fallback nội bộ** (`prod_1.jpg` .. `prod_8.jpg`, `hero_banner.jpg`, `gothic_dress.jpg`, `korean_cardigan.jpg`, `lace_skirt.jpg`, `linen_shirt.jpg`, `lolita_dress.jpg`, `mori_dress.jpg`, `pastel_dress.jpg`) để đảm bảo web không bao giờ hiện ảnh vỡ khi mất mạng.

## 2. Kiểm chứng dựng sạch & chạy thử theo `README.md`

- **Môi trường:** `.NET 10` (`net10.0`, SDK `10.0.405`), chạy tại `http://localhost:5179`.
- **Build sạch:** `dotnet build` đạt `0 Warning(s), 0 Error(s)`.
- **Kiểm thử endpoint:**
  - `GET /` → HTTP `200 OK`, giao diện Canifa đa giới tính hiển thị đầy đủ.
  - `GET /api/products` → trả về đủ **250 sản phẩm Canifa** (`70 Nữ`, `70 Nam`, `45 Bé gái`, `45 Bé trai`, `20 Unisex`).
