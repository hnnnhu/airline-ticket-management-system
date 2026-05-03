using System;
using System.Collections.Generic;

namespace AirlineTicketManagementSystem.ViewModels
{
    /// <summary>
    /// ViewModel tổng thể cho trang Phân quyền
    /// </summary>
    public class RolePermissionVM
    {
        // Danh sách vai trò bên Sidebar trái
        public List<RoleItemVM> Roles { get; set; } = new();

        // ID của vai trò đang được chọn để cấu hình
        public int SelectedRoleId { get; set; }

        // Thông tin chi tiết của vai trò đang chọn (để hiển thị tiêu đề, mô tả)
        public RoleItemVM SelectedRoleInfo { get; set; }

        // Cấu trúc phân quyền theo nhóm (Module > Chức năng)
        public List<PermissionGroupVM> PermissionGroups { get; set; } = new();

        // Metadata cho UI
        public DateTime? LastModified { get; set; }
        public string ModifiedBy { get; set; }
    }

    /// <summary>
    /// Chi tiết về một Vai trò (Role)
    /// </summary>
    public class RoleItemVM
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Code { get; set; } // Ví dụ: ADMIN, STAFF, B2B
        public string Description { get; set; }
        public int UserCount { get; set; } // Hiển thị số lượng user thuộc role này (UX)
        public bool IsSystemRole { get; set; } // Nếu là role hệ thống thì không cho xóa
    }

    /// <summary>
    /// Nhóm chức năng (Module lớn hoặc Sub-module)
    /// </summary>
    public class PermissionGroupVM
    {
        public int GroupId { get; set; }
        public string GroupName { get; set; }
        public string Description { get; set; }

        // Hỗ trợ đệ quy nếu giao diện có nhiều cấp (Module > Sub-Module)
        public List<PermissionGroupVM> ChildGroups { get; set; } = new();

        // Danh sách các chức năng/hành động trong nhóm này
        public List<PermissionItemVM> Permissions { get; set; } = new();

        // Trạng thái Helper cho UI (dùng cho checkbox "Chọn tất cả" của nhóm)
        public bool IsAllSelected => Permissions.TrueForAll(p => p.CanView && p.CanCreate && p.CanUpdate && p.CanDelete);
    }

    /// <summary>
    /// Chi tiết quyền của từng Chức năng (Dòng trong Matrix)
    /// </summary>
    public class PermissionItemVM
    {
        public int FunctionId { get; set; }
        public string FunctionName { get; set; }
        public string FunctionCode { get; set; } // Để check logic phía Frontend nếu cần
        public string Description { get; set; } // Dùng cho Tooltip giải thích quyền

        // Các quyền cơ bản
        public bool CanView { get; set; }
        public bool CanCreate { get; set; }
        public bool CanUpdate { get; set; }
        public bool CanDelete { get; set; }

        // Mở rộng cho các hành động đặc thui (ví dụ: Xuất Excel, Duyệt vé)
        public bool CanExport { get; set; }
        public bool CanApprove { get; set; }

        // Tracking trạng thái (để UI highlight dòng đã thay đổi)
        public bool IsDirty { get; set; }
    }

    /// <summary>
    /// Model dùng để nhận dữ liệu từ AJAX Save
    /// </summary>
    public class SavePermissionRequest
    {
        public int RoleId { get; set; }
        public List<PermissionSubmitItem> Permissions { get; set; }
    }

    public class PermissionSubmitItem
    {
        public int FunctionId { get; set; }
        public bool CanView { get; set; }
        public bool CanCreate { get; set; }
        public bool CanUpdate { get; set; }
        public bool CanDelete { get; set; }
    }
}