document.addEventListener('DOMContentLoaded', () => {

    // --- 1. BIẾN GLOBAL ---
    const attendanceDrawer = document.getElementById('attendance-drawer');
    const leaveDrawer = document.getElementById('leave-drawer');
    const attendanceBody = document.getElementById('attendance-detail-content');
    const leaveBody = document.getElementById('leave-detail-content');

    let currentSelectedLeaveId = null;
    let focusedLeaveIndex = -1;
    const leaveList = document.getElementById('leave-request-list');

    // --- 2. DRAWER MANAGEMENT ---
    const closeAllDrawers = () => {
        document.querySelectorAll('.drawer-overlay').forEach(d => d.classList.remove('active'));
        currentSelectedLeaveId = null;
    };

    document.querySelectorAll('.btn-close-drawer').forEach(btn => {
        btn.addEventListener('click', closeAllDrawers);
    });

    document.querySelectorAll('.drawer-overlay').forEach(overlay => {
        overlay.addEventListener('click', (e) => {
            if (e.target === overlay) closeAllDrawers();
        });
    });

    // --- 3. TOAST SYSTEM ---
    const showToast = (msg, type = 'success') => {
        const container = document.getElementById('toast-container');
        const toast = document.createElement('div');
        toast.className = `toast ${type}`;
        toast.innerText = msg;
        container.appendChild(toast);

        setTimeout(() => {
            toast.classList.add('fade-out');
            setTimeout(() => toast.remove(), 400);
        }, 3000);
    };

    // --- 4. API BẢNG CÔNG (ATTENDANCE DETAIL) ---
    document.querySelectorAll('.cell-status').forEach(cell => {
        cell.addEventListener('click', async (e) => {
            if (cell.classList.contains('empty-cell')) return;

            const recordId = cell.dataset.id;
            if (!recordId) return;

            attendanceDrawer.classList.add('active');
            attendanceBody.innerHTML = '<div class="skeleton-loader"></div><div class="skeleton-loader"></div><div class="skeleton-loader"></div>';

            try {
                const res = await fetch(`/hr/dashboard/attendance-detail/${recordId}`);
                if (!res.ok) throw new Error('Không thể tải dữ liệu');
                const data = await res.json();

                // Render UI Detail
                attendanceBody.innerHTML = `
                    <div class="detail-group">
                        <span class="detail-label">Nhân viên</span>
                        <div class="detail-value">${data.nhanVien.hoTen} (${data.nhanVien.phongBan})</div>
                    </div>
                    <div class="detail-group">
                        <span class="detail-label">Ngày ghi nhận</span>
                        <div class="detail-value">${new Date(data.ngay).toLocaleDateString('vi-VN')}</div>
                    </div>
                    <div class="detail-group" style="display: flex; gap: 20px;">
                        <div>
                            <span class="detail-label">Giờ vào</span>
                            <div class="detail-value">${data.gioVao || '--:--'}</div>
                        </div>
                        <div>
                            <span class="detail-label">Giờ ra</span>
                            <div class="detail-value">${data.gioRa || '--:--'}</div>
                        </div>
                    </div>
                    <div class="detail-group">
                        <span class="detail-label">Lịch sử thiết bị (Log)</span>
                        <div class="history-timeline">
                            ${data.history.map(h => `
                                <div class="history-item">
                                    <strong>${h.hanhDong}</strong> lúc ${new Date(h.thoiGian).toLocaleTimeString('vi-VN')} <br/>
                                    <span style="color:#64748B; font-size:11px;">Thiết bị: ${h.thietBi}</span>
                                </div>
                            `).join('')}
                        </div>
                    </div>
                `;
            } catch (error) {
                attendanceBody.innerHTML = `<p style="color:red;">Lỗi: ${error.message}</p>`;
            }
        });
    });

    // --- 5. API QUẢN LÝ NGHỈ PHÉP (LEAVE QUICK ACTION & DETAIL) ---
    if (leaveList) {
        leaveList.addEventListener('click', async (e) => {
            const item = e.target.closest('.leave-item');
            if (!item) return;

            const donId = item.dataset.id;

            // Nút Approve Inline
            if (e.target.closest('.btn-approve')) {
                e.stopPropagation();
                await handleLeaveAction(donId, 'Approve', '', item);
                return;
            }

            // Nút Reject Inline
            if (e.target.closest('.btn-reject')) {
                e.stopPropagation();
                const reason = prompt("Vui lòng nhập lý do từ chối:");
                if (reason === null) return; // Cancelled
                if (reason.trim() === '') {
                    showToast('Phải nhập lý do khi từ chối!', 'danger');
                    return;
                }
                await handleLeaveAction(donId, 'Reject', reason, item);
                return;
            }

            // Click vào row mở Drawer Detail
            currentSelectedLeaveId = donId;
            openLeaveDrawer(donId);
        });
    }

    // Nút duyệt trong Drawer
    document.getElementById('drawer-btn-approve')?.addEventListener('click', () => {
        if (currentSelectedLeaveId) {
            handleLeaveAction(currentSelectedLeaveId, 'Approve', '', findLeaveElement(currentSelectedLeaveId));
            closeAllDrawers();
        }
    });

    document.getElementById('drawer-btn-reject')?.addEventListener('click', () => {
        if (currentSelectedLeaveId) {
            const reason = prompt("Lý do từ chối đơn này:");
            if (reason) {
                handleLeaveAction(currentSelectedLeaveId, 'Reject', reason, findLeaveElement(currentSelectedLeaveId));
                closeAllDrawers();
            }
        }
    });

    // Hàm gọi API xử lý Action
    async function handleLeaveAction(id, actionType, reason, domElement) {
        try {
            const response = await fetch('/hr/dashboard/action', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({
                    MaDonNghiPhep: parseInt(id),
                    Type: actionType,
                    PhanHoi: reason
                })
            });

            if (!response.ok) {
                const errText = await response.text();
                throw new Error(errText);
            }

            showToast(`Đã ${actionType === 'Approve' ? 'phê duyệt' : 'từ chối'} đơn thành công.`, actionType === 'Approve' ? 'success' : 'danger');

            // UI Animation Remove
            if (domElement) {
                domElement.classList.add('anim-remove');
                setTimeout(() => domElement.remove(), 300);
            }
        } catch (error) {
            showToast(`Lỗi: ${error.message}`, 'danger');
        }
    }

    // API Get Detail vào Drawer
    async function openLeaveDrawer(id) {
        leaveDrawer.classList.add('active');
        leaveBody.innerHTML = '<div class="skeleton-loader"></div><div class="skeleton-loader"></div><div class="skeleton-loader"></div>';

        try {
            const res = await fetch(`/hr/dashboard/leave-detail/${id}`);
            if (!res.ok) throw new Error('Failed to fetch leave details');
            const data = await res.json();

            // Tính % quỹ phép
            const percentUsed = (data.quyPhep.daNghi / data.quyPhep.tongPhep) * 100;

            leaveBody.innerHTML = `
                <div class="detail-group">
                    <span class="detail-label">Nhân viên</span>
                    <div class="detail-value">${data.nhanVien.hoTen}</div>
                </div>
                <div class="detail-group">
                    <span class="detail-label">Chi tiết nghỉ</span>
                    <div class="detail-value">${data.loaiNghi} (${data.soNgayNghi} ngày)</div>
                    <div style="font-size:12px; margin-top:4px;">Từ ${new Date(data.ngayBatDau).toLocaleDateString()} đến ${new Date(data.ngayKetThuc).toLocaleDateString()}</div>
                </div>
                <div class="detail-group">
                    <span class="detail-label">Lý do</span>
                    <div class="detail-value" style="background:#F1F5F9; padding:8px; border-radius:4px;">${data.lyDo || 'Không có lý do'}</div>
                </div>
                
                <hr style="border:0; border-top:1px solid #E2E8F0; margin:16px 0;" />
                
                <div class="detail-group">
                    <span class="detail-label" style="display:flex; justify-content:space-between;">
                        <span>Quỹ phép năm (Đã dùng ${data.quyPhep.daNghi}/${data.quyPhep.tongPhep})</span>
                        <strong style="color:var(--clr-info)">Còn ${data.quyPhep.conLai} ngày</strong>
                    </span>
                    <div class="balance-bar-bg">
                        <div class="balance-bar-fill" style="width: ${percentUsed}%"></div>
                    </div>
                </div>
            `;
        } catch (error) {
            leaveBody.innerHTML = `<p style="color:red;">Lỗi: ${error.message}</p>`;
        }
    }

    // Helper: Tìm row trong danh sách để xóa
    function findLeaveElement(id) {
        return document.querySelector(`.leave-item[data-id="${id}"]`);
    }

    // --- 6. KEYBOARD SHORTCUTS (UX PATTERNS) ---
    const leaveItems = document.querySelectorAll('.leave-item');
    if (leaveItems.length > 0) {
        document.addEventListener('keydown', (e) => {
            // Không trigger nếu đang gõ text/input
            if (['INPUT', 'TEXTAREA', 'SELECT'].includes(document.activeElement.tagName)) return;

            const visibleItems = document.querySelectorAll('.leave-item:not(.anim-remove)');
            if (visibleItems.length === 0) return;

            if (e.key === 'ArrowDown') {
                e.preventDefault();
                focusedLeaveIndex = (focusedLeaveIndex + 1) % visibleItems.length;
                updateFocus(visibleItems);
            }
            else if (e.key === 'ArrowUp') {
                e.preventDefault();
                focusedLeaveIndex = (focusedLeaveIndex - 1 + visibleItems.length) % visibleItems.length;
                updateFocus(visibleItems);
            }
            else if ((e.key === 'a' || e.key === 'A') && focusedLeaveIndex >= 0) {
                const item = visibleItems[focusedLeaveIndex];
                handleLeaveAction(item.dataset.id, 'Approve', '', item);
            }
            else if ((e.key === 'r' || e.key === 'R') && focusedLeaveIndex >= 0) {
                const item = visibleItems[focusedLeaveIndex];
                const reason = prompt("Lý do từ chối:");
                if (reason) handleLeaveAction(item.dataset.id, 'Reject', reason, item);
            }
        });

        function updateFocus(items) {
            items.forEach((el, index) => {
                if (index === focusedLeaveIndex) {
                    el.classList.add('active-focus');
                    el.focus();
                } else {
                    el.classList.remove('active-focus');
                }
            });
        }
    }
});