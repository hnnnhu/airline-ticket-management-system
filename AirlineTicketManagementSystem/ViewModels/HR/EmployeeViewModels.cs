using AirlineTicketManagementSystem.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AirlineTicketManagementSystem.ViewModels.HR
{
    [Area("Manager")]
    public class EmployeeFilterVM
    {
        public string? Keyword { get; set; } // Tìm theo Tên, Email, SĐT, CCCD

        public int? MaVaiTro { get; set; } // Lọc theo chức vụ

        public TrangThaiNhanVien? TrangThai { get; set; } // Đã chuyển sang dùng Enum

        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = 10;
    }

    public class EmployeeListItemVM
    {
        public int MaNV { get; set; }
        public string HoTen { get; set; }
        public string Email { get; set; }
        public string SDT { get; set; }
        public string ChucVu { get; set; }
        public DateTime NgayVaoLam { get; set; }

        public string? TenNguoiQuanLy { get; set; } // MỚI: Hiển thị ai đang quản lý nhân viên này

        public TrangThaiNhanVien TrangThai { get; set; } // Enum

        public string? AvatarUrl { get; set; }
        public int MaTaiKhoan { get; set; }
    }

    public class EmployeeFormVM
    {
        public int? MaNV { get; set; }

        // ==========================================
        // 1. THÔNG TIN CÁ NHÂN
        // ==========================================
        [Required(ErrorMessage = "Vui lòng nhập họ nhân viên.")]
        [StringLength(50, ErrorMessage = "Họ không được vượt quá 50 ký tự.")]
        public string Ho { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên nhân viên.")]
        [StringLength(50, ErrorMessage = "Tên không được vượt quá 50 ký tự.")]
        public string Ten { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn ngày sinh.")]
        public DateTime? NgaySinh { get; set; } // Thêm '?' để bắt lỗi tiếng Việt

        [Required(ErrorMessage = "Vui lòng chọn giới tính.")]
        public string GioiTinh { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ email.")]
        [EmailAddress(ErrorMessage = "Địa chỉ email không đúng định dạng (VD: email@company.com).")]
        [StringLength(100, ErrorMessage = "Email không được vượt quá 100 ký tự.")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại di động.")]
        [RegularExpression(@"^(0[3|5|7|8|9])+([0-9]{8})\b", ErrorMessage = "Số điện thoại không hợp lệ. Vui lòng nhập đúng định dạng 10 số (VD: 0912345678).")]
        public string SDT { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ liên hệ.")]
        [StringLength(200, ErrorMessage = "Địa chỉ không được vượt quá 200 ký tự.")]
        public string DiaChi { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số CCCD/CMND.")]
        [RegularExpression(@"^\d{12}$", ErrorMessage = "CCCD phải bao gồm chính xác 12 chữ số và không chứa ký tự khác.")]
        public string CCCD { get; set; }

        [Required(ErrorMessage = "Vui lòng thiết lập mức lương cơ bản.")]
        // Khai báo rõ kiểu decimal và bọc số trong dấu nháy kép ""
        [Range(typeof(decimal), "1000000", "100000000000", ErrorMessage = "Mức lương cơ bản không hợp lệ (Phải từ 1,000,000 VNĐ trở lên).")]
        public decimal? LuongCoBan { get; set; }

        // ==========================================
        // 2. CÔNG VIỆC & PHÂN QUYỀN
        // ==========================================
        [Required(ErrorMessage = "Vui lòng chọn ngày vào làm.")]
        public DateTime? NgayVaoLam { get; set; } // Thêm '?'

        // Không để [Required] vì có thể là nhân viên cấp cao nhất (CEO) không có người quản lý
        public int? MaNguoiQuanLy { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn trạng thái công việc.")]
        public TrangThaiNhanVien? TrangThai { get; set; } // Thêm '?' để bắt lỗi Dropdown chưa chọn

        [Required(ErrorMessage = "Vui lòng chọn chức vụ / vai trò cho nhân viên này.")]
        public int? MaVaiTro { get; set; } // Thêm '?'

        // ==========================================
        // 3. THÔNG TIN TÀI KHOẢN (Tùy chọn tạo)
        // ==========================================
        public bool TaoTaiKhoan { get; set; }

        // Validate độ dài nếu có nhập
        [StringLength(50, MinimumLength = 5, ErrorMessage = "Tên đăng nhập phải từ 5 đến 50 ký tự.")]
        public string? Username { get; set; }

        [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu phải có ít nhất 6 ký tự.")]
        public string? Password { get; set; }

        // ==========================================
        // 4. TÀI LIỆU ĐÍNH KÈM
        // ==========================================
        public IFormFile? Avatar { get; set; }
    }

    // ==========================================
    // CÁC TABS CHI TIẾT KHI XEM HỒ SƠ 1 NHÂN VIÊN
    // ==========================================
    public class EmployeeTabsVM
    {
        public EmployeeLeaveQuotaVM LeaveQuota { get; set; } // MỚI: Hiển thị quỹ phép năm hiện tại
        public List<EmployeeLeaveVM> Leaves { get; set; }
        public List<EmployeeAttendanceVM> Attendances { get; set; }
        public List<EmployeeSalaryVM> Salaries { get; set; }
        public List<EmployeeAuditLogVM> AuditLogs { get; set; }
    }

    // MỚI: View Model cho Quỹ Phép Năm
    public class EmployeeLeaveQuotaVM
    {
        public int Nam { get; set; }
        public int SoNgayPhepToiDa { get; set; }
        public decimal SoNgayDaSuDung { get; set; }
        public decimal SoNgayPhepDaThanhToan { get; set; }
        public decimal SoNgayPhepHienTai { get; set; }
    }

    public class EmployeeLeaveVM
    {
        public int MaDonNghiPhep { get; set; }
        public DateTime NgayBatDau { get; set; }
        public DateTime NgayKetThuc { get; set; }
        public decimal SoNgayNghi { get; set; } // Cập nhật sang decimal
        public string LoaiNghi { get; set; }
        public string LyDo { get; set; }
        public string TrangThai { get; set; } // ChoDuyet, DaDuyet...
        public string? NguoiDuyet { get; set; } // Tên người duyệt
        public string? PhanHoiCuaQuanLy { get; set; }
    }

    public class EmployeeAttendanceVM
    {
        public DateTime NgayLamViec { get; set; } // Sửa tên biến cho khớp Model
        public TimeSpan? GioVao { get; set; }
        public TimeSpan? GioRa { get; set; }

        public TrangThaiChamCong TrangThai { get; set; } // Dùng Enum chấm công

        // MỚI: Dữ liệu OT và Online
        public decimal SoGioOT { get; set; }
        public string? DiaChiIP { get; set; }
        public string? ThietBi { get; set; }
        public string? GhiChu { get; set; }
    }

    public class EmployeeSalaryVM
    {
        public int MaLuong { get; set; }
        public int Thang { get; set; }
        public int Nam { get; set; }

        // Chi tiết bảng lương
        public decimal LuongCoBan { get; set; }
        public decimal TongGioOT { get; set; }
        public decimal TienOT { get; set; }
        public decimal Thuong { get; set; }
        public decimal KhauTru { get; set; }
        public decimal TongLuong { get; set; } // Thực lãnh

        public string TrangThai { get; set; } // MoiTao, DaChot...
    }

    public class EmployeeAuditLogVM
    {
        public DateTime ThoiGian { get; set; }
        public string HanhDong { get; set; }
        public string TenBang { get; set; }
        public string NguoiThucHien { get; set; }
        public string? GiaTriCu { get; set; }
        public string? GiaTriMoi { get; set; }
    }

    public class EmployeeSummaryVM
    {
        public int TongNhanVien { get; set; }
        public int DangLam { get; set; } // Ánh xạ với TrangThaiNhanVien.DangLam
        public int NghiViec { get; set; } // Ánh xạ với TrangThaiNhanVien.NghiViec
        public int TamNghi { get; set; } // Đổi ThuViec thành TamNghi cho khớp với Enum bạn có
    }

    public class EmployeePageVM
    {
        public EmployeeFilterVM Filter { get; set; }
        public List<EmployeeListItemVM> Employees { get; set; }
        public EmployeeSummaryVM Summary { get; set; }
    }
}