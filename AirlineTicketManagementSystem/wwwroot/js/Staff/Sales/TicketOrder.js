// ==========================================
// 1. CẤU HÌNH & TRẠNG THÁI (STATE)
// ==========================================
const STORAGE_KEY = 'FlightBookingWizardState';
const TOTAL_STEPS = 5;

// Cấu trúc State chuẩn hóa để khớp 100% với TicketOrderViewModel của C#
let orderState = {
    currentStep: 1,

    // Các biến dùng cho tính toán UI
    SoLuongHanhKhach: 1,
    TotalBaseFare: 0,
    ThuePhi: 0,
    TotalPayable: 0,

    // GÓI DỮ LIỆU ĐỂ GỬI LÊN BACKEND (Khớp với C# Model)
    FlightConfirm: null,
    PassengerInfo: null,
    Step4_Checkout: null,

    // Dữ liệu tạm để hiển thị giao diện (không gửi lên server)
    DisplayInfo: {
        AirlineName: "",
        TuyenBay: "",
        DepTime: "",
        ArrTime: "",
        DepDate: "",
        Duration: "",
        TenDi: "",
        TenDen: ""
    }
};

let currentFlightsList = []; // Biến toàn cục lưu danh sách vé đang hiển thị

// ==========================================
// 2. KHỞI TẠO (INIT)
// ==========================================
document.addEventListener("DOMContentLoaded", () => {
    loadState();

    if (orderState.currentStep === 1) {
        goToStep(1, true);
    }

    // Xử lý nút Stepper
    document.querySelectorAll('.step').forEach(stepEl => {
        stepEl.addEventListener('click', function () {
            let target = parseInt(this.getAttribute('data-step'));
            // Chỉ cho phép lùi bước, hoặc tiến bước nếu form đã hợp lệ
            if (target < orderState.currentStep) {
                goToStep(target, true);
            }
        });
    });

    // Tự động đóng dropdown suggest
    document.addEventListener("click", e => {
        if (!e.target.closest('.field-group')) {
            toggleSuggest('', false);
        }
    });
});

// ==========================================
// 3. QUẢN LÝ TRẠNG THÁI (SESSION STORAGE)
// ==========================================
function loadState() {
    const saved = sessionStorage.getItem(STORAGE_KEY);
    if (saved) {
        orderState = JSON.parse(saved);
        updateSummaryUI();
        goToStep(orderState.currentStep, true);
    }
}

function saveState() {
    sessionStorage.setItem(STORAGE_KEY, JSON.stringify(orderState));
}

function resetWizard() {
    sessionStorage.removeItem(STORAGE_KEY);
    window.location.reload();
}

// ==========================================
// 4. ĐIỀU HƯỚNG BƯỚC (WIZARD STEPPER)
// ==========================================
function nextStep(current) { goToStep(current + 1); }
function prevStep(current) { goToStep(current - 1, true); }

function goToStep(targetStep, skipValidation = false) {
    if (!skipValidation && targetStep > orderState.currentStep) {
        if (!validateStep(orderState.currentStep)) return;
    }

    orderState.currentStep = targetStep;
    saveState();

    // Hiển thị Form
    document.querySelectorAll('.wizard-step').forEach(el => el.classList.remove('active-step'));
    let targetForm = document.getElementById(`form-step-${targetStep}`);
    if (targetForm) targetForm.classList.add('active-step');

    // UI thanh tiến trình
    for (let i = 1; i <= TOTAL_STEPS; i++) {
        let stepEl = document.querySelector(`.step[data-step="${i}"]`);
        let lineEl = document.querySelector(`.step-line[data-line="${i}"]`);

        if (stepEl) {
            stepEl.classList.remove('active', 'completed', 'upcoming', 'error');
            let iconBox = stepEl.querySelector('i');

            if (i < targetStep) {
                stepEl.classList.add('completed');
                iconBox.className = 'bx bx-check';
            } else if (i === targetStep) {
                stepEl.classList.add('active');
            } else {
                stepEl.classList.add('upcoming');
            }
        }

        if (lineEl) {
            if (i < targetStep) lineEl.classList.add('completed');
            else lineEl.classList.remove('completed');
        }
    }

    // Nếu vào bước 3, gen form hành khách
    if (targetStep === 3) generatePassengerForms();

    // THÊM ĐOẠN NÀY VÀO ĐỂ HIỂN THỊ DỮ LIỆU BƯỚC 5:
    if (targetStep === 5 && typeof renderStep5ClientSummary === 'function') {
        renderStep5ClientSummary();
    }

    hideError();
}

// ==========================================
// 5. VALIDATION & XỬ LÝ LỖI
// ==========================================
function showError(stepId, msg) {
    let stepEl = document.querySelector(`.step[data-step="${stepId}"]`);
    if (stepEl) stepEl.classList.add('error');

    let banner = document.getElementById('global-error-banner');
    if (banner) {
        document.getElementById('error-message').innerText = msg;
        banner.classList.remove('hidden');
    } else {
        alert(msg);
    }
}

function hideError() {
    let banner = document.getElementById('global-error-banner');
    if (banner) banner.classList.add('hidden');
    document.querySelectorAll('.step.error').forEach(el => el.classList.remove('error'));
}

function validateStep(stepId) {
    hideError();
    let isValid = true;

    if (stepId === 2 && !orderState.FlightConfirm) {
        isValid = false;
        showError(2, "Chưa có chuyến bay nào được chọn.");
    }

    if (stepId === 3) {
        let reqs = document.querySelectorAll('.req-step-3');
        reqs.forEach(el => {
            if (!el.value.trim()) {
                isValid = false;
                el.classList.add('input-error');
            } else {
                el.classList.remove('input-error');
            }
        });
        if (!isValid) showError(3, "Vui lòng nhập đầy đủ thông tin hành khách (*).");
    }

    return isValid;
}

// ==========================================
// 6. UI DROPDOWN & TÌM KIẾM CƠ BẢN
// ==========================================
function toggleSuggest(id, show) {
    document.querySelectorAll('.suggestion-container').forEach(el => el.style.display = 'none');
    if (show) {
        let targetList = document.getElementById(id);
        if (targetList) targetList.style.display = 'block';
    }
}

function filterSuggest(inputId, listId) {
    const val = document.getElementById(inputId).value.toLowerCase().trim();
    const list = document.getElementById(listId);
    if (!list) return;

    list.querySelectorAll('li').forEach(li => {
        let text = li.innerText.toLowerCase();
        li.style.display = text.includes(val) ? 'flex' : 'none';
    });
}

function pickLocation(type, val, text) {
    document.getElementById('val-' + type).value = val;
    document.getElementById('txt-' + type).value = text;
    toggleSuggest('', false);
}

function updatePriceLabel(val) {
    let display = document.getElementById('price-display');
    if (display) {
        display.innerText = new Intl.NumberFormat('vi-VN').format(val) + " đ";
    }
}


// ==========================================
// 6. TÌM KIẾM CHUYẾN BAY (BƯỚC 1)
// ==========================================
// [Giữ nguyên hàm searchFlights() và renderFlightResults() của bạn]
// ... (Bạn dán code hàm searchFlights và renderFlightResults của bạn vào đây) ...

function searchFlights() {
    const container = document.getElementById('results-render-area');

    let soLuongHK = parseInt(document.getElementById('qty-passengers').value || 1);
    let maSanBayDi = parseInt(document.getElementById('val-from').value || 0);
    let maSanBayDen = parseInt(document.getElementById('val-to').value || 0);
    let ngayDi = document.getElementById('date-departure').value;
    let maHangGhe = parseInt(document.getElementById('seat-class').value || 0);

    console.log("Searching for:", { maSanBayDi, maSanBayDen, ngayDi });

    if (!maSanBayDi || !maSanBayDen) {
        alert("Vui lòng chọn Điểm đi và Điểm đến từ danh sách gợi ý!");
        return;
    }

    // ĐÃ XÓA ĐOẠN orderState.FlightConfirm BỊ DÁN NHẦM Ở ĐÂY

    const requestData = {
        Request: {
            MaSanBayDi: maSanBayDi,
            MaSanBayDen: maSanBayDen,
            NgayDi: ngayDi,
            MaHangDichVu: maHangGhe,
            TongSoHanhKhach: soLuongHK
        },
        Filters: {
            SelectedAirlines: Array.from(document.querySelectorAll('.airline-check:checked')).map(c => parseInt(c.value)),
            PriceMax: parseFloat(document.getElementById('price-range').value)
        },
        SortBy: 1
    };

    container.innerHTML = `
        <div class="text-center py-5">
            <i class="bx bx-loader-alt bx-spin" style="font-size:40px; color:#2F80ED"></i>
            <p class="mt-3 fw-bold text-primary">Đang tìm kiếm chuyến bay...</p>
        </div>`;

    fetch('/Staff/FlightSearch/SearchFlights', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(requestData)
    })
        .then(res => res.json())
        .then(res => {
            if (res.success && res.data.length > 0) {
                currentFlightsList = res.data;
                renderFlightResults(res.data, soLuongHK);
            } else {
                container.innerHTML = `
                <div class="alert alert-light text-center p-5 rounded-4 border mt-2">
                    <i class='bx bx-paper-plane fs-1 text-muted mb-2'></i><br>
                    <strong class="fs-5">Không tìm thấy chuyến bay!</strong><br>
                    <span class="text-muted">Vui lòng thay đổi ngày bay hoặc bộ lọc.</span>
                </div>`;
            }
        })
        .catch(err => {
            console.error("Search API Error: ", err);
            container.innerHTML = '<div class="alert alert-danger mt-4"><i class="bx bx-error"></i> Lỗi kết nối Server!</div>';
        });
}
function renderFlightResults(flights, soLuongHK) {
    const container = document.getElementById('results-render-area');

    // 1. LẤY NGÀY BAY TỪ Ô TÌM KIẾM
    let rawSearchDate = document.getElementById('date-departure').value;
    let dateStr = "";
    if (rawSearchDate) {
        let d = new Date(rawSearchDate);
        let days = ['CN', 'T2', 'T3', 'T4', 'T5', 'T6', 'T7'];
        let months = ['Thg 1', 'Thg 2', 'Thg 3', 'Thg 4', 'Thg 5', 'Thg 6', 'Thg 7', 'Thg 8', 'Thg 9', 'Thg 10', 'Thg 11', 'Thg 12'];
        dateStr = `${days[d.getDay()]}, ${d.getDate() < 10 ? '0' + d.getDate() : d.getDate()} ${months[d.getMonth()]}`;
    }

    // 2. LẤY TÊN SÂN BAY TRỰC TIẾP TỪ Ô TÌM KIẾM (Dùng khi API bị thiếu data)
    let rawTu = document.getElementById('txt-from').value || '';
    let rawDen = document.getElementById('txt-to').value || '';
    let tenDiFallback = rawTu.includes('(') ? rawTu.split('(')[0].trim() : rawTu;
    let tenDenFallback = rawDen.includes('(') ? rawDen.split('(')[0].trim() : rawDen;

    function formatAMPM(timeStr) {
        if (!timeStr) return { time: '--:--', period: '' };
        let [h, m] = timeStr.split(':');
        let hours = parseInt(h);
        let ampm = hours >= 12 ? 'PM' : 'AM';
        hours = hours % 12 || 12;
        return { time: `${hours < 10 ? '0' + hours : hours}:${m}`, period: ampm };
    }

    // 3. RENDER GIAO DIỆN THẺ VÉ
    container.innerHTML = flights.map((f, i) => {
        let dep = formatAMPM(f.gioCatCanh);
        let arr = formatAMPM(f.gioHaCanh);

        let tenDi = f.tenSanBayDi || f.TenSanBayDi || tenDiFallback;
        let tenDen = f.tenSanBayDen || f.TenSanBayDen || tenDenFallback;

        return `
        <div class="flight-ticket-card">
            <div class="ft-top">
                <div class="ft-airline">
                    <i class='bx bxs-plane-alt text-primary fs-4'></i> ${f.tenHangHangKhong || 'Hãng bay'}
                </div>
                <div class="ft-duration">
                    <i class='bx bx-time-five'></i> ${f.thoiGianBayText || 'N/A'}
                </div>
            </div>

            <div class="ft-middle">
                <div class="ft-time-box">
                    <div class="ft-time">${dep.time} <span class="am-pm">${dep.period}</span></div>
                    <span class="ft-location" title="${tenDi}">${tenDi}</span>
                    <span class="ft-date">${dateStr}</span>
                </div>

                <div class="ft-timeline">
                    <div class="ft-line-wrapper">
                        <i class='bx bxs-plane-take-off ft-plane-icon'></i>
                        <div class="ft-dot"></div>
                        <div class="ft-dot hollow"></div>
                    </div>
                    <div class="ft-transfer-badge">Bay thẳng</div>
                </div>

                <div class="ft-time-box right">
                    <div class="ft-time">${arr.time} <span class="am-pm">${arr.period}</span></div>
                    <span class="ft-location" title="${tenDen}">${tenDen}</span>
                    <span class="ft-date">${dateStr}</span>
                </div>
            </div>

            <div class="ft-bottom">
                <div>
                    <div class="text-success small fw-bold mb-1"><i class='bx bx-check-circle'></i> Còn ${f.soVeConLai || 0} chỗ</div>
                    <div class="d-flex align-items-baseline gap-2">
                        <h4 class="ft-price">${(f.giaVe || 0).toLocaleString('vi-VN')} ₫</h4>
                        <span class="ft-price-sub">/ khách</span>
                    </div>
                </div>
                <button type="button" class="btn-select-ticket" onclick="selectFlight(${f.maChuyenBay}, ${f.maKhoVe}, ${f.giaVe}, ${soLuongHK})">
                    Chọn vé
                </button>
            </div>
        </div>
        `;
    }).join('');
}

// ==========================================
// 7. CHỌN VÉ (BƯỚC 1 -> BƯỚC 2)
// ==========================================
// ==========================================
// 7. CHỌN VÉ (BƯỚC 1 -> BƯỚC 2)
// ==========================================
function selectFlight(maChuyenBay, maKhoVe, giaVe, soLuongHK) {
    let selectedFlight = currentFlightsList.find(f => f.maChuyenBay === maChuyenBay);
    if (!selectedFlight) {
        showError(1, "Dữ liệu chuyến bay bị lỗi. Vui lòng thử lại.");
        return;
    }

    // 1. Lưu thông tin chuẩn bị gửi C# (ĐÂY MỚI LÀ CHỖ ĐÚNG)
    orderState.FlightConfirm = {
        MaChuyenBay: maChuyenBay,
        MaKhoVe: maKhoVe,
        GiaVeCoBanTieuChuan: giaVe,
        TongSoHanhKhach: soLuongHK, // <--- BỔ SUNG ĐÚNG CHỖ NÀY NHÉ!
        TuyenBay: `${selectedFlight.tenSanBayDi || ''} - ${selectedFlight.tenSanBayDen || ''}`,
        NgayBay: document.getElementById('date-departure').value,
        GioBay: selectedFlight.gioCatCanh,
        GioDen: selectedFlight.gioHaCanh
    };

    // 2. Cập nhật biến tính toán UI
    orderState.SoLuongHanhKhach = soLuongHK;
    orderState.DisplayInfo = {
        AirlineName: selectedFlight.tenHangHangKhong || "AeroGate",
        DepTime: (selectedFlight.gioCatCanh || "00:00").substring(0, 5),
        ArrTime: (selectedFlight.gioHaCanh || "00:00").substring(0, 5),
        Duration: selectedFlight.thoiGianBayText || "N/A",
        TenDi: selectedFlight.tenSanBayDi || document.getElementById('txt-from').value.split('(')[0].trim(),
        TenDen: selectedFlight.tenSanBayDen || document.getElementById('txt-to').value.split('(')[0].trim()
    };

    // 3. Chuyển bước UI locally (Không gọi API nữa)
    updateSummaryUI();
    renderStep2Confirm();
    goToStep(2);
}

// ==========================================
// 8. RENDER THÔNG TIN XÁC NHẬN (BƯỚC 2)
// ==========================================
function renderStep2Confirm() {
    let basePrice = orderState.FlightConfirm.GiaVeCoBanTieuChuan * orderState.SoLuongHanhKhach;
    let tax = basePrice * 0.1;
    let total = basePrice + tax;

    let rawDate = orderState.FlightConfirm.NgayBay;
    let dateStr = rawDate ? new Date(rawDate).toLocaleDateString('vi-VN') : "--/--/----";

    document.getElementById('s2-airline').innerText = orderState.DisplayInfo.AirlineName;
    document.getElementById('s2-duration').innerText = orderState.DisplayInfo.Duration;
    document.getElementById('s2-dep-time').innerText = orderState.DisplayInfo.DepTime;
    document.getElementById('s2-dep-city').innerText = orderState.DisplayInfo.TenDi;
    document.getElementById('s2-date').innerText = dateStr;

    document.getElementById('s2-arr-time').innerText = orderState.DisplayInfo.ArrTime;
    document.getElementById('s2-arr-city').innerText = orderState.DisplayInfo.TenDen;
    document.getElementById('s2-date-2').innerText = dateStr;

    document.getElementById('s2-pax-count').innerText = orderState.SoLuongHanhKhach;
    document.getElementById('s2-base-price').innerText = basePrice.toLocaleString('vi-VN') + ' ₫';
    document.getElementById('s2-tax').innerText = tax.toLocaleString('vi-VN') + ' ₫';
    document.getElementById('s2-total-price').innerText = total.toLocaleString('vi-VN') + ' ₫';

    // Bật giao diện
    document.getElementById('step2-skeleton').style.display = 'none';
    document.getElementById('step2-price-skeleton').style.display = 'none';
    document.getElementById('step2-flight-content').style.display = 'block';
    document.getElementById('step2-price-summary').style.display = 'block';
    document.getElementById('btn-step2-next').disabled = false;
}

function confirmFlightSelection() {
    goToStep(3);
}

// ==========================================
// 9. NHẬP HÀNH KHÁCH (BƯỚC 3 -> BƯỚC 4)
// ==========================================
// [Giữ nguyên hàm generatePassengerForms() của bạn]
// ... (Dán code hàm generatePassengerForms vào đây) ...
function generatePassengerForms() {
    const container = document.getElementById('passenger-forms-container');
    if (!container) return;

    container.innerHTML = '';

    for (let i = 1; i <= orderState.SoLuongHanhKhach; i++) {
        container.insertAdjacentHTML('beforeend', `
        <div class="form-card passenger-item mb-4" data-id="${i}">
            <h4 class="card-title"><i class='bx bx-user'></i> Hành khách ${i}</h4>
            <div class="row">
                <div class="col-md-3 mb-2">
                    <label>Danh xưng</label>
                    <select class="form-control p-danhxung">
                        <option value="Ông">Ông</option>
                        <option value="Bà">Bà</option>
                        <option value="Anh">Anh</option>
                        <option value="Chị">Chị</option>
                    </select>
                </div>
                <div class="col-md-4 mb-2">
                    <label>Họ <span class="text-danger">*</span></label>
                    <input type="text" class="form-control p-ho req-step-3 uppercase-input" placeholder="VD: NGUYEN" />
                </div>
                <div class="col-md-5 mb-2">
                    <label>Tên & Tên Đệm <span class="text-danger">*</span></label>
                    <input type="text" class="form-control p-ten req-step-3 uppercase-input" placeholder="VD: VAN A" />
                </div>
            </div>
            <div class="row mt-2">
                <div class="col-md-6 mb-2">
                    <label>Ngày sinh <span class="text-danger">*</span></label>
                    <input type="date" class="form-control p-ngaysinh req-step-3"/>
                </div>
                <div class="col-md-6 mb-2">
                    <label>CCCD / Passport</label>
                    <input type="text" class="form-control p-cccd" placeholder="Tùy chọn" />
                </div>
            </div>
        </div>`);
    }
}


function submitPassengers() {
    if (!validateStep(3)) return;

    let passengerList = [];
    document.querySelectorAll('.passenger-item').forEach(el => {
        passengerList.push({
            DanhXung: el.querySelector('.p-danhxung').value,
            Ho: el.querySelector('.p-ho').value.trim().toUpperCase(),
            Ten: el.querySelector('.p-ten').value.trim().toUpperCase(),
            NgaySinh: el.querySelector('.p-ngaysinh').value,
            CCCD_Passport: el.querySelector('.p-cccd').value.trim() || null
        });
    });

    // 1. Lưu thông tin vào State locally (Không gọi API)
    orderState.PassengerInfo = {
        NguoiLienHe: {
            HoTen: document.getElementById('Contact_Name')?.value.trim() || 'Khách hàng',
            SoDienThoai: document.getElementById('Contact_Phone')?.value.trim() || '',
            Email: document.getElementById('Contact_Email')?.value.trim() || ''
        },
        DanhSachHanhKhach: passengerList
    };

    updateSummaryUI();
    goToStep(4);
}

// ==========================================
// 10. TÓM TẮT ĐƠN HÀNG VÀ TÍNH TIỀN
// ==========================================
function updateSummaryUI() {
    if (!orderState.FlightConfirm) return;

    orderState.TotalBaseFare = orderState.SoLuongHanhKhach * orderState.FlightConfirm.GiaVeCoBanTieuChuan;
    orderState.ThuePhi = orderState.TotalBaseFare * 0.1;
    orderState.TotalPayable = orderState.TotalBaseFare + orderState.ThuePhi;

    if (document.getElementById('sum-route'))
        document.getElementById('sum-route').innerText = `Mã CB: ${orderState.FlightConfirm.MaChuyenBay}`;

    if (document.getElementById('sum-pax-count'))
        document.getElementById('sum-pax-count').innerText = orderState.SoLuongHanhKhach;

    if (document.getElementById('sum-base-fare'))
        document.getElementById('sum-base-fare').innerText = orderState.TotalBaseFare.toLocaleString('vi-VN') + ' ₫';

    if (document.getElementById('sum-taxes'))
        document.getElementById('sum-taxes').innerText = orderState.ThuePhi.toLocaleString('vi-VN') + ' ₫';

    if (document.getElementById('sum-total'))
        document.getElementById('sum-total').innerText = orderState.TotalPayable.toLocaleString('vi-VN') + ' ₫';
}

// ==========================================
// 11. BƯỚC CUỐI: SUBMIT TOÀN BỘ LÊN BACKEND
// ==========================================
function submitFinalBooking() {
    // 1. Cập nhật thông tin thanh toán cuối cùng
    let phuongThucThanhToan = 1; // Mặc định tiền mặt
    let paymentRadio = document.querySelector('input[name="paymentMethod"]:checked');
    if (paymentRadio) {
        phuongThucThanhToan = parseInt(paymentRadio.value);
    }

    orderState.Step4_Checkout = {
        PhuongThucThanhToan: phuongThucThanhToan,
        TotalPayable: orderState.TotalPayable
    };

    // 2. Chặn thao tác người dùng & Hiển thị Loading (tùy UI của bạn)
    let btnSubmit = document.getElementById('btn-final-checkout');
    if (btnSubmit) {
        btnSubmit.disabled = true;
        btnSubmit.innerHTML = "<i class='bx bx-loader-alt bx-spin'></i> Đang xử lý...";
    }

    // 3. Gửi Gói Data khổng lồ lên API duy nhất
    fetch('/Staff/TicketOrder/ConfirmBooking', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(orderState) // Payload cực sạch, khớp 100% C#
    })
        .then(res => res.json())
        .then(res => {
            if (res.success) {
                // Nhảy sang bước 5: Hiển thị PNR và Hóa đơn
                renderFinalSuccessUI(res.data);
                goToStep(5, true);
                sessionStorage.removeItem(STORAGE_KEY); // Hoàn tất vòng đời Order
            } else {
                showError(4, res.message || "Lỗi hệ thống khi thanh toán.");
                if (btnSubmit) {
                    btnSubmit.disabled = false;
                    btnSubmit.innerHTML = "Thanh toán & Xuất vé";
                }
            }
        })
        .catch(err => {
            console.error("Booking Error:", err);
            showError(4, "Mất kết nối máy chủ khi xuất vé. Vui lòng kiểm tra lại!");
            if (btnSubmit) {
                btnSubmit.disabled = false;
                btnSubmit.innerHTML = "Thanh toán & Xuất vé";
            }
        });
}

function renderFinalSuccessUI(data) {
    // Render kết quả Bước 5 dựa trên cục data trả về từ Controller
    let pnrDiv = document.getElementById('final-pnr-code');
    if (pnrDiv) pnrDiv.innerText = data.pnrCode || data.PNRCode;

    // Bạn có thể map thêm các trường khác như Mã Hóa Đơn, Tên khách v.v vào giao diện.
}