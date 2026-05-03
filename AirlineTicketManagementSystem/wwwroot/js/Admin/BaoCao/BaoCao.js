let currentModule = 'tickets';

// Cấu hình các cột cho từng Module (Map chính xác với Properties trong ViewModels của C#)
const tableConfigs = {
    tickets: [
        { key: 'ticketCode', label: 'Mã Vé' },
        { key: 'flightInfo', label: 'Chuyến Bay' },
        { key: 'seatClass', label: 'Hạng Ghế' },
        { key: 'importDate', label: 'Ngày Nhập', format: 'date' },
        { key: 'costPrice', label: 'Giá Vốn', format: 'currency' },
        { key: 'sellDate', label: 'Ngày Bán', format: 'date' },
        { key: 'sellPrice', label: 'Giá Bán', format: 'currency' },
        { key: 'sellerName', label: 'Người Bán' },
        { key: 'status', label: 'Trạng Thái', format: 'badge' }
    ],
    inventory: [
        { key: 'receiptCode', label: 'Mã Phiếu' },
        { key: 'transactionType', label: 'Loại GD' },
        { key: 'totalQuantity', label: 'Số Lượng' },
        { key: 'transactionDate', label: 'Ngày Thực Hiện', format: 'date' },
        { key: 'actorName', label: 'Người Phụ Trách' },
        { key: 'reason', label: 'Ghi Chú' },
        { key: 'status', label: 'Trạng Thái' }
    ],
    payroll: [
        { key: 'employeeId', label: 'Mã NV' },
        { key: 'employeeName', label: 'Tên Nhân Viên' },
        { key: 'department', label: 'Phòng Ban' },
        { key: 'baseSalary', label: 'Lương Cơ Bản', format: 'currency' },
        { key: 'bonus', label: 'Thưởng', format: 'currency' },
        { key: 'deductions', label: 'Khấu Trừ', format: 'currency' },
        { key: 'ticketsSold', label: 'Số Vé Bán' },
        { key: 'totalSalary', label: 'Thực Nhận', format: 'currency', isBold: true },
        { key: 'status', label: 'Trạng Thái', format: 'badge' }
    ]
};

document.addEventListener('DOMContentLoaded', () => {
    // Set default dates (Đầu tháng đến hiện tại)
    const date = new Date();
    document.getElementById('fromDate').value = new Date(date.getFullYear(), date.getMonth(), 1).toISOString().split('T')[0];
    document.getElementById('toDate').value = date.toISOString().split('T')[0];

    loadData();
});

// Chuyển đổi Tab và Form lọc
function switchTab(moduleName) {
    currentModule = moduleName;

    // Đổi style Tab
    document.querySelectorAll('.tab-btn').forEach(btn => btn.classList.remove('active'));
    document.querySelector(`.tab-btn[data-tab="${moduleName}"]`).classList.add('active');

    // Ẩn/Hiện Filters tương ứng
    document.querySelectorAll('.module-filter').forEach(el => el.style.display = 'none');
    document.getElementById(`filter-${moduleName}`).style.display = 'flex';

    loadData();
}

function clearFilters() {
    document.querySelectorAll('.filter-section input:not([type="date"]), .filter-section select').forEach(el => el.value = '');
    loadData();
}

// Xây dựng QueryString từ các ô input
function buildQueryString() {
    const params = new URLSearchParams();

    const fromDate = document.getElementById('fromDate').value;
    const toDate = document.getElementById('toDate').value;
    if (fromDate) params.append('FromDate', fromDate);
    if (toDate) params.append('ToDate', toDate);

    if (currentModule === 'tickets') {
        params.append('DateFilterType', document.getElementById('tkDateType').value);
        if (document.getElementById('tkCode').value) params.append('TicketCode', document.getElementById('tkCode').value);
        if (document.getElementById('tkStatus').value) params.append('Statuses', document.getElementById('tkStatus').value);
    }
    else if (currentModule === 'inventory') {
        if (document.getElementById('invCode').value) params.append('ReceiptCode', document.getElementById('invCode').value);
        if (document.getElementById('invType').value) params.append('TransactionType', document.getElementById('invType').value);
    }
    else if (currentModule === 'payroll') {
        // Form này dùng Month/Year thay vì full Date theo ViewModel
        if (fromDate) {
            const d = new Date(fromDate);
            params.append('Month', d.getMonth() + 1);
            params.append('Year', d.getFullYear());
        }
        if (document.getElementById('prEmpId').value) params.append('EmployeeId', document.getElementById('prEmpId').value);
        if (document.getElementById('prMinSalary').value) params.append('MinSalary', document.getElementById('prMinSalary').value);
    }

    return params.toString();
}

// Gọi API và Render Bảng
async function loadData() {
    const loading = document.getElementById('loadingIndicator');
    const emptyState = document.getElementById('emptyState');
    const tableBody = document.getElementById('tableBody');

    loading.style.display = 'flex';
    emptyState.style.display = 'none';
    tableBody.innerHTML = '';

    renderTableHeader();

    try {
        let endpoint = currentModule === 'inventory' ? 'inventory-movements' : currentModule;
        const query = buildQueryString();
        const response = await fetch(`/api/admin/baocao/${endpoint}?${query}`);
        const result = await response.json();

        if (result.isSuccess && result.data && result.data.length > 0) {
            renderTableBody(result.data);
        } else {
            emptyState.style.display = 'flex';
        }
    } catch (error) {
        console.error("Lỗi tải dữ liệu:", error);
        alert("Có lỗi xảy ra khi tải dữ liệu từ máy chủ.");
    } finally {
        loading.style.display = 'none';
    }
}

// Render Tiêu đề cột
function renderTableHeader() {
    const thead = document.getElementById('tableHead');
    const config = tableConfigs[currentModule];
    let html = '<tr>';
    config.forEach(col => {
        html += `<th>${col.label}</th>`;
    });
    html += '</tr>';
    thead.innerHTML = html;
}

// Render Nội dung
function renderTableBody(dataList) {
    const tbody = document.getElementById('tableBody');
    const config = tableConfigs[currentModule];
    let html = '';

    dataList.forEach(row => {
        html += '<tr>';
        config.forEach(col => {
            let value = row[col.key];
            let displayValue = value;

            if (value === null || value === undefined) {
                displayValue = '-';
            } else if (col.format === 'currency') {
                displayValue = new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(value);
            } else if (col.format === 'date') {
                displayValue = new Date(value).toLocaleDateString('vi-VN');
            } else if (col.format === 'badge') {
                let badgeClass = 'badge-neutral';
                if (value === 'Đã bán' || value === 'DaThanhToan' || value === 'Active') badgeClass = 'badge-success';
                if (value === 'Chưa bán' || value === 'Pending') badgeClass = 'badge-warning';
                displayValue = `<span class="badge ${badgeClass}">${value}</span>`;
            }

            let style = col.isBold ? 'font-weight: 600; color: var(--primary);' : '';
            html += `<td style="${style}">${displayValue}</td>`;
        });
        html += '</tr>';
    });

    tbody.innerHTML = html;
}

// Gọi API Xuất Excel
async function exportExcel() {
    const requestData = {
        ModuleName: currentModule,
        Format: "Excel",
        Scope: "CurrentFilter",
        SelectedColumns: tableConfigs[currentModule].map(c => c.label),
        CurrentFilterJson: buildQueryString() // Gửi query string thay vì Json để server tự parse nếu cần
    };

    try {
        const response = await fetch('/api/admin/baocao/export', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(requestData)
        });

        if (response.ok) {
            const blob = await response.blob();
            const url = window.URL.createObjectURL(blob);
            const a = document.createElement('a');
            a.href = url;
            a.download = `BaoCao_${currentModule}_${new Date().getTime()}.xlsx`;
            document.body.appendChild(a);
            a.click();
            window.URL.revokeObjectURL(url);
            a.remove();
        } else {
            alert("Lỗi khi xuất file Excel.");
        }
    } catch (error) {
        console.error("Lỗi Export:", error);
    }
}