document.addEventListener('DOMContentLoaded', function () {
    initChart();
    initCheckboxLogic();
});

// ==========================================
// 1. INIT CHART (DONUT)
// ==========================================
function initChart() {
    const canvas = document.getElementById('leaveDonutChart');
    if (!canvas) return;

    const pending = parseInt(canvas.dataset.pending) || 0;
    const approved = parseInt(canvas.dataset.approved) || 0;
    const rejected = parseInt(canvas.dataset.rejected) || 0;

    new Chart(canvas, {
        type: 'doughnut',
        data: {
            labels: ['Chờ duyệt', 'Đã duyệt', 'Từ chối'],
            datasets: [{
                data: [pending, approved, rejected],
                backgroundColor: ['#f59e0b', '#10b981', '#ef4444'],
                borderWidth: 0,
                cutout: '75%'
            }]
        },
        options: {
            responsive: true,
            maintainAspectRatio: false,
            plugins: { legend: { display: false }, tooltip: { enabled: true } }
        }
    });
}

// ==========================================
// 2. CHECKBOX & BULK ACTION LOGIC
// ==========================================
function initCheckboxLogic() {
    const checkAll = document.getElementById('checkAll');
    const checkItems = document.querySelectorAll('.check-item');
    const bulkBar = document.getElementById('bulkActionBar');
    const selectedCountSpan = document.getElementById('selectedCount');

    if (!checkAll) return;

    function updateBulkBar() {
        const checkedCount = document.querySelectorAll('.check-item:checked').length;
        selectedCountSpan.textContent = checkedCount;

        if (checkedCount > 0) {
            bulkBar.classList.remove('hidden');
        } else {
            bulkBar.classList.add('hidden');
            checkAll.checked = false;
        }
    }

    checkAll.addEventListener('change', function () {
        checkItems.forEach(item => item.checked = this.checked);
        updateBulkBar();
    });

    checkItems.forEach(item => {
        item.addEventListener('change', function () {
            const allChecked = document.querySelectorAll('.check-item:checked').length === checkItems.length;
            checkAll.checked = allChecked;
            updateBulkBar();
        });
    });
}

function handleBulkAction(type) {
    const checkedBoxes = document.querySelectorAll('.check-item:checked');
    if (checkedBoxes.length === 0) return;

    const ids = Array.from(checkedBoxes).map(cb => parseInt(cb.value));
    const actionText = type === 'Approve' ? 'duyệt' : 'từ chối';

    if (type === 'Reject') {
        Swal.fire({
            title: `Từ chối ${ids.length} đơn?`,
            input: 'textarea',
            inputPlaceholder: 'Nhập lý do từ chối...',
            showCancelButton: true,
            confirmButtonText: 'Xác nhận',
            cancelButtonText: 'Hủy',
            inputValidator: (value) => {
                if (!value) return 'Bạn cần nhập lý do từ chối!';
            }
        }).then((result) => {
            if (result.isConfirmed) {
                postAction('/hr/leave/bulk-action', { Ids: ids, Type: type, PhanHoi: result.value });
            }
        });
    } else {
        Swal.fire({
            title: `Xác nhận ${actionText} ${ids.length} đơn?`,
            icon: 'warning',
            showCancelButton: true,
            confirmButtonText: 'Đồng ý',
            cancelButtonText: 'Hủy'
        }).then((result) => {
            if (result.isConfirmed) {
                postAction('/hr/leave/bulk-action', { Ids: ids, Type: type });
            }
        });
    }
}

// ==========================================
// 3. QUICK ACTIONS (TRÊN TỪNG DÒNG)
// ==========================================
function submitSingleAction(id, type) {
    Swal.fire({
        title: 'Xác nhận duyệt đơn này?',
        icon: 'question',
        showCancelButton: true,
        confirmButtonText: 'Duyệt ngay',
        cancelButtonText: 'Hủy'
    }).then((result) => {
        if (result.isConfirmed) {
            postAction('/hr/leave/action', { MaDonNghiPhep: id, Type: type });
        }
    });
}

function promptSingleReject(id) {
    Swal.fire({
        title: 'Lý do từ chối?',
        input: 'textarea',
        inputPlaceholder: 'Nhập lý do chi tiết...',
        showCancelButton: true,
        confirmButtonText: 'Xác nhận từ chối',
        cancelButtonText: 'Hủy',
        inputValidator: (value) => {
            if (!value) return 'Bạn cần nhập lý do từ chối!';
        }
    }).then((result) => {
        if (result.isConfirmed) {
            postAction('/hr/leave/action', { MaDonNghiPhep: id, Type: 'Reject', PhanHoi: result.value });
        }
    });
}

// ==========================================
// 4. RIGHT PANEL DRAWER (DETAIL)
// ==========================================
let currentDrawerId = null;

function openDrawer(id) {
    currentDrawerId = id;
    document.getElementById('drawerOverlay').classList.add('active');
    document.getElementById('detailDrawer').classList.add('open');

    // UI State: Show skeleton, hide content/footer
    document.getElementById('drawerSkeleton').classList.remove('hidden');
    document.getElementById('drawerContent').classList.add('hidden');
    document.getElementById('drawerFooter').classList.add('hidden');

    fetch(`/hr/leave/detail/${id}`)
        .then(res => res.json())
        .then(data => {
            renderDrawerContent(data);
            document.getElementById('drawerSkeleton').classList.add('hidden');
            document.getElementById('drawerContent').classList.remove('hidden');

            // Show action buttons only if Pending
            if (data.trangThai === "ChoDuyet") {
                document.getElementById('drawerFooter').classList.remove('hidden');
            }
        })
        .catch(err => {
            console.error(err);
            Swal.fire('Lỗi', 'Không thể tải chi tiết đơn.', 'error');
            closeDrawer();
        });
}

function closeDrawer() {
    currentDrawerId = null;
    document.getElementById('drawerOverlay').classList.remove('active');
    document.getElementById('detailDrawer').classList.remove('open');
}

function renderDrawerContent(data) {
    const container = document.getElementById('drawerContent');

    const badgeClass = data.trangThai === "ChoDuyet" ? "badge-pending" : data.trangThai === "DaDuyet" ? "badge-approved" : "badge-rejected";
    const statusText = data.trangThai === "ChoDuyet" ? "Chờ duyệt" : data.trangThai === "DaDuyet" ? "Đã duyệt" : "Từ chối";

    let html = `
        <div class="cell-nhanvien" style="margin-bottom: 24px; padding-bottom: 24px; border-bottom: 1px solid var(--gray-200);">
            <div class="avatar" style="width: 56px; height: 56px; font-size: 20px;">${data.nhanVien.hoTen.substring(0, 1)}</div>
            <div class="user-info">
                <span class="user-name" style="font-size: 18px;">${data.nhanVien.hoTen}</span>
                <span class="user-email">${data.nhanVien.phongBan} • ${data.nhanVien.email}</span>
            </div>
        </div>

        <div class="detail-section">
            <div class="detail-label">Thông tin kỳ nghỉ</div>
            <div class="detail-value" style="margin-bottom: 8px;"><strong>Loại:</strong> ${data.loaiNghi}</div>
            <div class="detail-value" style="margin-bottom: 8px;"><strong>Thời gian:</strong> ${formatDate(data.ngayBatDau)} - ${formatDate(data.ngayKetThuc)}</div>
            <div class="detail-value"><strong>Tổng cộng:</strong> ${data.soNgayNghi} ngày</div>
        </div>

        <div class="detail-section">
            <div class="detail-label">Lý do xin nghỉ</div>
            <div class="reason-box">${data.lyDo}</div>
        </div>

        <div class="detail-section">
            <div class="detail-label">Quỹ phép (Leave Balance)</div>
            <div class="balance-box">
                <div class="balance-item"><span>Tổng năm</span><strong>${data.quyPhep.tongPhep}</strong></div>
                <div class="balance-item"><span>Đã dùng</span><strong>${data.quyPhep.daNghi}</strong></div>
                <div class="balance-item"><span>Còn lại</span><strong class="text-success">${data.quyPhep.conLai}</strong></div>
            </div>
        </div>

        <div class="detail-section">
            <div class="detail-label">Trạng thái</div>
            <span class="status-badge ${badgeClass}">${statusText}</span>
            ${data.phanHoiCuaQuanLy ? `<div style="margin-top: 12px; font-size: 13px; color: var(--gray-700);"><strong>Phản hồi:</strong> ${data.phanHoiCuaQuanLy}</div>` : ''}
            ${data.nguoiDuyet ? `<div style="margin-top: 4px; font-size: 13px; color: var(--gray-500);">Bởi: ${data.nguoiDuyet}</div>` : ''}
        </div>
    `;

    container.innerHTML = html;
}

function formatDate(dateString) {
    if (!dateString) return "";
    const date = new Date(dateString);
    return date.toLocaleDateString('vi-VN', { day: '2-digit', month: '2-digit', year: 'numeric' });
}

// ==========================================
// 5. CALL API CHUNG CHO DETAIL DRAWER
// ==========================================
function approveFromDrawer() {
    if (!currentDrawerId) return;
    postAction('/hr/leave/action', { MaDonNghiPhep: currentDrawerId, Type: 'Approve' });
}

function promptRejectFromDrawer() {
    if (!currentDrawerId) return;
    promptSingleReject(currentDrawerId);
}

// Hàm fetch lõi
function postAction(url, payload) {
    fetch(url, {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json'
        },
        body: JSON.stringify(payload)
    })
        .then(res => {
            if (res.ok) {
                Swal.fire({
                    title: 'Thành công!',
                    text: 'Đã xử lý đơn nghỉ phép.',
                    icon: 'success',
                    timer: 1500,
                    showConfirmButton: false
                }).then(() => {
                    location.reload();
                });
            } else {
                res.text().then(text => Swal.fire('Lỗi', text || 'Có lỗi xảy ra, vui lòng thử lại.', 'error'));
            }
        })
        .catch(() => Swal.fire('Lỗi', 'Không thể kết nối máy chủ.', 'error'));
}