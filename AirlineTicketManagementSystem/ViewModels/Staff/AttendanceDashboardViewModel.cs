using System;
using System.Collections.Generic;
using System.Globalization;

namespace AirlineTicketManagementSystem.ViewModels.Staff
{
    /// <summary>
    /// ViewModel quản lý toàn bộ dữ liệu và trạng thái UI cho màn hình Điểm danh (Chấm công)
    /// Hỗ trợ 2 Tab: Hôm nay & Lịch sử
    /// Thiết kế chuẩn UI/UX Mobile-First (max-width: 480px)
    /// </summary>
    public class AttendanceDashboardViewModel
    {
        #region 1. TAB HÔM NAY: THÔNG TIN CHUNG (TODAY STATUS CARD)

        public DateTime CurrentDate { get; set; } = DateTime.Now;

        // Format: "Thứ 3, 07/04/2026"
        public string CurrentDateFormatted => CurrentDate.ToString("dddd, dd/MM/yyyy", new CultureInfo("vi-VN"));

        public TimeSpan? GioVao { get; set; }
        public TimeSpan? GioRa { get; set; }

        public string GioVaoFormatted => GioVao.HasValue ? GioVao.Value.ToString(@"hh\:mm") : "--:--";
        public string GioRaFormatted => GioRa.HasValue ? GioRa.Value.ToString(@"hh\:mm") : "--:--";

        // Tính tổng thời gian (hoặc gán từ Controller)
        public string TotalTimeFormatted
        {
            get
            {
                if (GioVao.HasValue && GioRa.HasValue)
                {
                    var total = GioRa.Value - GioVao.Value;
                    return $"{(int)total.TotalHours:D2}h {total.Minutes:D2}m";
                }
                return "--h --m";
            }
        }

        // Giá trị từ DB: "Chưa check-in", "Đã check-in", "Đã check-out", "Đi trễ", "Lỗi"
        public string TrangThai { get; set; }

        /// <summary>
        /// Logic render màu sắc Badge dựa theo Design Token
        /// </summary>
        public string StatusBadgeCssClass => TrangThai switch
        {
            "Chưa check-in" => "bg-gray-100 text-gray-500", // Gray-100
            "Đã check-in" => "bg-blue-100 text-primary",    // Blue-100 / Primary (#2563EB)
            "Đã check-out" => "bg-green-100 text-success",  // Green-100 / Success (#16A34A)
            "Đi trễ" => "bg-orange-100 text-warning",       // Orange-100 / Warning (#F59E0B)
            "Lỗi" => "bg-red-100 text-danger",              // Red-100 / Danger (#DC2626)
            _ => "bg-gray-100 text-gray-500"
        };

        #endregion

        #region 2. TAB HÔM NAY: ACTION BUTTON & STATE MACHINE (UX Cốt lõi)

        /// <summary>
        /// State Machine: NOT_CHECKED_IN -> CHECKED_IN -> CHECKED_OUT
        /// Tự động xác định trạng thái dựa vào Giờ Vào / Giờ Ra
        /// </summary>
        public AttendanceState CurrentState
        {
            get
            {
                if (!GioVao.HasValue) return AttendanceState.NotCheckedIn;
                if (GioVao.HasValue && !GioRa.HasValue) return AttendanceState.CheckedIn;
                return AttendanceState.CheckedOut;
            }
        }

        // Tên nút hiển thị
        public string ActionButtonLabel => CurrentState switch
        {
            AttendanceState.NotCheckedIn => "Check-in ngay",
            AttendanceState.CheckedIn => "Check-out",
            AttendanceState.CheckedOut => "Hoàn tất",
            _ => "Không khả dụng"
        };

        // Màu sắc nút
        public string ActionButtonCssClass => CurrentState switch
        {
            AttendanceState.NotCheckedIn => "btn-primary", // Background: Primary (#2563EB)
            AttendanceState.CheckedIn => "btn-danger",     // Background: Danger (#DC2626)
            AttendanceState.CheckedOut => "btn-gray",      // Background: Gray-500, disabled
            _ => "btn-gray"
        };

        // Disable nút nếu đã hoàn tất quy trình
        public bool IsActionDisabled => CurrentState == AttendanceState.CheckedOut || IsSaiGPS;

        #endregion

        #region 3. TAB HÔM NAY: TIMELINE CARD

        public List<AttendanceTimelineItem> Timelines { get; set; } = new List<AttendanceTimelineItem>();

        #endregion

        #region 4. TAB HÔM NAY: DEVICE INFO CARD (Bảo mật & Vị trí)

        public string DiaChiIP { get; set; }     // VD: 192.168.1.1
        public string ThietBi { get; set; }      // VD: Chrome - Windows
        public string ViTri { get; set; }        // VD: Hồ Chí Minh

        #endregion

        #region 5. TAB LỊCH SỬ: DANH SÁCH & BỘ LỌC (MỚI THÊM)

        // Phục vụ cho bộ lọc dropdown chọn tháng/năm trên UI
        public int SelectedMonth { get; set; } = DateTime.Now.Month;
        public int SelectedYear { get; set; } = DateTime.Now.Year;

        // Thống kê nhanh cho tab Lịch sử
        public int TongSoNgayDiLam { get; set; }
        public int TongSoNgayDiTre { get; set; }
        public double TongSoGioLamViec { get; set; }

        // Danh sách dữ liệu chấm công hiển thị trên Tab Lịch Sử
        public List<AttendanceHistoryItem> LichSuChamCong { get; set; } = new List<AttendanceHistoryItem>();

        #endregion

        #region 6. EDGE CASE UX & DATA BINDING

        // Tooltip hoặc label phụ
        public double? SoGioOT { get; set; }

        // Hiển thị Modal hoặc Accordion
        public string GhiChu { get; set; }

        // Case: Quên check-out hôm trước (Highlight đỏ, yêu cầu giải trình)
        public bool IsQuenCheckOut { get; set; }

        // Case: Check-in 2 lần liên tiếp (Chặn UI)
        public bool IsDuplicateCheckIn { get; set; }

        // Case: Sai GPS (Hiển thị cảnh báo Warning, khóa nút)
        public bool IsSaiGPS { get; set; }

        #endregion
    }

    /// <summary>
    /// Item cho Timeline Card (Dùng trong Tab Hôm nay)
    /// </summary>
    public class AttendanceTimelineItem
    {
        public TimeSpan Time { get; set; }
        public string TimeFormatted => Time.ToString(@"hh\:mm");

        public string ActionName { get; set; } // VD: "Check-in", "Nghỉ trưa", "Vào làm lại"

        // Tùy chọn để đổi màu Dot trên timeline (mặc định là Primary, lỗi là Danger)
        public string DotColorClass { get; set; } = "dot-primary";
    }

    /// <summary>
    /// Item cho History List (Dùng trong Tab Lịch sử)
    /// </summary>
    public class AttendanceHistoryItem
    {
        public DateTime NgayChamCong { get; set; }

        // Trả về ngày ngắn gọn: "05/04", "06/04"
        public string NgayFormatted => NgayChamCong.ToString("dd/MM");

        // Trả về thứ: "T2", "T3"
        public string ThuFormatted => NgayChamCong.ToString("ddd", new CultureInfo("vi-VN"));

        public TimeSpan? GioVao { get; set; }
        public TimeSpan? GioRa { get; set; }

        public string GioVaoFormatted => GioVao.HasValue ? GioVao.Value.ToString(@"hh\:mm") : "--:--";
        public string GioRaFormatted => GioRa.HasValue ? GioRa.Value.ToString(@"hh\:mm") : "--:--";

        public string TrangThai { get; set; }

        // Tái sử dụng logic màu sắc giống card hôm nay để đồng bộ UI
        public string StatusBadgeCssClass => TrangThai switch
        {
            "Hợp lệ" => "bg-green-100 text-success",
            "Đi trễ" => "bg-orange-100 text-warning",
            "Về sớm" => "bg-orange-100 text-warning",
            "Quên check-out" => "bg-red-100 text-danger",
            "Nghỉ phép" => "bg-blue-100 text-primary",
            _ => "bg-gray-100 text-gray-500"
        };
    }

    /// <summary>
    /// Các trạng thái hữu hạn của hệ thống chấm công (Dùng cho nút bấm hôm nay)
    /// </summary>
    public enum AttendanceState
    {
        NotCheckedIn = 1,
        CheckedIn = 2,
        CheckedOut = 3
    }
}