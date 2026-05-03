let currentPromotions = [];
let selectedPromoId = null;
let currentCustomerId = null;
let searchTimeout = null;

document.addEventListener("DOMContentLoaded", () => {
    document.getElementById('customerEmpty').style.display = 'block';
    document.getElementById('customerContextView').style.display = 'none';

    // Thêm dòng này để tự động load danh sách khuyến mãi ngay khi mở giao diện
    searchPromotions();
});

function handleEnter(e, callback) {
    if (e.key === 'Enter') callback();
}

function truncateStr(str, n) {
    if (!str) return "";
    return str.length > n ? str.substring(0, n - 1) + "..." : str;
}

function getAntiForgeryHeader() {
    const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
    return token ? { 'RequestVerificationToken': token } : {};
}

// ================= CỘT 1: THÔNG TIN KHÁCH HÀNG =================
async function loadCustomerContext() {
    const inputId = document.getElementById('txtCustomerId').value;
    if (!inputId) return;

    currentCustomerId = inputId;
    document.getElementById('customerEmpty').style.display = 'none';
    toggleLoader('customerContextLoader', 'customerContextView', true);

    try {
        const res = await fetch(`/Staff/PromotionLookup/CustomerContext/${currentCustomerId}`);
        if (!res.ok) throw new Error("Khách hàng không tồn tại hoặc lỗi hệ thống.");

        const data = await res.json();

        document.getElementById('lblCusName').innerText = data.name || "N/A";
        const tierBadge = document.getElementById('lblCusTier');
        const colorMap = { "Kim Cương": "danger", "Bạch Kim": "primary", "Vàng": "warning", "Bạc": "neutral" };
        tierBadge.innerText = data.tier || "Standard";
        tierBadge.className = `badge badge-${colorMap[data.tier] || 'neutral'}`;

        document.getElementById('lblCusLTV').innerText = formatCurrency(data.lifetimeValue || 0);
        document.getElementById('lblCusLast').innerText = data.lastPurchaseDate ? formatDate(data.lastPurchaseDate) : 'Chưa có';
        document.getElementById('cusAvatar').src = `https://ui-avatars.com/api/?name=${encodeURIComponent(data.name || "KH")}&background=E2E8F0&color=0F172A&bold=true`;

        toggleLoader('customerContextLoader', 'customerContextView', false);

        loadAIRecommendations();
        searchPromotions();

    } catch (error) {
        console.error(error);
        alert(error.message);
        document.getElementById('customerEmpty').style.display = 'block';
        toggleLoader('customerContextLoader', 'customerContextView', false);
        document.getElementById('customerContextView').style.display = 'none';
    }
}

async function loadAIRecommendations() {
    const container = document.getElementById('aiRecommendations');
    container.innerHTML = '<div class="skeleton-line w-75"></div><div class="skeleton-line w-50 mt-8"></div>';

    try {
        const res = await fetch(`/Staff/PromotionLookup/Recommend/${currentCustomerId}`);
        const data = await res.json();

        if (!data || data.length === 0) {
            container.innerHTML = '<span class="text-secondary text-sm">Chưa có gợi ý chuyên biệt.</span>';
            return;
        }

        container.innerHTML = data.map(rec => `
            <div class="mb-12 p-12 border-radius-12 bg-white soft-shadow" style="border-left: 4px solid var(--primary)">
                <div class="text-main" style="font-size: 13px; line-height: 1.5;">${rec.reason}</div>
                <button class="crm-btn crm-btn-secondary mt-8" style="padding: 6px 12px; font-size: 12px" onclick="loadPromotionDetail(${rec.maKM})">Phân tích ngay</button>
            </div>
        `).join('');
    } catch (e) {
        container.innerHTML = '';
    }
}

// ================= CỘT 2: KHO KHUYẾN MÃI =================
function debounceSearch() {
    clearTimeout(searchTimeout);
    searchTimeout = setTimeout(searchPromotions, 300); // Giảm time delay cho UX nhanh hơn
}

async function searchPromotions() {
    const keyword = document.getElementById('txtSearchPromo').value;
    const status = document.getElementById('ddlStatus').value;
    const date = document.getElementById('txtDate').value;

    const payload = {
        searchKeyword: keyword,
        selectedStatus: status,
        validAtDate: date ? date : null,
        targetMaKH: currentCustomerId ? parseInt(currentCustomerId) : null
    };

    toggleLoader('promoListLoader', 'promoListContainer', true);

    try {
        const res = await fetch('/Staff/PromotionLookup/SearchPromotions', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                ...getAntiForgeryHeader()
            },
            body: JSON.stringify(payload)
        });

        if (!res.ok) throw new Error("Không thể tải danh sách khuyến mãi.");

        currentPromotions = await res.json();
        renderPromotions();
    } catch (e) {
        document.getElementById('promoListContainer').innerHTML = `<p class="text-error text-center mt-24">${e.message}</p>`;
    } finally {
        toggleLoader('promoListLoader', 'promoListContainer', false);
    }
}

function renderPromotions() {
    const container = document.getElementById('promoListContainer');
    if (!currentPromotions || currentPromotions.length === 0) {
        container.innerHTML = '<div class="empty-state-subtle p-24"><div class="empty-icon-small"><i class="fa-regular fa-folder-open"></i></div><p class="text-secondary">Không tìm thấy ưu đãi phù hợp tiêu chí lọc.</p></div>';
        return;
    }

    container.innerHTML = currentPromotions.map(p => {
        const isActive = p.maKM === selectedPromoId;
        const statusColor = p.trangThai === "Đang áp dụng" ? "success" : "neutral";

        return `
            <div class="promo-card ${isActive ? 'active' : ''}" onclick="loadPromotionDetail(${p.maKM})">
                <div class="discount-huge tabular-nums">
                    Giảm ${p.discountValue}${p.discountUnit}
                </div>
                <h3 class="card-title mt-8">${p.title}</h3>
                <p class="card-desc text-secondary">${truncateStr(p.description, 80)}</p>
                <div class="card-meta-row">
                    <span class="text-xs text-secondary tabular-nums"><i class="fa-regular fa-calendar"></i> HSD: ${formatDate(p.ngayKetThuc)}</span>
                    <span class="badge badge-${statusColor}">${p.trangThai}</span>
                </div>
            </div>
        `;
    }).join('');
}

// ================= CỘT 3: CHI TIẾT LOGIC =================
async function loadPromotionDetail(maKM) {
    selectedPromoId = maKM;
    renderPromotions();

    document.getElementById('promoDetailEmpty').style.display = 'none';
    toggleLoader('promoDetailLoader', 'promoDetailView', true);

    try {
        const queryParams = currentCustomerId ? `?customerId=${currentCustomerId}` : '';
        const res = await fetch(`/Staff/PromotionLookup/Detail/${maKM}${queryParams}`);
        if (!res.ok) throw new Error("Lỗi tải chi tiết");

        const data = await res.json();

        document.getElementById('dtlName').innerText = data.tenKM;
        const statusBadge = document.getElementById('dtlStatus');
        statusBadge.innerText = data.status;
        statusBadge.className = `badge badge-${data.semanticStatusColor || 'primary'}`;
        document.getElementById('dtlCountdown').innerText = data.timeRemainingText;

        const rulesContainer = document.getElementById('dtlRulesContainer');
        if (data.visualRules && data.visualRules.length > 0) {
            rulesContainer.innerHTML = data.visualRules.map((rule, index) => {
                const cardClass = rule.isSatisfied ? 'rule-passed' : 'rule-failed';
                const statusHtml = rule.isSatisfied
                    ? `<span class="rule-status passed"><i class="fa-solid fa-circle-check"></i> Đạt</span>`
                    : `<span class="rule-status failed"><i class="fa-solid fa-circle-xmark"></i> Không đạt</span>`;

                return `
                    <div class="visual-rule-card ${cardClass}">
                        <div class="rule-header">
                            <span class="rule-title">Trường hợp ${index + 1}</span>
                            ${statusHtml}
                        </div>
                        <div class="rule-body">
                            <div class="condition-group">
                                ${rule.conditions.map(cond => `
                                    <div class="cond-chip">
                                        <i class="fa-solid fa-layer-group text-secondary"></i>
                                        <span>${cond.field}: <b class="tabular-nums">${cond.value}</b></span>
                                    </div>
                                `).join('')}
                            </div>
                            <div class="rule-action mt-8">
                                <i class="fa-solid fa-arrow-turn-down text-secondary" style="margin-right: 8px; transform: scaleY(-1)"></i>
                                <div class="action-chip tabular-nums">
                                    <i class="fa-solid fa-tags"></i> Giảm ${rule.action.value}${rule.action.unit}
                                </div>
                            </div>
                        </div>
                    </div>
                `;
            }).join('');
        } else {
            rulesContainer.innerHTML = '<p class="text-secondary text-sm">Áp dụng cho mọi chuyến bay trên hệ thống.</p>';
        }

        document.getElementById('txtTestFlight').value = '';
        document.getElementById('validationResult').innerHTML = '';

    } catch (e) {
        alert("Lỗi tải chi tiết khuyến mãi");
    } finally {
        toggleLoader('promoDetailLoader', 'promoDetailView', false);
    }
}

async function validatePromo() {
    if (!selectedPromoId) {
        alert("Vui lòng chọn khuyến mãi.");
        return;
    }
    const flightId = document.getElementById('txtTestFlight').value;
    if (!flightId) return;

    const payload = {
        maKM: selectedPromoId,
        maKHDangChon: currentCustomerId ? parseInt(currentCustomerId) : 0,
        maChuyenBayDangChon: parseInt(flightId),
        tongTienGioHang: 0
    };

    const resultDiv = document.getElementById('validationResult');
    resultDiv.innerHTML = '<span class="text-secondary text-sm"><i class="fa-solid fa-circle-notch fa-spin"></i> Đang phân tích rule...</span>';

    try {
        const res = await fetch('/Staff/PromotionLookup/Validate', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                ...getAntiForgeryHeader()
            },
            body: JSON.stringify(payload)
        });
        const data = await res.json();

        if (data.isApplyAllowed) {
            resultDiv.innerHTML = `<div class="p-12 border-radius-12" style="background:var(--success-bg); border:1px solid #BBF7D0; color:var(--success); font-weight: 500;"><i class="fa-solid fa-check-circle"></i> Mã hợp lệ cho chuyến bay này!</div>`;
        } else {
            let html = `<div class="p-12 border-radius-12" style="background:var(--error-bg); border:1px solid #FECACA; color:var(--error); font-weight: 500;"><i class="fa-solid fa-circle-xmark"></i> ${data.errorMessages.join('<br>')}</div>`;
            if (data.upsellSuggestions && data.upsellSuggestions.length > 0) {
                html += `<div class="mt-8 p-12 border-radius-12 text-sm" style="background:var(--warning-bg); color:var(--warning); border:1px solid #FDE68A"><i class="fa-solid fa-lightbulb"></i> ${data.upsellSuggestions.join('<br>')}</div>`;
            }
            resultDiv.innerHTML = html;
        }
    } catch (e) {
        resultDiv.innerHTML = `<span class="text-error"><i class="fa-solid fa-triangle-exclamation"></i> Lỗi kết nối Validation Engine</span>`;
    }
}

// ================= UTILITIES =================
function toggleLoader(loaderId, viewId, showLoader) {
    const loader = document.getElementById(loaderId);
    const view = document.getElementById(viewId);
    if (loader) loader.style.display = showLoader ? 'block' : 'none';
    if (view) view.style.display = showLoader ? 'none' : 'block';
}

function formatCurrency(amount) {
    return new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(amount);
}

function formatDate(dateString) {
    if (!dateString) return "N/A";
    const d = new Date(dateString);
    return d.toLocaleDateString('vi-VN', { day: '2-digit', month: '2-digit', year: 'numeric' });
}