/* ========================================================
   STOCK TRANSACTION LOGIC - ENTERPRISE EDITION
   ======================================================== */
const StockManager = {
    init: function () {
        this.bindEvents();
        this.calculateTotal(); // Chạy lần đầu để reset mốc 0
    },

    bindEvents: function () {
        const self = this;

        // --- 1. Xử lý Thêm/Xóa dòng Line Items ---
        document.getElementById('btnAddRow')?.addEventListener('click', function (e) {
            e.preventDefault();
            self.addLineItem();
        });

        // Dùng event delegation cho các nút xóa dòng (vì dòng được thêm động bằng JS)
        document.addEventListener('click', function (e) {
            if (e.target.closest('.btn-remove-row')) {
                e.preventDefault();
                e.target.closest('tr').remove();
                self.reindexRows();
                self.calculateTotal();
            }
        });

        // --- 2. Xử lý tính toán Real-time khi nhập Số lượng / Đơn giá ---
        document.addEventListener('input', function (e) {
            if (e.target.classList.contains('input-qty') || e.target.classList.contains('input-price')) {
                const row = e.target.closest('tr');
                self.calculateRow(row);
                self.calculateTotal();
            }
        });

        // --- 3. Kiểm tra tồn kho Real-time (Dành riêng cho màn hình Xuất kho) ---
        document.addEventListener('change', function (e) {
            if (e.target.classList.contains('select-kho-ve')) {
                self.checkStock(e.target);
            }
        });

        // --- 4. AJAX Drawer cho màn hình xem Chi tiết giao dịch ---
        document.querySelectorAll('.btn-view-detail').forEach(btn => {
            btn.addEventListener('click', function (e) {
                e.preventDefault();
                self.openDrawer(this.href);
            });
        });

        document.getElementById('closeDrawer')?.addEventListener('click', () => this.closeDrawer());
        document.getElementById('drawerOverlay')?.addEventListener('click', () => this.closeDrawer());

        // --- 5. XỬ LÝ SUBMIT FORM (NHẬP/XUẤT) BẰNG AJAX FETCH ---
        const importForm = document.getElementById('importForm');
        if (importForm) {
            importForm.addEventListener('submit', function (e) {
                e.preventDefault();
                self.submitTransactionForm(this, '/manager/stock-transaction/create-import', 'IMPORT');
            });
        }

        const exportForm = document.getElementById('exportForm');
        if (exportForm) {
            exportForm.addEventListener('submit', function (e) {
                e.preventDefault();
                self.submitTransactionForm(this, '/manager/stock-transaction/create-export', 'EXPORT');
            });
        }
    },

    // ==========================================
    // CÁC HÀM XỬ LÝ GIAO DIỆN & TÍNH TOÁN
    // ==========================================

    addLineItem: function () {
        const tbody = document.querySelector('#lineItemsTable tbody');
        const templateNode = document.getElementById('rowTemplate');

        if (!templateNode) return;

        const template = templateNode.innerHTML;
        const temp = document.createElement('tbody');
        temp.innerHTML = template;
        const newRow = temp.firstElementChild;

        tbody.appendChild(newRow);
        this.reindexRows();
    },

    // Đánh lại chỉ mục (index) cho mảng Items gửi lên C# (Items[0], Items[1]...)
    reindexRows: function () {
        const rows = document.querySelectorAll('#lineItemsTable tbody tr');
        rows.forEach((row, index) => {
            row.querySelectorAll('input, select').forEach(input => {
                const name = input.getAttribute('name');
                if (name) {
                    // Tìm và thay thế số trong ngoặc vuông: Items[x].ThuocTinh -> Items[index].ThuocTinh
                    input.setAttribute('name', name.replace(/\[\d+\]/, `[${index}]`));
                }
            });
        });
    },

    calculateRow: function (row) {
        const qty = parseFloat(row.querySelector('.input-qty')?.value) || 0;
        const price = parseFloat(row.querySelector('.input-price')?.value) || 0;
        const totalCell = row.querySelector('.row-total');

        if (totalCell) {
            const rowTotal = qty * price;
            totalCell.textContent = new Intl.NumberFormat('vi-VN').format(rowTotal);
        }
    },

    calculateTotal: function () {
        let grandTotal = 0;
        let totalQty = 0;

        document.querySelectorAll('#lineItemsTable tbody tr').forEach(row => {
            const qty = parseFloat(row.querySelector('.input-qty')?.value) || 0;
            const price = parseFloat(row.querySelector('.input-price')?.value) || 0;
            grandTotal += (qty * price);
            totalQty += qty;
        });

        const displayTotal = document.getElementById('summaryGrandTotal');
        const displayQty = document.getElementById('summaryTotalQty');

        if (displayTotal) displayTotal.textContent = new Intl.NumberFormat('vi-VN').format(grandTotal) + ' ₫';
        if (displayQty) displayQty.textContent = totalQty;
    },

    checkStock: async function (input) {
        const maKhoVe = input.value;
        const row = input.closest('tr');
        const stockDisplay = row.querySelector('.stock-available');

        if (!maKhoVe) return;

        stockDisplay.innerHTML = '<span style="color: var(--text-muted);"><i class="fas fa-spinner fa-spin"></i> Đang check...</span>';

        try {
            const response = await fetch(`/manager/stock-transaction/api/check-stock/${maKhoVe}`);

            if (!response.ok) throw new Error("Not Found");

            const data = await response.json();

            if (data.available <= 5) {
                stockDisplay.innerHTML = `<span class="badge badge-warning" style="font-size:0.8rem;">Sắp hết: ${data.available} vé</span>`;
            } else {
                stockDisplay.innerHTML = `<span class="badge badge-success" style="font-size:0.8rem;">Tồn kho: ${data.available} vé</span>`;
            }
        } catch (error) {
            stockDisplay.innerHTML = `<span class="text-danger small"><i class="fas fa-exclamation-triangle"></i> Kho không tồn tại</span>`;
        }
    },

    openDrawer: async function (url) {
        const overlay = document.getElementById('drawerOverlay');
        const drawer = document.getElementById('erpDrawer');
        const body = document.getElementById('drawerBody');

        overlay.style.display = 'block';
        body.innerHTML = '<div style="padding: 3rem; text-align: center; color: var(--text-muted);"><i class="fas fa-circle-notch fa-spin fa-2x mb-3"></i><br/>Đang tải dữ liệu...</div>';

        setTimeout(() => drawer.classList.add('open'), 50);

        try {
            const response = await fetch(url);
            const html = await response.text();
            body.innerHTML = html;
        } catch (err) {
            body.innerHTML = '<div class="alert alert-danger m-4">Không thể tải chi tiết phiếu. Vui lòng thử lại sau.</div>';
        }
    },

    closeDrawer: function () {
        document.getElementById('erpDrawer').classList.remove('open');
        setTimeout(() => {
            document.getElementById('drawerOverlay').style.display = 'none';
        }, 400);
    },

    // ==========================================
    // 🔥 CORE LOGIC: SUBMIT DỮ LIỆU LÊN SERVER 🔥
    // ==========================================
    submitTransactionForm: async function (form, url, type) {
        const submitBtn = form.querySelector('button[type="submit"]');
        const originalBtnText = submitBtn.innerHTML;

        // 1. Lấy tất cả các dòng sản phẩm
        const rows = form.querySelectorAll('#lineItemsTable tbody tr');

        // --- VALIDATE CLIENT-SIDE TRƯỚC KHI GỬI ---
        if (rows.length === 0) {
            Swal.fire({
                icon: 'warning',
                title: 'Dữ liệu trống',
                text: 'Vui lòng thêm ít nhất 1 dòng sản phẩm trước khi lưu phiếu!'
            });
            return;
        }

        submitBtn.disabled = true;
        submitBtn.innerHTML = '<i class="fas fa-spinner fa-spin"></i> Đang xử lý...';

        try {
            const token = form.querySelector('input[name="__RequestVerificationToken"]').value;
            const payload = {
                GhiChu: form.querySelector('[name="GhiChu"]')?.value || '',
                Items: []
            };

            if (type === 'EXPORT') {
                payload.LyDoXuat = form.querySelector('[name="LyDoXuat"]')?.value || '';
            }

            // 2. Build mảng Items
            let hasValidationError = false;

            rows.forEach(row => {
                if (type === 'IMPORT') {
                    const cb = parseInt(row.querySelector('[name$=".MaChuyenBay"]').value);
                    const hang = parseInt(row.querySelector('[name$=".MaHangDichVu"]').value);

                    if (isNaN(cb) || isNaN(hang)) {
                        hasValidationError = true;
                    }

                    payload.Items.push({
                        MaChuyenBay: cb,
                        MaHangDichVu: hang,
                        SoLuong: parseInt(row.querySelector('.input-qty').value),
                        DonGiaNhap: parseFloat(row.querySelector('.input-price').value)
                    });
                } else if (type === 'EXPORT') {
                    const kho = parseInt(row.querySelector('.select-kho-ve').value);
                    if (isNaN(kho)) hasValidationError = true;

                    payload.Items.push({
                        MaKhoVe: kho,
                        SoLuong: parseInt(row.querySelector('.input-qty').value)
                    });
                }
            });

            if (hasValidationError) {
                Swal.fire('Thiếu thông tin', 'Vui lòng chọn đầy đủ Chuyến bay và Hạng dịch vụ ở tất cả các dòng!', 'error');
                submitBtn.disabled = false;
                submitBtn.innerHTML = originalBtnText;
                return;
            }

            // 3. Gửi Fetch API
            const response = await fetch(url, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    'RequestVerificationToken': token
                },
                body: JSON.stringify(payload)
            });

            const result = await response.json();

            // 4. Xử lý Giao diện sau khi Server trả kết quả
            if (result.success) {
                if (type === 'IMPORT' && result.maPhieu) {
                    // Hỏi người dùng có in PDF không bằng SweetAlert2
                    Swal.fire({
                        title: 'Thành công!',
                        text: 'Phiếu nhập kho đã được lưu. Bạn có muốn xuất/in file PDF cho phiếu này không?',
                        icon: 'success',
                        showCancelButton: true,
                        confirmButtonColor: '#2563eb',
                        cancelButtonColor: '#64748b',
                        confirmButtonText: '<i class="fas fa-print"></i> Có, In phiếu ngay',
                        cancelButtonText: 'Không, về danh sách',
                        allowOutsideClick: false
                    }).then((swalResult) => {
                        if (swalResult.isConfirmed) {
                            window.open(`/manager/stock-transaction/export-pdf/${result.maPhieu}`, '_blank');
                        }
                        window.location.href = '/manager/stock-transaction';
                    });
                } else {
                    // Case Xuất Kho (Export)
                    Swal.fire({
                        title: 'Thành công!',
                        text: result.message,
                        icon: 'success',
                        confirmButtonColor: '#2563eb'
                    }).then(() => {
                        window.location.href = '/manager/stock-transaction';
                    });
                }
            } else {
                // Backend trả về mảng lỗi hoặc chuỗi lỗi
                Swal.fire({
                    title: 'Lỗi hệ thống',
                    text: result.message,
                    icon: 'error',
                    confirmButtonColor: '#d33'
                });
                submitBtn.disabled = false;
                submitBtn.innerHTML = originalBtnText;
            }
        } catch (err) {
            Swal.fire('Mất kết nối', 'Đã xảy ra lỗi kết nối đến máy chủ. Vui lòng kiểm tra mạng và thử lại.', 'error');
            submitBtn.disabled = false;
            submitBtn.innerHTML = originalBtnText;
        }
    }
};

// Khởi chạy khi DOM sẵn sàng
document.addEventListener('DOMContentLoaded', () => StockManager.init());