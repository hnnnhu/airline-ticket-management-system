document.addEventListener("DOMContentLoaded", function () {
    if (!window.chartData) return;

    // Premium Global Config - Contrast Typography
    Chart.defaults.font.family = "'Inter', -apple-system, sans-serif";
    Chart.defaults.color = "#4B5563";
    Chart.defaults.font.size = 13;

    const chartInstances = {};

    function createChart(id, config) {
        const canvas = document.getElementById(id);
        if (!canvas) return;
        const ctx = canvas.getContext('2d');
        if (chartInstances[id]) chartInstances[id].destroy();
        chartInstances[id] = new Chart(ctx, config);
    }

    const getLabels = (dataArray) => dataArray ? dataArray.map(x => x.label || x.Label || 'N/A') : [];
    const getValues = (dataArray) => dataArray ? dataArray.map(x => x.value || x.Value || 0) : [];

    // 1. REVENUE LINE
    if (window.chartData.revenueLine?.length > 0) {
        const canvas = document.getElementById('revenueLineChart');
        if (canvas) {
            const ctx = canvas.getContext('2d');
            let gradientFill = ctx.createLinearGradient(0, 0, 0, 300);
            gradientFill.addColorStop(0, 'rgba(37, 99, 235, 0.2)');
            gradientFill.addColorStop(1, 'rgba(37, 99, 235, 0)');

            createChart('revenueLineChart', {
                type: 'line',
                data: {
                    labels: getLabels(window.chartData.revenueLine),
                    datasets: [{
                        label: 'Doanh thu (VNĐ)',
                        data: getValues(window.chartData.revenueLine),
                        borderColor: '#2563EB',
                        backgroundColor: gradientFill,
                        borderWidth: 3,
                        tension: 0.4,
                        fill: true,
                        pointBackgroundColor: '#FFFFFF',
                        pointBorderColor: '#2563EB',
                        pointBorderWidth: 2,
                        pointRadius: 4,
                        pointHoverRadius: 6
                    }]
                },
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    plugins: { legend: { display: false }, tooltip: { padding: 12 } },
                    scales: {
                        y: {
                            beginAtZero: true,
                            border: { display: true, color: '#D1D5DB', width: 1.5 },
                            grid: { borderDash: [4, 4], color: '#F3F4F6' },
                            ticks: {
                                padding: 8,
                                font: { weight: 500 },
                                callback: function (value) { return (value / 1000000) + 'M'; }
                            }
                        },
                        x: {
                            border: { display: true, color: '#D1D5DB', width: 1.5 },
                            grid: { display: false },
                            ticks: { padding: 8, font: { weight: 500 } }
                        }
                    }
                }
            });
        }
    }

    // 2. ORDER STATUS - BUBBLE CHART (Thay thế Donut bằng Bubble giao nhau)
    // 2. ORDER STATUS - BUBBLE CHART (Bản fix lỗi tràn viền và đè text)
    if (window.chartData.orderStatus?.length > 0) {
        const data = window.chartData.orderStatus;
        const total = data.reduce((sum, item) => sum + (item.value || item.Value || 0), 0);

        // Bảng màu chuẩn theo thứ tự Legend: Xanh, Vàng, Đỏ, Xám
        const themeColors = ['#10B981', '#FBBF24', '#F43F5E', '#6B7280'];

        // 1. Map dữ liệu và gắn màu sắc gốc trước khi sắp xếp
        let processData = data.map((item, index) => {
            const val = item.value || item.Value || 0;
            return {
                label: item.label || item.Label || 'N/A',
                rawVal: val,
                percentage: total > 0 ? Math.round((val / total) * 100) : 0,
                bgColor: themeColors[index % themeColors.length]
            };
        });

        // 2. QUAN TRỌNG: Sắp xếp giảm dần. 
        // Hình lớn nhất ở index 0 sẽ được Chart.js vẽ trước (nằm dưới cùng), hình nhỏ sẽ nổi lên trên.
        processData.sort((a, b) => b.rawVal - a.rawVal);

        // 3. Cấu hình tọa độ (x,y) để tạo hiệu ứng Venn Diagram
        const positions = [
            { x: 50, y: 60 }, // Vòng lớn nhất: Nằm lệch sang trái
            { x: 75, y: 75 }, // Vòng thứ 2: Nằm góc trên phải
            { x: 75, y: 45 } // Vòng thứ 3: Nằm góc dưới phải
        ];



        const bubbleData = processData.map((item, index) => {
            const pos = positions[index % positions.length];
            return {
                x: pos.x,
                y: pos.y,
                // Thu nhỏ tỷ lệ nhân để vòng tròn vừa vặn màn hình hơn
                r: item.percentage > 0 ? 25 + (item.percentage * 0.7) : 0,
                rawVal: item.rawVal,
                percentage: item.percentage,
                label: item.label,
                backgroundColor: item.bgColor
            };
        });

        // Plugin tùy chỉnh hiển thị phần trăm
        const customBubbleTextPlugin = {
            id: 'customBubbleText',
            afterDatasetsDraw(chart) {
                const ctx = chart.ctx;
                chart.data.datasets.forEach((dataset, i) => {
                    const meta = chart.getDatasetMeta(i);
                    meta.data.forEach((element, index) => {
                        const dataPoint = dataset.data[index];
                        if (dataPoint.r > 0) {
                            ctx.save();
                            ctx.fillStyle = '#ffffff';
                            // Cỡ chữ linh hoạt nhưng không bao giờ quá nhỏ hoặc quá to
                            const fontSize = Math.max(11, dataPoint.r * 0.4);
                            ctx.font = `bold ${fontSize}px Inter, sans-serif`;
                            ctx.textAlign = 'center';
                            ctx.textBaseline = 'middle';
                            ctx.fillText(dataPoint.percentage + '%', element.x, element.y);
                            ctx.restore();
                        }
                    });
                });
            }
        };

        createChart('orderStatusBubble', {
            type: 'bubble',
            data: {
                datasets: [{
                    label: 'Order Status',
                    data: bubbleData,
                    backgroundColor: bubbleData.map(d => d.backgroundColor),
                    borderWidth: 0,
                    hoverRadius: 0,
                    clip: false // Chống cắt lẹm viền nếu hình tròn chạm sát mép canvas
                }]
            },
            plugins: [customBubbleTextPlugin],
            options: {
                responsive: true,
                maintainAspectRatio: false,
                layout: {
                    padding: 20 // Padding đẩy hình vẽ vào giữa, tránh sát lề
                },
                scales: {
                    x: { display: false, min: 0, max: 100 }, // Mở rộng Scale từ 0-100 để có không gian rộng hơn
                    y: { display: false, min: 0, max: 100 }
                },
                plugins: {
                    legend: { display: false },
                    tooltip: {
                        callbacks: {
                            label: function (context) {
                                const d = context.raw;
                                return `${d.label}: ${d.rawVal} (${d.percentage}%)`;
                            }
                        }
                    }
                }
            }
        });

        // Render Legend HTML bên dưới giữ đúng thứ tự dữ liệu truyền vào gốc
        const legendContainer = document.getElementById('orderStatusLegend');
        if (legendContainer) {
            legendContainer.innerHTML = data.map((item, index) => `
                <div class="legend-item">
                    <span class="legend-dot" style="background-color: ${themeColors[index % themeColors.length]}"></span>
                    <span>${item.label || item.Label}</span>
                </div>
            `).join('');
        }
    }

    // 3. BAR (AIRLINE)
    if (window.chartData.airlineBar?.length > 0) {
        createChart('airlineBarChart', {
            type: 'bar',
            data: {
                labels: getLabels(window.chartData.airlineBar),
                datasets: [{
                    label: 'Doanh thu',
                    data: getValues(window.chartData.airlineBar),
                    backgroundColor: '#2563EB',
                    hoverBackgroundColor: '#1D4ED8',
                    borderRadius: 6,
                    barPercentage: 0.6
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: { legend: { display: false } },
                scales: {
                    y: {
                        beginAtZero: true,
                        border: { display: true, color: '#D1D5DB', width: 1.5 },
                        grid: { borderDash: [4, 4], color: '#F3F4F6' },
                        ticks: {
                            padding: 8,
                            font: { weight: 500 },
                            callback: function (value) { return (value / 1000000) + 'M'; }
                        }
                    },
                    x: {
                        border: { display: true, color: '#D1D5DB', width: 1.5 },
                        grid: { display: false },
                        ticks: { padding: 8, font: { weight: 500 } }
                    }
                }
            }
        });
    }
});