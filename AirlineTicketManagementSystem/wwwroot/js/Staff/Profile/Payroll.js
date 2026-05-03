// =========================================================
// 1. SERVICES & STORE
// =========================================================
const PayrollStore = {
    state: { data: null, loading: false, error: null, isEmpty: false },
    init() {
        if (window.__INITIAL_PAYROLL_STATE__) {
            const initialData = window.__INITIAL_PAYROLL_STATE__;
            if (initialData.SystemState?.IsEmpty) this.state.isEmpty = true;
            else if (initialData.SystemState?.HasError) this.state.error = initialData.SystemState.ErrorMessage;
            else this.state.data = initialData;
        }
    },
    setLoading(loading) { this.state.loading = loading; PayrollUI.renderState(); }
};

// =========================================================
// 2. UTILS (Formatting & Animations)
// =========================================================
const Utils = {
    formatCurrency(amount) { return new Intl.NumberFormat('vi-VN').format(amount); },

    // Hiệu ứng số chạy (Count-up) mượt mà
    animateValue(id, start, end, duration) {
        const obj = document.getElementById(id);
        if (!obj) return;
        let startTimestamp = null;
        const step = (timestamp) => {
            if (!startTimestamp) startTimestamp = timestamp;
            const progress = Math.min((timestamp - startTimestamp) / duration, 1);
            // Easing function (easeOutQuart)
            const easeProgress = 1 - Math.pow(1 - progress, 4);
            obj.innerHTML = Utils.formatCurrency(Math.floor(easeProgress * (end - start) + start));
            if (progress < 1) window.requestAnimationFrame(step);
            else obj.innerHTML = Utils.formatCurrency(end);
        };
        window.requestAnimationFrame(step);
    }
};

// =========================================================
// 3. UI CONTROLLER & DATA VIZ
// =========================================================
const PayrollUI = {
    charts: {},

    init() {
        PayrollStore.init();
        this.bindEvents();
        this.renderState();
        if (PayrollStore.state.data) this.renderData();
    },

    bindEvents() {
        // Tải PDF
        const btnDownload = document.getElementById('btn-download-payslip');
        if (btnDownload) {
            btnDownload.addEventListener('click', (e) => {
                const id = e.currentTarget.dataset.id;
                window.open(`/Staff/Payroll/PrintPayslip/${id}`, '_blank');
            });
        }

        // Feature So sánh (Mock)
        const btnCompare = document.getElementById('btn-compare');
        if (btnCompare) {
            btnCompare.addEventListener('click', () => {
                document.getElementById('trendChart').scrollIntoView({ behavior: 'smooth', block: 'center' });
            });
        }

        // Filter Logic
        const reloadData = () => {
            PayrollStore.setLoading(true);
            const m = document.getElementById('month-filter').value;
            const y = document.getElementById('year-filter').value;
            window.location.href = `?month=${m}&year=${y}`;
        };
        document.getElementById('month-filter')?.addEventListener('change', reloadData);
        document.getElementById('year-filter')?.addEventListener('change', reloadData);
        document.getElementById('btn-retry-payroll')?.addEventListener('click', () => window.location.reload());
    },

    renderState() {
        const { loading, error, isEmpty } = PayrollStore.state;
        const el = (id, show) => { const e = document.getElementById(id); if (e) e.style.display = show ? 'block' : 'none'; };

        el('payroll-skeleton', loading);
        el('payroll-error', error && !loading);
        el('payroll-empty', isEmpty && !loading);
        el('payroll-content', !loading && !error && !isEmpty);
        if (error && document.getElementById('error-message')) document.getElementById('error-message').innerText = error;
    },

    renderData() {
        const data = PayrollStore.state.data;
        const sum = data.SummaryCards;
        const bk = data.Breakdown;

        if (data.History?.length > 0 && document.getElementById('btn-download-payslip')) {
            document.getElementById('btn-download-payslip').dataset.id = data.History[0].Id;
        }

        // Đổ Filters
        const mSelect = document.getElementById('month-filter');
        if (mSelect) {
            mSelect.innerHTML = Array.from({ length: 12 }, (_, i) => i + 1).map(i =>
                `<option value="${i}" ${i === data.Filter.SelectedMonth ? 'selected' : ''}>Kỳ tháng ${i < 10 ? '0' + i : i}</option>`
            ).join('');
        }
        const ySelect = document.getElementById('year-filter');
        if (ySelect && data.Filter.AvailableYears) {
            ySelect.innerHTML = data.Filter.AvailableYears.map(y =>
                `<option value="${y}" ${y === data.Filter.SelectedYear ? 'selected' : ''}>Năm ${y}</option>`
            ).join('');
        }

        // Đổ Summary & Animate Net Salary
        document.getElementById('val-gross').innerText = Utils.formatCurrency(sum.TotalGross) + ' ₫';
        document.getElementById('val-deduction').innerText = Utils.formatCurrency(sum.TotalDeductions) + ' ₫';
        document.getElementById('val-status').innerText = sum.Status;
        if (document.getElementById('mobile-val-net')) document.getElementById('mobile-val-net').innerText = Utils.formatCurrency(sum.NetSalary) + ' ₫';

        // Kích hoạt hiệu ứng số chạy trong 1.5 giây
        Utils.animateValue("val-net", 0, sum.NetSalary, 1500);

        // Đổ List Breakdown
        const renderList = (arr, isDeduct) => arr.map(x => `
            <li>
                <span class="pr-item-label">${x.Label}</span>
                <span class="pr-item-val pr-num ${isDeduct ? 'pr-text-danger' : ''}">${isDeduct ? '-' : ''} ${Utils.formatCurrency(x.Amount)} ₫</span>
            </li>`).join('');
        document.getElementById('list-earnings').innerHTML = renderList(bk.Earnings, false);
        document.getElementById('list-deductions').innerHTML = renderList(bk.Deductions, true);

        // Đổ Lịch sử Timeline ngang
        document.getElementById('history-container').innerHTML = data.History.map(h => {
            let trend = `<span class="pr-trend trend-flat">—</span>`;
            if (h.DifferenceFromLastMonth > 0) trend = `<span class="pr-trend trend-up">↑ +${Utils.formatCurrency(h.DifferenceFromLastMonth)}</span>`;
            else if (h.DifferenceFromLastMonth < 0) trend = `<span class="pr-trend trend-down">↓ ${Utils.formatCurrency(Math.abs(h.DifferenceFromLastMonth))}</span>`;
            return `
            <div class="pr-timeline-card">
                <span class="pr-tl-month">${h.MonthYear}</span>
                <div class="pr-tl-net pr-num">${Utils.formatCurrency(h.Net)} ₫</div>
                ${trend}
            </div>`;
        }).join('');

        // Vẽ Biểu Đồ
        this.renderCharts(data);
    },

    renderCharts(data) {
        if (typeof Chart === 'undefined') return; // Bỏ qua nếu CDN lỗi

        // 1. Pie Chart cho Cơ cấu thu nhập
        const pieCtx = document.getElementById('breakdownChart')?.getContext('2d');
        if (pieCtx && data.Breakdown.Earnings.length > 0) {
            if (this.charts.pie) this.charts.pie.destroy();
            this.charts.pie = new Chart(pieCtx, {
                type: 'doughnut',
                data: {
                    labels: data.Breakdown.Earnings.map(e => e.Label),
                    datasets: [{
                        data: data.Breakdown.Earnings.map(e => e.Amount),
                        backgroundColor: ['#059669', '#34D399', '#A7F3D0', '#FCD34D'],
                        borderWidth: 0,
                        hoverOffset: 4
                    }]
                },
                options: {
                    responsive: true, maintainAspectRatio: false,
                    plugins: { legend: { display: false }, tooltip: { callbacks: { label: (ctx) => ' ' + Utils.formatCurrency(ctx.raw) + ' ₫' } } },
                    cutout: '70%'
                }
            });
        }

        // 2. Line Chart cho Biến động 6 tháng
        const trendCtx = document.getElementById('trendChart')?.getContext('2d');
        if (trendCtx && data.Charts.Labels.length > 0) {
            if (this.charts.line) this.charts.line.destroy();
            // Đảo ngược mảng vì data đang từ mới nhất -> cũ nhất, trên biểu đồ cần xem từ cũ -> mới (Trái sang Phải)
            const labels = [...data.Charts.Labels].reverse();
            const netData = [...data.Charts.NetTrendData].reverse();

            this.charts.line = new Chart(trendCtx, {
                type: 'line',
                data: {
                    labels: labels,
                    datasets: [{
                        label: 'Thực lãnh',
                        data: netData,
                        borderColor: '#059669',
                        backgroundColor: 'rgba(5, 150, 105, 0.1)',
                        borderWidth: 3,
                        tension: 0.4, // Đường cong mềm mại
                        fill: true,
                        pointBackgroundColor: '#FFFFFF',
                        pointBorderColor: '#059669',
                        pointRadius: 4,
                        pointHoverRadius: 6
                    }]
                },
                options: {
                    responsive: true, maintainAspectRatio: false,
                    plugins: { legend: { display: false }, tooltip: { callbacks: { label: (ctx) => ' ' + Utils.formatCurrency(ctx.raw) + ' ₫' } } },
                    scales: {
                        y: { display: false, beginAtZero: false }, // Ẩn cột Y cho giao diện tối giản
                        x: { grid: { display: false }, ticks: { font: { family: 'Inter' } } }
                    }
                }
            });
        }
    }
};

document.addEventListener('DOMContentLoaded', () => PayrollUI.init());