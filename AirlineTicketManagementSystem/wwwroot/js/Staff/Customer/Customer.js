document.addEventListener("DOMContentLoaded", () => {
    const API_BASE = "/Staff/Customer";
    let state = {
        filter: { searchTerm: "", tiers: [], statuses: [], sortBy: "highest_spend", page: 1, pageSize: 8 },
        isLoading: false, currentCustomerProfile: null
    };

    const grid = document.getElementById("customerGrid");
    const emptyState = document.getElementById("emptyState");
    const paginationContainer = document.getElementById("pagination");
    const drawer = document.getElementById("profileDrawer");
    const overlay = document.getElementById("drawerOverlay");
    const editModal = document.getElementById("editModal");
    const btnSaveEdit = document.getElementById("btnSaveEdit");

    // UTILITIES
    const renderIcons = () => { if (typeof lucide !== 'undefined') lucide.createIcons(); };
    const formatCurrency = (amount) => new Intl.NumberFormat('vi-VN').format(amount).replace(/\./g, '.') + '&nbsp;đ';
    const formatDate = (dateStr) => dateStr ? new Date(dateStr).toLocaleDateString('vi-VN') : "Chưa cập nhật";
    const formatDateTime = (dateStr) => {
        if (!dateStr) return "Chưa cập nhật";
        const d = new Date(dateStr);
        return d.toLocaleDateString('vi-VN') + " " + d.toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit' });
    };
    const formatInputDate = (dateStr) => dateStr ? dateStr.split('T')[0] : "";
    const getTierStyle = (tier) => {
        const styles = { 'Kim Cương': 'background: var(--tier-kimcuong-bg); color: var(--tier-kimcuong);', 'Vàng': 'background: var(--tier-vang-bg); color: var(--tier-vang);', 'Bạch Kim': 'background: var(--tier-bachkim-bg); color: var(--tier-bachkim);', 'Bạc': 'background: var(--tier-bac-bg); color: var(--tier-bac);', 'Thành viên': 'background: var(--bg-main); color: var(--text-muted);' };
        return styles[tier] || styles['Thành viên'];
    };
    const getStatusStyle = (status) => status === 'Hoạt động' ? 'background: var(--success-bg); color: var(--success);' : 'background: #FFE4E6; color: var(--danger);';
    const getAvatarUrl = (url, name) => (!url || ['default.png', 'staff-avatar.jpg', 'avatar.jpg'].some(invalid => url.includes(invalid))) ? `https://ui-avatars.com/api/?name=${encodeURIComponent(name || 'KH')}&background=0F172A&color=FFFFFF&bold=true` : url;

    function showToast(message, type = 'success') {
        const container = document.getElementById('toast-container');
        if (!container) return;
        const toast = document.createElement('div');
        toast.className = `toast ${type}`;
        toast.innerHTML = `<span>${type === 'success' ? '✅' : '❌'}</span> <span>${message}</span>`;
        container.appendChild(toast);
        setTimeout(() => { toast.style.animation = 'fadeOut 0.3s forwards'; setTimeout(() => toast.remove(), 300); }, 3000);
    }

    // INIT & EVENTS
    init();
    function init() {
        renderIcons();
        bindEvents();
        fetchCustomers();
    }

    function bindEvents() {
        let timeout = null;
        const searchInput = document.getElementById("searchInput");
        if (searchInput) {
            searchInput.addEventListener("input", (e) => {
                clearTimeout(timeout);
                timeout = setTimeout(() => { state.filter.searchTerm = e.target.value; state.filter.page = 1; fetchCustomers(); }, 500);
            });
        }

        const safeListen = (id, event, cb) => { const el = document.getElementById(id); if (el) el.addEventListener(event, cb); };

        safeListen("filterTier", "change", (e) => { state.filter.tiers = e.target.value ? [e.target.value] : []; state.filter.page = 1; fetchCustomers(); });
        safeListen("filterStatus", "change", (e) => { state.filter.statuses = e.target.value ? [e.target.value] : []; state.filter.page = 1; fetchCustomers(); });
        safeListen("sortSelect", "change", (e) => { state.filter.sortBy = e.target.value; state.filter.page = 1; fetchCustomers(); });

        const clearFilterAction = () => {
            if (document.getElementById("searchInput")) document.getElementById("searchInput").value = "";
            if (document.getElementById("filterTier")) document.getElementById("filterTier").value = "";
            if (document.getElementById("filterStatus")) document.getElementById("filterStatus").value = "";
            if (document.getElementById("sortSelect")) document.getElementById("sortSelect").value = "highest_spend";
            state.filter = { searchTerm: "", tiers: [], statuses: [], sortBy: "highest_spend", page: 1, pageSize: 8 };
            fetchCustomers();
        };

        safeListen("btnClearFilter", "click", clearFilterAction);
        safeListen("btnResetEmpty", "click", clearFilterAction);
        safeListen("closeDrawer", "click", () => { overlay.classList.remove('active'); drawer.classList.remove('open'); document.body.style.overflow = ''; });
        if (overlay) overlay.addEventListener("click", () => document.getElementById("closeDrawer")?.click());

        document.querySelectorAll('.tab-btn').forEach(btn => {
            btn.addEventListener('click', (e) => {
                document.querySelectorAll('.tab-btn, .tab-pane').forEach(el => el.classList.remove('active'));
                e.target.classList.add('active');
                document.getElementById(`tab-${e.target.dataset.tab}`).classList.add('active');
            });
        });

        // Event Mở Modal Thêm Mới
        safeListen("btnOpenAdd", "click", openAddModal);
        // Event Mở Modal Sửa
        safeListen("btnOpenEdit", "click", openEditModal);

        safeListen("closeModal", "click", () => editModal.classList.add('hidden'));
        safeListen("btnCancelEdit", "click", () => editModal.classList.add('hidden'));
        safeListen("btnSaveEdit", "click", submitCustomerForm);
    }

    function renderSkeleton() {
        const skeletons = Array(8).fill(`
            <div class="skeleton-card">
                <div class="skeleton-line" style="width: 40%; height: 28px;"></div>
                <div class="skeleton-line" style="width: 30%; margin-top: -8px;"></div>
                <div style="display: flex; gap: 12px; margin-top: 16px;">
                    <div class="skeleton-line" style="width: 48px; height: 48px; border-radius: 50%;"></div>
                    <div style="flex:1;">
                        <div class="skeleton-line" style="width: 60%; margin-bottom: 8px;"></div>
                        <div class="skeleton-line" style="width: 40%;"></div>
                    </div>
                </div>
                <div class="skeleton-line" style="margin-top: auto; height: 16px;"></div>
            </div>`).join('');
        grid.innerHTML = skeletons;
    }

    async function fetchCustomers() {
        emptyState.classList.add("hidden");
        renderSkeleton();
        state.isLoading = true;

        try {
            const response = await fetch(`${API_BASE}/GetProfile`, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(state.filter)
            });
            if (!response.ok) throw new Error(`HTTP error! status: ${response.status}`);
            const data = await response.json();
            const items = data.items || data.Items || [];

            renderGrid(items);
            renderAdvancedPagination(data.currentPage || 1, data.totalPages || 0);
        } catch (error) {
            grid.innerHTML = "";
            emptyState.classList.remove("hidden");
        } finally {
            state.isLoading = false;
        }
    }

    // ------------------------------------------
    // RENDER LƯỚI & PHÂN TRANG NÂNG CAO
    // ------------------------------------------
    function renderGrid(items) {
        if (!items || items.length === 0) { grid.innerHTML = ""; emptyState.classList.remove("hidden"); return; }
        grid.innerHTML = items.map(item => `
            <div class="crm-card" onclick="openCustomerProfile('${item.id}')">
                <div class="quick-actions">
                    <button class="quick-btn" title="Xem" onclick="event.stopPropagation(); openCustomerProfile('${item.id}')"><i data-lucide="eye" class="icon-sm"></i></button>
                    <button class="quick-btn" title="Sửa" onclick="event.stopPropagation(); openEditCustomerQuick('${item.id}')"><i data-lucide="edit-2" class="icon-sm"></i></button>
                    ${item.phone ? `<button class="quick-btn" title="Gọi" onclick="event.stopPropagation(); window.location.href='tel:${item.phone}'"><i data-lucide="phone" class="icon-sm"></i></button>` : ''}
                </div>
                <div class="card-hero-metric">
                    <span class="value" title="${formatCurrency(item.totalSpend).replace(/&nbsp;/g, ' ')}">${formatCurrency(item.totalSpend)}</span>
                    <span class="label">Tổng chi tiêu</span>
                </div>
                <div class="card-user-info-wrapper">
                    <img src="${getAvatarUrl(item.avatarUrl, item.fullName)}" onerror="this.onerror=null; this.src='https://ui-avatars.com/api/?name=${encodeURIComponent(item.fullName || 'KH')}&background=0F172A&color=FFFFFF&bold=true';" class="card-avatar" alt="avatar"/>
                    <div class="card-user-info">
                        <h4 title="${item.fullName}">${item.fullName}</h4>
                        <div class="badges">
                            <span class="badge" style="${getTierStyle(item.tier)}">${item.tier}</span>
                            <span class="badge" style="${getStatusStyle(item.status)}">${item.status}</span>
                        </div>
                    </div>
                </div>
                <div class="card-footer">
                    <span class="meta-contact"><i data-lucide="phone" class="icon-sm"></i> ${item.phone || 'Chưa cập nhật'}</span>
                    <button class="btn-card-cta" onclick="event.stopPropagation(); openCustomerProfile('${item.id}')">
                        Chi tiết <i data-lucide="arrow-right" class="icon-sm"></i>
                    </button>
                </div>
            </div>`).join('');
        renderIcons();
    }

    function renderAdvancedPagination(current, total) {
        if (total <= 1) { paginationContainer.innerHTML = ""; paginationContainer.classList.add("hidden"); return; }
        paginationContainer.classList.remove("hidden");

        let pages = [];
        const range = 2;

        // Nút Prev
        pages.push(`<button class="page-btn" ${current === 1 ? 'disabled' : ''} onclick="changePage(${current - 1})"><i data-lucide="chevron-left"></i></button>`);

        for (let i = 1; i <= total; i++) {
            if (i === 1 || i === total || (i >= current - range && i <= current + range)) {
                pages.push(`<button class="page-btn ${i === current ? 'active' : ''}" onclick="changePage(${i})">${i}</button>`);
            } else if (i === current - range - 1 || i === current + range + 1) {
                pages.push(`<span class="pagination-dots">...</span>`);
            }
        }

        // Nút Next
        pages.push(`<button class="page-btn" ${current === total ? 'disabled' : ''} onclick="changePage(${current + 1})"><i data-lucide="chevron-right"></i></button>`);

        paginationContainer.innerHTML = pages.join('');
        renderIcons();
    }

    window.changePage = function (page) { state.filter.page = page; fetchCustomers(); }

    // ------------------------------------------
    // CHI TIẾT & CHỈNH SỬA
    // ------------------------------------------
    window.openCustomerProfile = async function (id) {
        overlay.classList.add('active'); drawer.classList.add('open'); document.body.style.overflow = 'hidden';
        document.querySelector('.drawer-content').style.opacity = '0.4';
        try {
            const response = await fetch(`${API_BASE}/GetProfile/${id}`, { cache: 'no-store' });
            if (!response.ok) throw new Error();
            const data = await response.json();
            state.currentCustomerProfile = data;
            populateDrawer(data);
        } catch { showToast("Lỗi tải chi tiết hồ sơ", "error"); }
        finally { document.querySelector('.drawer-content').style.opacity = '1'; }
    };

    function populateDrawer(data) {
        document.getElementById("drawerAvatar").src = getAvatarUrl(data.avatarUrl, data.fullName);
        document.getElementById("drawerName").textContent = data.fullName;
        document.getElementById("drawerTier").textContent = data.tier;
        document.getElementById("drawerTier").style = getTierStyle(data.tier);
        document.getElementById("drawerStatus").textContent = data.status;
        document.getElementById("drawerStatus").style = getStatusStyle(data.status);
        document.getElementById("dt-spend").innerHTML = formatCurrency(data.totalSpend);
        document.getElementById("dt-points").textContent = new Intl.NumberFormat('vi-VN').format(data.accumulatedPoints || 0);
        document.getElementById("dt-email").textContent = data.email || 'Chưa cập nhật';
        document.getElementById("dt-phone").textContent = data.phone || 'Chưa cập nhật';
        document.getElementById("dt-address").textContent = data.address || 'Chưa cập nhật';
        document.getElementById("dt-dob").textContent = formatDate(data.dateOfBirth);
        document.getElementById("dt-nationality").textContent = data.nationality || 'Chưa cập nhật';
        document.getElementById("dt-identity").textContent = `${data.identityNumber || 'N/A'} (CCCD) / ${data.passportNumber || 'N/A'} (Passport)`;
        renderIcons();
    }

    // Modal Mở để THÊM
    function openAddModal() {
        document.getElementById("modalTitle").textContent = "Thêm khách hàng mới";
        document.getElementById("editForm").reset(); // Xóa sạch form
        document.getElementById("edit-id").value = "0"; // Gán ID = 0 để hệ thống biết là Add
        editModal.classList.remove('hidden');
    }

    // Modal Mở để SỬA
    function openEditModal() {
        const data = state.currentCustomerProfile;
        if (!data) return;

        document.getElementById("modalTitle").textContent = "Cập nhật hồ sơ khách hàng";
        let parts = data.fullName.split(' ');

        document.getElementById("edit-id").value = data.id;
        document.getElementById("edit-ho").value = parts[0];
        document.getElementById("edit-ten").value = parts.length > 1 ? parts.slice(1).join(' ') : '';
        document.getElementById("edit-gioitinh").value = data.gender || "Khác";
        document.getElementById("edit-ngaysinh").value = formatInputDate(data.dateOfBirth);
        document.getElementById("edit-quoctich").value = data.nationality || "";
        document.getElementById("edit-phone").value = data.phone || "";
        document.getElementById("edit-email").value = data.email || "";
        document.getElementById("edit-address").value = data.address || "";
        document.getElementById("edit-cccd").value = data.identityNumber || "";
        document.getElementById("edit-passport").value = data.passportNumber || "";
        document.getElementById("edit-ngayhethan").value = "";

        editModal.classList.remove('hidden');
    }

    window.openEditCustomerQuick = function (id) {
        window.openCustomerProfile(id).then(() => { setTimeout(openEditModal, 300); });
    }

    // XỬ LÝ LƯU (DÙNG CHUNG ADD VÀ EDIT)
    async function submitCustomerForm() {
        const idValue = parseInt(document.getElementById("edit-id").value);
        const isNew = idValue === 0;

        const formData = {
            ho: document.getElementById("edit-ho").value.trim(),
            ten: document.getElementById("edit-ten").value.trim(),
            gioiTinh: document.getElementById("edit-gioitinh").value,
            ngaySinh: document.getElementById("edit-ngaysinh").value || null,
            quocTich: document.getElementById("edit-quoctich").value.trim(),
            email: document.getElementById("edit-email").value.trim(),
            phone: document.getElementById("edit-phone").value.trim(),
            address: document.getElementById("edit-address").value.trim(),
            identityNumber: document.getElementById("edit-cccd").value.trim(),
            passportNumber: document.getElementById("edit-passport").value.trim(),
            ngayHetHanGiayTo: document.getElementById("edit-ngayhethan").value || null
        };

        if (!formData.ho || !formData.ten || !formData.phone) {
            showToast("Vui lòng nhập đầy đủ Họ, Tên và Số điện thoại", "error");
            return;
        }

        // Nếu là Edit thì thêm ID vào payload
        if (!isNew) {
            formData.id = idValue;
        }

        btnSaveEdit.disabled = true;
        btnSaveEdit.textContent = "Đang lưu...";

        const apiEndpoint = isNew ? `${API_BASE}/CreateCustomer` : `${API_BASE}/UpdateProfile`;

        try {
            const response = await fetch(apiEndpoint, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(formData)
            });

            const result = await response.json();

            if (response.ok) {
                showToast(result.message || (isNew ? "Thêm mới thành công!" : "Cập nhật thành công!"), "success");
                editModal.classList.add('hidden');

                await fetchCustomers(); // Refresh Grid

                // Nếu đang SỬA và Drawer đang mở, thì cập nhật lại Drawer
                if (!isNew && drawer.classList.contains('open')) {
                    await window.openCustomerProfile(formData.id);
                }
            } else {
                showToast(result.message || "Đã xảy ra lỗi từ máy chủ.", "error");
            }
        } catch (error) {
            console.error("Submit Error:", error);
            showToast("Mất kết nối hoặc máy chủ gặp sự cố.", "error");
        } finally {
            btnSaveEdit.disabled = false;
            btnSaveEdit.textContent = "Lưu thay đổi";
        }
    }
});