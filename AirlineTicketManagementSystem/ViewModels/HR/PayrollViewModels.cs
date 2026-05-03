using System;
using System.Collections.Generic;
using AirlineTicketManagementSystem.Enums;

// =========================================================================
// 1. DASHBOARD VIEWMODELS (Tab 1: Tổng quan)
// =========================================================================
namespace AirlineTicketManagementSystem.ViewModels.HR.Dashboard
{
    public class PayrollOverviewDashboardViewModel
    {
        public int Thang { get; set; }
        public int Nam { get; set; }
        public TrangThaiBangLuong TrangThai { get; set; }

        // KPI Cards
        public int TongNhanVien { get; set; }
        public decimal TongChiPhiLuong { get; set; }
        public decimal TongThuong { get; set; }
        public decimal TongKhauTru { get; set; }
        public decimal NetPayout { get; set; }

        // Alerts Panel (Rất quan trọng theo yêu cầu)
        public int SoNhanVienChuaCoChamCong { get; set; }
        public int SoNhanVienLuongAm { get; set; }
        public int SoLoiValidation { get; set; }

        public List<AlertItemViewModel> Alerts { get; set; } = new List<AlertItemViewModel>();
    }

    public class AlertItemViewModel
    {
        public int MaNV { get; set; }
        public string TenNhanVien { get; set; }
        public string PhongBan { get; set; }
        public MucDoCanhBao LoaiCanhBao { get; set; }
        public string ThongDiep { get; set; } // VD: "Lương thực nhận đang âm (-500,000)"
    }
}

// =========================================================================
// 2. PAYROLL VIEWMODELS (Tab 2: Bảng lương)
// =========================================================================
namespace AirlineTicketManagementSystem.ViewModels.HR.Payroll
{
    using AirlineTicketManagementSystem.ViewModels.HR.Audit;

    // Dùng cho Data Table (Chỉ load các field cần thiết cho Virtual Scroll)
    public class PayrollListItemViewModel
    {
        public int MaLuong { get; set; }
        public int MaNV { get; set; }
        public string TenNhanVien { get; set; }
        public string PhongBan { get; set; }

        public decimal LuongCoBan { get; set; }
        public decimal SoNgayDiLam { get; set; }
        public decimal TongGioOT { get; set; }

        // Inline Edit fields
        public decimal PhuCap { get; set; }
        public decimal Thuong { get; set; }
        public decimal KhauTru { get; set; }

        // Cột in đậm nhất UI
        public decimal TongLuong { get; set; } // Net Salary

        public TrangThaiBangLuong TrangThai { get; set; }
        public bool HasErrors { get; set; } // Trigger icon màu đỏ nếu true
    }

    // Dùng cho Row Detail (Click expand)
    public class PayrollDetailViewModel : PayrollListItemViewModel
    {
        // Chi tiết công
        public decimal SoNgayCongChuan { get; set; }
        public decimal SoNgayNghiCoLuong { get; set; }
        public decimal SoNgayNghiKhongLuong { get; set; }
        public decimal SoNgayVangMat { get; set; }
        public int SoLanDiTreVeSom { get; set; }
        public decimal TienOT { get; set; }
        public decimal TienPhepChuaNghi { get; set; }

        public string GhiChu { get; set; }

        // Danh sách lỗi/cảnh báo của cá nhân này (Validation System)
        public List<ValidationResultViewModel> Validations { get; set; } = new List<ValidationResultViewModel>();

        // Lịch sử chỉnh sửa cá nhân (Audit)
        public List<AuditLogItemViewModel> LichSuChinhSua { get; set; } = new List<AuditLogItemViewModel>();
    }

    public class ValidationResultViewModel
    {
        public MucDoCanhBao Loai { get; set; } // Error/Warning/Info
        public string TruongDuLieu { get; set; } // Field bị lỗi (VD: KhauTru)
        public string MoTa { get; set; } // VD: "Khấu trừ lớn hơn tổng lương gross"
    }
}

// =========================================================================
// 3. BONUS & SIMULATION VIEWMODELS (Tab 3: Thưởng)
// =========================================================================
namespace AirlineTicketManagementSystem.ViewModels.HR.Bonus
{
    using AirlineTicketManagementSystem.ViewModels.HR.Payroll;

    // Dành cho Tab Bonus (Rules Panel)
    public class BonusRuleViewModel
    {
        public int RuleId { get; set; }
        public string TenRule { get; set; }
        public string LoaiThuong { get; set; } // "Fixed", "KPI", "Tier"
        public decimal GiaTri { get; set; } // Số tiền hoặc %
        public string TieuChiKPI { get; set; }
        public bool IsActive { get; set; }
    }

    // Kết quả trả về cho Simulation Mode (Tính năng "Nếu áp dụng rule thì chi phí ntn?")
    public class BonusSimulationResultViewModel
    {
        public decimal TongChiPhiCu { get; set; }
        public decimal TongChiPhiMoi { get; set; }
        public decimal ChenhLech { get; set; }
        public int SoNhanVienAnhHuong { get; set; }

        public List<PayrollListItemViewModel> BanXemTruoc { get; set; } = new List<PayrollListItemViewModel>();
    }
}

// =========================================================================
// 4. AUDIT LOG VIEWMODELS (Tab 4: Lịch sử)
// =========================================================================
namespace AirlineTicketManagementSystem.ViewModels.HR.Audit
{
    // Ánh xạ chuẩn theo Schema ở Section XII.4
    public class AuditLogItemViewModel
    {
        public int AuditId { get; set; }
        public int UserId { get; set; }
        public string TenNguoiThucHien { get; set; } // (Manager, HR, Finance)

        public string Action { get; set; } // VD: "EDIT_BONUS", "LOCK_PAYROLL", "APPLY_RULE"
        public string Entity { get; set; } // VD: "Luong"
        public string EntityId { get; set; } // MaLuong

        public string TruongThayDoi { get; set; } // VD: "Thuong"
        public string GiaTriCu { get; set; } // Before (JSON string hoặc số)
        public string GiaTriMoi { get; set; } // After

        public string LyDo { get; set; } // Ghi chú từ modal xác nhận
        public DateTime? Timestamp { get; set; }
    }
}

// =========================================================================
// 5. CONFIGURATION VIEWMODELS (Tab 5: Cấu hình)
// =========================================================================
namespace AirlineTicketManagementSystem.ViewModels.HR.Settings
{
    // Dùng cho Tab Cấu hình Thuế và Bảo hiểm
    public class PayrollSettingViewModel
    {
        // Insurance Rules
        public decimal TyLeBHXH_NhanVien { get; set; }
        public decimal TyLeBHYT_NhanVien { get; set; }
        public decimal TyLeBHTN_NhanVien { get; set; }
        public decimal MucLuongCoSo { get; set; } // Mức trần đóng bảo hiểm

        // Tax Rules
        public decimal GiamTruBanThan { get; set; }
        public decimal GiamTruNguoiPhuThuoc { get; set; }

        // Formula
        public decimal HeSoOTNgayThuong { get; set; }
        public decimal HeSoOTNgayNghi { get; set; }
        public decimal HeSoOTNgayLe { get; set; }

        public string NguoiCapNhat { get; set; }
        public DateTime NgayCapNhatCuoi { get; set; }
    }
}

// =========================================================================
// 6. REQUEST VIEWMODELS (Gửi từ Client -> Server)
// =========================================================================
namespace AirlineTicketManagementSystem.ViewModels.HR.Requests
{
    // Phục vụ tính năng Virtual Scroll / Phân trang
    public class PayrollListFilterRequest
    {
        public int Thang { get; set; }
        public int Nam { get; set; }

        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 50;

        public string SearchTerm { get; set; }
        public string PhongBan { get; set; }
        public TrangThaiBangLuong? TrangThai { get; set; }

        public string SortBy { get; set; }
        public bool IsDescending { get; set; } = true;
    }

    // Dùng cho Inline Edit (Chỉnh sửa trực tiếp trên ô)
    public class UpdatePayrollItemRequest
    {
        public int MaLuong { get; set; }
        public decimal? PhuCap { get; set; }
        public decimal? Thuong { get; set; }
        public decimal? KhauTru { get; set; }
        public string GhiChu { get; set; }

        public int UserId { get; set; }
        public string ActionReason { get; set; }
    }

    // Dùng cho Bulk Edit (Sửa hàng loạt nhân viên)
    public class BulkUpdatePayrollRequest
    {
        public List<int> DanhSachMaLuong { get; set; }

        public decimal? PhuCapMoi { get; set; }
        public decimal? KhauTruMoi { get; set; }
        public string LyDo { get; set; }

        public int UserId { get; set; }
    }

    // Dùng cho Flow chuẩn bị (Sync Data)
    public class SyncPayrollDataRequest
    {
        public int Thang { get; set; }
        public int Nam { get; set; }

        public bool SyncChamCong { get; set; } = true;
        public bool SyncKPI { get; set; } = true;
        public bool SyncLeave { get; set; } = true;

        public int UserId { get; set; }
    }

    // Dùng cho Thưởng hàng loạt / Simulation
    public class ApplyBonusRuleRequest
    {
        public int Thang { get; set; }
        public int Nam { get; set; }
        public string PhongBan { get; set; }
        public string TieuChiKPI { get; set; }
        public decimal TyLePhanTram { get; set; }

        public int NguoiThucHienId { get; set; }
        public string LyDoChinhSua { get; set; }
    }

    // Dùng cho Flow Step 4 & 5 (Approve, Lock)
    public class ChangePayrollStateRequest
    {
        public int Thang { get; set; }
        public int Nam { get; set; }
        public TrangThaiBangLuong TrangThaiDich { get; set; }

        public List<string> PhongBanDuocDuyet { get; set; }

        public int UserId { get; set; }
        public string ChuKyXacNhan { get; set; }
    }
}