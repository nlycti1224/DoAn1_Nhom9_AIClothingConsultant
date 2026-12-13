# Q-53 (Tuần 7) — Nâng cấp Giao diện Web: Thẻ Nguồn Trích Dẫn RAG, Bộ Lọc Khoảng Giá & Sơ Đồ Kiến Trúc Hybrid

> **Trạng thái:** Hoàn thành (Admin Nguyễn Ngọc Ly thực hiện hỗ trợ để chốt tiến độ Tuần 7).

## 1. Các nâng cấp giao diện đã thực hiện

### 1.1. Hiển thị thẻ nguồn trích dẫn RAG trong khung chat AI (`wwwroot/js/site.js`, `wwwroot/css/site.css`)
- Nâng cấp `sendChatMessage()` và `appendMessage()` để nhận trực tiếp mảng `citations` và trường `mode` (`SQL` / `RAG` / `Hybrid`) từ API `POST /api/chat`.
- Tự động tách và chuẩn hóa cả các dòng trích dẫn nội tuyến `(Nguồn: ...)` / `Nguồn: ...` trong câu trả lời của AI, hiển thị thành **thẻ pill trích dẫn màu đỏ Canifa** (`📄 Nguồn: ...`) kèm huy hiệu chế độ (`⚡ Hybrid SQL + RAG`, `📚 RAG Cẩm nang`, `🗄️ SQL Sản phẩm`) ngay chân bong bóng chat.

### 1.2. Thêm bộ lọc nhanh theo khoảng giá (`Pages/Index.cshtml`, `wwwroot/js/site.js`, `wwwroot/css/site.css`)
- Bổ sung thanh lọc khoảng giá ngay bên dưới thanh danh mục sản phẩm gồm 4 mức:
  - **Tất cả giá**
  - **Dưới 350K** (`< 350.000đ`)
  - **350K – 800K** (`350.000đ – 800.000đ`)
  - **Trên 800K** (`> 800.000đ`)
- Hoạt động **kết hợp đồng thời** với bộ lọc **Giới tính** (Nữ / Nam / Bé gái / Bé trai / Unisex), **Loại đồ** (Áo / Quần / Đầm / Chân váy / Áo khoác) và **Ô tìm kiếm từ khóa**, tự reset sạch khi bấm *Xem tất cả*.

### 1.3. Sơ đồ Kiến trúc Hybrid (SQL + RAG + Multi-turn Memory)
- Lưu tại: [`03_Docs/hybrid_architecture.png`](../03_Docs/hybrid_architecture.png)
- Mô tả đầy đủ 5 tầng xử lý: Giao diện Web → Intent Router & Multi-turn Memory → Nhánh SQL Parameterized (6.000 SKU Canifa) + Nhánh RAG Cẩm nang (`cam_nang_canifa.md`) → Hybrid Prompt & LLM Generator (Gemini/Groq Cloud + Ollama fallback) → Phản hồi chuẩn hóa kèm `[IMG:id]` và thẻ trích dẫn nguồn.

![Kiến trúc Hybrid SQL + RAG](../03_Docs/hybrid_architecture.png)
