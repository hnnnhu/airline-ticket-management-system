document.addEventListener("DOMContentLoaded", function () {

    // ================= VALIDATE DATA =================
    const data = window.rawData;
    if (!data) {
        console.error("AeroGate Error: window.rawData is missing!");
        return;
    }

    // ================= CONSTANTS =================
    const COLORS = {
        primary: '#2563EB',      // Revenue
        success: '#10B981',      // Positive
        warning: '#F59E0B',      // Warning
        danger: '#EF4444',       // Negative
        purple: '#7C3AED',       // Fill rate
        pink: '#DB2777',         // Users
        gray: '#94A3B8',         // Neutral
        text: '#0F172A'
    };

    // ================= SAFE DATA =================
    const revenue7Days = data.revenue7Days?.length ? data.revenue7Days : [5, 10, 8, 12, 7, 14, 9];
    const userData = data.userGrowth7Days?.length ? data.userGrowth7Days : [2, 5, 3, 6, 4, 8, 10];
    const sold = data.sold || 1;
    const empty = data.empty || 1;

    // ================= SAFE CHART WRAPPER =================
    function safeChart(id, config) {
        const canvas = document.getElementById(id);
        if (!canvas) return;

        const ctx = canvas.getContext("2d");

        if (canvas._chart) {
            canvas._chart.destroy();
        }

        canvas._chart = new Chart(ctx, config);
    }

    // =====================================================
    // 1. MINI CHARTS (KPI)
    // =====================================================

    // --- Doanh thu ---
    safeChart("sparkRevenue", {
        type: "line",
        data: {
            labels: revenue7Days.map((_, i) => i + 1),
            datasets: [{
                data: revenue7Days,
                borderColor: "#10B981",
                backgroundColor: "rgba(16,185,129,0.2)",
                fill: true,
                tension: 0.4,
                pointRadius: 0
            }]
        },
        options: {
            maintainAspectRatio: false,
            plugins: { legend: { display: false }, tooltip: { enabled: false } },
            scales: { x: { display: false }, y: { display: false } }
        }
    });

    // --- Fill Rate ---
    safeChart("miniFillRate", {
        type: "doughnut",
        data: {
            datasets: [{
                data: [sold, empty],
                backgroundColor: [
                    COLORS.purple,
                    "rgba(124,58,237,0.15)"
                ],
                borderWidth: 0
            }]
        },
        options: {
            cutout: "75%",
            plugins: { legend: { display: false }, tooltip: { enabled: false } }
        }
    });

    // --- Profit ---
    const profitColor = data.profit >= 0 ? COLORS.success : COLORS.danger;

    safeChart("miniProfit", {
        type: "bar",
        data: {
            labels: revenue7Days.map((_, i) => i + 1),
            datasets: [{
                data: revenue7Days,
                backgroundColor: profitColor,
                borderRadius: 4,
                barPercentage: 0.6
            }]
        },
        options: {
            plugins: { legend: { display: false }, tooltip: { enabled: false } },
            scales: { x: { display: false }, y: { display: false } }
        }
    });

    // --- User Growth ---
    safeChart("miniUserGrowth", {
        type: "bar",
        data: {
            labels: userData.map((_, i) => i + 1),
            datasets: [{
                data: userData,
                backgroundColor: COLORS.pink,
                borderRadius: 4,
                barPercentage: 0.6
            }]
        },
        options: {
            plugins: { legend: { display: false }, tooltip: { enabled: false } },
            scales: { x: { display: false }, y: { display: false } }
        }
    });

    // =====================================================
    // 2. CHART CHÍNH - DOANH THU
    // =====================================================

    const ctx1 = document.getElementById('dailyRevenueChart');
    if (ctx1) {
        const revenue = data.dailyRevenue || [];

        const movingAvg = revenue.map((_, i, arr) => {
            const start = Math.max(0, i - 6);
            const subset = arr.slice(start, i + 1);
            return subset.reduce((a, b) => a + b, 0) / subset.length;
        });

        const target = revenue.map(() => 12000000);

        new Chart(ctx1, {
            data: {
                labels: data.labels || [],
                datasets: [
                    {
                        type: 'bar',
                        label: 'Doanh thu',
                        data: revenue,
                        backgroundColor: 'rgba(148,163,184,0.35)', // nhẹ hơn
                        borderRadius: 6,
                        barPercentage: 0.7
                    },
                    {
                        type: 'line',
                        label: 'Xu hướng',
                        data: movingAvg,
                        borderColor: COLORS.primary,
                        borderWidth: 2.5,
                        tension: 0.4,
                        pointRadius: 0,
                        fill: true,
                        backgroundColor: 'rgba(37,99,235,0.08)'
                    }
                ]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                interaction: { mode: 'index', intersect: false },

                plugins: {
                    legend: {
                        position: 'top',
                        labels: {
                            color: COLORS.text,
                            font: { size: 12, weight: '600' }
                        }
                    },
                    tooltip: {
                        backgroundColor: '#0f172a',
                        padding: 10,
                        titleFont: { size: 13 },
                        bodyFont: { size: 12 }
                    }
                },

                scales: {
                    x: {
                        grid: { display: false },
                        ticks: { color: '#64748b', font: { size: 11 } }
                    },
                    y: {
                        grid: { color: 'rgba(148,163,184,0.2)' },
                        ticks: { color: '#64748b' }
                    }
                }
            }
        });

    }

    // =====================================================
    // 3. DONUT - CƠ CẤU DOANH THU
    // =====================================================

    const ctx2 = document.getElementById('classRevenueChart');
    if (ctx2) {
        const values = [
            (data.revHN || []).reduce((a, b) => a + b, 0),
            (data.revTG || []).reduce((a, b) => a + b, 0),
            (data.revPTCC || []).reduce((a, b) => a + b, 0),
            (data.revPT || []).reduce((a, b) => a + b, 0)
        ];

        const total = values.reduce((a, b) => a + b, 0);

        new Chart(ctx2, {
            type: 'doughnut',
            data: {
                labels: ['Hạng Nhất', 'Thương gia', 'PTCC', 'Phổ thông'],
                datasets: [{
                    data: values,
                    backgroundColor: [
                        COLORS.primary,
                        COLORS.warning,
                        COLORS.success,
                        COLORS.danger
                    ],
                    borderWidth: 0
                }]
            },
            options: {
                cutout: '75%',
                plugins: {
                    legend: {
                        position: 'bottom',
                        labels: { usePointStyle: true }
                    }
                }
            }
        });

        const totalEl = document.getElementById('radialTotalValue');
        if (totalEl) totalEl.innerText = (total / 1_000_000).toFixed(1) + "M";
    }

    // =====================================================
    // 4. PIE - TỶ LỆ BÁN VÉ
    // =====================================================

    const ctx3 = document.getElementById('ticketStatusChart');
    if (ctx3) {
        new Chart(ctx3, {
            type: 'doughnut',
            data: {
                labels: ['Đã bán', 'Còn trống'],
                datasets: [{
                    data: [sold, empty],
                    backgroundColor: [COLORS.purple, COLORS.success],
                    borderWidth: 2
                }]
            },
            options: {
                cutout: '70%',
                responsive: true
            }
        });
    }

});