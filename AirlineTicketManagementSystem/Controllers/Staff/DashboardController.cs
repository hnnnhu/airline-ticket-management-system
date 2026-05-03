using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.Models;
using AirlineTicketManagementSystem.ViewModels.Staff;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace AirlineTicketManagementSystem.Controllers.Staff
{
    [Area("Staff")]
    public class DashboardController : Controller
    {
        private readonly AppDbContext _context;

        public DashboardController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            try
            {
                int maNV = GetCurrentEmployeeId();

                var now = DateTime.Now;
                var today = now.Date;
                var yesterday = today.AddDays(-1);
                var sevenDaysAgo = today.AddDays(-6); // Lấy 7 ngày (bao gồm hôm nay)

                var viewModel = new StaffDashboardVM();

                // ==========================================
                // 1. USER PROFILE
                // ==========================================
                var nhanVien = await _context.NhanViens
                    .AsNoTracking()
                    .FirstOrDefaultAsync(nv => nv.MaNV == maNV);

                viewModel.UserProfile = new UserProfileVM
                {
                    FullName = nhanVien != null ? $"{nhanVien.Ho} {nhanVien.Ten}" : "Nhân viên Admin",
                    AvatarUrl = $"/images/avatars/default.png",
                    Role = "Nhân viên Bán vé"
                };

                // ==========================================
                // 2. QUERY DỮ LIỆU CỐT LÕI (7 NGÀY QUA)
                // ==========================================
                var last7DaysOrders = await _context.HoaDons
                    .AsNoTracking()
                    .Where(h => h.NgayLapHoaDon >= sevenDaysAgo && h.NgayLapHoaDon <= now)
                    .ToListAsync();

                var last7DaysCustomersLog = await _context.NhatKyHeThongs
                    .AsNoTracking()
                    .Where(n => n.TenBang == "KhachHang" && n.HanhDong == "Thêm" && n.ThoiGian >= sevenDaysAgo)
                    .ToListAsync();

                // Lọc riêng dữ liệu Hôm nay & Hôm qua để tính Trend
                var todayOrders = last7DaysOrders.Where(h => h.NgayLapHoaDon.Date == today).ToList();
                var yesterdayOrders = last7DaysOrders.Where(h => h.NgayLapHoaDon.Date == yesterday).ToList();

                // ==========================================
                // 3. KPI WIDGETS & SPARKLINE DATA
                // ==========================================
                viewModel.KPIs = new KPIOverviewVM
                {
                    TodayBookings = BuildKPIDetail(
                        title: "Đơn hôm nay",
                        todayValue: todayOrders.Count,
                        yesterdayValue: yesterdayOrders.Count,
                        trendData: Enumerable.Range(0, 7).Select(i => (decimal)last7DaysOrders.Count(o => o.NgayLapHoaDon.Date == sevenDaysAgo.AddDays(i))).ToList(),
                        isCurrency: false
                    ),
                    Revenue = BuildKPIDetail(
                        title: "Doanh thu hôm nay",
                        todayValue: todayOrders.Where(h => h.TrangThai == "Đã thanh toán").Sum(h => h.ThanhTien),
                        yesterdayValue: yesterdayOrders.Where(h => h.TrangThai == "Đã thanh toán").Sum(h => h.ThanhTien),
                        trendData: Enumerable.Range(0, 7).Select(i => last7DaysOrders.Where(o => o.NgayLapHoaDon.Date == sevenDaysAgo.AddDays(i) && o.TrangThai == "Đã thanh toán").Sum(h => h.ThanhTien)).ToList(),
                        isCurrency: true
                    ),
                    NewCustomers = BuildKPIDetail(
                        title: "Khách hàng mới",
                        todayValue: last7DaysCustomersLog.Count(c => c.ThoiGian.Date == today),
                        yesterdayValue: last7DaysCustomersLog.Count(c => c.ThoiGian.Date == yesterday),
                        trendData: Enumerable.Range(0, 7).Select(i => (decimal)last7DaysCustomersLog.Count(c => c.ThoiGian.Date == sevenDaysAgo.AddDays(i))).ToList(),
                        isCurrency: false
                    ),
                    CompletionRate = BuildKPIDetail(
                        title: "Tỉ lệ hoàn thành",
                        todayValue: todayOrders.Count > 0 ? (decimal)todayOrders.Count(h => h.TrangThai == "Đã thanh toán") / todayOrders.Count * 100 : 0,
                        yesterdayValue: yesterdayOrders.Count > 0 ? (decimal)yesterdayOrders.Count(h => h.TrangThai == "Đã thanh toán") / yesterdayOrders.Count * 100 : 0,
                        trendData: Enumerable.Range(0, 7).Select(i => {
                            var dailyOrders = last7DaysOrders.Where(o => o.NgayLapHoaDon.Date == sevenDaysAgo.AddDays(i)).ToList();
                            return dailyOrders.Count > 0 ? (decimal)dailyOrders.Count(h => h.TrangThai == "Đã thanh toán") / dailyOrders.Count * 100 : 0M;
                        }).ToList(),
                        isCurrency: false,
                        isPercent: true
                    )
                };

                // ==========================================
                // 4. MAIN CHART (DOANH THU & ĐƠN HÀNG)
                // ==========================================
                viewModel.MainChart = new RevenueChartVM
                {
                    Granularity = "day",
                    Labels = Enumerable.Range(0, 7).Select(i => sevenDaysAgo.AddDays(i).ToString("dd/MM")).ToList(),
                    RevenueData = viewModel.KPIs.Revenue.TrendData,
                    OrdersData = viewModel.KPIs.TodayBookings.TrendData.Select(d => (int)d).ToList()
                };

                // ==========================================
                // 5. SALES FUNNEL
                // ==========================================
                int paidOrders = todayOrders.Count(h => h.TrangThai == "Đã thanh toán");
                viewModel.SalesFunnel = new SalesFunnelVM
                {
                    Searched = todayOrders.Count * 3 + 12, // Giả lập số lượt tìm kiếm bằng công thức nội bộ
                    Booked = todayOrders.Count,
                    Paid = paidOrders,
                    Ticketed = paidOrders // Thường đã thanh toán là sẽ xuất vé, trừ khi bị lỗi
                };

                // ==========================================
                // 6. SYSTEM ALERTS
                // ==========================================
                viewModel.SystemAlerts = new List<SystemAlertVM>();
                if (viewModel.KPIs.CompletionRate.RawValue < 40 && todayOrders.Count > 5)
                {
                    viewModel.SystemAlerts.Add(new SystemAlertVM { Title = "Cảnh báo thanh toán", Message = "Tỷ lệ rớt đơn chưa thanh toán đang ở mức cao (>60%).", Severity = AlertSeverity.Warning, CreatedAt = now });
                }
                if (viewModel.KPIs.Revenue.DeltaPercent <= -30 && yesterdayOrders.Count > 0)
                {
                    viewModel.SystemAlerts.Add(new SystemAlertVM { Title = "Doanh thu sụt giảm", Message = "Doanh thu hôm nay giảm mạnh so với hôm qua.", Severity = AlertSeverity.Critical, CreatedAt = now });
                }

                // ==========================================
                // 7. QUICK ACTIONS
                // ==========================================
                viewModel.QuickActions = new List<QuickActionVM>
                {
                    new QuickActionVM { Title = "Tạo đơn vé", IconClass = "fas fa-ticket-alt", ActionUrl = "/Staff/TicketOrder/Create", IsPrimary = true },
                    new QuickActionVM { Title = "Check-in", IconClass = "fas fa-user-clock", ActionUrl = "/Staff/AttendanceDashboard", IsPrimary = false },
                    new QuickActionVM { Title = "Thêm khách", IconClass = "fas fa-user-plus", ActionUrl = "/Staff/Customer/Index", IsPrimary = false },
                    new QuickActionVM { Title = "Tra cứu vé", IconClass = "fas fa-search", ActionUrl = "/Staff/FlightSearch/StandaloneSearch", IsPrimary = false }
                };

                // ==========================================
                // 8. ĐƠN HÀNG GẦN ĐÂY (CORE BUSINESS)
                // ==========================================
                var recentOrders = await _context.HoaDons
                    .Include(h => h.KhachHang).ThenInclude(k => k.HangKhachHang)
                    .Include(h => h.ChiTietHoaDons).ThenInclude(ct => ct.VeKhachHang).ThenInclude(vkh => vkh.Ve).ThenInclude(v => v.KhoVe).ThenInclude(kv => kv.ChuyenBay).ThenInclude(cb => cb.SanBayDi)
                    .Include(h => h.ChiTietHoaDons).ThenInclude(ct => ct.VeKhachHang).ThenInclude(vkh => vkh.Ve).ThenInclude(v => v.KhoVe).ThenInclude(kv => kv.ChuyenBay).ThenInclude(cb => cb.SanBayDen)
                    .AsNoTracking()
                    .OrderByDescending(h => h.NgayLapHoaDon)
                    .Take(6)
                    .ToListAsync();

                viewModel.RecentBookings = recentOrders.Select(h => {
                    var firstFlight = h.ChiTietHoaDons.FirstOrDefault()?.VeKhachHang?.Ve?.KhoVe?.ChuyenBay;
                    return new BookingVM
                    {
                        Code = $"ORD{h.MaHoaDon:D6}",
                        CustomerName = h.KhachHang != null ? $"{h.KhachHang.Ho} {h.KhachHang.Ten}" : "Khách vãng lai",
                        CustType = MapCustomerType(h.KhachHang?.HangKhachHang?.TenHang),
                        Itinerary = firstFlight != null ? $"{firstFlight.SanBayDi.MaIATA} - {firstFlight.SanBayDen.MaIATA}" : "N/A",
                        Price = h.ThanhTien,
                        Status = MapBookingStatus(h.TrangThai),
                        PaymentState = h.TrangThai == "Đã thanh toán" ? PaymentStatus.Paid : PaymentStatus.Unpaid,
                        AgentName = h.MaNV == maNV ? nhanVien?.Ten ?? "Tôi" : $"NV_{h.MaNV}",
                        CreatedTime = h.NgayLapHoaDon
                    };
                }).ToList();

                // ==========================================
                // 9. GROUPED ACTIVITIES (GOM NHÓM THEO NGÀY)
                // ==========================================
                var recentLogs = await _context.NhatKyHeThongs
                    .AsNoTracking()
                    .OrderByDescending(n => n.ThoiGian)
                    .Take(15)
                    .ToListAsync();

                viewModel.GroupedActivities = recentLogs
                    .GroupBy(log => GetRelativeDayName(log.ThoiGian.Date, today))
                    .ToDictionary(
                        g => g.Key,
                        g => g.Select(log => new ActivityVM
                        {
                            Timestamp = log.ThoiGian,
                            ActionDescription = GetActionDescription(log),
                            IconType = MapActivityIcon(log.TenBang, log.HanhDong),
                            EntityType = log.TenBang,
                            EntityId = log.KhoaChinh
                        }).ToList()
                    );

                // ==========================================
                // 10. CHẤM CÔNG (CÓ TIMELINE & CHECK-OUT)
                // ==========================================
                var todayAttendance = await _context.ChamCongs
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.MaNV == maNV && c.NgayLamViec.Date == today);

                double workHours = 0;
                if (todayAttendance != null && todayAttendance.GioVao.HasValue && todayAttendance.GioRa.HasValue)
                {
                    workHours = (todayAttendance.GioRa.Value - todayAttendance.GioVao.Value).TotalHours;
                }

                viewModel.Attendance = new AttendanceVM
                {
                    Date = today,
                    CheckInTime = todayAttendance?.GioVao,
                    CheckOutTime = todayAttendance?.GioRa,
                    TotalHours = Math.Round(workHours, 1),
                    Status = MapAttendanceStatus(todayAttendance != null ? (int)todayAttendance.TrangThai : -1)
                };

                return View("~/Views/Staff/Dashboard/Index.cshtml", viewModel);
            }
            catch (UnauthorizedAccessException)
            {
                return RedirectToAction("DangNhap", "TaiKhoan", new { area = "" });
            }
        }

        #region --- HELPERS CHO ENTERPRISE LOGIC ---

        private int GetCurrentEmployeeId()
        {
            var sessionUserId = HttpContext.Session.GetInt32("MaNhanVien");
            if (!sessionUserId.HasValue) return 130; // ID Mock để test
            return sessionUserId.Value;
        }

        private KPIDetailVM BuildKPIDetail(string title, decimal todayValue, decimal yesterdayValue, List<decimal> trendData, bool isCurrency = false, bool isPercent = false)
        {
            double delta = yesterdayValue == 0 ? (todayValue > 0 ? 100 : 0) : (double)((todayValue - yesterdayValue) / yesterdayValue * 100);

            string displayValue = todayValue.ToString();
            if (isCurrency) displayValue = todayValue.ToString("C0", new CultureInfo("vi-VN"));
            else if (isPercent) displayValue = $"{Math.Round(todayValue, 1)}%";

            return new KPIDetailVM
            {
                Title = title,
                RawValue = todayValue,
                ValueDisplay = displayValue,
                DeltaPercent = Math.Round(delta, 1),
                ComparisonLabel = "vs hôm qua",
                TrendData = trendData
            };
        }

        private string GetRelativeDayName(DateTime targetDate, DateTime today)
        {
            if (targetDate == today) return "Hôm nay";
            if (targetDate == today.AddDays(-1)) return "Hôm qua";
            return targetDate.ToString("dd/MM/yyyy");
        }

        private string GetActionDescription(NhatKyHeThong log)
        {
            if (log.TenBang == "HoaDon" && log.HanhDong == "Thêm") return $"Khởi tạo vé #{log.KhoaChinh}";
            if (log.TenBang == "HoaDon" && log.HanhDong == "Sửa") return $"Cập nhật đơn #{log.KhoaChinh}";
            if (log.TenBang == "KhachHang") return "Hồ sơ khách hàng mới";
            if (log.TenBang == "ChamCong") return "Đã chấm công";
            if (log.TenBang == "Luong") return "Truy xuất bảng lương";
            return $"{log.HanhDong} {log.TenBang} #{log.KhoaChinh}";
        }

        private ActivityIconType MapActivityIcon(string tenBang, string hanhDong)
        {
            if (tenBang == "HoaDon" && hanhDong == "Thêm") return ActivityIconType.OrderCreated;
            if (tenBang == "HoaDon") return ActivityIconType.OrderUpdated;
            if (tenBang == "ChamCong") return ActivityIconType.CheckIn;
            if (tenBang == "KhachHang") return ActivityIconType.CustomerAdded;
            if (tenBang == "Luong") return ActivityIconType.PayrollViewed;
            return ActivityIconType.SystemAlert;
        }

        private BookingStatus MapBookingStatus(string statusString)
        {
            return statusString switch
            {
                "Đã thanh toán" => BookingStatus.Ticketed, // Đã có tiền -> chuyển sang trạng thái chờ/đã xuất vé
                "Hoàn tất" => BookingStatus.Confirmed,
                "Đã hủy" => BookingStatus.Cancelled,
                _ => BookingStatus.Pending
            };
        }

        private CustomerType MapCustomerType(string tierName)
        {
            if (string.IsNullOrEmpty(tierName)) return CustomerType.Standard;
            if (tierName.Contains("Kim") || tierName.Contains("Vàng") || tierName.Contains("VIP")) return CustomerType.VIP;
            return CustomerType.Standard;
        }

        private AttendanceStatus MapAttendanceStatus(int dbStatus)
        {
            return dbStatus switch
            {
                1 => AttendanceStatus.OnTime,
                2 or 3 or 4 => AttendanceStatus.Late,
                5 => AttendanceStatus.Completed,
                -1 => AttendanceStatus.Absent,
                _ => AttendanceStatus.Absent
            };
        }

        #endregion
    }
}