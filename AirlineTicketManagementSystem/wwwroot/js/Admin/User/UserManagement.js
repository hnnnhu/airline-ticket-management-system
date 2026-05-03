document.addEventListener("DOMContentLoaded", function () {
    // Lắng nghe sự kiện Enter ở ô tìm kiếm để tự động lọc
    const searchInput = document.getElementById('searchInput');
    if (searchInput) {
        searchInput.addEventListener('keypress', function (e) {
            if (e.key === 'Enter') applyFilter();
        });
    }
});

// ==========================================
// 1. TÌM KIẾM & LỌC DỮ LIỆU
// ==========================================
function applyFilter() {
    const search = document.getElementById('searchInput')?.value || '';
    const role = document.getElementById('roleFilter')?.value || '';
    const status = document.getElementById('statusFilter')?.value || '';

    let url = `/Admin/User/Index?page=1`;
    if (search) url += `&search=${encodeURIComponent(search)}`;
    if (role) url += `&roleFilter=${role}`;
    if (status) url += `&statusFilter=${status}`;

    window.location.href = url;
}

// ==========================================
// 2. PHÂN TRANG (PAGINATION)
// ==========================================
function goToPage(pageNumber) {
    const search = document.getElementById('searchInput')?.value || '';
    const role = document.getElementById('roleFilter')?.value || '';
    const status = document.getElementById('statusFilter')?.value || '';

    let url = `/Admin/User/Index?page=${pageNumber}`;
    if (search) url += `&search=${encodeURIComponent(search)}`;
    if (role) url += `&roleFilter=${role}`;
    if (status) url += `&statusFilter=${status}`;

    window.location.href = url;
}

function changePage(offset) {
    const searchParams = new URLSearchParams(window.location.search);
    let currentPage = parseInt(searchParams.get('page')) || 1;
    goToPage(currentPage + offset);
}

// ==========================================
// 3. XỬ LÝ MODAL POPUP (THÊM MỚI)
// ==========================================
function openModal() {
    const titleEl = document.getElementById('modalTitle');
    const modalEl = document.getElementById('userModal');

    // Kiểm tra an toàn: Đảm bảo HTML đã load xong Modal
    if (!titleEl || !modalEl) {
        Swal.fire('Lỗi giao diện', 'Không tìm thấy khung Modal trong HTML. Vui lòng kiểm tra lại file View!', 'error');
        return;
    }

    titleEl.innerText = "Thêm tài khoản mới";
    document.getElementById('userId').value = "0";
    document.getElementById('username').value = "";
    document.getElementById('email').value = "";
    document.getElementById('userRole').value = "";

    modalEl.style.display = "flex";
}

function closeModal() {
    const modalEl = document.getElementById('userModal');
    if (modalEl) modalEl.style.display = "none";
}

// ==========================================
// 4. LẤY DỮ LIỆU ĐỂ CHỈNH SỬA (EDIT)
// ==========================================
function editUser(id) {
    fetch(`/Admin/User/Get/${id}`)
        .then(res => {
            if (!res.ok) throw new Error(`Mã lỗi HTTP: ${res.status}`);
            return res.json();
        })
        .then(data => {
            const titleEl = document.getElementById('modalTitle');
            const modalEl = document.getElementById('userModal');

            if (!titleEl || !modalEl) {
                console.error("Lỗi: Không tìm thấy DOM Element của Modal.");
                return;
            }

            titleEl.innerText = "Chỉnh sửa tài khoản";

            // Bắt cả 2 trường hợp JSON trả về (camelCase hoặc PascalCase)
            document.getElementById('userId').value = data.maTK || data.MaTK;
            document.getElementById('username').value = data.username || data.Username;
            document.getElementById('email').value = data.email || data.Email;
            document.getElementById('userRole').value = data.maVaiTro || data.MaVaiTro;

            modalEl.style.display = "flex";
        })
        .catch(err => {
            console.error("Lỗi khi fetch dữ liệu User:", err);
            Swal.fire('Lỗi kết nối!', 'Không thể lấy dữ liệu tài khoản từ máy chủ. Vui lòng thử lại.', 'error');
        });
}

// ==========================================
// 5. LƯU DỮ LIỆU (CREATE / UPDATE)
// ==========================================
function saveUser() {
    const id = document.getElementById('userId').value;
    const username = document.getElementById('username').value.trim();
    const email = document.getElementById('email').value.trim();
    const role = document.getElementById('userRole').value;

    // Validate form cơ bản
    if (!username || !email || !role) {
        Swal.fire('Thiếu thông tin', 'Vui lòng điền đầy đủ Tên đăng nhập, Email và Vai trò.', 'warning');
        return;
    }

    // Đóng gói dữ liệu gửi lên ASP.NET Core Controller
    const payload = {
        MaTK: parseInt(id),
        Username: username,
        Email: email,
        MaVaiTro: parseInt(role)
    };

    fetch('/Admin/User/Save', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload)
    })
        .then(res => {
            if (res.ok) {
                Swal.fire({
                    title: 'Thành công!',
                    text: 'Thông tin tài khoản đã được lưu.',
                    icon: 'success',
                    timer: 1500,
                    showConfirmButton: false
                }).then(() => window.location.reload());
            } else {
                Swal.fire('Lỗi hệ thống!', 'Đã có lỗi xảy ra trong quá trình lưu dữ liệu vào Database.', 'error');
            }
        })
        .catch(err => {
            console.error("Lỗi lưu dữ liệu:", err);
            Swal.fire('Lỗi kết nối!', 'Không thể gửi yêu cầu lên máy chủ.', 'error');
        });
}

// ==========================================
// 6. XÓA TÀI KHOẢN (DELETE)
// ==========================================
function deleteUser(id, username) {
    Swal.fire({
        title: 'Xóa tài khoản?',
        html: `Bạn có chắc chắn muốn xóa tài khoản <b>${username}</b> không?<br/>Dữ liệu không thể khôi phục!`,
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: '#ef4444',
        cancelButtonColor: '#64748b',
        confirmButtonText: '<i class="fa-solid fa-trash"></i> Xóa vĩnh viễn',
        cancelButtonText: 'Hủy bỏ'
    }).then((result) => {
        if (result.isConfirmed) {
            fetch(`/Admin/User/Delete/${id}`, { method: 'DELETE' })
                .then(res => {
                    if (res.ok) {
                        Swal.fire({
                            title: 'Đã xóa!',
                            text: 'Tài khoản đã bị xóa khỏi hệ thống.',
                            icon: 'success',
                            timer: 1500,
                            showConfirmButton: false
                        }).then(() => window.location.reload());
                    } else {
                        Swal.fire('Thất bại!', 'Không thể xóa tài khoản này (có thể do ràng buộc dữ liệu khóa ngoại).', 'error');
                    }
                });
        }
    });
}

// ==========================================
// 7. KHÓA / MỞ KHÓA TÀI KHOẢN
// ==========================================
function toggleStatus(id, currentStatus) {
    const actionText = currentStatus ? "Khóa" : "Mở khóa";
    const icon = currentStatus ? "fa-lock" : "fa-lock-open";
    const color = currentStatus ? "#f59e0b" : "#10b981";

    Swal.fire({
        title: `${actionText} tài khoản?`,
        text: `Bạn có chắc chắn muốn ${actionText.toLowerCase()} quyền truy cập của tài khoản này?`,
        icon: 'question',
        showCancelButton: true,
        confirmButtonColor: color,
        cancelButtonColor: '#64748b',
        confirmButtonText: `<i class="fa-solid ${icon}"></i> Đồng ý ${actionText}`,
        cancelButtonText: 'Hủy bỏ'
    }).then((result) => {
        if (result.isConfirmed) {
            fetch(`/Admin/User/ToggleStatus/${id}`, { method: 'POST' })
                .then(res => {
                    if (res.ok) {
                        window.location.reload();
                    } else {
                        Swal.fire('Lỗi', `Không thể thực hiện thao tác ${actionText.toLowerCase()}.`, 'error');
                    }
                });
        }
    });
}

// ==========================================
// 8. XUẤT EXCEL (EXPORT)
// ==========================================
function exportUsers() {
    Swal.fire({
        title: 'Đang chuẩn bị dữ liệu...',
        text: 'Hệ thống đang xuất file Excel, vui lòng chờ trong giây lát.',
        allowOutsideClick: false,
        didOpen: () => {
            Swal.showLoading();
            // Chuyển hướng để tải file về
            window.location.href = "/Admin/User/Export";

            // Đóng popup sau 2 giây (thời gian ước tính tải file)
            setTimeout(() => {
                Swal.close();
            }, 2000);
        }
    });
}