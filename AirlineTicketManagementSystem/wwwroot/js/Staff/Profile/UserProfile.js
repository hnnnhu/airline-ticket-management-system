let isEditMode = false;

// 1. Logic chuyển Tab
function switchTab(evt, tabId) {
    evt.preventDefault();

    // Xóa active hiện tại
    document.querySelectorAll('.segmented-control .nav-link').forEach(link => {
        link.classList.remove('active');
    });
    document.querySelectorAll('.custom-tab-pane').forEach(pane => {
        pane.classList.remove('active');
    });

    // Đặt active mới
    evt.currentTarget.classList.add('active');
    document.getElementById(tabId).classList.add('active');
}

// 2. Form chỉnh sửa hồ sơ
function toggleEditMode() {
    if (isEditMode) return;
    isEditMode = true;

    const form = document.getElementById('personalInfoForm');
    const inputs = form.querySelectorAll('.inline-input');

    inputs.forEach(input => {
        if (input.tagName === 'SELECT') {
            input.removeAttribute('disabled');
        } else {
            input.removeAttribute('readonly');
        }
    });

    document.getElementById('formActions').style.display = 'block';

    // Chuyển sang tab cá nhân nếu đang ở tab khác
    const personalTabBtn = document.querySelector('button[data-target="personal"]');
    if (personalTabBtn && !personalTabBtn.classList.contains('active')) {
        personalTabBtn.click();
    }

    setTimeout(() => {
        const firstInput = form.querySelector('input:not([type="hidden"]):not([readonly])');
        if (firstInput) {
            firstInput.focus();
        }
    }, 200);
}

function cancelEditMode() {
    Swal.fire({
        title: 'Hủy thao tác?',
        text: "Các thay đổi bạn vừa nhập sẽ không được lưu lại.",
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: '#d33',
        cancelButtonColor: '#6c757d',
        confirmButtonText: 'Đồng ý hủy',
        cancelButtonText: 'Tiếp tục chỉnh sửa',
        reverseButtons: true
    }).then((result) => {
        if (result.isConfirmed) {
            isEditMode = false;
            window.location.reload();
        }
    });
}

// 3. Upload Avatar
function triggerAvatarUpload() {
    document.getElementById('avatarFileInput').click();
}

function submitAvatarForm() {
    const fileInput = document.getElementById('avatarFileInput');
    if (fileInput.files && fileInput.files.length > 0) {
        const file = fileInput.files[0];
        const validTypes = ['image/jpeg', 'image/png', 'image/jpg'];

        if (!validTypes.includes(file.type)) {
            Swal.fire('Định dạng không hỗ trợ!', 'Vui lòng chọn ảnh JPG hoặc PNG.', 'error');
            fileInput.value = '';
            return;
        }

        if (file.size > 2 * 1024 * 1024) {
            Swal.fire('Ảnh quá lớn!', 'Kích thước ảnh không được vượt quá 2MB.', 'error');
            fileInput.value = '';
            return;
        }

        Swal.fire({
            title: 'Đang tải lên...',
            text: 'Vui lòng chờ trong giây lát.',
            allowOutsideClick: false,
            didOpen: () => {
                Swal.showLoading();
            }
        });

        document.getElementById('avatarUploadForm').submit();
    }
}

// 4. Quản lý Modal & Alert
function openModal(modalId) {
    document.getElementById(modalId).classList.add('show');
    document.body.style.overflow = 'hidden';
}

function closeModal(modalId) {
    document.getElementById(modalId).classList.remove('show');
    document.body.style.overflow = '';
}

function closeAlert(alertId) {
    const alertElem = document.getElementById(alertId);
    if (alertElem) {
        alertElem.style.display = 'none';
    }
}

// Đóng modal khi click ra ngoài vùng xám
window.onclick = function (event) {
    if (event.target.classList.contains('custom-modal')) {
        event.target.classList.remove('show');
        document.body.style.overflow = '';
    }
}

// Clear Dirty Check state khi submit
document.addEventListener("DOMContentLoaded", function () {
    const form = document.getElementById('personalInfoForm');
    if (form) {
        form.addEventListener('submit', function () {
            isEditMode = false;
        });
    }
});