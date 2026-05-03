using AirlineTicketManagementSystem.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace AirlineTicketManagementSystem.ViewModels.HR
{
    // ==========================================
    // 1. PAGE & ITEM (Danh sách & KPI Cards)
    // ==========================================
    public class PositionPageVM
    {
        public List<PositionItemVM> Items { get; set; } = new();
        public PositionFilterVM Filter { get; set; } = new();
        public PaginationVM Pagination { get; set; } = new();

        public bool IsEmpty => Items == null || !Items.Any();

        // KPI Cards Data (30% Layout)
        public int TotalItems { get; set; }
        public int ActiveCount { get; set; }
        public int InactiveCount => TotalItems - ActiveCount;
        public decimal ActivePercentage => TotalItems > 0 ? Math.Round((decimal)ActiveCount / TotalItems * 100, 1) : 0;
        public int AverageHeadcount { get; set; }
        public string TopRoleName { get; set; } = "N/A";
        public int TopRoleUsage { get; set; }
    }

    public class PositionItemVM
    {
        public int Id { get; set; }
        public string TenVaiTro { get; set; } = string.Empty;
        public int LoaiVaiTro { get; set; }
        public string LoaiLabel => LoaiVaiTro == 1 ? "Quản trị viên" : LoaiVaiTro == 2 ? "Quản lý" : LoaiVaiTro == 4 ? "Nhân viên" : "Chưa phân loại";

        // Headcount Tracking
        public int SoNhanVien { get; set; }
        public int SoLuongToiDa { get; set; }
        public bool IsFull => SoLuongToiDa > 0 && SoNhanVien >= SoLuongToiDa;
        public decimal CapacityPercentage => SoLuongToiDa > 0 ? Math.Round((decimal)SoNhanVien / SoLuongToiDa * 100, 1) : 0;

        public bool CoNhanVien => SoNhanVien > 0;
        public TrangThaiVaiTro TrangThai { get; set; }
        public string? MoTa { get; set; }
    }

    public class PositionFilterVM
    {
        public string? Keyword { get; set; }
        public int? LoaiVaiTro { get; set; }
        public TrangThaiVaiTro? TrangThai { get; set; }
    }

    public class PaginationVM
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public int TotalItems { get; set; }
        public int TotalPages => (int)Math.Ceiling((double)TotalItems / PageSize);
    }

    // ==========================================
    // 2. DETAIL (Side Panel: Info, Users, Logs)
    // ==========================================
    public class PositionDetailVM
    {
        public int Id { get; set; }
        public string TenVaiTro { get; set; } = string.Empty;
        public TrangThaiVaiTro TrangThai { get; set; }
        public string? MoTa { get; set; }

        // Cảnh báo / Tracking
        public int SoLuongToiDa { get; set; }
        public bool IsFull => SoLuongToiDa > 0 && TongNhanVien >= SoLuongToiDa;

        // Tabs Data
        public int TongNhanVien { get; set; }
        public int DangHoatDong { get; set; }
        public int NgungHoatDong { get; set; }
        public List<EmployeeInRoleVM> Employees { get; set; } = new();
        public List<PositionHistoryVM> NhatKy { get; set; } = new();
    }

    public class PositionHistoryVM
    {
        public DateTime ThoiGian { get; set; }
        public string NguoiThucHien { get; set; } = string.Empty;
        public string HanhDong { get; set; } = string.Empty;
        public string NoiDung { get; set; } = string.Empty;
        public string? GiaTriCu { get; set; }
        public string? GiaTriMoi { get; set; }
    }

    public class EmployeeInRoleVM
    {
        public int Id { get; set; }
        public string HoTen { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public TrangThaiNhanVien TrangThai { get; set; }
    }

    // ==========================================
    // 3. FORMS (Create/Edit)
    // ==========================================
    public class PositionFormVM
    {
        public int? Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên chức vụ.")]
        [StringLength(100, ErrorMessage = "Tên chức vụ không được vượt quá 100 ký tự.")]
        public string TenVaiTro { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn loại vai trò.")]
        public int LoaiVaiTro { get; set; }

        [Range(0, 10000, ErrorMessage = "Số lượng tối đa không hợp lệ (0 = Không giới hạn).")]
        public int SoLuongToiDa { get; set; } = 0;

        [StringLength(500, ErrorMessage = "Mô tả không vượt quá 500 ký tự.")]
        public string? MoTa { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn trạng thái.")]
        public TrangThaiVaiTro TrangThai { get; set; }
    }
}