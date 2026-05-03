// State
let currentTablePage = 1;
let growthChartInstance = null;

// Khởi tạo
document.addEventListener("DOMContentLoaded", () => {
    // Set mặc định 30 ngày cho filter
    const today = new Date();
    const thirtyAgo = new Date(); thirtyAgo.setDate(today.getDate() - 30);
    document.getElementById('filter-end').value = today.toISOString().split('T')[0];
    document.getElementById('filter-start').value = thirtyAgo.toISOString().split('T')[0];

    loadDashboardOverview();
    loadTiersOverview();
    loadCustomerTable(1);

    // Đóng Dropdown khi click ra ngoài
    document.addEventListener('click', (e) => {
        if (!e.target.matches('.tier-menu-btn') && !e.target.closest('.ec-dropdown-menu')) {
            document.querySelectorAll('.ec-dropdown-menu').forEach(menu => menu.classList.remove('show'));
        }
    });
});

const Toast = Swal.mixin({ toast: true, position: 'top-end', showConfirmButton: false, timer: 3000 });

// ==========================================
// 1. DATA OVERVIEW
// ==========================================
async function loadDashboardOverview() {
    const payload = {
        StartDate: document.getElementById('filter-start').value,
        EndDate: document.getElementById('filter-end').value
    };

    try {
        const res = await fetch('/Enterprise/CustomerDashboard/GetDashboardOverview', {
            method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(payload)
        });
        const data = await res.json();

        // Xử lý an toàn camelCase từ C# JSON
        const kpisData = data.kpis || data.KPIs || data.kPIs || {};
        const healthData = data.health || data.Health || {};
        const pipeData = data.pipeline || data.Pipeline || {};

        if (Object.keys(kpisData).length > 0) renderKPIs(kpisData);
        if (Object.keys(healthData).length > 0) renderChart(healthData);
        if (Object.keys(pipeData).length > 0) renderPipeline(pipeData);

    } catch (error) {
        console.error("Fetch Error:", error);
        Toast.fire({ icon: 'error', title: 'Lỗi tải dữ liệu. Xem Console.' });
    }
}

function renderKPIs(kpis) {
    const container = document.getElementById('kpi-container');
    container.innerHTML = '';
    const iconMap = { TotalCustomers: 'fa-users', ActiveCustomers: 'fa-user-check', NetRevenue: 'fa-wallet', ARPU: 'fa-chart-line', ChurnRate: 'fa-user-minus' };

    Object.keys(kpis).forEach(key => {
        const kpi = kpis[key];
        const alertClass = kpi.isAlert ? 'alert' : '';
        const trendHTML = kpi.isTrendUp
            ? `<span class="ec-badge-trend ec-trend-up"><i class="fas fa-arrow-up"></i> ${kpi.trendPercentage}%</span>`
            : `<span class="ec-badge-trend ec-trend-down"><i class="fas fa-arrow-down"></i> ${kpi.trendPercentage}%</span>`;

        container.innerHTML += `
            <div class="ec-kpi-box ${alertClass}">
                <div class="ec-kpi-title">${kpi.title}</div>
                <div class="ec-kpi-val">${kpi.value}</div>
                <div>${trendHTML} <span style="font-size: 11px; color: #888">so với kỳ trước</span></div>
                <i class="fas ${iconMap[key] || 'fa-chart-bar'} ec-kpi-icon"></i>
            </div>
        `;
    });
}

function renderChart(health) {
    const ctx = document.getElementById('growthChart').getContext('2d');
    if (growthChartInstance) growthChartInstance.destroy();

    growthChartInstance = new Chart(ctx, {
        type: 'line',
        data: {
            labels: health.chartLabels,
            datasets: [
                { label: 'Khách hàng mới', data: health.newCustomersData, borderColor: '#4e73df', tension: 0.4 },
                { label: 'Khách hàng duy trì', data: health.retainedCustomersData, borderColor: '#1cc88a', tension: 0.4 }
            ]
        },
        options: { responsive: true, maintainAspectRatio: false }
    });
}

function renderPipeline(pipe) {
    document.getElementById('pipeline-container').innerHTML = `
        <h4 style="margin-bottom: 20px;"><i class="fas fa-funnel-dollar"></i> Phễu Chuyển đổi</h4>
        <div class="ec-funnel-item"><span>Tiềm năng (Leads)</span> <b>${pipe.leads}</b></div>
        <div class="ec-funnel-item"><span>Đạt chuẩn (Qualified)</span> <b>${pipe.qualified}</b></div>
        <div class="ec-funnel-item"><span>Đang giữ chỗ</span> <b>${pipe.proposals}</b></div>
        <div class="ec-funnel-item" style="border-left-color:#1cc88a;"><span>Đã xuất vé</span> <b style="color:#1cc88a; font-size:1.2rem">${pipe.converted}</b></div>
        <div style="margin-top:20px; border-top:1px solid rgba(255,255,255,0.2); padding-top:15px; display:flex; justify-content:space-between">
            <div><div style="font-size:12px">Khách cần gọi</div><b>${pipe.tasksToCall}</b></div>
            <div style="text-align:right"><div style="font-size:12px">Cần chăm sóc</div><b>${pipe.tasksToCare}</b></div>
        </div>
    `;
}

// ==========================================
// 2. TIER (HẠNG KHÁCH HÀNG)
// ==========================================
function toggleMenu(id) {
    document.querySelectorAll('.ec-dropdown-menu').forEach(m => m.classList.remove('show'));
    document.getElementById('menu-' + id).classList.add('show');
}

async function loadTiersOverview() {
    const res = await fetch('/Enterprise/CustomerDashboard/GetTiersOverview');
    const data = await res.json();
    const container = document.getElementById('tier-container');
    container.innerHTML = '';

    const tiers = data.tierCards || data.TierCards;
    tiers.forEach(tier => {
        container.innerHTML += `
            <div class="ec-card ec-tier-card" style="border-color: ${tier.colorCode}">
                <div class="ec-card-body">
                    <div class="ec-flex-between" style="margin-bottom: 15px">
                        <h4 style="color: ${tier.colorCode}">${tier.tenHang}</h4>
                        <div>
                            <i class="fas fa-ellipsis-v tier-menu-btn" onclick="toggleMenu(${tier.maHangKH})" style="padding:5px; cursor:pointer"></i>
                            <div class="ec-dropdown-menu" id="menu-${tier.maHangKH}">
                                <a class="ec-dropdown-item" onclick="editTier(${tier.maHangKH}, '${tier.tenHang}', ${tier.mucDiem})"><i class="fas fa-pen"></i> Sửa thông tin</a>
                                <a class="ec-dropdown-item" style="color:red" onclick="deleteTier(${tier.maHangKH})"><i class="fas fa-trash"></i> Xóa / Vô hiệu</a>
                            </div>
                        </div>
                    </div>
                    <div style="font-size:1.8rem; font-weight:700">${tier.customerCount} <span style="font-size:14px; color:#888; font-weight:normal">khách</span></div>
                    <div style="background:#eaecf4; height:6px; border-radius:3px; margin: 10px 0;">
                        <div style="width:${tier.percentageOfTotal}%; background:${tier.colorCode}; height:100%; border-radius:3px"></div>
                    </div>
                    <div class="ec-flex-between ec-text-muted" style="font-size:12px">
                        <span>Chiếm ${tier.percentageOfTotal}%</span>
                        <span>Trung bình (CLV): ${tier.avgCLV.toLocaleString()} đ</span>
                    </div>
                </div>
            </div>
        `;
    });
}

function openTierModal() {
    document.getElementById('tierForm').reset();
    document.getElementById('tier-id').value = '';
    document.getElementById('tierModalTitle').innerText = 'Thiết lập Hạng mới';
    document.getElementById('tierModalOverlay').classList.add('show');
}

function closeTierModal() { document.getElementById('tierModalOverlay').classList.remove('show'); }

function editTier(id, name, points) {
    document.getElementById('tier-id').value = id;
    document.getElementById('tier-name').value = name;
    document.getElementById('tier-points').value = points;
    document.getElementById('tierModalTitle').innerText = 'Cập nhật hạng';
    document.getElementById('tierModalOverlay').classList.add('show');
}

async function saveTier() {
    const id = document.getElementById('tier-id').value;
    const isUpdate = id !== '';
    const payload = { TenHang: document.getElementById('tier-name').value, MucDiem: parseInt(document.getElementById('tier-points').value), TrangThai: document.getElementById('tier-status').value };
    if (isUpdate) payload.MaHangKH = parseInt(id);

    try {
        const url = isUpdate ? '/Enterprise/CustomerDashboard/UpdateTier' : '/Enterprise/CustomerDashboard/CreateTier';
        const res = await fetch(url, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(payload) });
        if (res.ok) { closeTierModal(); Toast.fire({ icon: 'success', title: 'Lưu thành công' }); loadTiersOverview(); }
    } catch (e) { Toast.fire({ icon: 'error', title: 'Lỗi máy chủ' }); }
}

async function deleteTier(id) {
    if (confirm('Bạn có chắc chắn muốn xóa hoặc ngừng hoạt động hạng này không?')) {
        const res = await fetch(`/Enterprise/CustomerDashboard/DeleteTier/${id}`, { method: 'POST' });
        if (res.ok) { Toast.fire({ icon: 'success', title: 'Thao tác thành công' }); loadTiersOverview(); }
    }
}

// ==========================================
// 3. TABLE & OFFCANVAS
// ==========================================
// ==========================================
// 3. TABLE & OFFCANVAS
// ==========================================
async function loadCustomerTable(page) {
    currentTablePage = page;
    const search = document.getElementById('search-customer').value;

    // Gọi API lấy dữ liệu
    const res = await fetch(`/Enterprise/CustomerDashboard/GetOperationalList?page=${page}&pageSize=10&search=${search}`);
    const resData = await res.json();

    // Tương thích với Json C# (Có thể trả về data/Data, total/Total)
    const dataList = resData.data || resData.Data || [];
    const totalItems = resData.total || resData.Total || 0;
    const pageSize = 10;
    const totalPages = Math.ceil(totalItems / pageSize) || 1;

    const tbody = document.getElementById('customer-table-body');
    tbody.innerHTML = '';

    // Nếu không có dữ liệu
    if (dataList.length === 0) {
        tbody.innerHTML = '<tr><td colspan="7" style="text-align:center; color:#888; padding: 30px;">Không tìm thấy dữ liệu phù hợp.</td></tr>';
        document.getElementById('pagination-info').innerText = `Không có dữ liệu`;
        document.getElementById('table-pagination').innerHTML = '';
        return;
    }

    // Render Table Body
    dataList.forEach(row => {
        const name = row.customerInfo.split('|')[0];
        const email = row.customerInfo.split('|')[1] || '';
        const riskColor = row.riskLevel === 'High' ? 'var(--danger)' : 'var(--success)';
        const riskText = row.riskLevel === 'High' ? 'Rủi ro cao' : 'Ổn định';

        tbody.innerHTML += `
            <tr>
                <td>
                    <div class="ec-customer-info">
                        <img src="https://ui-avatars.com/api/?name=${name}&background=random" class="ec-avatar">
                        <div>
                            <div style="font-weight:700; color:var(--dark); cursor:pointer" onclick="openCustomer360(${row.maKH})">${name}</div>
                            <div style="font-size:12px; color:#888">${email}</div>
                        </div>
                    </div>
                </td>
                <td><span class="ec-badge" style="background:#eaecf4; color:#5a5c69">${row.tier}</span></td>
                <td style="font-weight:700; color: var(--dark)">${row.clv.toLocaleString()} đ</td>
                <td style="color: var(--text-muted); font-size: 0.9rem">${row.lastActivity ? new Date(row.lastActivity).toLocaleDateString('vi-VN') : 'Chưa giao dịch'}</td>
                <td>
                    <div style="display:flex; align-items:center; gap:10px">
                        <div style="flex:1; background:#eaecf4; height:6px; border-radius:3px">
                            <div style="width:${row.engagementScore}%; background:var(--primary); height:100%; border-radius:3px"></div>
                        </div>
                        <span style="font-size:12px; font-weight: 600">${row.engagementScore}%</span>
                    </div>
                </td>
                <td><span class="ec-badge" style="background:rgba(0,0,0,0.05); color:${riskColor}">${riskText}</span></td>
                <td style="text-align:right">
                    <button class="ec-btn ec-btn-icon" onclick="openCustomer360(${row.maKH})"><i class="fas fa-chevron-right"></i></button>
                </td>
            </tr>
        `;
    });

    // =====================================
    // RENDER THÔNG TIN PHÂN TRANG (UI MỚI)
    // =====================================
    const startItem = (page - 1) * pageSize + 1;
    const endItem = Math.min(page * pageSize, totalItems);

    // Cập nhật text "Hiển thị 1 - 10 trong tổng số 50"
    document.getElementById('pagination-info').className = 'ec-pagination-info';
    document.getElementById('pagination-info').innerHTML = `Hiển thị <b>${startItem} - ${endItem}</b> trong tổng số <b>${totalItems}</b> khách hàng`;

    // Render các nút bấm
    let paginationHTML = '';

    // Nút "Trang trước" (Disabled nếu đang ở trang 1)
    paginationHTML += `<button class="ec-page-btn" ${page === 1 ? 'disabled' : ''} onclick="loadCustomerTable(${page - 1})"><i class="fas fa-chevron-left"></i></button>`;

    // Render các số trang (Hiển thị tối đa 5 trang xung quanh trang hiện tại)
    let startPage = Math.max(1, page - 2);
    let endPage = Math.min(totalPages, page + 2);

    for (let i = startPage; i <= endPage; i++) {
        const activeClass = i === page ? 'active' : '';
        paginationHTML += `<button class="ec-page-btn ${activeClass}" onclick="loadCustomerTable(${i})">${i}</button>`;
    }

    // Nút "Trang sau" (Disabled nếu đang ở trang cuối cùng)
    paginationHTML += `<button class="ec-page-btn" ${page >= totalPages ? 'disabled' : ''} onclick="loadCustomerTable(${page + 1})"><i class="fas fa-chevron-right"></i></button>`;

    document.getElementById('table-pagination').innerHTML = paginationHTML;
}

// Custom Offcanvas
function openCustomer360(id) {
    document.getElementById('panelOverlay').classList.add('show');
    document.getElementById('customer360Panel').classList.add('open');
    fetchCustomerDetail(id);
}
function closeCustomer360() {
    document.getElementById('panelOverlay').classList.remove('show');
    document.getElementById('customer360Panel').classList.remove('open');
}

async function fetchCustomerDetail(id) {
    document.getElementById('c360-body').innerHTML = '<div style="text-align:center; padding: 50px">Đang tải dữ liệu...</div>';
    try {
        const res = await fetch(`/Enterprise/CustomerDashboard/GetCustomer360/${id}`);
        const data = await res.json();
        document.getElementById('c360-name').innerText = "Chi tiết: " + data.fullName;

        let tlHtml = data.timeline.map(t => `<div class="ec-timeline-item"><div style="font-size:11px;color:#888">${new Date(t.time).toLocaleString('vi-VN')}</div><div style="font-weight:700">${t.actionType === 'Booking' ? 'Đặt vé' : t.actionType}</div><div style="font-size:13px">${t.description}</div></div>`).join('');
        if (tlHtml === '') tlHtml = '<div style="font-size:13px; color:#888;">Chưa có lịch sử giao dịch.</div>';

        document.getElementById('c360-body').innerHTML = `
            <div style="text-align:center; background:#f8f9fc; padding:20px; border-bottom:1px solid #e3e6f0">
                <img src="https://ui-avatars.com/api/?name=${data.fullName}&background=random" style="width:80px; border-radius:50%; margin-bottom:10px">
                <h4>${data.fullName}</h4><span class="ec-badge" style="background:var(--primary); color:#fff">${data.tier}</span>
            </div>
            <div style="padding:20px">
                <div class="ec-grid-2" style="margin-bottom:20px">
                    <div style="background:#f8f9fc; padding:15px; border-radius:8px; text-align:center"><div style="font-size:12px;color:#888">Tổng chi tiêu (CLV)</div><div style="font-weight:bold; font-size:1.2rem">${data.clv.toLocaleString()} đ</div></div>
                    <div style="background:#f8f9fc; padding:15px; border-radius:8px; text-align:center"><div style="font-size:12px;color:#888">Điểm Sức Khỏe</div><div style="font-weight:bold; font-size:1.2rem; color:var(--success)">${data.healthScore}</div></div>
                </div>
                <h5 style="margin-bottom:10px"><i class="fas fa-robot text-primary"></i> Trợ lý AI Phân tích</h5>
                <div style="background: ${data.aiInsight.isHighRisk ? '#fff5f5' : '#e6ffe6'}; padding:15px; border-radius:8px; margin-bottom:20px; font-size:13px">${data.aiInsight.churnPrediction}</div>
                <h5 style="margin-bottom:15px"><i class="fas fa-history text-primary"></i> Lịch sử Giao dịch</h5>
                <div class="ec-timeline">${tlHtml}</div>
            </div>
        `;
    } catch (e) {
        document.getElementById('c360-body').innerHTML = '<div style="text-align:center; padding: 50px; color: red;">Không thể kết nối đến máy chủ.</div>';
    }
}