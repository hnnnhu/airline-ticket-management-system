using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AirlineTicketManagementSystem.ViewModels.HR
{
    public class LeaveViewModels
    {
        // =========================
        // 1. ROOT DASHBOARD
        // =========================
        public class Dashboard
        {
            public Kpi Kpis { get; set; }
            public Analytics AnalyticsData { get; set; }
            public Filter Filter { get; set; }
            public Pagination PaginationInfo { get; set; }
            public List<ListItem> DanhSachDon { get; set; }
            public Detail SelectedDon { get; set; }
            public List<int> SelectedIds { get; set; } = new();

            // Bổ sung: Dữ liệu cho Calendar View (Mục IX)
            public List<CalendarEvent> LichNghi { get; set; }
        }

        // =========================
        // 2. KPI HEADER
        // =========================
        public class Kpi
        {
            public int TongDon { get; set; }
            public int ChoDuyet { get; set; }
            public int DaDuyet { get; set; }
            public int TuChoi { get; set; }

            // Bổ sung (Mục IV)
            public int NhanVienNghiHomNay { get; set; }
        }

        // =========================
        // 3. ANALYTICS (TRENDS & CHARTS)
        // =========================
        public class Analytics
        {
            public int TongDon30Ngay { get; set; }
            public int ChoDuyet { get; set; }
            public int DaDuyet { get; set; }
            public int TuChoi { get; set; }
            // Có thể thêm List<TrendPoint> cho Mini chart (7 ngày) nếu cần render từ server
        }

        // =========================
        // 4. FILTER BAR
        // =========================
        public class Filter
        {
            public string Keyword { get; set; }
            public string TrangThai { get; set; }
            public string LoaiNghi { get; set; }

            // Bổ sung (Mục VI)
            public string PhongBan { get; set; }

            public DateTime? TuNgay { get; set; }
            public DateTime? DenNgay { get; set; }
            public int? MaQuanLy { get; set; }

            public int Page { get; set; } = 1;
            public int PageSize { get; set; } = 10;
        }

        // =========================
        // 5. PAGINATION INFO
        // =========================
        public class Pagination
        {
            public int CurrentPage { get; set; }
            public int PageSize { get; set; }
            public int TotalItems { get; set; }
            public int TotalPages => (int)Math.Ceiling((double)TotalItems / PageSize);
            public bool HasPreviousPage => CurrentPage > 1;
            public bool HasNextPage => CurrentPage < TotalPages;
        }

        // =========================
        // 6. TABLE LIST ITEM
        // =========================
        public class ListItem
        {
            public int MaDonNghiPhep { get; set; }
            public int MaNV { get; set; }
            public string TenNhanVien { get; set; }
            public string Email { get; set; }
            public string AvatarUrl { get; set; }

            // Bổ sung (Mục V)
            public string PhongBan { get; set; }
            public string LoaiNghi { get; set; }
            public DateTime NgayBatDau { get; set; }
            public DateTime NgayKetThuc { get; set; }
            public decimal SoNgayNghi { get; set; }

            // Bổ sung (Mục V - Để UX hiển thị ngày nộp đơn)
            public DateTime NgayTaoDon { get; set; }
            public string TrangThai { get; set; }

            public string TrangThaiText => TrangThai switch
            {
                "ChoDuyet" => "Chờ duyệt",
                "DaDuyet" => "Đã duyệt",
                "TuChoi" => "Từ chối",
                "YeuCauChinhSua" => "Yêu cầu chỉnh sửa",
                _ => TrangThai
            };
        }

        // =========================
        // 7. DETAIL DRAWER
        // =========================
        public class Detail
        {
            public int MaDonNghiPhep { get; set; }
            public EmployeeShort NhanVien { get; set; }
            public string LoaiNghi { get; set; }
            public string LyDo { get; set; }
            public DateTime NgayBatDau { get; set; }
            public DateTime NgayKetThuc { get; set; }
            public decimal SoNgayNghi { get; set; }
            public string TrangThai { get; set; }
            public DateTime NgayTaoDon { get; set; }
            public DateTime? NgayDuyet { get; set; }
            public string NguoiDuyet { get; set; }
            public string PhanHoiCuaQuanLy { get; set; }

            // Bổ sung: Quỹ phép (CRITICAL - Mục VIII, XV)
            public Balance QuyPhep { get; set; }

            // Bổ sung: Minh chứng (Mục VIII)
            public List<Attachment> DinhKem { get; set; }

            public List<ChamCongItem> ChamCongs { get; set; }
            public List<History> LichSu { get; set; }
        }

        // =========================
        // 8. EMPLOYEE MINI
        // =========================
        public class EmployeeShort
        {
            public int MaNV { get; set; }
            public string HoTen { get; set; }
            public string Email { get; set; }
            // Bổ sung cho panel detail
            public string AvatarUrl { get; set; }
            public string PhongBan { get; set; }
        }

        // =========================
        // 9. LEAVE BALANCE (BỔ SUNG)
        // =========================
        public class Balance
        {
            public decimal TongPhep { get; set; }
            public decimal DaNghi { get; set; }
            public decimal ConLai { get; set; }
        }

        // =========================
        // 10. ATTACHMENTS (BỔ SUNG)
        // =========================
        public class Attachment
        {
            public string TenFile { get; set; }
            public string Url { get; set; }
        }

        // =========================
        // 11. CALENDAR EVENT (BỔ SUNG MỤC IX)
        // =========================
        public class CalendarEvent
        {
            public DateTime Ngay { get; set; }
            public List<EmployeeShort> NhanVienNghi { get; set; }
        }

        // =========================
        // 12. CHẤM CÔNG & HISTORY
        // =========================
        public class ChamCongItem
        {
            public DateTime Ngay { get; set; }
            public string TrangThai { get; set; }
        }

        public class History
        {
            public DateTime ThoiGian { get; set; }
            public string HanhDong { get; set; }
            public string NguoiThucHien { get; set; }
            // Bổ sung: Có thể có note trong lịch sử
            public string GhiChu { get; set; }
        }

        // =========================
        // 13. ACTIONS
        // =========================
        public class Action
        {
            public int MaDonNghiPhep { get; set; }
            [Required]
            public string Type { get; set; }
            public string? PhanHoi { get; set; }
        }

        public class BulkAction
        {
            public List<int> Ids { get; set; }
            public string Type { get; set; }
        }
    }
}