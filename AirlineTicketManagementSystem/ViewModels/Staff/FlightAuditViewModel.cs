using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AirlineTicketManagementSystem.ViewModels.Staff
{
    #region 1. Request ViewModels (Xử lý Input)

    /// <summary>
    /// ViewModel dùng khi nhân viên/hệ thống thực hiện cập nhật trạng thái chuyến bay.
    /// Đã lược bỏ các trường dữ liệu cũ (OldData) và định danh (User/IP) để tránh lỗ hổng bảo mật Over-posting.
    /// </summary>
    public class FlightStatusUpdateReqViewModel
    {
        [Required(ErrorMessage = "Mã chuyến bay là bắt buộc")]
        public int FlightId { get; set; }

        [Required(ErrorMessage = "Trạng thái mới không được để trống")]
        public string NewStatus { get; set; }

        public DateTime? NewTime { get; set; }

        public string NewGate { get; set; }

        [Required(ErrorMessage = "Bắt buộc phải nhập lý do thay đổi")]
        [StringLength(500, MinimumLength = 10, ErrorMessage = "Lý do phải từ 10-500 ký tự")]
        public string Reason { get; set; }
    }

    #endregion

    #region 2. Core Display ViewModels (Giao diện Audit Trail)

    /// <summary>
    /// Lớp generic hỗ trợ so sánh dữ liệu Cũ - Mới (Diff UI).
    /// Dùng để in đậm/đổi màu các cell bị thay đổi trên Table.
    /// </summary>
    public class StatusChangeItem<T>
    {
        public T OldValue { get; set; }
        public T NewValue { get; set; }

        // Frontend sẽ check biến này để quyết định có render highlight hay không
        public bool IsChanged => !EqualityComparer<T>.Default.Equals(OldValue, NewValue);
    }

    /// <summary>
    /// ViewModel đại diện cho 1 dòng lịch sử trên Audit Table.
    /// </summary>
    public class FlightAuditHistoryViewModel
    {
        public int AuditId { get; set; }
        public int FlightId { get; set; }
        public string FlightNumber { get; set; } // Ví dụ: VN123

        // --- Dữ liệu thay đổi (Diff Data) ---
        public StatusChangeItem<string> StatusChange { get; set; }
        public StatusChangeItem<DateTime?> ScheduleChange { get; set; }
        public StatusChangeItem<string> GateChange { get; set; }
        public string Reason { get; set; }

        // --- Định danh & Ngữ cảnh (User Identity) ---
        public string ActionType { get; set; } // ManualUpdate, SystemAuto, Cancel, Delay
        public string UpdatedByName { get; set; }
        public string UserAvatarUrl { get; set; } // Phục vụ render Avatar tròn
        public string UserRole { get; set; }      // VD: "Admin", "Staff", "System" - Giúp set opacity text
        public string IpAddress { get; set; }

        // --- Xử lý Thời gian ---
        public DateTime UpdatedAt { get; set; }
        public string UpdatedAtRelative { get; set; } // VD: "5 phút trước", "Hôm qua" (Tính toán từ Service)

        // --- UI Metadata (Fintech Polish) ---
        // Semantic Token cho màu sắc trạng thái
        public string StatusColorToken => ActionType switch
        {
            "Cancel" => "red",
            "Delay" => "orange",
            "SystemAuto" => "blue",
            _ => "green" // On-time / Phục hồi
        };

        // Gợi ý Icon name cho Frontend (Dùng feather-icons hoặc heroicons)
        public string ActionIcon => ActionType switch
        {
            "Cancel" => "x-circle",
            "Delay" => "alert-triangle",
            "SystemAuto" => "cpu",
            _ => "clock"
        };
    }

    #endregion

    #region 3. Dashboard & Contextual Alerts (Giao diện Tổng quan)

    /// <summary>
    /// Cảnh báo theo ngữ cảnh (Contextual Alert).
    /// Đáp ứng việc hiển thị Banner khi có lỗi hoặc trạng thái Empty State.
    /// </summary>
    public class SystemAlertViewModel
    {
        public string AlertId { get; set; }
        public string AlertType { get; set; } // VD: "DelaySpike", "GateConflict"
        public string Title { get; set; }     // VD: "Tăng đột biến chuyến bay Delay"
        public string Message { get; set; }   // Chi tiết lỗi

        // "Critical" (Đỏ), "Warning" (Vàng), "Info" (Xanh/Neutral)
        public string Severity { get; set; }

        // Nếu False -> Trả về Empty State "Hệ thống đang hoạt động ổn định"
        public bool IsActive => Severity == "Critical" || Severity == "Warning";

        // Link hoặc Action để giải quyết cảnh báo (Ví dụ: Mở modal điều hướng)
        public string ActionUrl { get; set; }
    }

    /// <summary>
    /// ViewModel bao trùm cho Hero Section và toàn bộ màn hình Dashboard.
    /// </summary>
    public class FlightAuditDashboardViewModel
    {
        // --- KPI Metrics (Hero Section) ---
        public int TotalFlights { get; set; }
        public int TotalDelays { get; set; }
        public int TotalCancels { get; set; }
        public double OnTimeRate { get; set; } // Hiển thị font siêu lớn màu Green

        // --- Contextual Alerts ---
        // Danh sách các cảnh báo hiện tại của hệ thống
        public List<SystemAlertViewModel> ActiveAlerts { get; set; } = new List<SystemAlertViewModel>();

        // --- Audit Core Module ---
        // Load sẵn lịch sử thay đổi mới nhất
        public List<FlightAuditHistoryViewModel> RecentLogs { get; set; } = new List<FlightAuditHistoryViewModel>();
    }

    #endregion

    #region 4. Search & Filter (Thanh công cụ)

    /// <summary>
    /// ViewModel để hứng dữ liệu từ Form Search/Filter.
    /// </summary>
    public class FlightAuditFilterViewModel
    {
        public int? FlightId { get; set; }
        public string FlightNumber { get; set; }

        // Dropdown filter: All, System, Manual
        public string ActionType { get; set; }

        // Tìm theo người dùng
        public string UpdatedByUserId { get; set; }

        // Range thời gian
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }

        // Phân trang
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    /// <summary>
    /// Wrapper trả về kết quả kèm thông tin phân trang (Paging).
    /// </summary>

    #endregion
}