const app = {
    init() {
        this.generateDataDrivenCharts();
        this.setupCheckboxes();
    },

    // 1. Chart
    generateDataDrivenCharts() {
        const charts = document.querySelectorAll('.kpi-chart');
        charts.forEach(container => {
            container.innerHTML = '';
            const actualValue = parseInt(container.getAttribute('data-value')) || 0;
            const barsCount = 14; 
            for (let i = 0; i < barsCount; i++) {
                let height = actualValue === 0 ? 5 : (i === barsCount - 1 ? 100 : Math.floor(Math.random() * 40) + 20);
                if (container.classList.contains('chart-primary') && actualValue > 0) height = 30 + (i * 4) + (Math.random() * 10); 
                const bar = document.createElement('div');
                bar.className = 'bar';
                bar.style.height = `${height}%`;
                bar.style.animationDelay = `${i * 0.05}s`;
                container.appendChild(bar);
            }
        });
    },

    // 2. Checkbox
    setupCheckboxes() {
        const selectAll = document.getElementById('selectAll');
        if (selectAll) {
            selectAll.addEventListener('change', (e) => {
                document.querySelectorAll('.row-checkbox').forEach(cb => {
                    cb.checked = e.target.checked;
                    cb.closest('tr').style.backgroundColor = e.target.checked ? '#EFF6FF' : '';
                });
            });
        }
    },

    // 3. Create Account Toggle (Form.cshtml)
    toggleAccountFields() {
        const isChecked = document.getElementById('chkTaoTaiKhoan').checked;
        document.querySelectorAll('.account-field').forEach(f => {
            if (isChecked) {
                f.classList.remove('d-none');
                f.querySelector('input').setAttribute('required', 'required');
            } else {
                f.classList.add('d-none');
                f.querySelector('input').removeAttribute('required');
            }
        });
    },

    // 4. Tab Switcher (Details.cshtml)
    switchTab(tabId, element) {
        document.querySelectorAll('.tab-btn').forEach(btn => btn.classList.remove('active'));
        document.querySelectorAll('.tab-pane').forEach(pane => pane.classList.add('d-none'));
        element.classList.add('active');
        document.getElementById(`tab-${tabId}`).classList.remove('d-none');
    },

    // 5. Mở Modal Import
    openImportModal() { document.getElementById('importModal').classList.add('open'); document.getElementById('modalBackdrop').classList.add('show'); },
    closeAllModals() { document.querySelectorAll('.modal').forEach(m => m.classList.remove('open')); document.getElementById('modalBackdrop').classList.remove('show'); },

    // 6. XÓA NHÂN VIÊN AJAX
    // 6. XÓA NHÂN VIÊN AJAX
    deleteEmployee(id, name) {
        Swal.fire({
            title: 'Xác nhận xóa?',
            text: `Bạn sắp xóa nhân sự "${name}". Hành động này không thể hoàn tác!`,
            icon: 'warning',
            showCancelButton: true,
            confirmButtonColor: '#EF4444',
            cancelButtonColor: '#6B7280',
            confirmButtonText: 'Vâng, xóa ngay!',
            cancelButtonText: 'Hủy'
        }).then((result) => {
            if (result.isConfirmed) {
                // Hiển thị loading trong lúc đợi Server xóa
                Swal.fire({
                    title: 'Đang xử lý...',
                    allowOutsideClick: false,
                    didOpen: () => { Swal.showLoading() }
                });

                fetch(`/hr/employees/${id}/delete`, {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' }
                })
                    .then(res => res.json())
                    .then(data => {
                        if (data.success) {
                            // HIỂN THỊ THÔNG BÁO XÓA THÀNH CÔNG VÀ RELOAD TRANG
                            Swal.fire({
                                title: 'Đã xóa!',
                                text: data.message,
                                icon: 'success',
                                confirmButtonColor: '#2563EB'
                            }).then(() => {
                                window.location.reload();
                            });
                        } else {
                            // Bắt lỗi ràng buộc (Ví dụ: không cho xóa vì đã có hóa đơn)
                            Swal.fire({
                                title: 'Không thể xóa!',
                                text: data.message,
                                icon: 'error',
                                confirmButtonColor: '#2563EB'
                            });
                        }
                    })
                    .catch(error => {
                        Swal.fire('Lỗi hệ thống', 'Có lỗi xảy ra khi kết nối đến máy chủ', 'error');
                    });
            }
        });
    }
};

document.addEventListener('DOMContentLoaded', () => app.init());