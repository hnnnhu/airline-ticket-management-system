document.addEventListener("DOMContentLoaded", () => {
    startRealtimeClock();
    fetchGPSLocation();
});

function startRealtimeClock() {
    const clockElement = document.getElementById("realtimeClock");
    if (!clockElement) return;

    setInterval(() => {
        const now = new Date();
        clockElement.innerText = now.toLocaleTimeString('vi-VN', {
            hour12: false,
            hour: '2-digit',
            minute: '2-digit',
            second: '2-digit'
        });
    }, 1000);
}

function fetchGPSLocation() {
    const gpsElement = document.getElementById("gpsLocation");
    if (!gpsElement) return;

    if ("geolocation" in navigator) {
        navigator.geolocation.getCurrentPosition(
            (position) => {
                const lat = position.coords.latitude.toFixed(6);
                const lng = position.coords.longitude.toFixed(6);
                gpsElement.innerHTML = `<span style="color: #10B981;"><i class="fa-solid fa-location-crosshairs"></i> Đã xác định: ${lat}, ${lng}</span>`;
            },
            (error) => {
                gpsElement.innerHTML = `<span style="color: #F59E0B;"><i class="fa-solid fa-triangle-exclamation"></i> Chưa bật định vị GPS</span>`;
            }
        );
    } else {
        gpsElement.innerText = "Không hỗ trợ định vị.";
    }
}

/**
 * Điều hướng giao diện Tabs
 */
function switchTab(tabName) {
    document.getElementById('btnTabToday').classList.remove('active');
    document.getElementById('btnTabHistory').classList.remove('active');

    document.getElementById('tabToday').style.display = 'none';
    document.getElementById('tabHistory').style.display = 'none';

    if (tabName === 'today') {
        document.getElementById('btnTabToday').classList.add('active');
        document.getElementById('tabToday').style.display = 'block';
    } else {
        document.getElementById('btnTabHistory').classList.add('active');
        document.getElementById('tabHistory').style.display = 'block';
    }
}

/**
 * Submit Chấm công
 */
async function handleAttendance() {
    const btn = document.getElementById("btnAction");
    if (!btn || btn.disabled) return;

    const apiUrl = btn.getAttribute("data-url");
    const tokenInput = document.querySelector('input[name="__RequestVerificationToken"]');

    if (!apiUrl) return;

    if (!tokenInput) {
        Swal.fire('Lỗi bảo mật', 'Thiếu mã Token. Vui lòng tải lại trang.', 'error');
        return;
    }

    const originalContent = btn.innerHTML;
    btn.disabled = true;
    btn.innerHTML = `<div class="btn-content"><i class="fa-solid fa-spinner fa-spin btn-icon"></i><span class="btn-label">ĐANG XỬ LÝ...</span></div>`;

    try {
        const response = await fetch(apiUrl, {
            method: 'POST',
            headers: {
                'RequestVerificationToken': tokenInput.value,
                'Content-Type': 'application/json'
            },
            credentials: 'same-origin'
        });

        if (!response.ok) throw new Error("Lỗi hệ thống.");

        const result = await response.json();

        if (result.success) {
            if (navigator.vibrate) navigator.vibrate(200);
            await Swal.fire({ icon: 'success', title: 'Thành công!', text: result.message, timer: 2000, showConfirmButton: false });
            window.location.reload();
        } else {
            Swal.fire({ icon: 'error', title: 'Thất bại', text: result.message });
            btn.disabled = false;
            btn.innerHTML = originalContent;
        }

    } catch (error) {
        Swal.fire({ icon: 'error', title: 'Lỗi', text: 'Không thể kết nối máy chủ.' });
        btn.disabled = false;
        btn.innerHTML = originalContent;
    }
}

/**
 * Tải dữ liệu Lịch sử bằng AJAX
 */
async function fetchHistoryData() {
    const month = document.getElementById('filterMonth').value;
    const year = document.getElementById('filterYear').value;
    const container = document.getElementById('historyContainer');

    container.innerHTML = '<div class="history-loader"><i class="fa-solid fa-spinner fa-spin"></i></div>';

    try {
        const response = await fetch(`/Staff/AttendanceDashboard/GetHistoryData?month=${month}&year=${year}`);
        const result = await response.json();

        if (result.success) {
            document.getElementById('lblTongNgay').innerText = result.tongSoNgay;
            document.getElementById('lblTongTre').innerText = result.tongSoTre;

            // Format format kiểu 0,1 h thay vì 0.1 nếu cần
            let tongGioStr = result.tongSoGio.toString().replace('.', ',');
            document.getElementById('lblTongGio').innerText = tongGioStr + ' h';

            if (result.data && result.data.length > 0) {
                let htmlStr = '';
                result.data.forEach(item => {

                    // Logic màu sắc chuẩn thiết kế
                    let badgeClass = "bg-gray-100 text-gray-700"; // Mặc định Hoàn tất / Chưa check-out
                    if (item.trangThai.includes("Hợp lệ")) badgeClass = "bg-green-100 text-success";
                    else if (item.trangThai.includes("Trễ") || item.trangThai.includes("sớm")) badgeClass = "bg-orange-100 text-warning";
                    else if (item.trangThai.includes("Quên")) badgeClass = "bg-red-100 text-danger";
                    else if (item.trangThai.includes("Nghỉ")) badgeClass = "bg-blue-100 text-primary";

                    htmlStr += `
                        <div class="history-item-card">
                            <div class="history-date">
                                <span class="day">${item.ngayFormatted}</span>
                                <span class="weekday">${item.thuFormatted}</span>
                            </div>
                            <div class="history-details">
                                <div class="time-row">
                                    <span class="time-block">Vào: <strong>${item.gioVaoFormatted}</strong></span>
                                    <span class="time-block">Ra: <strong>${item.gioRaFormatted}</strong></span>
                                </div>
                                <span class="att-badge ${badgeClass}">${item.trangThai}</span>
                            </div>
                        </div>
                    `;
                });
                container.innerHTML = htmlStr;
            } else {
                container.innerHTML = '<div class="empty-state">Không có dữ liệu chấm công trong tháng này.</div>';
            }
        } else {
            container.innerHTML = `<div class="empty-state text-danger">Lỗi: ${result.message}</div>`;
        }
    } catch (error) {
        container.innerHTML = '<div class="empty-state text-danger">Lỗi kết nối mạng!</div>';
    }
}