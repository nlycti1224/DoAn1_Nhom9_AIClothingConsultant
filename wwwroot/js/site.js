// VELOUR — Canifa-Inspired Multi-Gender Storefront & AI Stylist

let allProducts = [];
let cart = [];
let currentGender = 'All';
let currentCategory = 'All';
let currentPriceRange = 'All';
let isChatOpen = false;
let chatSizeMode = 0; // 0 = normal, 1 = expanded, 2 = fullweb
let toastTimer = null;

const SVG_CHAT_EXPAND = `<svg viewBox="0 0 24 24" width="15" height="15" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><path d="M15 3H21V9M9 21H3V15M21 3L14 10M3 21L10 14"/></svg>`;
const SVG_CHAT_FULLWEB = `<svg viewBox="0 0 24 24" width="15" height="15" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><path d="M4 9V4H9M15 4H20V9M20 15V20H15M9 20H4V15"/></svg>`;
const SVG_CHAT_MINIMIZE = `<svg viewBox="0 0 24 24" width="15" height="15" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><path d="M4 14H10V20M20 10H14V4M14 10L21 3M3 21L10 14"/></svg>`;

const SVG_HEART_OUTLINE = `<svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round"><path d="M12 20.5C12 20.5 4 15.2 4 9.5C4 6.8 6.1 4.8 8.6 4.8C10.2 4.8 11.4 5.7 12 6.8C12.6 5.7 13.8 4.8 15.4 4.8C17.9 4.8 20 6.8 20 9.5C20 15.2 12 20.5 12 20.5Z"/></svg>`;
const SVG_HEART_FILLED = `<svg viewBox="0 0 24 24" width="16" height="16" fill="currentColor" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round"><path d="M12 20.5C12 20.5 4 15.2 4 9.5C4 6.8 6.1 4.8 8.6 4.8C10.2 4.8 11.4 5.7 12 6.8C12.6 5.7 13.8 4.8 15.4 4.8C17.9 4.8 20 6.8 20 9.5C20 15.2 12 20.5 12 20.5Z"/></svg>`;
const SVG_BAG = `<svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><path d="M6 8H18L19.2 20H4.8L6 8Z"/><path d="M9 8V6.5C9 4.84 10.34 3.5 12 3.5C13.66 3.5 15 4.84 15 6.5V8"/></svg>`;
const SVG_SPARK = `<svg viewBox="0 0 24 24" width="15" height="15" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round"><path d="M12 3L13.8 8.2L19 10L13.8 11.8L12 17L10.2 11.8L5 10L10.2 8.2L12 3Z"/></svg>`;

function colorNameToHex(colorName) {
    const c = (colorName || '').toLowerCase();
    if (c.includes('đen') || c.includes('den')) return '#1f2937';
    if (c.includes('trắng') || c.includes('trang')) return '#f8fafc';
    if (c.includes('đỏ') || c.includes('do')) return '#da291c';
    if (c.includes('xanh dương') || c.includes('navy') || c.includes('xanh')) return '#2b4c7e';
    if (c.includes('be') || c.includes('kem')) return '#e7dcc8';
    if (c.includes('xám') || c.includes('xam') || c.includes('ghi')) return '#9ca3af';
    if (c.includes('nâu') || c.includes('nau')) return '#7c5238';
    if (c.includes('hồng') || c.includes('hong')) return '#ec8fb1';
    if (c.includes('vàng') || c.includes('vang')) return '#eab308';
    if (c.includes('tím') || c.includes('tim')) return '#8b5cf6';
    return '#cbd5e1';
}

document.addEventListener('DOMContentLoaded', async () => {
    await loadProducts();
    initEventListeners();
    updateCartUI();
    updateWishlistBadge();
});

async function loadProducts() {
    try {
        const res = await fetch('/api/products');
        allProducts = await res.json();
        renderFilteredProducts();
    } catch (err) {
        console.error("Lỗi tải sản phẩm:", err);
    }
}

function initEventListeners() {
    const searchInput = document.getElementById('navSearch');
    if (searchInput) {
        searchInput.addEventListener('input', (e) => {
            renderFilteredProducts(e.target.value.trim().toLowerCase());
        });
        searchInput.addEventListener('keydown', (e) => {
            if (e.key === 'Enter') {
                e.preventDefault();
                triggerSearch();
            }
        });
    }

    const chatInput = document.getElementById('chatInput');
    if (chatInput) {
        chatInput.addEventListener('keydown', (e) => {
            if (e.key === 'Enter' && !e.shiftKey && !e.isComposing) {
                e.preventDefault();
                sendChatMessage();
            }
        });
        chatInput.addEventListener('input', () => autoResizeChatInput(chatInput));
    }

    document.addEventListener('keydown', (e) => {
        if (e.key === 'Escape') closeProductModal();
    });
}

function triggerSearch() {
    const kw = (document.getElementById('navSearch')?.value || '').trim().toLowerCase();
    renderFilteredProducts(kw);
    scrollToProducts();
}

function showToast(msg) {
    const el = document.getElementById('velourToast');
    if (!el) return;
    el.textContent = msg;
    el.classList.add('show');
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => el.classList.remove('show'), 2400);
}

function scrollToProducts() {
    const sec = document.getElementById('productsSection');
    if (sec) sec.scrollIntoView({ behavior: 'smooth' });
}

// ══════════════ MULTI-GENDER & CATEGORY FILTERING ══════════════
function resetAllFilters() {
    currentGender = 'All';
    currentCategory = 'All';
    currentPriceRange = 'All';
    const searchInput = document.getElementById('navSearch');
    if (searchInput) searchInput.value = '';
    syncFilterButtons();
    renderFilteredProducts('');
}

function filterGender(gender) {
    currentGender = gender;
    if (currentCategory === 'Yêu thích') currentCategory = 'All';
    syncFilterButtons();
    const kw = (document.getElementById('navSearch')?.value || '').trim().toLowerCase();
    renderFilteredProducts(kw);
    if (gender !== 'All') scrollToProducts();
}

function filterCategory(category) {
    currentCategory = category;
    syncFilterButtons();
    const kw = (document.getElementById('navSearch')?.value || '').trim().toLowerCase();
    renderFilteredProducts(kw);
    if (category !== 'All') scrollToProducts();
}

function filterPrice(range) {
    currentPriceRange = range;
    syncFilterButtons();
    const kw = (document.getElementById('navSearch')?.value || '').trim().toLowerCase();
    renderFilteredProducts(kw);
}

function syncFilterButtons() {
    document.querySelectorAll('.gnav-link[data-gender]').forEach(el => {
        el.classList.toggle('active', el.dataset.gender === currentGender && currentCategory !== 'BST Mới' && currentCategory !== 'Ưu đãi');
    });
    document.querySelectorAll('.gnav-link[data-cat]').forEach(el => {
        el.classList.toggle('active', el.dataset.cat === currentCategory);
    });
    document.querySelectorAll('.gtab-btn').forEach(el => {
        el.classList.toggle('active', el.dataset.gender === currentGender);
    });
    document.querySelectorAll('.cat-chip').forEach(el => {
        el.classList.toggle('active', el.dataset.cat === currentCategory);
    });
    document.querySelectorAll('.price-chip').forEach(el => {
        el.classList.toggle('active', el.dataset.price === currentPriceRange);
    });

    const title = document.getElementById('productSectionTitle');
    if (title) {
        if (currentCategory === 'Yêu thích') {
            title.innerText = 'SẢN PHẨM YÊU THÍCH';
        } else if (currentCategory === 'Ưu đãi') {
            title.innerText = 'SIÊU SALE GIÁ TỐT';
        } else if (currentCategory === 'BST Mới') {
            title.innerText = 'SẢN PHẨM MỚI NHẤT';
        } else if (currentGender !== 'All' && currentCategory !== 'All') {
            title.innerText = `THỜI TRANG ${currentGender.toUpperCase()} · ${currentCategory.toUpperCase()}`;
        } else if (currentGender !== 'All') {
            title.innerText = `THỜI TRANG ${currentGender.toUpperCase()}`;
        } else if (currentCategory !== 'All') {
            title.innerText = currentCategory.toUpperCase();
        } else {
            title.innerText = 'SẢN PHẨM MỚI & BÁN CHẠY';
        }
    }
}

function renderFilteredProducts(keyword = '') {
    const grid = document.getElementById('productsGrid');
    if (!grid) return;

    let filtered = allProducts;

    if (currentGender !== 'All') {
        filtered = filtered.filter(p => {
            const g = (p.gender || 'Unisex').toLowerCase();
            const target = currentGender.toLowerCase();
            if (target === 'nam' || target === 'nữ') {
                return g === target || g === 'unisex';
            }
            return g === target;
        });
    }

    if (currentCategory !== 'All') {
        if (currentCategory === 'BST Mới') {
            filtered = filtered.slice(0, 12);
        } else if (currentCategory === 'Ưu đãi') {
            filtered = filtered.filter(p => p.price < 350000);
        } else if (currentCategory === 'Yêu thích') {
            filtered = filtered.filter(p => p.isWishlisted);
        } else {
            filtered = filtered.filter(p => (p.category || '').toLowerCase() === currentCategory.toLowerCase());
        }
    }

    if (currentPriceRange !== 'All') {
        if (currentPriceRange === 'under350') {
            filtered = filtered.filter(p => p.price < 350000);
        } else if (currentPriceRange === '350to800') {
            filtered = filtered.filter(p => p.price >= 350000 && p.price <= 800000);
        } else if (currentPriceRange === 'over800') {
            filtered = filtered.filter(p => p.price > 800000);
        }
    }

    if (keyword) {
        filtered = filtered.filter(p =>
            (p.name || '').toLowerCase().includes(keyword) ||
            (p.category || '').toLowerCase().includes(keyword) ||
            (p.gender || '').toLowerCase().includes(keyword) ||
            (p.color || '').toLowerCase().includes(keyword) ||
            (p.description || '').toLowerCase().includes(keyword)
        );
    }

    const countEl = document.getElementById('productCountLabel');
    if (countEl) countEl.textContent = `${filtered.length} sản phẩm`;

    if (filtered.length === 0) {
        grid.innerHTML = `<div style="grid-column: 1/-1; text-align: center; padding: 52px 16px; color: var(--ink-muted);">
            <div style="font-weight:700;color:var(--ink);margin-bottom:6px;">Chưa có sản phẩm phù hợp bộ lọc này</div>
            <div style="font-size:0.88rem;margin-bottom:14px;">Dữ liệu Canifa đa giới tính đang được nhóm cập nhật thêm — bạn có thể chọn "Tất cả" hoặc hỏi AI Stylist!</div>
            <button class="btn-voucher-use" onclick="resetAllFilters()">Xem tất cả sản phẩm</button>
        </div>`;
        return;
    }

    grid.innerHTML = filtered.map(p => {
        const isSale = p.price < 350000;
        const origPrice = isSale ? Math.ceil(p.price / 0.85 / 1000) * 1000 : 0;
        const badgeHtml = isSale
            ? `<span class="canifa-badge badge-sale">-15%</span>`
            : (p.id <= 6 ? `<span class="canifa-badge badge-new">MỚI</span>` : '');
        const dotColor = colorNameToHex(p.color);
        const genderLabel = p.gender || 'Unisex';

        return `
        <article class="product-card">
            <div class="product-thumb" onclick="showProductModal(${p.id})">
                <img src="${p.imageUrl}" alt="${p.name}" loading="lazy" onerror="this.onerror=null;this.src='/images/no-image.svg';" />
                ${badgeHtml}
                <div class="card-fab-stack" onclick="event.stopPropagation()">
                    <button class="card-circle-btn" id="btn-cart-${p.id}" onclick="addToCart(${p.id})" title="Thêm nhanh vào giỏ">
                        ${SVG_BAG}
                    </button>
                    <button class="card-circle-btn card-circle-ai" onclick="askAiAboutProduct(${p.id})" title="Hỏi AI phối mẫu này">
                        ${SVG_SPARK}
                    </button>
                </div>
            </div>
            <div class="product-info">
                <div class="swatch-meta-row">
                    <div class="swatch-dots" title="Màu: ${p.color || 'Tiêu chuẩn'}">
                        <span class="swatch-dot active" style="background:${dotColor};"></span>
                        <span class="swatch-label">${p.color || 'Tiêu chuẩn'}</span>
                    </div>
                    <span class="gender-mini-tag">${genderLabel}</span>
                </div>
                <div class="product-title-row">
                    <h3 class="product-name" onclick="showProductModal(${p.id})" title="${p.name}">${p.name}</h3>
                    <button class="wish-inline-btn ${p.isWishlisted ? 'active' : ''}" onclick="toggleWishlist(${p.id})" aria-label="Yêu thích">
                        ${p.isWishlisted ? SVG_HEART_FILLED : SVG_HEART_OUTLINE}
                    </button>
                </div>
                <div class="price-row">
                    <span class="product-price ${isSale ? 'price-sale' : ''}">${p.formattedPrice}</span>
                    ${isSale ? `<span class="price-orig">${origPrice.toLocaleString('vi-VN')} ₫</span>` : ''}
                </div>
                <div class="tag-pill-row">
                    <span class="blush-tag">Freeship</span>
                    ${p.size ? `<span class="size-mini-tag">Size ${p.size}</span>` : ''}
                </div>
            </div>
        </article>`;
    }).join('');
}

// ══════════════ PRODUCT DETAIL MODAL ══════════════
function showProductModal(productId) {
    const p = allProducts.find(x => x.id === productId);
    if (!p) return;

    const pmImg = document.getElementById('pmImg');
    pmImg.onerror = function () { this.onerror = null; this.src = '/images/no-image.svg'; };
    pmImg.src = p.imageUrl || '/images/no-image.svg';
    pmImg.alt = p.name;
    document.getElementById('pmCat').textContent = `${p.gender || 'Unisex'} · ${p.category}`;
    document.getElementById('pmName').textContent = p.name;
    document.getElementById('pmPrice').textContent = p.formattedPrice;
    document.getElementById('pmDesc').textContent = p.description || `Màu sắc: ${p.color || 'Tiêu chuẩn'} · Kích cỡ: ${p.size || 'S–XL'}.`;

    document.getElementById('pmAddCartBtn').onclick = () => {
        addToCart(p.id);
        closeProductModal();
    };
    document.getElementById('pmAskAiBtn').onclick = () => {
        closeProductModal();
        askAiAboutProduct(p.id);
    };

    document.getElementById('productModalBackdrop').classList.add('open');
    document.getElementById('productModal').classList.add('open');
}

function closeProductModal() {
    const bd = document.getElementById('productModalBackdrop');
    const md = document.getElementById('productModal');
    if (bd) bd.classList.remove('open');
    if (md) md.classList.remove('open');
}

function selectSize(btn) {
    document.querySelectorAll('.size-pill').forEach(el => el.classList.remove('active'));
    btn.classList.add('active');
}

// ══════════════ WISHLIST & VOUCHERS ══════════════
function updateWishlistBadge() {
    const el = document.getElementById('wishBadge');
    if (!el) return;
    el.textContent = allProducts.filter(p => p.isWishlisted).length;
}

function toggleWishlist(productId) {
    const prod = allProducts.find(p => p.id === productId);
    if (!prod) return;
    prod.isWishlisted = !prod.isWishlisted;
    updateWishlistBadge();
    const kw = (document.getElementById('navSearch')?.value || '').trim().toLowerCase();
    renderFilteredProducts(kw);
    showToast(prod.isWishlisted ? `Đã lưu "${prod.name}" vào yêu thích.` : `Đã bỏ yêu thích "${prod.name}".`);
}

function copyPromoCode(code = 'VELOUR15', desc = 'Giảm 15%') {
    navigator.clipboard?.writeText(code).then(() => {
        showToast(`Đã sao chép mã ${code} (${desc}).`);
    }).catch(() => {
        showToast(`Mã ưu đãi của bạn: ${code}`);
    });
}

// ══════════════ SHOPPING CART ══════════════
function toggleCartDrawer() {
    const drawer = document.getElementById('cartDrawer');
    const overlay = document.getElementById('cartOverlay');
    if (!drawer || !overlay) return;

    drawer.classList.toggle('open');
    overlay.classList.toggle('open');
}

function addToCart(productId) {
    const prod = allProducts.find(x => x.id === productId);
    if (!prod) return;

    const item = cart.find(c => c.product.id === productId);
    if (item) {
        item.quantity++;
    } else {
        cart.push({ product: prod, quantity: 1 });
    }

    updateCartUI();
    showToast(`Đã thêm "${prod.name}" vào giỏ hàng.`);
}

function updateCartQty(productId, delta) {
    const item = cart.find(c => c.product.id === productId);
    if (!item) return;

    item.quantity += delta;
    if (item.quantity <= 0) {
        cart = cart.filter(c => c.product.id !== productId);
    }
    updateCartUI();
}

function removeCartItem(productId) {
    cart = cart.filter(c => c.product.id !== productId);
    updateCartUI();
}

function updateCartUI() {
    const badge = document.getElementById('cartBadge');
    const list = document.getElementById('cartItemsList');
    const totalEl = document.getElementById('cartTotalDisplay');

    const totalCount = cart.reduce((sum, item) => sum + item.quantity, 0);
    const totalPrice = cart.reduce((sum, item) => sum + item.product.price * item.quantity, 0);

    if (badge) badge.textContent = totalCount;
    if (totalEl) totalEl.textContent = totalPrice.toLocaleString('vi-VN') + ' ₫';

    if (!list) return;
    if (cart.length === 0) {
        list.innerHTML = `<div class="cart-empty">Giỏ hàng của bạn hiện đang trống.<br>Hãy khám phá bộ sưu tập đa giới tính của VELOUR nhé!</div>`;
        return;
    }

    list.innerHTML = cart.map(item => `
        <div class="cart-item-row">
            <img src="${item.product.imageUrl}" alt="${item.product.name}" onerror="this.onerror=null;this.src='/images/no-image.svg';" />
            <div class="cart-item-meta">
                <div>
                    <div class="cart-item-name">${item.product.name}</div>
                    <div class="cart-item-price">${item.product.formattedPrice}</div>
                </div>
                <div class="cart-qty-ctrl">
                    <div class="qty-box">
                        <button class="qty-btn" onclick="updateCartQty(${item.product.id}, -1)">-</button>
                        <span class="qty-val">${item.quantity}</span>
                        <button class="qty-btn" onclick="updateCartQty(${item.product.id}, 1)">+</button>
                    </div>
                    <button class="btn-remove-item" onclick="removeCartItem(${item.product.id})">Xóa</button>
                </div>
            </div>
        </div>
    `).join('');
}

function checkoutOrder() {
    if (cart.length === 0) {
        showToast("Giỏ hàng của bạn đang trống.");
        return;
    }
    const totalPrice = cart.reduce((sum, item) => sum + item.product.price * item.quantity, 0);
    showToast(`Đặt hàng thành công (${totalPrice.toLocaleString('vi-VN')} ₫). Cảm ơn bạn!`);
    cart = [];
    updateCartUI();
    toggleCartDrawer();
}

// ══════════════ AI CHAT WIDGET ══════════════
function toggleChat() {
    isChatOpen = !isChatOpen;
    const popup = document.getElementById('chatPopup');
    if (!popup) return;

    popup.classList.toggle('open', isChatOpen);
    document.body.style.overflow = (isChatOpen && chatSizeMode === 2) ? 'hidden' : '';
    if (isChatOpen) {
        const input = document.getElementById('chatInput');
        if (input) input.focus();
        scrollChatToBottom();
    }
}

function openChat() {
    isChatOpen = true;
    const popup = document.getElementById('chatPopup');
    if (popup) popup.classList.add('open');
    document.body.style.overflow = (isChatOpen && chatSizeMode === 2) ? 'hidden' : '';
    const input = document.getElementById('chatInput');
    if (input) input.focus();
    scrollChatToBottom();
}

function toggleExpandChat() {
    chatSizeMode = (chatSizeMode + 1) % 3;
    const popup = document.getElementById('chatPopup');
    const btn = document.getElementById('btnExpandChat');
    if (!popup) return;

    popup.classList.toggle('expanded', chatSizeMode === 1);
    popup.classList.toggle('fullweb', chatSizeMode === 2);
    document.body.style.overflow = (isChatOpen && chatSizeMode === 2) ? 'hidden' : '';

    if (btn) {
        if (chatSizeMode === 0) {
            btn.title = 'Mở rộng khung chat';
            btn.setAttribute('aria-label', 'Mở rộng khung chat');
            btn.innerHTML = SVG_CHAT_EXPAND;
        } else if (chatSizeMode === 1) {
            btn.title = 'Mở full màn hình web';
            btn.setAttribute('aria-label', 'Mở full màn hình web');
            btn.innerHTML = SVG_CHAT_FULLWEB;
        } else {
            btn.title = 'Thu nhỏ về mặc định';
            btn.setAttribute('aria-label', 'Thu nhỏ về mặc định');
            btn.innerHTML = SVG_CHAT_MINIMIZE;
        }
    }
    scrollChatToBottom();
}

function getChatSessionId() {
    let sid = sessionStorage.getItem('velour_chat_session_id');
    if (!sid) {
        sid = (typeof crypto !== 'undefined' && crypto.randomUUID)
            ? crypto.randomUUID()
            : 'sess-' + Date.now() + '-' + Math.random().toString(36).slice(2);
        sessionStorage.setItem('velour_chat_session_id', sid);
    }
    return sid;
}

async function resetChatHistory() {
    try {
        await fetch('/api/chat/reset', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ sessionId: getChatSessionId() })
        });
    } catch { }
    const container = document.getElementById('chatMessages');
    if (container) {
        container.innerHTML = `
            <div class="msg-row bot">
                <div class="msg-bubble">
                    Đã làm mới cuộc trò chuyện. Bạn cần <strong>VELOUR AI Stylist</strong> tư vấn đồ Nữ, Nam, Bé hay Unisex hôm nay?
                </div>
            </div>`;
    }
}

function askAiAboutProduct(productId) {
    const p = allProducts.find(x => x.id === productId);
    if (!p) return;

    openChat();
    const chatInput = document.getElementById('chatInput');
    if (chatInput) {
        chatInput.value = `Mẫu '${p.name}' (${p.gender || 'Unisex'}, ${p.category}, giá ${p.formattedPrice}) nên phối cùng trang phục nào và hợp mặc dịp gì?`;
        chatInput.focus();
    }
}

let isChatSending = false;

function sendQuickPrompt(promptText) {
    if (isChatSending) return;
    openChat();
    const input = document.getElementById('chatInput');
    if (!input) return;
    input.value = promptText;
    sendChatMessage();
}

function autoResizeChatInput(el) {
    if (!el) return;
    el.style.height = 'auto';
    el.style.height = Math.min(el.scrollHeight, 110) + 'px';
}

function setChatControlsDisabled(disabled) {
    const input = document.getElementById('chatInput');
    const sendBtn = document.getElementById('btnSendChat');
    if (input) input.disabled = disabled;
    if (sendBtn) sendBtn.disabled = disabled;
    document.querySelectorAll('.quick-prompt-btn').forEach(btn => {
        btn.disabled = disabled;
    });
}

async function sendChatMessage() {
    if (isChatSending) return;
    const input = document.getElementById('chatInput');
    if (!input) return;

    const message = input.value.trim();
    if (!message) return;

    isChatSending = true;
    appendMessage('user', message);
    input.value = '';
    autoResizeChatInput(input);
    setChatControlsDisabled(true);

    const typing = document.getElementById('chatTyping');
    if (typing) typing.style.display = 'block';
    scrollChatToBottom();

    const controller = new AbortController();
    const timeoutId = setTimeout(() => controller.abort(), 155000);

    try {
        const res = await fetch('/api/chat', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ message, sessionId: getChatSessionId() }),
            signal: controller.signal
        });

        let data = {};
        try {
            data = await res.json();
        } catch {
            data = {};
        }

        if (typing) typing.style.display = 'none';

        if (res.ok && data.reply) {
            appendMessage('bot', data.reply, { citations: data.citations, mode: data.mode });
        } else {
            appendMessage('bot', data.error || "Xin lỗi, AI tạm thời không phản hồi. Bạn vui lòng thử lại sau nhé.");
        }
    } catch (err) {
        if (typing) typing.style.display = 'none';
        if (err.name === 'AbortError') {
            appendMessage('bot', "AI đang phản hồi quá lâu (hết thời gian chờ). Bạn vui lòng thử gửi lại câu hỏi ngắn gọn hơn nhé!");
        } else {
            appendMessage('bot', "Không thể kết nối tới máy chủ web. Hãy đảm bảo ứng dụng đang chạy rồi thử lại.");
        }
    } finally {
        clearTimeout(timeoutId);
        isChatSending = false;
        setChatControlsDisabled(false);
        input.focus();
        scrollChatToBottom();
    }
}

function appendMessage(sender, text, meta = null) {
    const container = document.getElementById('chatMessages');
    if (!container) return;

    const row = document.createElement('div');
    row.className = `msg-row ${sender}`;

    const regex = /\[IMG:(\d+)\]/g;
    let match;
    const matchedProducts = [];
    const seenProductIds = new Set();

    // 1) Explicit [IMG:id] tags from LLM
    while ((match = regex.exec(text)) !== null) {
        const pid = parseInt(match[1]);
        const prod = allProducts.find(p => p.id === pid);
        if (prod && !seenProductIds.has(prod.id)) {
            seenProductIds.add(prod.id);
            matchedProducts.push(prod);
        }
    }

    // 2) Fallback: match SPU/SKU codes mentioned in bot reply (e.g. 6OT25C008-SA152)
    if (sender === 'bot' && matchedProducts.length < 5) {
        const codeRegex = /\b([0-9][A-Z]{2}[0-9]{2}[A-Z][0-9]{3})(?:-[A-Z0-9]+)?\b/gi;
        while ((match = codeRegex.exec(text)) !== null && matchedProducts.length < 5) {
            const spu = match[1].toLowerCase();
            const prod = allProducts.find(p =>
                (p.skuCode || '').toLowerCase().startsWith(spu) ||
                (p.description || '').toLowerCase().includes(spu) ||
                (p.productUrl || '').toLowerCase().includes(spu)
            );
            if (prod && !seenProductIds.has(prod.id)) {
                seenProductIds.add(prod.id);
                matchedProducts.push(prod);
            }
        }
    }

    // 3) Fallback: exact product name match (>= 12 chars) if still no cards found
    if (sender === 'bot' && matchedProducts.length === 0) {
        const lowerText = text.toLowerCase();
        for (const prod of allProducts) {
            const name = (prod.name || '').trim().toLowerCase();
            if (name.length >= 12 && lowerText.includes(name) && !seenProductIds.has(prod.id)) {
                seenProductIds.add(prod.id);
                matchedProducts.push(prod);
                if (matchedProducts.length >= 5) break;
            }
        }
    }

    let productCardsHtml = '';
    for (const prod of matchedProducts) {
        const imgSrc = prod.imageUrl || '/images/no-image.svg';
        const metaParts = [];
        if (prod.gender) metaParts.push(prod.gender);
        if (prod.size) {
            const szList = String(prod.size).split(',').map(s => s.trim()).filter(Boolean);
            const sizeText = szList.length > 4
                ? `Size ${szList[0]}–${szList[szList.length - 1]}`
                : `Size ${szList.join(', ')}`;
            metaParts.push(sizeText);
        }
        if (prod.color) {
            const cleanColors = Array.from(new Set(
                String(prod.color)
                    .split(',')
                    .map(c => c.replace(/\s*\([A-Z0-9_-]{3,10}\)/gi, '').trim())
                    .filter(Boolean)
            ));
            if (cleanColors.length > 0) {
                const colorText = cleanColors.length > 2
                    ? `${cleanColors.slice(0, 2).join(', ')} +${cleanColors.length - 2} màu`
                    : cleanColors.join(', ');
                metaParts.push(colorText);
            }
        }
        const metaHtml = metaParts.length
            ? `<div class="msg-card-meta">${metaParts.join(' · ')}</div>`
            : '';

        productCardsHtml += `
            <div class="msg-card-product">
                <img src="${imgSrc}" alt="${prod.name}" onerror="this.onerror=null;this.src='/images/no-image.svg';" onclick="showProductModal(${prod.id})" />
                <div class="msg-card-info">
                    <div class="msg-card-name" onclick="showProductModal(${prod.id})" title="${prod.name}">${prod.name}</div>
                    ${metaHtml}
                    <div class="msg-card-price">${prod.formattedPrice}</div>
                </div>
                <button type="button" class="msg-card-btn" onclick="addToCart(${prod.id})">+ Giỏ</button>
            </div>
        `;
    }

    let cleanText = text.replace(regex, '').trim();
    cleanText = cleanText.replace(/^\s*[-*•]\s*$/gm, '').replace(/\n{3,}/g, '\n\n').trim();

    // Q-53: Extract inline "(Nguồn: ...)" / "Nguồn: ..." citations and merge with backend RAG citations
    const citationsSet = new Set();
    if (sender === 'bot') {
        if (meta && Array.isArray(meta.citations)) {
            meta.citations.forEach(c => {
                const s = String(c || '').trim();
                if (s) citationsSet.add(s);
            });
        }
        cleanText = cleanText.replace(/\(\s*(?:📄\s*)?Nguồn\s*:\s*([^)]+)\)/gi, (_, src) => {
            const s = src.trim();
            if (s) citationsSet.add(s);
            return '';
        });
        cleanText = cleanText.replace(/^\s*(?:📄\s*)?(?:\*\*)?Nguồn\s*:(?:\*\*)?\s*(.+)$/gim, (_, src) => {
            const s = src.replace(/^\*\*|\*\*$/g, '').trim();
            if (s) citationsSet.add(s);
            return '';
        });
        cleanText = cleanText.replace(/\n{3,}/g, '\n\n').trim();
    }

    const escHtml = (s) => String(s)
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;');

    const formattedHtml = escHtml(cleanText)
        .replace(/\*\*(.+?)\*\*/g, '<strong>$1</strong>')
        .replace(/\n/g, '<br>');

    row.innerHTML = `
        <div class="msg-bubble">${formattedHtml}</div>
        ${productCardsHtml}
    `;

    container.appendChild(row);
    scrollChatToBottom();
}

function scrollChatToBottom() {
    const container = document.getElementById('chatMessages');
    if (container) {
        container.scrollTop = container.scrollHeight;
    }
}
