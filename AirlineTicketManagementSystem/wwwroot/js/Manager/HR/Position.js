const positionManager = {
    init: function () {
        // Init tooltip, event listeners nếu cần
    },

    // --- XỬ LÝ ĐÓNG/MỞ UI ---
    openModal: function (modalId) {
        document.getElementById(modalId).classList.add('show');
        document.getElementById('mainOverlay').classList.add('show');
    },

    openSidePanel: function () {
        document.getElementById('sidePanel').classList.add('open');
        document.getElementById('mainOverlay').classList.add('show');
    },

    closeAll: function () {
        document.getElementById('sidePanel').classList.remove('open');
        document.getElementById('positionModal').classList.remove('show');
        document.getElementById('mainOverlay').classList.remove('show');
    },

    // --- TABS LOGIC ---
    switchTab: function (tabId, element) {
        document.querySelectorAll('.saas-tab').forEach(t => t.classList.remove('active'));
        document.querySelectorAll('.tab-content').forEach(p => p.classList.remove('active'));
        element.classList.add('active');
        document.getElementById(tabId).classList.add('active');
    },

    // --- THAO TÁC FORM ---
    openCreateModal: function () {
        document.getElementById('positionForm').reset();
        document.getElementById('form_Id').value = '';
        document.getElementById('modalTitle').innerText = 'Tạo chức vụ mới';
        document.getElementById('saveText').innerText = 'Tạo chức vụ';
        this.openModal('positionModal');
        setTimeout(() => document.getElementById('form_TenVaiTro').focus(), 150);
    },

    openEditModal: function (id, name, desc, status, roleType) {
        document.getElementById('positionForm').reset();
        document.getElementById('form_Id').value = id;
        document.getElementById('form_TenVaiTro').value = name;
        document.getElementById('form_MoTa').value = (desc === 'null' || desc === '') ? '' : desc;
        document.getElementById('form_TrangThai').value = status;
        document.getElementById('form_LoaiVaiTro').value = roleType;

        document.getElementById('modalTitle').innerText = 'Chỉnh sửa chức vụ';
        document.getElementById('saveText').innerText = 'Lưu thay đổi';
        this.openModal('positionModal');
    },

    // --- AJAX RENDER SIDE PANEL ---
    loadDetail: async function (id) {
        const contentDiv = document.getElementById('detailContent');
        this.openSidePanel();
        contentDiv.innerHTML = `<div class="text-center py-5 mt-5"><div class="spinner-border text-primary" role="status"></div></div>`;

        try {
            const response = await fetch(`/hr/position/detail/${id}`);
            if (response.ok) {
                contentDiv.innerHTML = await response.text();
            } else {
                contentDiv.innerHTML = `<div class="alert text-danger text-center mt-4">Không thể tải dữ liệu chi tiết (${response.status})</div>`;
            }
        } catch (error) {
            contentDiv.innerHTML = '<div class="alert text-danger text-center mt-4">Lỗi kết nối máy chủ.</div>';
        }
    },

    // --- SUBMIT SAVE (Tạo/Sửa) ---
    savePosition: async function (e) {
        e.preventDefault();
        const btn = document.getElementById('btnSavePosition');
        const textElem = document.getElementById('saveText');
        const originalText = textElem.innerText;

        textElem.innerHTML = 'Đang xử lý...';
        btn.disabled = true;

        const form = document.getElementById('positionForm');
        const formData = new FormData(form);
        const data = Object.fromEntries(formData.entries());

        data.Id = data.Id ? parseInt(data.Id) : null;
        data.LoaiVaiTro = parseInt(data.LoaiVaiTro);
        data.TrangThai = parseInt(data.TrangThai);

        const url = data.Id ? '/hr/position/update' : '/hr/position/create';

        try {
            const response = await fetch(url, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(data)
            });
            const result = await response.json();

            if (result.success) {
                Swal.fire({
                    icon: 'success',
                    title: 'Thành công',
                    text: result.message,
                    timer: 1500,
                    showConfirmButton: false
                }).then(() => window.location.reload());
            } else {
                Swal.fire('Lỗi thao tác!', result.message || 'Vui lòng kiểm tra lại dữ liệu nhập.', 'error');
            }
        } catch (error) {
            Swal.fire('Lỗi hệ thống!', 'Không thể kết nối đến máy chủ.', 'error');
        } finally {
            textElem.innerText = originalText;
            btn.disabled = false;
        }
    },

    // --- DELETE / SUSPEND LOGIC (Ràng buộc nghiệp vụ) ---
    deletePosition: function (id, name, employeeCount) {
        // Business logic: Không cho xóa nếu đang có nhân sự
        if (employeeCount > 0) {
            Swal.fire({
                title: 'Không thể xóa',
                text: `Chức vụ "${name}" đang có ${employeeCount} nhân sự đảm nhiệm. Bạn chỉ có thể chuyển trạng thái sang "Ngưng hoạt động".`,
                icon: 'warning',
                confirmButtonColor: '#4F46E5'
            });
            return;
        }

        Swal.fire({
            title: 'Ngưng sử dụng chức vụ?',
            html: `Xác nhận vô hiệu hóa chức vụ <b>${name}</b>?<br><span class="text-muted small">Dữ liệu sẽ không bị xóa vĩnh viễn khỏi hệ thống.</span>`,
            icon: 'warning',
            showCancelButton: true,
            confirmButtonColor: '#DC2626',
            cancelButtonColor: '#F9FAFB',
            confirmButtonText: 'Đồng ý',
            cancelButtonText: '<span class="text-dark">Hủy</span>',
        }).then(async (result) => {
            if (result.isConfirmed) {
                try {
                    const response = await fetch(`/hr/position/delete/${id}`, { method: 'POST' });
                    const resData = await response.json();

                    if (resData.success) {
                        Swal.fire({
                            icon: 'success',
                            title: 'Đã vô hiệu hóa!',
                            timer: 1000,
                            showConfirmButton: false
                        }).then(() => location.reload());
                    } else {
                        Swal.fire('Lỗi thao tác!', resData.message, 'error');
                    }
                } catch (error) {
                    Swal.fire('Lỗi hệ thống!', 'Không kết nối được server.', 'error');
                }
            }
        });
    }
};

document.addEventListener("DOMContentLoaded", function () {
    positionManager.init();
});