using System;
using System.Collections.Generic;
// using AirlineTicketManagementSystem.Enums; // Thay thế bằng namespace Enum thực tế của bạn

namespace AirlineTicketManagementSystem.ViewModels.HR
{
    /// <summary>
    /// Wrapper class chứa toàn bộ ViewModels cho Module Quản lý Chấm Công (Attendance)
    /// Chuẩn UI/UX SaaS: Data-first, Action-driven
    /// </summary>
    public class AttendanceViewModels
    {
        // =====================================================
        // 1. MAIN DASHBOARD (Mục 2)
        // =====================================================
        public class Dashboard
        {
            public DateTime LastSync { get; set; } = DateTime.Now;
            public DashboardKpis KpiDashboard { get; set; } = new DashboardKpis();
            public FilterParams Filter { get; set; } = new FilterParams();
            public Pagination PaginationInfo { get; set; } = new Pagination();
            public List<RecordItem> Records { get; set; } = new List<RecordItem>();
            public List<SystemAlert> Alerts { get; set; } = new List<SystemAlert>();
        }

        // =====================================================
        // 2. GLOBAL FILTERS & SMART TOOLBAR (Mục 3 & 5)
        // =====================================================
        public class FilterParams
        {
            public string Keyword { get; set; } // Tìm theo tên / mã NV / email
            public DateTime TuNgay { get; set; } = DateTime.Today;
            public DateTime DenNgay { get; set; } = DateTime.Today;

            // Bắt buộc theo Spec
            public int? PhongBanId { get; set; }
            public int? CaLamViecId { get; set; }
            public int? TrangThaiId { get; set; } // Thay thế bằng Enum thực tế nếu cần

            // Smart Toolbar Sorting
            public string SortBy { get; set; } = "Date"; // "Date" | "LateMinutes" | "OT"
            public bool IsDescending { get; set; } = true;

            // Phân trang
            public int Page { get; set; } = 1;
            public int PageSize { get; set; } = 50; // Mặc định scale tốt hơn

            // Multi-view mode (Mục 8)
            public string ViewMode { get; set; } = "Table"; // "Table" | "Timeline" | "Calendar"
        }

        // =====================================================
        // 3. KPI DASHBOARD - ANALYTICS LAYER (Mục 4)
        // =====================================================
        public class DashboardKpis
        {
            // Row 1 - Core Attendance
            public KpiCard TotalEmployees { get; set; }
            public KpiCard PresentToday { get; set; }
            public KpiCard Absent { get; set; }
            public KpiCard NotCheckedOut { get; set; }

            // Row 2 - Quality Metrics
            public KpiCard LateArrivals { get; set; }
            public KpiCard EarlyLeaves { get; set; }
            public KpiCard AvgWorkingHours { get; set; }
            public KpiCard OtHours { get; set; }
        }

        /// <summary>
        /// Component chuẩn cho 1 thẻ KPI (Có Trend & Comparison)
        /// </summary>
        public class KpiCard
        {
            public string Label { get; set; }
            public string Value { get; set; }
            public string SubText { get; set; } // VD: "hours", "nhân viên"

            // Trend & Comparison
            public TrendDirection Trend { get; set; } // Up, Down, Neutral
            public string ComparisonText { get; set; } // VD: "+3 vs yesterday"

            // UI Chart (Dùng cho Sparkline/Mini Chart trên UI)
            public List<int> MiniChartData { get; set; } = new List<int>();
        }

        // =====================================================
        // 4. DATA TABLE CORE (Mục 6)
        // =====================================================
        public class RecordItem
        {
            public int MaChamCong { get; set; }
            public int MaNV { get; set; }
            public string HoTen { get; set; }
            public string Avatar { get; set; }
            public string Email { get; set; }

            public DateTime Ngay { get; set; }

            // Core Time Logic
            public TimeSpan? GioVao { get; set; }
            public TimeSpan? GioRa { get; set; }
            public string ThoiGianLam { get; set; } // Format: "8h 30m"

            // THÔNG TIN BẮT BUỘC BỔ SUNG THEO SPEC
            public string CaLam { get; set; } // VD: "Ca sáng (08:00 - 17:00)"
            public int SoPhutTre { get; set; } // Quantified data
            public int SoPhutVeSom { get; set; } // Quantified data
            public string WorkMode { get; set; } // "Remote" | "Onsite"
            public decimal GioOT { get; set; }

            // Status chuẩn hóa
            public string TrangThai { get; set; } // "On-time", "Late", "Early Leave", "Absent", "In Progress"

            // UX Nâng cao: Highlight thông minh (Row styling)
            public string RowHighlightClass => TrangThai switch
            {
                "Late" or "Early Leave" => "bg-warning-light", // Trễ -> Vàng nhạt
                "Absent" => "bg-danger-light",               // Vắng -> Đỏ nhạt
                "In Progress" => "bg-info-light",            // Chưa checkout -> Xanh nhạt
                _ => "" // On-time -> Bình thường
            };

            public string StatusBadgeClass => TrangThai switch
            {
                "On-time" => "badge-success",
                "Late" => "badge-warning",
                "Absent" => "badge-danger",
                "In Progress" => "badge-info",
                _ => "badge-secondary"
            };
        }

        // =====================================================
        // 5. RIGHT DRAWER DETAIL (Mục 7) - QUAN TRỌNG NHẤT
        // =====================================================
        public class DrawerDetail
        {
            public int MaChamCong { get; set; }

            // Header Profile
            public string HoTen { get; set; }
            public string ChucVu { get; set; }
            public string Avatar { get; set; }

            // Attendance Summary
            public string CaLam { get; set; } // VD: "08:00 - 17:00"
            public string TrangThai { get; set; }
            public int TongPhutTre { get; set; }
            public int TongPhutVeSom { get; set; }

            // Timeline Builder
            public List<TimelineEvent> Timeline { get; set; } = new List<TimelineEvent>();

            // Location
            public string DiaChiIP { get; set; }
            public string GpsLocation { get; set; } // Link Google Map hoặc Tên đường
            public string ThietBi { get; set; }

            public string GhiChu { get; set; }
        }

        public class TimelineEvent
        {
            public string ThoiGian { get; set; } // VD: "08:15"
            public string HanhDong { get; set; } // "Check-in", "Break Start", "Check-out"
            public string LoaiHanhDong { get; set; } // Dùng để tô màu icon: "success", "warning", "info"
        }

        // =====================================================
        // 6. ALERT SYSTEM (Mục 10)
        // =====================================================
        public class SystemAlert
        {
            public AlertSeverity Severity { get; set; }
            public string Message { get; set; } // VD: "⚠️ 5 nhân viên chưa checkout"
            public string ActionUrl { get; set; } // Link xử lý nhanh
        }

        // =====================================================
        // 7. ENTERPRISE ACTIONS (Mục 11 - Bulk Actions)
        // =====================================================
        public class BulkActionCommand
        {
            public List<int> SelectedIds { get; set; } = new List<int>();
            public string ActionType { get; set; } // "Approve", "MarkAbsent", "AdjustTime"
            public string LyDo { get; set; }
            public TimeSpan? NewTime { get; set; } // Cho trường hợp Adjust Time
        }

        public class Pagination
        {
            public int CurrentPage { get; set; }
            public int PageSize { get; set; }
            public int TotalItems { get; set; }
            public int TotalPages => TotalItems == 0 ? 0 : (int)Math.Ceiling((double)TotalItems / PageSize);
        }

        // =====================================================
        // ENUMS
        // =====================================================
        public enum TrendDirection
        {
            Up,
            Down,
            Neutral
        }

        public enum AlertSeverity
        {
            Info,
            Warning, // Trễ, Chưa checkout
            Critical // Vắng mặt hàng loạt, OT vượt ngưỡng
        }
    }
}