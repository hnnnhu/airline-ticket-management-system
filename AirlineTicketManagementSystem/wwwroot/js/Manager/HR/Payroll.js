const PayrollApp = {
    state: {
        month: new Date().getMonth() + 1,
        year: new Date().getFullYear(),
        dbStatus: 'Draft', // Draft, Validated, Locked
        data: [],
        alerts: [],
        expectedEmployees: 0,
        hasData: false
    },

    init() {
        this.bindEvents();
        this.loadDashboardData();
        this.loadTableData();
    },

    bindEvents() {
        document.getElementById('monthSelect').addEventListener('change', (e) => {
            this.state.month = parseInt(e.target.value);
            this.refreshAll();
        });
        document.getElementById('yearSelect').addEventListener('change', (e) => {
            this.state.year = parseInt(e.target.value);
            this.refreshAll();
        });
    },

    refreshAll() {
        this.loadDashboardData();
        this.loadTableData();
    },

    formatCurrency(amount) {
        return new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(amount);
    },

    // UX FLOW CONTROLLER
    updateWorkflowUI() {
        const steps = document.querySelectorAll('.step');
        const lines = document.querySelectorAll('.step-line');
        const btnFinalize = document.getElementById('btnFinalize');
        const guardrail = document.getElementById('lockGuardrailMsg');
        const btnSync = document.getElementById('btnSync');
        const btnValidate = document.getElementById('btnValidate');

        // Reset states
        steps.forEach(s => s.className = 'step');
        lines.forEach(l => l.className = 'step-line');

        const hasErrors = this.state.alerts.some(a => a.loaiCanhBao === 2); // 2 = Error

        // STEP 1: Draft (No data or Just created)
        if (this.state.dbStatus === 'Draft' && !this.state.hasData) {
            steps[0].classList.add('active'); // Focus Khởi tạo
            btnSync.classList.add('ds-btn-primary');
            btnSync.classList.remove('ds-btn-secondary');

            btnValidate.disabled = true;
            btnFinalize.disabled = true;
            guardrail.innerHTML = '<i class="fas fa-info-circle"></i> Vui lòng "Đồng bộ dữ liệu" để bắt đầu tính lương.';
            guardrail.style.color = "var(--gray-500)";
        }
        // STEP 2: Data exists, needs validation
        else if (this.state.dbStatus === 'Draft' && this.state.hasData) {
            steps[0].classList.add('completed');
            lines[0].classList.add('active');
            steps[1].classList.add('active'); // Focus Kiểm tra

            btnSync.classList.remove('ds-btn-primary');
            btnSync.classList.add('ds-btn-secondary');
            btnValidate.disabled = false;

            btnFinalize.disabled = true;
            if (hasErrors) {
                guardrail.innerHTML = '<i class="fas fa-engine-warning"></i> Hệ thống đang có cảnh báo/lỗi (chữ đỏ). Vui lòng khắc phục trước khi Chốt.';
                guardrail.style.color = "var(--error-700)";
            } else {
                guardrail.innerHTML = '<i class="fas fa-shield-check"></i> Hãy bấm "Chạy Kiểm Tra (Validate)" để mở khóa nút Chốt Lương.';
                guardrail.style.color = "var(--warning-700)";
            }
        }
        // STEP 3: Validated, ready to lock
        else if (this.state.dbStatus === 'Validated') {
            steps[0].classList.add('completed');
            lines[0].classList.add('active');
            steps[1].classList.add('completed');
            lines[1].classList.add('active');

            btnFinalize.disabled = false;
            btnFinalize.innerHTML = '<i class="fas fa-lock"></i> 3. Chốt Bảng Lương';
            guardrail.innerHTML = '<i class="fas fa-check-circle"></i> Dữ liệu đã hợp lệ. Sẵn sàng chốt kỳ lương.';
            guardrail.style.color = "var(--success-700)";
        }
        // STEP 4: Locked
        else if (this.state.dbStatus === 'Locked') {
            steps[0].classList.add('completed');
            lines[0].classList.add('active');
            steps[1].classList.add('completed');
            lines[1].classList.add('active');
            steps[2].classList.add('completed');

            btnSync.disabled = true;
            btnValidate.disabled = true;
            btnFinalize.disabled = true;
            btnFinalize.innerHTML = '<i class="fas fa-lock"></i> Đã Chốt Lương';
            btnFinalize.classList.remove('ds-btn-primary');
            btnFinalize.classList.add('ds-btn-secondary');
            guardrail.innerHTML = '<i class="fas fa-lock"></i> Bảng lương tháng này đã bị khóa (Read-only).';
            guardrail.style.color = "var(--success-700)";
        }
    },

    // ==========================================
    // API CALLS
    // ==========================================

    async syncData() {
        try {
            btnSync.innerHTML = '<i class="fas fa-spinner fa-spin"></i> Đang đồng bộ...';
            const res = await fetch('/Manager/hr/payroll/sync', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ thang: this.state.month, nam: this.state.year, syncChamCong: true, userId: 1 })
            });
            const json = await res.json();
            if (json.success) {
                alert(json.message);
                document.getElementById('lastSyncTime').innerText = new Date().toLocaleTimeString('vi-VN');
                this.refreshAll();
            } else {
                alert(json.message);
            }
        } catch (e) { console.error(e); }
        finally {
            btnSync.innerHTML = '<i class="fas fa-sync"></i> 1. Đồng bộ dữ liệu';
        }
    },

    async loadDashboardData() {
        try {
            const res = await fetch(`/Manager/hr/payroll/dashboard-data?thang=${this.state.month}&nam=${this.state.year}`);
            const json = await res.json();

            if (json.success) {
                const d = json.data;
                this.state.hasData = d.tongNhanVien > 0;

                // Map backend status to UI status
                if (d.trangThai === 0 || d.trangThai === 1) this.state.dbStatus = 'Draft';
                else if (d.trangThai === 2) this.state.dbStatus = 'Validated';
                else if (d.trangThai === 3) this.state.dbStatus = 'Locked';

                this.state.alerts = d.alerts || [];
                this.state.expectedEmployees = json.expectedEmployees;

                this.renderDashboard(d, json.prevData);
                this.renderAlerts();
                this.renderAnalytics(d);
                this.updateWorkflowUI();
            }
        } catch (e) { console.error(e); }
    },

    async loadTableData(searchTerm = "") {
        const payload = {
            thang: this.state.month,
            nam: this.state.year,
            pageNumber: 1, pageSize: 50,
            searchTerm: searchTerm,
            sortBy: "MaNV", isDescending: false
        };

        try {
            const res = await fetch('/Manager/hr/payroll/list', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(payload)
            });
            const json = await res.json();

            if (json.success) {
                this.state.data = json.data;
                this.renderTable();
            }
        } catch (e) { console.error(e); }
    },

    runValidation() {
        const hasErrors = this.state.alerts.some(a => a.loaiCanhBao === 2);
        if (hasErrors) {
            alert("Phát hiện lỗi nghiêm trọng (chữ đỏ). Vui lòng kiểm tra 'Trung tâm cảnh báo lỗi' và khắc phục.");
            this.state.dbStatus = 'Draft';
        } else {
            alert("Kiểm tra thành công! Dữ liệu hợp lệ, bạn có thể tiến hành chốt lương.");
            this.state.dbStatus = 'Validated';
        }
        this.updateWorkflowUI();
    },

    async submitLockPayroll() {
        const pwd = document.getElementById('lockSignature').value;
        if (!pwd) { alert("Vui lòng nhập mật khẩu xác nhận!"); return; }

        try {
            const res = await fetch('/Manager/hr/payroll/lock', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ thang: this.state.month, nam: this.state.year, userId: 1, chuKyXacNhan: pwd })
            });
            const json = await res.json();
            if (json.success) {
                alert(json.message);
                this.closeLockModal();
                this.state.dbStatus = 'Locked';
                this.refreshAll();
            } else {
                alert(json.message);
            }
        } catch (e) { console.error(e); }
    },

    // ==========================================
    // RENDERERS
    // ==========================================
    renderDashboard(data, prevData) {
        document.getElementById('kpi-net').innerText = this.formatCurrency(data.netPayout);
        document.getElementById('kpi-employees').innerText = data.tongNhanVien;
        document.getElementById('kpi-bonus').innerText = this.formatCurrency(data.tongThuong);
        document.getElementById('kpi-deduction').innerText = this.formatCurrency(data.tongKhauTru);

        // Trend calculation
        const trendEl = document.getElementById('kpi-net-trend');
        if (prevData && prevData.prevNetPayout > 0 && data.netPayout > 0) {
            const pct = ((data.netPayout - prevData.prevNetPayout) / prevData.prevNetPayout * 100).toFixed(1);
            if (pct >= 0) {
                trendEl.innerHTML = `<i class="fas fa-arrow-trend-up"></i> +${pct}% so với tháng trước`;
                trendEl.className = "kpi-trend trend-up mt-sm";
            } else {
                trendEl.innerHTML = `<i class="fas fa-arrow-trend-down"></i> ${pct}% so với tháng trước`;
                trendEl.className = "kpi-trend trend-down mt-sm";
            }
            trendEl.style.display = 'inline-flex';
        } else {
            trendEl.style.display = 'none';
        }

        // Missing employee insight
        const empInsight = document.getElementById('kpi-emp-insight');
        if (data.tongNhanVien > 0 && data.tongNhanVien < this.state.expectedEmployees) {
            empInsight.innerHTML = `<i class="fas fa-exclamation-triangle"></i> Cần: ${this.state.expectedEmployees} NV (Thiếu đồng bộ)`;
            empInsight.style.display = 'block';
        } else {
            empInsight.style.display = 'none';
        }
    },

    renderAlerts() {
        const container = document.getElementById('alertList');
        const badge = document.getElementById('alertCountBadge');
        container.innerHTML = '';

        badge.innerText = `${this.state.alerts.length} vấn đề`;
        if (this.state.alerts.length === 0) {
            badge.className = "ds-badge badge-valid";
            container.innerHTML = '<div class="empty-state caption"><i class="fas fa-check-circle text-success"></i> Không phát hiện lỗi dữ liệu.</div>';
            return;
        }

        badge.className = "ds-badge badge-error";
        this.state.alerts.forEach(a => {
            const isErr = a.loaiCanhBao === 2; // 2 = Error enum
            const cssClass = isErr ? 'ds-alert-error' : 'ds-alert-warning';
            const icon = isErr ? 'fa-circle-xmark' : 'fa-triangle-exclamation';

            container.innerHTML += `
                <div class="ds-alert ${cssClass}" onclick="PayrollApp.highlightRow(${a.maNV})">
                    <i class="fas ${icon} mt-xs"></i>
                    <div>
                        <strong>NV${a.maNV} - ${a.tenNhanVien}</strong><br>
                        <span class="caption" style="color:inherit">${a.thongDiep}</span>
                    </div>
                </div>
            `;
        });
    },

    renderTable() {
        const tbody = document.getElementById('payrollTableBody');
        document.getElementById('paginationInfo').innerText = `Hiển thị ${this.state.data.length} bản ghi`;
        tbody.innerHTML = '';

        if (this.state.data.length === 0) {
            tbody.innerHTML = `<tr><td colspan="7" class="text-center py-4 caption">Chưa có dữ liệu. Vui lòng nhấn "Đồng bộ dữ liệu".</td></tr>`;
            return;
        }

        this.state.data.forEach(r => {
            const hasErr = r.hasErrors;
            const rowClass = hasErr ? 'row-error' : '';

            let statusBadge = '';
            if (this.state.dbStatus === 'Locked') {
                statusBadge = '<span class="ds-badge badge-valid"><i class="fas fa-lock"></i> Đã Chốt</span>';
            } else if (hasErr) {
                statusBadge = '<span class="ds-badge badge-error"><i class="fas fa-exclamation-circle"></i> Lỗi</span>';
            } else {
                statusBadge = '<span class="ds-badge badge-draft"><i class="fas fa-file-pen"></i> Bản Nháp</span>';
            }

            tbody.innerHTML += `
                <tr class="${rowClass}" id="row-${r.maNV}">
                    <td><strong>NV${r.maNV}</strong></td>
                    <td><strong>${r.tenNhanVien}</strong></td>
                    <td class="text-right">${this.formatCurrency(r.luongCoBan)}</td>
                    <td class="text-right text-success">+ ${this.formatCurrency(r.thuong)}</td>
                    <td class="text-right text-danger">- ${this.formatCurrency(r.khauTru)}</td>
                    <td class="text-right"><strong class="text-primary-700">${this.formatCurrency(r.tongLuong)}</strong></td>
                    <td class="text-center">${statusBadge}</td>
                </tr>
            `;
        });
    },

    renderAnalytics(data) {
        const gross = data.tongChiPhiLuong || 1;
        const baseCost = data.tongChiPhiLuong - data.tongThuong + data.tongKhauTru;

        const pctBase = (baseCost / gross * 100) || 0;
        const pctBonus = (data.tongThuong / gross * 100) || 0;
        const pctDeduct = (data.tongKhauTru / gross * 100) || 0;

        document.getElementById('barBase').style.width = `${pctBase}%`;
        document.getElementById('barBonus').style.width = `${pctBonus}%`;
        document.getElementById('barDeduct').style.width = `${pctDeduct}%`;

        document.getElementById('pctBase').innerText = `${pctBase.toFixed(1)}%`;
        document.getElementById('pctBonus').innerText = `${pctBonus.toFixed(1)}%`;
        document.getElementById('pctDeduct').innerText = `${pctDeduct.toFixed(1)}%`;

        document.getElementById('side-gross').innerText = this.formatCurrency(baseCost);
        document.getElementById('side-bonus').innerText = this.formatCurrency(data.tongThuong);
        document.getElementById('side-deduction').innerText = this.formatCurrency(data.tongKhauTru);
        document.getElementById('side-net').innerText = this.formatCurrency(data.netPayout);
    },

    // UI Helpers
    debounceSearch() {
        clearTimeout(this.searchTimeout);
        this.searchTimeout = setTimeout(() => {
            const val = document.getElementById('searchInput').value;
            this.loadTableData(val);
        }, 400);
    },

    highlightRow(maNV) {
        const row = document.getElementById(`row-${maNV}`);
        if (row) {
            row.scrollIntoView({ behavior: 'smooth', block: 'center' });
            row.style.outline = "2px solid var(--error-500)";
            row.style.outlineOffset = "-2px";
            setTimeout(() => {
                row.style.outline = "none";
                row.style.outlineOffset = "0";
            }, 2000);
        }
    },

    showLockModal() {
        document.getElementById('modalPeriod').innerText = `Tháng ${this.state.month}/${this.state.year}`;
        document.getElementById('lockModal').style.display = 'flex';
    },

    closeLockModal() {
        document.getElementById('lockModal').style.display = 'none';
        document.getElementById('lockSignature').value = '';
    }
};

document.addEventListener('DOMContentLoaded', () => {
    PayrollApp.init();
});