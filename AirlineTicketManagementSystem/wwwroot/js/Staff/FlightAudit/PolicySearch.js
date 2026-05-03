document.addEventListener('DOMContentLoaded', async function () {
    lucide.createIcons();

    // GỌI API LẤY DANH SÁCH HÃNG BAY TỪ DATABASE ĐẦU TIÊN
    await loadAirlines();

    loadPolicies();

    const checkAll = document.getElementById('checkAll');
    if (checkAll) {
        checkAll.addEventListener('change', function (e) {
            document.querySelectorAll('.row-checkbox').forEach(cb => cb.checked = e.target.checked);
        });
    }
});

let debounceTimer;
let currentFilter = { pageIndex: 1, pageSize: 10 };

// ==========================================
// 0. FETCH DANH SÁCH HÃNG BAY (DYNAMIC DROPDOWN)
// ==========================================
async function loadAirlines() {
    try {
        const res = await fetch('/Staff/AirlinePolicy/GetAirlines');
        if (!res.ok) throw new Error("Lỗi tải danh sách hãng bay");
        const data = await res.json();

        const filterSelect = document.getElementById('filterAirline');
        const editSelect = document.getElementById('editAirline');

        let optionsHtml = '';
        data.forEach(item => {
            optionsHtml += `<option value="${item.id}">${item.name}</option>`;
        });

        // Bơm options vào cả 2 dropdown (Filter và Form Add/Edit)
        filterSelect.insertAdjacentHTML('beforeend', optionsHtml);
        editSelect.insertAdjacentHTML('beforeend', optionsHtml);
    } catch (e) {
        console.error("Không thể load danh sách hãng bay: ", e);
    }
}

// ==========================================
// 1. FILTER & DEBOUNCE LOGIC
// ==========================================
function debounceLoad() {
    clearTimeout(debounceTimer);
    debounceTimer = setTimeout(() => { currentFilter.pageIndex = 1; loadPolicies(); }, 400);
}

function resetAndLoad() { currentFilter.pageIndex = 1; loadPolicies(); }

function resetFilter() {
    document.getElementById('txtKeyword').value = '';
    document.getElementById('filterAirline').value = '';
    document.getElementById('filterCategory').value = '';
    document.getElementById('filterStatus').value = '';
    resetAndLoad();
}

// ==========================================
// 2. DATA GRID & PAGINATION LOGIC
// ==========================================
async function loadPolicies() {
    const listContainer = document.getElementById('policyList');
    listContainer.innerHTML = '<div style="padding: 40px; text-align: center; color: #94A3B8;"><i class="fas fa-spinner fa-spin fa-2x"></i></div>';

    const filters = {
        keyword: document.getElementById('txtKeyword').value,
        airlineId: document.getElementById('filterAirline').value,
        category: document.getElementById('filterCategory').value,
        status: document.getElementById('filterStatus').value,
        pageIndex: currentFilter.pageIndex,
        pageSize: currentFilter.pageSize
    };

    try {
        const queryParams = new URLSearchParams();
        Object.keys(filters).forEach(key => { if (filters[key]) queryParams.append(key, filters[key]); });

        const res = await fetch(`/Staff/AirlinePolicy/GetPolicies?${queryParams}`);
        if (!res.ok) throw new Error("Lỗi fetch");
        const result = await res.json();

        if (!result.data || result.data.length === 0) {
            listContainer.innerHTML = `<div style="padding: 40px; text-align: center; color: #64748B;">Không tìm thấy quy định phù hợp.</div>`;
            document.getElementById('pagination').style.display = 'none';
            return;
        }

        renderDataList(result.data);
        const totalPages = Math.ceil(result.total / currentFilter.pageSize);
        renderAdvancedPagination(result.page, totalPages);

    } catch (err) {
        listContainer.innerHTML = `<div style="padding: 20px; color: #DC2626; text-align: center;">Lỗi tải dữ liệu.</div>`;
    }
}

function renderDataList(data) {
    const mapStatusClass = { 0: 'status-draft', 1: 'status-active', 2: 'status-expired' };
    const mapStatusText = { 0: 'Nháp', 1: 'Đang áp dụng', 2: 'Hết hiệu lực' };

    document.getElementById('policyList').innerHTML = data.map(item => `
        <div class="data-row" id="row-${item.id}" onclick="viewDetailDrawer('${item.id}')">
            <div class="row-left">
                <input type="checkbox" class="row-checkbox custom-checkbox" value="${item.id}" onclick="event.stopPropagation()" />
                <div class="row-info">
                    <div class="row-title-bar">
                        <span class="code-badge">${item.code}</span>
                        <span class="title-text">${item.title}</span>
                    </div>
                    <div class="row-meta">
                        <span><i class="fas fa-plane"></i> ${item.airlineName}</span>
                        <span><i class="fas fa-tags"></i> ${item.categoryName}</span>
                        <span>Cập nhật: ${new Date(item.lastModifiedAt).toLocaleDateString('vi-VN')}</span>
                    </div>
                </div>
            </div>

            <div class="row-right">
                <div class="row-actions">
                    <button class="action-btn" title="Xem chi tiết" onclick="event.stopPropagation(); viewDetailDrawer('${item.id}')"><i data-lucide="eye" class="icon-sm"></i></button>
                    <button class="action-btn" title="Sửa" onclick="event.stopPropagation(); openEditForm('${item.id}')"><i data-lucide="edit-2" class="icon-sm"></i></button>
                </div>
                <span class="status-badge ${mapStatusClass[item.status]}">${mapStatusText[item.status]}</span>
            </div>
        </div>
    `).join('');
    lucide.createIcons();
}

function renderAdvancedPagination(current, total) {
    const container = document.getElementById('pagination');
    if (total <= 1) { container.style.display = 'none'; return; }

    container.style.display = 'flex';
    let pages = [];

    pages.push(`<button class="page-btn" ${current === 1 ? 'disabled' : ''} onclick="goToPage(${current - 1})"><i data-lucide="chevron-left" class="icon-sm"></i></button>`);
    for (let i = 1; i <= total; i++) {
        if (i === 1 || i === total || (i >= current - 1 && i <= current + 1)) {
            pages.push(`<button class="page-btn ${i === current ? 'active' : ''}" onclick="goToPage(${i})">${i}</button>`);
        } else if (i === current - 2 || i === current + 2) {
            pages.push(`<span class="pagination-dots">...</span>`);
        }
    }
    pages.push(`<button class="page-btn" ${current === total ? 'disabled' : ''} onclick="goToPage(${current + 1})"><i data-lucide="chevron-right" class="icon-sm"></i></button>`);

    container.innerHTML = pages.join('');
    lucide.createIcons();
}

window.goToPage = function (page) { currentFilter.pageIndex = page; loadPolicies(); }


// ==========================================
// 3. FORM DRAWER (CREATE & UPDATE)
// ==========================================
const formDrawer = document.getElementById('formDrawer');
const overlay = document.getElementById('drawerOverlay');

window.openFormDrawer = function () {
    closeDetailDrawer(); // Đóng drawer đọc nếu đang mở
    document.getElementById('formDrawerTitle').textContent = "Tạo quy định mới";
    document.getElementById('frmPolicy').reset();
    document.getElementById('editId').value = "";

    // Default values
    document.getElementById('editStatus').value = "0";
    document.getElementById('editValidFrom').value = new Date().toISOString().split('T')[0];

    overlay.classList.remove('hidden');
    formDrawer.classList.remove('translate-x-full');
}

window.openEditForm = async function (id) {
    closeDetailDrawer();
    document.getElementById('formDrawerTitle').textContent = "Cập nhật Quy định";

    try {
        const res = await fetch(`/Staff/AirlinePolicy/GetPolicyDetail/${id}`);
        const data = await res.json();

        document.getElementById('editId').value = data.id;
        document.getElementById('editCode').value = data.code;
        document.getElementById('editTitle').value = data.title;

        // MAP HÃNG BAY TỪ DATABASE LÊN FORM
        document.getElementById('editAirline').value = data.airlineId > 0 ? data.airlineId : "";

        document.getElementById('editCategory').value = data.category;
        document.getElementById('editStatus').value = data.status;
        document.getElementById('editDesc').value = data.description || "";

        if (data.validFrom) document.getElementById('editValidFrom').value = data.validFrom.split('T')[0];
        if (data.validTo) document.getElementById('editValidTo').value = data.validTo.split('T')[0];

        overlay.classList.remove('hidden');
        formDrawer.classList.remove('translate-x-full');
    } catch (err) {
        showToast("Lỗi khi tải dữ liệu form", "error");
    }
}

window.closeFormDrawer = function () {
    formDrawer.classList.add('translate-x-full');
    overlay.classList.add('hidden');
}

window.savePolicy = async function () {
    const form = document.getElementById('frmPolicy');
    if (!form.checkValidity()) { form.reportValidity(); return; }

    const btn = document.getElementById('btnSubmitPolicy');
    const btnText = document.getElementById('btnSubmitText');
    const idVal = document.getElementById('editId').value;

    const payload = {
        id: idVal ? idVal : null,
        code: document.getElementById('editCode').value.trim(),
        title: document.getElementById('editTitle').value.trim(),
        airlineId: document.getElementById('editAirline').value,
        category: parseInt(document.getElementById('editCategory').value),
        status: parseInt(document.getElementById('editStatus').value),
        validFrom: document.getElementById('editValidFrom').value || null,
        validTo: document.getElementById('editValidTo').value || null,
        description: document.getElementById('editDesc').value.trim(),
        ruleJson: "{}",
        changeReason: "Lưu từ Hệ thống"
    };

    btn.disabled = true;
    btnText.innerHTML = `Đang lưu...`;

    try {
        const res = await fetch(`/Staff/AirlinePolicy/SavePolicy`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(payload)
        });

        if (res.ok) {
            showToast("Lưu quy định thành công!", "success");
            closeFormDrawer();
            loadPolicies();
        } else {
            const errBody = await res.text();
            showToast("Lỗi từ máy chủ: " + errBody, "error");
        }
    } catch (e) {
        showToast("Mất kết nối", "error");
    } finally {
        btn.disabled = false;
        btnText.innerHTML = `Lưu quy định`;
    }
}

// ==========================================
// 4. DETAIL DRAWER (READ-ONLY)
// ==========================================
const detailDrawer = document.getElementById('detailDrawer');

window.viewDetailDrawer = async function (id) {
    document.querySelectorAll('.data-row').forEach(row => row.classList.remove('selected'));
    document.getElementById(`row-${id}`).classList.add('selected');

    closeFormDrawer(); // Đóng form nếu đang mở

    detailDrawer.classList.remove('hidden');
    detailDrawer.classList.remove('translate-x-full');

    const content = document.getElementById('detailContent');
    content.innerHTML = `<div style="padding:40px; text-align:center;"><i class="fas fa-spinner fa-spin fa-2x text-primary"></i></div>`;

    try {
        const res = await fetch(`/Staff/AirlinePolicy/GetPolicyDetail/${id}`);
        const data = await res.json();

        content.innerHTML = `
            <div style="padding: 24px; border-bottom: 1px solid #E2E8F0; display:flex; justify-content:space-between; align-items:center;">
                <h3 style="margin:0; font-size: 16px; font-weight: 700;">Chi tiết Quy định</h3>
                <button onclick="closeDetailDrawer()" style="background:none; border:none; cursor:pointer;"><i data-lucide="x" class="icon-sm"></i></button>
            </div>
            <div style="padding: 24px;">
                <span style="font-family:monospace; background:#E2E8F0; padding:4px 8px; border-radius:4px; font-size:12px;">${data.code}</span>
                <h4 style="font-size: 18px; font-weight: bold; margin: 12px 0;">${data.title}</h4>
                <p style="color: #64748B; font-size: 14px; line-height: 1.5; background: #F8FAFC; padding: 12px; border-radius: 8px;">${data.description || 'Không có mô tả.'}</p>
                
                <div style="margin-top: 32px;">
                    <h5 style="font-size: 12px; text-transform: uppercase; color: #94A3B8; font-weight: bold; margin-bottom: 16px;">Lịch sử thay đổi</h5>
                    ${data.auditLogs.map(log => `
                        <div style="margin-bottom: 16px; padding-left: 12px; border-left: 2px solid #2563EB;">
                            <div style="font-size: 13px; font-weight: 600;">${log.reason}</div>
                            <div style="font-size: 11px; color: #64748B; margin-top: 4px;">${new Date(log.changedAt).toLocaleString('vi-VN')} bởi ${log.changedBy}</div>
                        </div>
                    `).join('')}
                </div>
            </div>
            <div style="padding: 16px 24px; border-top: 1px solid #E2E8F0; text-align:right;">
                <button class="btn btn-primary" onclick="openEditForm('${id}')">Chỉnh sửa</button>
            </div>
        `;
        lucide.createIcons();
    } catch (e) {
        content.innerHTML = `<div style="padding: 24px; color: red;">Lỗi tải dữ liệu.</div>`;
    }
}

window.closeDetailDrawer = function () {
    detailDrawer.classList.add('translate-x-full');
    document.querySelectorAll('.data-row').forEach(row => row.classList.remove('selected'));
}

window.closeAllDrawers = function () {
    closeFormDrawer();
    closeDetailDrawer();
}

function showToast(msg, type) {
    const container = document.getElementById('toast-container');
    const t = document.createElement('div');
    t.className = `toast ${type === 'success' ? 'toast-success' : 'toast-error'}`;
    t.innerHTML = `<i data-lucide="${type === 'success' ? 'check-circle' : 'alert-triangle'}" class="icon-sm"></i> ${msg}`;
    container.appendChild(t);
    lucide.createIcons();
    setTimeout(() => { t.style.opacity = 0; setTimeout(() => t.remove(), 300); }, 3000);
}