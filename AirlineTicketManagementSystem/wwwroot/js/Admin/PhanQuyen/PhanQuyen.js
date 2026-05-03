/**
 * Chức năng: Quản lý Phân quyền Hệ thống
 */

// 1. Chuyển đổi qua lại giữa các vai trò
function selectRole(roleId) {
    // Không dùng AJAX fetch HTML nữa, gọi trực tiếp để MVC render View mới
    // Ngăn chặn bấm nhiều lần
    Swal.fire({
        title: 'Đang tải dữ liệu...',
        allowOutsideClick: false,
        didOpen: () => { Swal.showLoading(); }
    });

    window.location.href = `/Admin/PhanQuyen/Index?roleId=${roleId}`;
}

// 2. Lưu quyền (Gửi AJAX lên Server)
function savePermissions() {
    const roleId = parseInt(document.getElementById('currentRoleId').value);
    const btnSave = document.getElementById('btnSave');
    const permissions = [];

    // Thu thập tất cả các row
    document.querySelectorAll('.permission-row').forEach(row => {
        permissions.push({
            FunctionId: parseInt(row.getAttribute('data-func-id')),
            CanView: row.querySelector('.cb-view').checked,
            CanCreate: row.querySelector('.cb-create').checked,
            CanUpdate: row.querySelector('.cb-update').checked,
            CanDelete: row.querySelector('.cb-delete').checked
        });
    });

    // Thay đổi UI khi đang lưu
    const originalText = btnSave.innerHTML;
    btnSave.innerHTML = '<i class="fa-solid fa-spinner fa-spin"></i> Đang lưu...';
    btnSave.disabled = true;

    fetch('/Admin/PhanQuyen/Save', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ RoleId: roleId, Permissions: permissions })
    })
        .then(res => res.json())
        .then(data => {
            if (data.success) {
                Swal.fire({
                    icon: 'success',
                    title: 'Thành công!',
                    text: 'Dữ liệu phân quyền đã được lưu lại.',
                    timer: 2000,
                    showConfirmButton: false
                });
            } else {
                Swal.fire('Lỗi', data.message, 'error');
            }
        })
        .catch(err => Swal.fire('Lỗi', 'Không thể kết nối đến máy chủ!', 'error'))
        .finally(() => {
            btnSave.innerHTML = originalText;
            btnSave.disabled = false;
        });
}

// 3. Chọn tất cả checkbox trong 1 Nhóm (Accordion)
function toggleAllInGroup(btn, event) {
    event.stopPropagation(); // Ngăn sự kiện click lan ra ngoài gây đóng/mở group

    // Tìm tất cả checkbox trong group này
    const groupItems = btn.closest('.permission-group').querySelectorAll('input[type="checkbox"]');

    // Kiểm tra xem hiện tại tất cả đã check chưa?
    let allChecked = true;
    groupItems.forEach(cb => { if (!cb.checked) allChecked = false; });

    // Đảo ngược trạng thái
    const targetState = !allChecked;
    groupItems.forEach(cb => { cb.checked = targetState; });

    // Đổi chữ trên nút
    btn.innerText = targetState ? "Bỏ chọn tất cả" : "Chọn tất cả";
}

// 4. Mở / Đóng Accordion Group
function toggleGroup(header) {
    const items = header.nextElementSibling;
    const icon = header.querySelector('i');

    if (items.style.display === "none") {
        items.style.display = "block";
        icon.className = "fa-solid fa-folder-open";
    } else {
        items.style.display = "none";
        icon.className = "fa-solid fa-folder";
    }
}

// 5. Lọc Vai trò (Thanh Search)
function filterRoles(input) {
    const filter = input.value.toUpperCase();
    const items = document.querySelectorAll('.role-item');

    items.forEach(item => {
        const text = item.querySelector('.role-name').innerText;
        item.style.display = text.toUpperCase().indexOf(filter) > -1 ? "flex" : "none";
    });
}

// 6. Thêm Vai trò mới (Gọi API CreateRole)
function addNewRole() {
    Swal.fire({
        title: 'Thêm Vai Trò Mới',
        html: `
            <input id="roleName" class="swal2-input" placeholder="Tên vai trò (VD: Kế toán)">
            <input id="roleDesc" class="swal2-input" placeholder="Mô tả công việc">
        `,
        showCancelButton: true,
        confirmButtonText: 'Tạo mới',
        cancelButtonText: 'Hủy bỏ',
        focusConfirm: false,
        preConfirm: () => {
            const name = document.getElementById('roleName').value;
            const desc = document.getElementById('roleDesc').value;
            if (!name) { Swal.showValidationMessage('Tên vai trò không được bỏ trống'); }
            return { name: name, desc: desc };
        }
    }).then((result) => {
        if (result.isConfirmed) {
            // Gửi dữ liệu qua FormData
            const formData = new FormData();
            formData.append('name', result.value.name);
            formData.append('desc', result.value.desc);

            fetch('/Admin/PhanQuyen/CreateRole', {
                method: 'POST',
                body: formData,
                redirect: 'follow'
            })
                .then(res => {
                    // Controller trả về RedirectToAction, nên ta load lại trang theo URL mới
                    if (res.redirected) window.location.href = res.url;
                    else window.location.reload();
                })
                .catch(err => Swal.fire('Lỗi', 'Không thể tạo vai trò mới', 'error'));
        }
    });
}

// 7. Xóa vai trò (Gọi API DeleteRole)
function deleteRole(roleId, roleName) {
    Swal.fire({
        title: `Xóa vai trò '${roleName}'?`,
        text: "Bạn không thể khôi phục sau khi xóa!",
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: '#d33',
        cancelButtonColor: '#3085d6',
        confirmButtonText: 'Vâng, xóa nó!',
        cancelButtonText: 'Hủy'
    }).then((result) => {
        if (result.isConfirmed) {
            const formData = new FormData();
            formData.append('id', roleId);

            fetch('/Admin/PhanQuyen/DeleteRole', {
                method: 'POST',
                body: formData
            })
                .then(res => res.json())
                .then(data => {
                    if (data.success) {
                        Swal.fire('Đã xóa!', 'Vai trò đã bị xóa.', 'success').then(() => {
                            window.location.href = '/Admin/PhanQuyen/Index'; // Trở về role mặc định
                        });
                    } else {
                        Swal.fire('Lỗi', data.message, 'error');
                    }
                });
        }
    });
}