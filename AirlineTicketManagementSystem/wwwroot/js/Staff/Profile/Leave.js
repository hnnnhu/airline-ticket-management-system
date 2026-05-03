document.addEventListener("DOMContentLoaded", function () {
    // 1. DOM Elements
    const form = document.getElementById('leaveForm');
    const startInput = document.getElementById('ngayBatDau');
    const endInput = document.getElementById('ngayKetThuc');
    const typeSelect = document.getElementById('loaiNghiSelect');
    const halfDayCb = document.getElementById('nghiNuaNgay');
    const halfDayContainer = document.getElementById('buoiNghiContainer');
    const fileContainer = document.getElementById('fileDinhKemContainer');
    const fileUpload = document.getElementById('fileUpload');

    // Sticky Elements
    const stickyDaysDisplay = document.getElementById('stickyDaysDisplay');
    const stickyWarning = document.getElementById('stickyWarning');
    const btnSubmit = document.getElementById('btnSubmit');

    // Chuyển Quota về số thực tế
    const quotaConLaiInput = document.getElementById('hiddenQuotaConLai');
    let rawQuota = quotaConLaiInput ? quotaConLaiInput.value.replace(',', '.') : "0";
    const quotaConLai = parseFloat(rawQuota) || 0;

    // 2. CORE LOGIC: Tính toán và Validate
    function updateCalculation() {
        if (!startInput || !endInput) return;

        const startDate = new Date(startInput.value);
        const endDate = new Date(endInput.value);
        const isHalfDay = halfDayCb ? halfDayCb.checked : false;
        const leaveType = typeSelect ? parseInt(typeSelect.value) : 0; // 0 = Nghỉ phép năm

        // Reset UI States
        startInput.style.borderColor = "var(--border)";
        endInput.style.borderColor = "var(--border)";
        if (btnSubmit) {
            btnSubmit.disabled = false;
            btnSubmit.innerHTML = 'Gửi đơn <i class="fas fa-arrow-right ml-2"></i>';
        }
        if (stickyWarning) stickyWarning.style.display = 'none';

        if (!startInput.value || !endInput.value) {
            updateUI(0);
            return;
        }

        // Validate Ngày
        if (endDate < startDate) {
            endInput.style.borderColor = "var(--danger)";
            disableSubmit();
            updateUI(0);
            return;
        }

        // Ép ngày nếu là nửa ngày
        if (isHalfDay && startDate.getTime() !== endDate.getTime()) {
            endInput.value = startInput.value;
        }

        // Tính ngày
        let calculatedDays = isHalfDay ? 0.5 : Math.ceil(Math.abs(endDate - startDate) / (1000 * 60 * 60 * 24)) + 1;
        updateUI(calculatedDays);

        // Báo lỗi Quota
        if (leaveType === 0 && calculatedDays > quotaConLai) {
            if (stickyWarning) stickyWarning.style.display = 'inline-block';
            endInput.style.borderColor = "var(--warning)";
            disableSubmit();
        }
    }

    function updateUI(days) {
        if (stickyDaysDisplay) {
            stickyDaysDisplay.textContent = days;
            // Hiệu ứng Pop nhỏ
            stickyDaysDisplay.style.transform = "scale(1.2)";
            setTimeout(() => stickyDaysDisplay.style.transform = "scale(1)", 200);
        }
    }

    function disableSubmit() {
        if (btnSubmit) {
            btnSubmit.disabled = true;
        }
    }

    // 3. EVENT LISTENERS
    if (startInput) {
        startInput.addEventListener('change', () => {
            if (!endInput.value || new Date(endInput.value) < new Date(startInput.value)) {
                endInput.value = startInput.value;
            }
            updateCalculation();
        });
    }

    if (endInput) endInput.addEventListener('change', updateCalculation);

    if (typeSelect) {
        typeSelect.addEventListener('change', (e) => {
            if (e.target.value === "2") { // 2 = Nghỉ ốm
                fileContainer.style.display = 'block';
                fileUpload.setAttribute('required', 'required');
            } else {
                fileContainer.style.display = 'none';
                fileUpload.removeAttribute('required');
            }
            updateCalculation();
        });
    }

    if (halfDayCb) {
        halfDayCb.addEventListener('change', (e) => {
            if (e.target.checked) {
                halfDayContainer.style.display = 'block';
                endInput.value = startInput.value;
                endInput.setAttribute('readonly', true);
                endInput.style.backgroundColor = 'var(--surface-bg)';
            } else {
                halfDayContainer.style.display = 'none';
                endInput.removeAttribute('readonly');
                endInput.style.backgroundColor = 'var(--surface-card)';
                document.getElementById('buoiSang').checked = false;
                document.getElementById('buoiChieu').checked = false;
            }
            updateCalculation();
        });
    }

    // 4. GỢI Ý LÝ DO (Tags)
    window.appendReason = function (text) {
        const textarea = document.getElementById('lyDoTextarea');
        if (!textarea) return;

        let currentVal = textarea.value.trim();
        if (currentVal.length > 0 && !currentVal.endsWith(',')) {
            textarea.value = currentVal + ', ' + text;
        } else {
            textarea.value += text;
        }
        textarea.focus();
    };

    // 5. MODAL LOGIC (Chi tiết đơn)
    window.openLeaveDetail = function (maDon) {
        fetch(`/Staff/Leave/GetLeaveDetail?maDon=${maDon}`)
            .then(response => response.json())
            .then(data => {
                if (data.success) {
                    document.getElementById('md-ngayTao').textContent = data.ngayTao;
                    document.getElementById('md-loaiNghi').textContent = data.loaiNghi;
                    document.getElementById('md-thoiGian').textContent = data.thoiGianNghi;
                    document.getElementById('md-soNgay').textContent = data.soNgay;
                    document.getElementById('md-trangThai').textContent = data.trangThai;

                    document.getElementById('md-lyDo').textContent = data.lyDo || "Không có lý do";
                    document.getElementById('md-phanHoi').textContent = data.phanHoi;

                    document.getElementById('leaveDetailModal').style.display = 'flex';
                } else {
                    alert(data.message || "Không thể tải chi tiết đơn.");
                }
            })
            .catch(error => console.error('Lỗi fetch:', error));
    };

    window.closeLeaveDetail = function () {
        document.getElementById('leaveDetailModal').style.display = 'none';
    };

    // Đóng modal khi click ra ngoài overlay
    const modalOverlay = document.getElementById('leaveDetailModal');
    if (modalOverlay) {
        modalOverlay.addEventListener('click', function (e) {
            if (e.target === modalOverlay) closeLeaveDetail();
        });
    }

    // 6. XỬ LÝ SUBMIT (Optimistic UI)
    if (form) {
        form.addEventListener('submit', function (e) {
            if (!form.reportValidity() || btnSubmit.disabled) {
                e.preventDefault();
                return;
            }

            setTimeout(() => {
                btnSubmit.disabled = true;
                btnSubmit.innerHTML = '<i class="fas fa-circle-notch fa-spin mr-2"></i> Đang xử lý...';
            }, 50);
        });
    }

    // Init
    updateCalculation();
});