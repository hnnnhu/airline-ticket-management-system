document.addEventListener('DOMContentLoaded', function () {

    // ==========================================
    // 1. GLOBAL SEARCH (Ctrl + K)
    // ==========================================
    const searchInput = document.getElementById('globalSearch');
    document.addEventListener('keydown', (e) => {
        if ((e.ctrlKey || e.metaKey) && e.key === 'k') {
            e.preventDefault();
            searchInput.focus();
        }
    });

    // ==========================================
    // 2. ROW ACTIONS NAVIGATION (Không bị trigger khi click vào nút thao tác)
    // ==========================================
    const actionableRows = document.querySelectorAll('.actionable-row');
    actionableRows.forEach(row => {
        row.addEventListener('click', function (e) {
            // Ngăn chặn nếu người dùng đang click vào các nút thao tác riêng lẻ
            if (e.target.closest('.action-btn')) return;

            const id = this.getAttribute('data-id');
            const type = this.getAttribute('data-type');
            if (!id) return;

            switch (type) {
                case 'Order':
                case 'HoaDon': window.location.href = `/Staff/OrderManagement/Detail/${id}`; break;
                case 'Customer':
                case 'KhachHang': window.location.href = `/Staff/Customer/Detail/${id}`; break;
                case 'Luong': window.location.href = `/Staff/Payroll/Index`; break;
            }
        });
    });

    // Cấu hình Tooltip chung
    const tooltip = document.getElementById('chart-tooltip');
    function showTooltip(e, text) {
        tooltip.innerHTML = text;
        tooltip.style.opacity = '1';
        tooltip.style.left = (e.pageX + 15) + 'px';
        tooltip.style.top = (e.pageY - 15) + 'px';
    }
    function hideTooltip() { tooltip.style.opacity = '0'; }

    // ==========================================
    // 3. ENTERPRISE SPARKLINE (WITH MIN/MAX HIGHLIGHT)
    // ==========================================
    const sparklineContainers = document.querySelectorAll('.sparkline-container');
    sparklineContainers.forEach(container => {
        const dataStr = container.getAttribute('data-trend');
        if (!dataStr) return;

        const data = dataStr.split(',').map(Number);
        if (data.length === 0) return;

        const isUp = container.getAttribute('data-color') === 'success';
        const strokeColor = isUp ? '#10B981' : '#EF4444';

        const width = 90; const height = 40;
        const max = Math.max(...data);
        const min = Math.min(...data);
        const range = max - min === 0 ? 1 : max - min;
        const stepX = width / (data.length - 1);

        // Tính tọa độ Line
        const pointCoords = data.map((val, index) => {
            const x = index * stepX;
            const y = height - 4 - ((val - min) / range) * (height - 8);
            return { x, y, val };
        });

        const pointsString = pointCoords.map(p => `${p.x},${p.y}`).join(' ');

        // Tìm Node Max và Min để Highlight theo Audit Spec
        const maxNode = pointCoords.find(p => p.val === max);
        const minNode = pointCoords.find(p => p.val === min);

        let svgContent = `<svg viewBox="0 0 ${width} ${height}" style="width:100%; height:100%; overflow:visible;">
            <polyline fill="none" stroke="${strokeColor}" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" points="${pointsString}" />
        `;

        // Vẽ chấm Max (Xanh lá)
        if (maxNode) svgContent += `<circle cx="${maxNode.x}" cy="${maxNode.y}" r="3" fill="#10B981" stroke="#ffffff" stroke-width="1.5" />`;
        // Vẽ chấm Min (Đỏ)
        if (minNode) svgContent += `<circle cx="${minNode.x}" cy="${minNode.y}" r="3" fill="#EF4444" stroke="#ffffff" stroke-width="1.5" />`;

        svgContent += `</svg>`;
        container.innerHTML = svgContent;

        // Tooltip cho Sparkline
        container.addEventListener('mousemove', (e) => showTooltip(e, `Max: ${max} <br> Min: ${min}`));
        container.addEventListener('mouseleave', hideTooltip);
    });

    // ==========================================
    // 4. MAIN CHART (BAR + LINE WITH TOOLTIPS)
    // ==========================================
    const mainChartContainer = document.querySelector('.native-chart-container');
    if (mainChartContainer) {
        const labels = mainChartContainer.getAttribute('data-labels').split(',');
        const revData = mainChartContainer.getAttribute('data-revenue').split(',').map(Number);
        const ordData = mainChartContainer.getAttribute('data-orders').split(',').map(Number);

        // Kích thước chuẩn
        const width = mainChartContainer.clientWidth || 700;
        const height = 240;
        const padding = { top: 20, right: 20, bottom: 20, left: 20 };

        const drawW = width - padding.left - padding.right;
        const drawH = height - padding.top - padding.bottom;

        const maxRev = Math.max(...revData) || 1;
        const maxOrd = Math.max(...ordData) || 1;
        const stepX = drawW / (labels.length - 1);
        const barWidth = Math.min(24, (drawW / labels.length) * 0.5);

        let svgContent = `<svg width="100%" height="100%" viewBox="0 0 ${width} ${height}" style="overflow:visible;">`;

        // Render Bars (Orders)
        ordData.forEach((val, i) => {
            const x = padding.left + i * stepX;
            const barH = (val / maxOrd) * drawH;
            const y = padding.top + drawH - barH;
            svgContent += `
                <g class="chart-group" data-val="Đơn hàng: ${val}" data-lbl="${labels[i]}">
                    <rect x="${x - barWidth / 2}" y="${y}" width="${barWidth}" height="${barH}" rx="4" fill="#38BDF8" opacity="0.5" class="chart-bar" />
                    <text x="${x}" y="${height}" font-size="11" fill="#64748B" font-weight="500" text-anchor="middle">${labels[i]}</text>
                </g>
            `;
        });

        // Render Line (Revenue)
        const linePoints = revData.map((val, i) => {
            const x = padding.left + i * stepX;
            const y = padding.top + drawH - ((val / maxRev) * drawH);
            return `${x},${y}`;
        }).join(' ');

        svgContent += `<polyline fill="none" stroke="#4F46E5" stroke-width="3" stroke-linecap="round" stroke-linejoin="round" points="${linePoints}" />`;

        // Render Dots (Revenue)
        revData.forEach((val, i) => {
            const x = padding.left + i * stepX;
            const y = padding.top + drawH - ((val / maxRev) * drawH);
            svgContent += `
                <circle cx="${x}" cy="${y}" r="5" fill="#ffffff" stroke="#4F46E5" stroke-width="2.5" class="chart-dot" data-val="Doanh thu: ${val.toLocaleString('vi-VN')} ₫" data-lbl="${labels[i]}" />
            `;
        });

        svgContent += `</svg>`;
        mainChartContainer.innerHTML = svgContent;

        // Bắt sự kiện Hover Tooltip cho các phần tử vẽ trong SVG
        mainChartContainer.querySelectorAll('.chart-group, .chart-dot').forEach(el => {
            el.addEventListener('mousemove', (e) => {
                const lbl = el.getAttribute('data-lbl');
                const val = el.getAttribute('data-val');
                showTooltip(e, `<strong>${lbl}</strong><br/>${val}`);
                if (el.tagName === 'rect') el.setAttribute('opacity', '0.8');
                if (el.tagName === 'circle') el.setAttribute('r', '7');
            });
            el.addEventListener('mouseleave', (e) => {
                hideTooltip();
                if (el.tagName === 'rect') el.setAttribute('opacity', '0.5');
                if (el.tagName === 'circle') el.setAttribute('r', '5');
            });
        });
    }

    // ==========================================
    // 5. ATTENDANCE TIMELINE PLACEMENT
    // ==========================================
    function timeToMinutes(timeStr) {
        if (!timeStr || timeStr === "--:--") return null;
        const parts = timeStr.split(':');
        return parseInt(parts[0]) * 60 + parseInt(parts[1]);
    }

    const startWorkDay = timeToMinutes("08:00");
    const endWorkDay = timeToMinutes("17:00");
    const workDayLength = endWorkDay - startWorkDay;

    document.querySelectorAll('.timeline-bar .marker').forEach(marker => {
        const timeStr = marker.getAttribute('data-time');
        const mins = timeToMinutes(timeStr);
        if (mins) {
            let clampedMins = Math.max(startWorkDay, Math.min(mins, endWorkDay));
            let percent = ((clampedMins - startWorkDay) / workDayLength) * 100;
            marker.style.left = `${percent}%`;
        }
    });
});