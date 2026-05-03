/**
 * Quản lý Đơn hàng - Staff Sales
 * Các chức năng: Detail Drawer, AJAX Cancel/Delete, Pagination, Export Excel, Print
 */

document.addEventListener('DOMContentLoaded', () => {
    setupEventListeners();
});

// --- 1. DRAWER LOGIC (CHI TIẾT ĐƠN HÀNG) ---

/**
 * Mở Drawer và gọi API lấy dữ liệu chi tiết
 * @param {number} orderId 
 */
async function openDrawer(orderId) {
    const overlay = document.getElementById('drawerOverlay');
    const panel = document.getElementById('drawerPanel');
    const content = document.getElementById('drawerContent');

    // Hiện Drawer với trạng thái loading
    overlay.classList.add('active');
    panel.classList.add('open');
    content.innerHTML = `
        <div style="padding: 60px 40px; text-align: center; color: var(--text-sub);">
            <div class="loader" style="margin-bottom: 16px;"></div>
            <p>Đang tải dữ liệu đơn hàng...</p>
        </div>
    `;

    try {
        const response = await fetch(`/Staff/OrderManagement/GetOrderDetails?id=${orderId}`);

        if (!response.ok) throw new Error("Không thể kết nối đến máy chủ.");

        const result = await response.json();

        if (result.success) {
            renderDrawerContent(result.data);
        } else {
            content.innerHTML = `<div style="padding: 40px; color: var(--danger-text); text-align: center;">Lỗi: ${result.message}</div>`;
        }
    } catch (error) {
        content.innerHTML = `<div style="padding: 40px; color: var(--danger-text); text-align: center;">Lỗi kết nối Server hoặc phiên làm việc hết hạn!</div>`;
        console.error("Drawer Error:", error);
    }
}

/**
 * Render HTML vào ruột của Drawer
 * @param {object} data 
 */
function renderDrawerContent(data) {
    const formatter = new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' });
    const content = document.getElementById('drawerContent');

    // An toàn kiểm tra vé đầu tiên
    const t = (data.tickets && data.tickets.length > 0) ? data.tickets[0] : null;

    // Định dạng lại Route từ "SGN → HAN" thành "SGN ✈ HAN"
    let flightRoute = t?.route ? t.route.replace('→', '✈') : 'Thông tin chuyến bay trống';

    content.innerHTML = `
        <div class="drawer-header">
            <div>
                <h3 style="margin: 0; font-size: 22px; color: var(--text-main); font-weight: 700;">${data.orderCode}</h3>
                <div class="badge ${data.statusColorCode}" style="margin-top: 8px; display: inline-block;">${data.status}</div>
            </div>
            <button class="close-drawer-btn" style="border: none; background: none; font-size: 24px; color: var(--text-muted); cursor: pointer;" onclick="closeDrawer()">✕</button>
        </div>

        <div class="drawer-body">
            <div>
                <div class="section-title">Hành trình bay</div>
                <div class="info-box">
                    <div style="font-size: 20px; font-weight: 700; color: var(--text-main);">${flightRoute}</div>
                    <div style="color: var(--text-sub); margin: 4px 0 12px;">${t?.airlineName || 'N/A'} - Chuyến: <strong>${t?.flightNumber || 'N/A'}</strong></div>
                    <div style="font-size: 14px; background: var(--primary-light); color: var(--primary); padding: 8px 12px; border-radius: 8px; display: inline-block;">
                        📅 Khởi hành: <strong>${t?.flightDate ? new Date(t.flightDate).toLocaleDateString('vi-VN') : 'N/A'}</strong>
                    </div>
                </div>
            </div>

            <div>
                <div class="section-title">Thông tin liên hệ</div>
                <div class="info-box" style="display: flex; flex-direction: column; gap: 8px;">
                    <strong style="font-size: 16px; color: var(--text-main);">${data.buyer?.fullName || 'Khách vãng lai'}</strong>
                    <div style="color: var(--text-sub); display: flex; align-items: center; gap: 8px;">
                        <span>📞</span> ${data.buyer?.phone || 'Chưa cung cấp SĐT'}
                    </div>
                    ${data.buyer?.email ? `<div style="color: var(--text-sub); display: flex; align-items: center; gap: 8px;"><span>✉️</span> ${data.buyer.email}</div>` : ''}
                </div>
            </div>

            <div>
                <div class="section-title">Thanh toán</div>
                <div class="info-box" style="display: flex; justify-content: space-between; align-items: center; border-color: var(--primary-light); background: var(--primary-light);">
                    <span style="color: var(--text-main); font-weight: 600;">Tổng tiền thu:</span>
                    <strong style="color: var(--primary); font-size: 24px;">${formatter.format(data.finalPrice || 0)}</strong>
                </div>
            </div>

            <div>
                <div class="section-title">Lịch sử hệ thống</div>
                <ul class="timeline">
                    <li class="timeline-item active">
                        <strong style="color: var(--text-main);">${data.createdDate ? new Date(data.createdDate).toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit' }) : ''}</strong><br>
                        Đơn hàng được khởi tạo thành công
                    </li>
                    ${(data.status === 'Đã thanh toán' || data.status === 'Hoàn tất') ? `
                        <li class="timeline-item active">
                            <strong style="color: var(--primary);">Hệ thống</strong><br>
                            Ghi nhận thanh toán thành công
                        </li>` : ''}
                    ${data.status === 'Đã hủy' ? `
                        <li class="timeline-item" style="color: var(--danger-text);">
                            <strong style="color: var(--danger-text);">Hệ thống</strong><br>
                            Đơn hàng đã bị hủy bỏ
                        </li>` : ''}
                </ul>
            </div>
        </div>

        <div class="drawer-footer">
            ${data.status === 'Đã hủy' ? `
                <button class="om-btn om-btn-outline" style="color: var(--danger-text); border-color: var(--danger-border);" onclick="deleteOrder(${data.orderId})">🗑 Xóa vĩnh viễn</button>
            ` : ''}
            
            <div style="margin-left: auto; display: flex; gap: 12px;">
                <button class="om-btn om-btn-outline" onclick="closeDrawer()">Đóng</button>
                
                ${(data.status === 'Chờ thanh toán' || data.status === 'Đã thanh toán') ? `
                    <button class="om-btn om-btn-outline" style="color: var(--danger-text); border-color: var(--danger-border);" onclick="cancelOrder(${data.orderId})">Hủy đơn</button>
                ` : ''}
                
                <button class="om-btn edit-btn-footer" style="background: var(--bg-main); border: 1px solid var(--border);" onclick="location.href='/Staff/OrderManagement/Edit/${data.orderId}'">✏️ Sửa</button>

                ${(data.status === 'Đã thanh toán' || data.status === 'Hoàn tất') ? `
                    <button class="om-btn om-btn-gradient" onclick="printTicket(${data.orderId})">🖨 In vé</button>
                ` : ''}
            </div>
        </div>
    `;
}

function closeDrawer() {
    document.getElementById('drawerOverlay').classList.remove('active');
    document.getElementById('drawerPanel').classList.remove('open');
}

// --- 2. AJAX POST ACTIONS (HỦY / XÓA) ---

function getToken() {
    return document.querySelector('input[name="__RequestVerificationToken"]')?.value;
}

/**
 * Hủy đơn hàng - Gọi AJAX POST
 * @param {number} id 
 */
async function cancelOrder(id) {
    const confirmPopup = await Swal.fire({
        title: 'Hủy đơn hàng?',
        text: "Hành động này sẽ giải phóng ghế trống trong kho vé!",
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: '#EF4444',
        cancelButtonColor: '#6B7280',
        confirmButtonText: 'Đồng ý hủy',
        cancelButtonText: 'Quay lại'
    });

    if (!confirmPopup.isConfirmed) return;

    try {
        const res = await fetch(`/Staff/OrderManagement/CancelOrder/${id}`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': getToken() }
        });
        const result = await res.json();

        if (result.success) {
            await Swal.fire({ icon: 'success', title: 'Đã hủy!', text: result.message, timer: 1500 });
            location.reload();
        } else {
            Swal.fire('Lỗi!', result.message, 'error');
        }
    } catch (err) { Swal.fire('Lỗi!', 'Không thể kết nối đến máy chủ!', 'error'); }
}

/**
 * Xóa vĩnh viễn đơn hàng
 * @param {number} id 
 */
async function deleteOrder(id) {
    const confirmPopup = await Swal.fire({
        title: 'Xóa vĩnh viễn?',
        text: "Dữ liệu sẽ mất hoàn toàn khỏi hệ thống và không thể khôi phục!",
        icon: 'error',
        showCancelButton: true,
        confirmButtonColor: '#EF4444',
        cancelButtonColor: '#6B7280',
        confirmButtonText: 'Chắc chắn xóa',
        cancelButtonText: 'Hủy'
    });

    if (!confirmPopup.isConfirmed) return;

    try {
        const res = await fetch(`/Staff/OrderManagement/DeleteOrder/${id}`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': getToken() }
        });
        const result = await res.json();

        if (result.success) {
            await Swal.fire({ icon: 'success', title: 'Đã xóa!', text: 'Dữ liệu đã được gỡ bỏ.', timer: 1500 });
            location.reload();
        } else {
            Swal.fire('Lỗi!', result.message, 'error');
        }
    } catch (err) { Swal.fire('Lỗi!', 'Lỗi hệ thống, vui lòng thử lại sau!', 'error'); }
}

// --- 3. UTILITIES & PHÂN TRANG ---

/**
 * Chuyển trang (Giữ bộ lọc)
 * @param {number} newPage 
 */
function changePage(newPage) {
    const pageInput = document.getElementById('pageIndexInput');
    if (pageInput) {
        pageInput.value = newPage;
        document.getElementById('searchForm').submit();
    }
}

/**
 * Trở về trang 1 và tìm kiếm/lọc
 */
function resetPageAndSubmit() {
    const pageInput = document.getElementById('pageIndexInput');
    if (pageInput) {
        pageInput.value = 1;
    }
    document.getElementById('searchForm').submit();
}

/**
 * In vé máy bay (Mở tab mới)
 */
function printTicket(id) {
    window.open(`/Staff/OrderManagement/PrintTicket/${id}`, '_blank');
}

/**
 * Xuất Excel dựa theo bộ lọc hiện tại
 */
function exportExcel() {
    const qs = window.location.search;
    window.location.href = `/Staff/OrderManagement/ExportExcel${qs}`;
}

/**
 * Thiết lập các sự kiện lắng nghe (Shortcut, Debounce)
 */
function setupEventListeners() {
    // Phím tắt Ctrl + N tạo đơn mới
    document.addEventListener('keydown', e => {
        if (e.ctrlKey && e.key === 'n') {
            e.preventDefault();
            location.href = '/Staff/TicketOrder/Create';
        }
    });

    // Tự động submit khi gõ Search (Debounce 600ms)
    let timeout;
    const searchInput = document.getElementById('searchInput');
    if (searchInput) {
        searchInput.addEventListener('input', () => {
            clearTimeout(timeout);
            timeout = setTimeout(() => {
                resetPageAndSubmit();
            }, 600);
        });
    }

    // Đóng Drawer bằng phím ESC
    document.addEventListener('keydown', e => {
        if (e.key === 'Escape') closeDrawer();
    });
}