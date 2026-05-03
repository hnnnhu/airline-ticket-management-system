const PromoJS = {
    // 1. Debounce Search
    initSearchDebounce: function () {
        let timeout = null;
        const searchInput = document.getElementById('searchInput');
        if (searchInput) {
            searchInput.addEventListener('keyup', function (e) {
                clearTimeout(timeout);
                timeout = setTimeout(function () {
                    document.getElementById('filterForm').submit();
                }, 500);
            });
        }
    },

    // 2. Sorting
    sort: function (columnName) {
        const urlParams = new URLSearchParams(window.location.search);
        let direction = urlParams.get('SortDirection') === 'Ascending' ? 'Descending' : 'Ascending';
        urlParams.set('SortBy', columnName);
        urlParams.set('SortDirection', direction);
        window.location.href = window.location.pathname + '?' + urlParams.toString();
    },

    // 3. Quản lý Thanh Bulk Action
    toggleSelectAll: function (source) {
        const checkboxes = document.querySelectorAll('.row-checkbox');
        checkboxes.forEach(cb => cb.checked = source.checked);
        this.updateBulkBar();
    },

    updateBulkBar: function () {
        const checkboxes = document.querySelectorAll('.row-checkbox:checked');
        const count = checkboxes.length;
        const bulkBar = document.getElementById('bulkActionBar');
        const countNum = document.getElementById('countNum');

        if (count > 0) {
            countNum.innerText = count;
            bulkBar.classList.add('show');
        } else {
            bulkBar.classList.remove('show');
            document.getElementById('selectAll').checked = false;
        }
    },

    clearSelection: function () {
        document.getElementById('selectAll').checked = false;
        this.toggleSelectAll({ checked: false });
    },

    // 4. Bulk Actions kèm SweetAlert2
    bulkAction: function (actionType) {
        const selectedIds = Array.from(document.querySelectorAll('.row-checkbox:checked')).map(cb => parseInt(cb.value));

        let actionText = actionType === 'Activate' ? 'kích hoạt' : actionType === 'Disable' ? 'tạm dừng' : 'XÓA';
        let actionColor = actionType === 'Delete' ? '#DC2626' : '#2563EB';

        Swal.fire({
            title: `Xác nhận ${actionText}?`,
            text: `Bạn đang thao tác trên ${selectedIds.length} chương trình khuyến mãi.`,
            icon: actionType === 'Delete' ? 'warning' : 'info',
            showCancelButton: true,
            confirmButtonColor: actionColor,
            cancelButtonColor: '#64748B',
            confirmButtonText: `Đồng ý ${actionText}`,
            cancelButtonText: 'Hủy bỏ'
        }).then((result) => {
            if (result.isConfirmed) {
                Swal.fire({ title: 'Đang xử lý...', allowOutsideClick: false, didOpen: () => { Swal.showLoading() } });

                fetch('/Manager/Promotions/BulkAction', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ PromotionIds: selectedIds, Action: actionType })
                })
                    .then(res => res.json())
                    .then(data => {
                        if (data.success) {
                            Swal.fire('Thành công!', `Đã ${actionText} thành công.`, 'success')
                                .then(() => location.reload());
                        } else {
                            Swal.fire('Lỗi!', 'Có lỗi xảy ra trong quá trình xử lý.', 'error');
                        }
                    })
                    .catch(() => Swal.fire('Lỗi!', 'Mất kết nối tới máy chủ.', 'error'));
            }
        });
    },

    deleteSingle: function (id) {
        this.clearSelection();
        const targetCheckbox = document.querySelector(`.row-checkbox[value="${id}"]`);
        if (targetCheckbox) targetCheckbox.checked = true;
        this.bulkAction('Delete');
    },

    // 5. Cập nhật trạng thái Optimistic UI (Cập nhật sang Pill Badge)
    toggleStatus: function (id, currentStatus) {
        let newStatus = currentStatus === 'Active' ? 'Disabled' : 'Active';
        let newStatusText = newStatus === 'Active' ? 'Đang hoạt động' : 'Tạm dừng';

        let badge = document.getElementById(`status-badge-${id}`);
        // Cập nhật class theo chuẩn Pill mới
        badge.className = `badge-pill pill-${newStatus.toLowerCase()}`;
        badge.innerText = newStatusText;

        fetch('/Manager/Promotions/BulkAction', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ PromotionIds: [id], Action: newStatus === 'Active' ? 'Activate' : 'Disable' })
        }).then(res => res.json())
            .then(data => {
                if (data.success) {
                    const Toast = Swal.mixin({ toast: true, position: 'top-end', showConfirmButton: false, timer: 2000 });
                    Toast.fire({ icon: 'success', title: 'Cập nhật trạng thái thành công' });
                }
            });
    },

    // 6. Quản lý Modal
    openModal: function (id) {
        const modal = document.getElementById(id);
        modal.classList.add('show');
        document.body.style.overflow = 'hidden';
    },

    closeModal: function (id) {
        const modal = document.getElementById(id);
        modal.classList.remove('show');
        document.body.style.overflow = 'auto';
    },

    // 7. Validate Form
    validateForm: function () {
        let isValid = true;

        const type = document.getElementById('LoaiKhuyenMai').value;
        const value = parseFloat(document.getElementById('GiaTri').value);
        if (type === 'DiscountPercent' && value > 100) {
            document.getElementById('valueError').classList.add('show');
            isValid = false;
        } else {
            document.getElementById('valueError').classList.remove('show');
        }

        const start = document.getElementById('NgayBatDau').value;
        const end = document.getElementById('NgayKetThuc').value;
        if (start && end && new Date(end) <= new Date(start)) {
            document.getElementById('dateError').classList.add('show');
            isValid = false;
        } else {
            document.getElementById('dateError').classList.remove('show');
        }

        return isValid;
    }
};

document.addEventListener("DOMContentLoaded", function () {
    PromoJS.initSearchDebounce();
});