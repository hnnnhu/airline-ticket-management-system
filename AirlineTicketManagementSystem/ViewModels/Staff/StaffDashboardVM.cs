using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace AirlineTicketManagementSystem.ViewModels.Staff
{
    [Area("Staff")]
    public class StaffDashboardVM
    {
        // 1. Header & Profile
        public UserProfileVM UserProfile { get; set; }
        public List<SystemAlertVM> SystemAlerts { get; set; } // Cảnh báo hệ thống (NEW)

        // 2. KPI Cards & Sparklines (Nâng cấp)
        public KPIOverviewVM KPIs { get; set; }

        // 3. Biểu đồ trung tâm (NEW - Core Enterprise)
        public RevenueChartVM MainChart { get; set; }

        // 4. Phễu bán hàng - Sales Funnel (NEW)
        public SalesFunnelVM SalesFunnel { get; set; }

        // 5. Khối thao tác & Dữ liệu
        public List<QuickActionVM> QuickActions { get; set; }
        public List<BookingVM> RecentBookings { get; set; }

        // Hoạt động được gom nhóm theo ngày thay vì list phẳng (UPDATED)
        public Dictionary<string, List<ActivityVM>> GroupedActivities { get; set; }

        public AttendanceVM Attendance { get; set; }
    }

    #region --- 1. USER PROFILE & ALERTS ---
    public class UserProfileVM
    {
        public string FullName { get; set; }
        public string AvatarUrl { get; set; }
        public string Role { get; set; }
    }

    public class SystemAlertVM
    {
        public string Title { get; set; }
        public string Message { get; set; }
        public AlertSeverity Severity { get; set; }
        public DateTime CreatedAt { get; set; }
        public string TimeDisplay => CreatedAt.ToString("HH:mm");
    }

    public enum AlertSeverity
    {
        Info,
        Warning,
        Critical
    }
    #endregion

    #region --- 2. KPI WIDGETS VỚI SPARKLINE ---
    public class KPIOverviewVM
    {
        public KPIDetailVM TodayBookings { get; set; }
        public KPIDetailVM Revenue { get; set; }
        public KPIDetailVM NewCustomers { get; set; }
        public KPIDetailVM CompletionRate { get; set; }
    }

    public class KPIDetailVM
    {
        public string Title { get; set; }
        public string ValueDisplay { get; set; } // Raw text (e.g., "3", "12.500.000 ₫", "85%")
        public decimal RawValue { get; set; }

        // Phần trăm thay đổi
        public double DeltaPercent { get; set; }
        public string TrendDirection => DeltaPercent >= 0 ? "Up" : "Down";
        public string ComparisonLabel { get; set; } // VD: "vs hôm qua", "vs TB tuần"

        // Sparkline Data (Dữ liệu vẽ biểu đồ line nhỏ 7 ngày qua)
        public List<decimal> TrendData { get; set; } = new List<decimal>();
    }
    #endregion

    #region --- 3. BIỂU ĐỒ TRUNG TÂM & FUNNEL ---
    public class RevenueChartVM
    {
        public string Granularity { get; set; } // "hour" | "day" | "week"
        public List<string> Labels { get; set; } = new List<string>();

        // Series Data
        public List<decimal> RevenueData { get; set; } = new List<decimal>();
        public List<int> OrdersData { get; set; } = new List<int>();
    }

    public class SalesFunnelVM
    {
        public int Searched { get; set; }
        public int Booked { get; set; }
        public int Paid { get; set; }
        public int Ticketed { get; set; }

        // Tỉ lệ chuyển đổi tổng (Searched -> Ticketed)
        public double OverallConversionRate => Searched > 0 ? Math.Round((double)Ticketed / Searched * 100, 1) : 0;
    }
    #endregion

    #region --- 4. DANH SÁCH ĐƠN HÀNG (CORE) ---
    public class BookingVM
    {
        public string Code { get; set; }
        public string CustomerName { get; set; }
        public CustomerType CustType { get; set; } // NEW: Loại khách
        public string Itinerary { get; set; }

        public decimal Price { get; set; }
        public string FormattedPrice => Price.ToString("C0", new CultureInfo("vi-VN"));

        // Status System Nâng cấp
        public BookingStatus Status { get; set; }
        public PaymentStatus PaymentState { get; set; } // NEW: Trạng thái thanh toán

        public string AgentName { get; set; } // NEW: Nhân viên tạo đơn (hoặc Online)

        public DateTime CreatedTime { get; set; }
        public string TimeDisplay => CreatedTime.ToString("dd/MM/yyyy HH:mm");
    }

    public enum BookingStatus
    {
        Pending,
        Confirmed,
        Ticketed, // Đã xuất vé (New spec)
        Cancelled
    }

    public enum PaymentStatus
    {
        Unpaid,
        Paid,
        Refunded
    }

    public enum CustomerType
    {
        Standard,
        VIP,
        Corporate // Khách doanh nghiệp
    }
    #endregion

    #region --- 5. CHẤM CÔNG (CÓ CHECK-OUT & TIMELINE) ---
    public class AttendanceVM
    {
        public DateTime Date { get; set; }

        public TimeSpan? CheckInTime { get; set; }
        public string CheckInDisplay => CheckInTime.HasValue ? CheckInTime.Value.ToString(@"hh\:mm") : "--:--";

        // Cập nhật thêm Check-out
        public TimeSpan? CheckOutTime { get; set; }
        public string CheckOutDisplay => CheckOutTime.HasValue ? CheckOutTime.Value.ToString(@"hh\:mm") : "--:--";

        // Tổng giờ làm việc để vẽ thanh Progress Bar
        public double TotalHours { get; set; }

        public AttendanceStatus Status { get; set; }
    }

    public enum AttendanceStatus
    {
        OnTime,
        Late,
        Absent,
        Completed // Đã hoàn thành ca
    }
    #endregion

    #region --- 6. HOẠT ĐỘNG (GOM NHÓM & CÓ THỰC THỂ TRỎ TỚI) ---
    public class ActivityVM
    {
        public DateTime Timestamp { get; set; }
        public string TimeDisplay => Timestamp.ToString("HH:mm");

        public string ActionDescription { get; set; }
        public ActivityIconType IconType { get; set; }

        // NEW: Lưu trữ ID và loại thực thể để cho phép click redirect tới chi tiết
        public string EntityType { get; set; } // VD: "Order", "Customer", "Invoice"
        public string EntityId { get; set; }
    }

    public enum ActivityIconType
    {
        OrderCreated,
        OrderUpdated,
        CheckIn,
        CustomerAdded,
        SystemAlert,
        PayrollViewed
    }
    #endregion

    #region --- 7. QUICK ACTION ---
    public class QuickActionVM
    {
        public string Title { get; set; }
        public string IconClass { get; set; }
        public string ActionUrl { get; set; }
        public bool IsPrimary { get; set; } // NEW: Phân cấp nút bấm (Nút tạo đơn màu Solid, còn lại Outline)
    }
    #endregion
}