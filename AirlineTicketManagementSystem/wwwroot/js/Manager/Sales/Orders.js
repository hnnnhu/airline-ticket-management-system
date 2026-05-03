document.addEventListener('DOMContentLoaded', () => {
    setupEventListeners();
});

async function openDrawer(orderId) {
    const overlay = document.getElementById('drawerOverlay');
    const panel = document.getElementById('drawerPanel');
    const content = document.getElementById('drawerContent');

    overlay.classList.add('active');
    panel.classList.add('open');
    content.innerHTML = `
        <div style="padding: 60px 40px; text-align: center; color: var(--text-sub);">
            <div class="loader" style="margin-bottom: 16px;"></div>
            <p>Đang tải dữ liệu đơn hàng...</p>
        </div>
    `;

    try {
        // Đổi từ /Staff sang /Manager
        const response = await fetch(`/Manager/OrderManagement/GetOrderDetails?id=${orderId}`);
        if (!response.ok) throw new Error("Không thể kết nối đến máy chủ.");
        const result = await response.json();

        if (result.success) {
            renderDrawerContent(result.data);
        } else {
            content.innerHTML = `<div style="padding: 40px; color: var(--danger-text); text-align: center;">Lỗi: ${result.message}</div>`;
        }
    } catch (error) {
        content.innerHTML = `<div style="padding: 40px; color: var(--danger-text); text-align: center;">Lỗi kết nối Server hoặc phiên làm việc hết hạn!</div>`;
    }
}

function renderDrawerContent(data) {
    const formatter = new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' });
    const content = document.getElementById('drawerContent');
    const t = (data.tickets && data.tickets.length > 0) ? data.tickets[0] : null;
    let flightRoute = t?.route ? t.route.replace('→', '✈') : 'Thông tin chuyến bay trống';

    content.innerHTML = `
        <div class="drawer-header">
            <div>
                <h3 style="margin: 0; font-size: 20px; color: var(--text-main); font-weight: 600;">${data.orderCode}</h3>
                <div class="status-badge badge-${data.statusColorCode}" style="margin-top: 8px;">${data.status}</div>
            </div>
            <button style="border: none; background: none; font-size: 20px; color: var(--text-muted); cursor: pointer;" onclick="closeDrawer()"><i class="fa-solid fa-xmark"></i></button>
        </div>

        <div class="drawer-body" style="display: flex; flex-direction: column; gap: 24px;">
            <div>
                <div style="font-size: 12px; font-weight: 600; color: var(--text-sub); text-transform: uppercase; margin-bottom: 8px;">Hành trình bay</div>
                <div style="border: 1px solid var(--border-color); border-radius: var(--radius-md); padding: 16px;">
                    <div style="font-size: 16px; font-weight: 600;">${flightRoute}</div>
                    <div style="color: var(--text-sub); font-size: 14px; margin: 4px 0 12px;">${t?.airlineName || 'N/A'} - Chuyến: <strong>${t?.flightNumber || 'N/A'}</strong></div>
                    <div style="font-size: 13px; background: var(--primary-bg); color: var(--primary-color); padding: 8px 12px; border-radius: 6px; display: inline-block;">
                        <i class="fa-regular fa-calendar"></i> Khởi hành: <strong>${t?.flightDate ? new Date(t.flightDate).toLocaleDateString('vi-VN') : 'N/A'}</strong>
                    </div>
                </div>
            </div>

            <div>
                <div style="font-size: 12px; font-weight: 600; color: var(--text-sub); text-transform: uppercase; margin-bottom: 8px;">Khách hàng</div>
                <div style="border: 1px solid var(--border-color); border-radius: var(--radius-md); padding: 16px; font-size: 14px;">
                    <strong style="display: block; margin-bottom: 8px; font-size: 15px;">${data.buyer?.fullName || 'Khách vãng lai'}</strong>
                    <div style="color: var(--text-sub); margin-bottom: 4px;"><i class="fa-solid fa-phone" style="width: 20px;"></i> ${data.buyer?.phone || 'Chưa cung cấp SĐT'}</div>
                    ${data.buyer?.email ? `<div style="color: var(--text-sub);"><i class="fa-solid fa-envelope" style="width: 20px;"></i> ${data.buyer.email}</div>` : ''}
                </div>
            </div>

            <div>
                <div style="font-size: 12px; font-weight: 600; color: var(--text-sub); text-transform: uppercase; margin-bottom: 8px;">Thanh toán</div>
                <div style="display: flex; justify-content: space-between; align-items: center; border: 1px solid var(--primary-bg); background: var(--primary-bg); padding: 16px; border-radius: var(--radius-md);">
                    <span style="font-weight: 500;">Tổng tiền thu:</span>
                    <strong style="color: var(--primary-color); font-size: 20px;">${formatter.format(data.finalPrice || 0)}</strong>
                </div>
            </div>
        </div>

        <div class="drawer-footer">
            ${data.status === 'Đã hủy' ? `<button class="btn btn-outline" style="color: var(--danger-text); border-color: var(--danger-bg);" onclick="deleteOrder(${data.orderId})">Xóa vĩnh viễn</button>` : ''}
            
            <div style="margin-left: auto; display: flex; gap: 8px;">
                <button class="btn btn-outline" onclick="closeDrawer()">Đóng</button>
                
                ${(data.status === 'Chờ thanh toán' || data.status === 'Đã thanh toán') ? `<button class="btn btn-outline" style="color: var(--danger-text); border-color: var(--danger-bg);" onclick="cancelOrder(${data.orderId})">Hủy đơn</button>` : ''}
                
                <button class="btn btn-secondary" onclick="location.href='/Manager/OrderManagement/Edit/${data.orderId}'">Sửa</button>

                ${(data.status === 'Đã thanh toán' || data.status === 'Hoàn tất') ? `<button class="btn btn-primary" onclick="printTicket(${data.orderId})">In vé</button>` : ''}
            </div>
        </div>
    `;
}

function closeDrawer() {
    document.getElementById('drawerOverlay').classList.remove('active');
    document.getElementById('drawerPanel').classList.remove('open');
}

function getToken() {
    return document.querySelector('input[name="__RequestVerificationToken"]')?.value;
}

async function cancelOrder(id) {
    const confirmPopup = await Swal.fire({ title: 'Hủy đơn hàng?', text: "Hành động này sẽ giải phóng ghế trống trong kho vé!", icon: 'warning', showCancelButton: true, confirmButtonColor: '#EF4444', cancelButtonColor: '#6B7280', confirmButtonText: 'Đồng ý hủy', cancelButtonText: 'Quay lại' });
    if (!confirmPopup.isConfirmed) return;
    try {
        // Đổi từ /Staff sang /Manager
        const res = await fetch(`/Manager/OrderManagement/CancelOrder/${id}`, { method: 'POST', headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': getToken() } });
        const result = await res.json();
        if (result.success) { await Swal.fire({ icon: 'success', title: 'Đã hủy!', text: result.message, timer: 1500 }); location.reload(); }
        else { Swal.fire('Lỗi!', result.message, 'error'); }
    } catch (err) { Swal.fire('Lỗi!', 'Không thể kết nối đến máy chủ!', 'error'); }
}

async function deleteOrder(id) {
    const confirmPopup = await Swal.fire({ title: 'Xóa vĩnh viễn?', text: "Dữ liệu sẽ mất hoàn toàn và không thể khôi phục!", icon: 'error', showCancelButton: true, confirmButtonColor: '#EF4444', cancelButtonColor: '#6B7280', confirmButtonText: 'Chắc chắn xóa', cancelButtonText: 'Hủy' });
    if (!confirmPopup.isConfirmed) return;
    try {
        // Đổi từ /Staff sang /Manager
        const res = await fetch(`/Manager/OrderManagement/DeleteOrder/${id}`, { method: 'POST', headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': getToken() } });
        const result = await res.json();
        if (result.success) { await Swal.fire({ icon: 'success', title: 'Đã xóa!', text: 'Dữ liệu đã được gỡ bỏ.', timer: 1500 }); location.reload(); }
        else { Swal.fire('Lỗi!', result.message, 'error'); }
    } catch (err) { Swal.fire('Lỗi!', 'Lỗi hệ thống, vui lòng thử lại sau!', 'error'); }
}

function changePage(newPage) {
    const pageInput = document.getElementById('pageIndexInput');
    if (pageInput) { pageInput.value = newPage; document.getElementById('searchForm').submit(); }
}

function resetPageAndSubmit() {
    const pageInput = document.getElementById('pageIndexInput');
    if (pageInput) pageInput.value = 1;
    document.getElementById('searchForm').submit();
}

function printTicket(id) {
    // Đổi từ /Staff sang /Manager
    window.open(`/Manager/OrderManagement/PrintTicket/${id}`, '_blank');
}

function exportExcel() {
    const qs = window.location.search;
    // Đổi từ /Staff sang /Manager
    window.location.href = `/Manager/OrderManagement/ExportExcel${qs}`;
}

function setupEventListeners() {
    // Phần này của bạn đã dùng /Manager/TicketOrder/Create rồi nên mình giữ nguyên
    document.addEventListener('keydown', e => { if (e.ctrlKey && e.key === 'n') { e.preventDefault(); location.href = '/Manager/TicketOrder/Create'; } });

    let timeout;
    const searchInput = document.getElementById('searchInput');
    if (searchInput) {
        searchInput.addEventListener('input', () => {
            clearTimeout(timeout);
            timeout = setTimeout(() => { resetPageAndSubmit(); }, 600);
        });
    }
    document.addEventListener('keydown', e => { if (e.key === 'Escape') closeDrawer(); });
}