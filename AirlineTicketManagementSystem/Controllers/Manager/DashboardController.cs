using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.Enums;
using AirlineTicketManagementSystem.ViewModels.HR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
// using AirlineTicketManagementSystem.Models; // Namespace chứa DbContext của bạn

namespace AirlineTicketManagementSystem.Areas.Manager.Controllers
{
    [Area("Manager")]
    // [Authorize(Roles = "Manager, Admin")] // Đảm bảo phân quyền Role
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
            var vm = new ManagerDashboardVM();

            // Lấy thời gian hiện tại (Năm 2026 theo bối cảnh dự án)
            var today = DateTime.Today;
            var yesterday = today.AddDays(-1);
            var firstDayOfMonth = new DateTime(today.Year, today.Month, 1);
            var firstDayOfLastMonth = firstDayOfMonth.AddMonths(-1);

            // -----------------------------------------------------------------
            // 🔴 ROW 1: ACTION REQUIRED (Cần xử lý ngay)
            // -----------------------------------------------------------------
            vm.ActionRequired.PendingOrdersCount = await _context.HoaDons
    .AsNoTracking()
    .CountAsync(h => h.TrangThai == "Chờ thanh toán");

            // Giả lập bảng Nghỉ phép và Nhập kho nếu chưa có trong DB hiện tại
            vm.ActionRequired.PendingLeavesCount = 3; // Mock data hoặc truy vấn bảng DonNghiPhep
            vm.ActionRequired.PendingInventoryReceipts = 5; // Mock data hoặc truy vấn PhieuNhapKho

            // Vé sắp hết (Tồn kho < 10% hoặc < 10 vé)
            vm.ActionRequired.LowStockTicketsCount = await _context.KhoVes
                .CountAsync(k => (k.TongVe - k.VeDaBan) > 0 && (k.TongVe - k.VeDaBan) <= 10);

            // 🔥 SMART ALERT (Tính năng nâng cao PRO)
            if (vm.ActionRequired.LowStockTicketsCount > 0)
            {
                ViewBag.SmartAlert = $"Cảnh báo: Có {vm.ActionRequired.LowStockTicketsCount} chuyến bay sắp hết vé!";
            }

            // -----------------------------------------------------------------
            // 🟡 ROW 2: KPI TỔNG QUAN (Có so sánh tăng trưởng)
            // -----------------------------------------------------------------
            // 1. Doanh thu hôm nay
            var start = today.Date;
            var end = start.AddDays(1);

            var todayRevenue = await _context.HoaDons
                .AsNoTracking()
                .Where(h => h.NgayLapHoaDon >= start
                         && h.NgayLapHoaDon < end
                         && h.TrangThai == "Đã thanh toán")
                .SumAsync(h => (decimal?)h.ThanhTien) ?? 0;

            var yesterdayRevenue = await _context.HoaDons
                .Where(h => h.NgayLapHoaDon.Date == yesterday && h.TrangThai == "Đã thanh toán")
                .SumAsync(h => h.ThanhTien);

            vm.KpiOverview.DailyRevenue = new KpiMetric
            {
                CurrentValue = todayRevenue,
                PreviousValue = yesterdayRevenue,
                PercentageChange = CalculatePercentage(todayRevenue, yesterdayRevenue)
            };

            // 2. Doanh thu tháng
            var monthlyRevenue = await _context.HoaDons
                .Where(h => h.NgayLapHoaDon >= firstDayOfMonth && h.TrangThai == "Đã thanh toán")
                .SumAsync(h => h.ThanhTien);

            var lastMonthRevenue = await _context.HoaDons
                .Where(h => h.NgayLapHoaDon >= firstDayOfLastMonth && h.NgayLapHoaDon < firstDayOfMonth && h.TrangThai == "Đã thanh toán")
                .SumAsync(h => h.ThanhTien);

            vm.KpiOverview.MonthlyRevenue = new KpiMetric
            {
                CurrentValue = monthlyRevenue,
                PreviousValue = lastMonthRevenue,
                PercentageChange = CalculatePercentage(monthlyRevenue, lastMonthRevenue)
            };

            // 3. Số vé bán ra trong tháng
            var ticketsSoldThisMonth = await _context.KhoVes
    .Where(k => k.NgayCapNhat >= firstDayOfMonth)
    .SumAsync(k => k.VeDaBan);

            vm.KpiOverview.TicketsSold = new KpiMetric
            {
                CurrentValue = ticketsSoldThisMonth,
                PreviousValue = 0, // Cần join thêm lịch sử để lấy tháng trước
                PercentageChange = 15 // Mock 15% tăng trưởng
            };

            // -----------------------------------------------------------------
            // 🟢 ROW 3: BIỂU ĐỒ PHÂN TÍCH
            // -----------------------------------------------------------------
            // Biểu đồ 1: Doanh thu 7 ngày qua (Revenue line)

            var start7Days = today.AddDays(-6);
            var endDate = today.AddDays(1); // đổi tên để không trùng

            // Lấy data từ DB (đã group luôn cho tối ưu)
            var rawData = await _context.HoaDons
                .AsNoTracking()
                .Where(h => h.NgayLapHoaDon >= start7Days
                         && h.NgayLapHoaDon < endDate
                         && h.TrangThai == "Đã thanh toán")
                .GroupBy(h => h.NgayLapHoaDon.Date)
                .Select(g => new
                {
                    Date = g.Key,
                    Total = g.Sum(x => x.ThanhTien)
                })
                .ToListAsync();

            // Tạo đủ 7 ngày (kể cả không có data)
            var last7Days = Enumerable.Range(0, 7)
                .Select(i => start7Days.AddDays(i))
                .ToList();

            // Map ra chart (đảm bảo đúng thứ tự + không thiếu ngày)
            vm.Charts.RevenueLineChart = last7Days
                .Select(day =>
                {
                    var matched = rawData.FirstOrDefault(x => x.Date == day.Date);

                    return new ChartDataPoint<string, decimal>
                    {
                        Label = day.ToString("dd/MM"),
                        Value = matched?.Total ?? 0
                    };
                })
                .ToList();

            // Biểu đồ 2: Trạng thái đơn hàng (Order status donut)
            var orderStatuses = await _context.HoaDons
                .GroupBy(h => h.TrangThai)
                .Select(g => new ChartDataPoint<string, int>
                {
                    Label = g.Key,
                    Value = g.Count()
                }).ToListAsync();
            vm.Charts.OrderStatusDonut = orderStatuses;

            // Biểu đồ 3: Doanh thu theo hãng bay (Revenue by airline bar)
            // Join HoaDon -> ChiTietHoaDon -> VeKhachHang -> Ve -> KhoVe -> ChuyenBay -> HangHangKhong
            var fromDate = DateTime.Today.AddDays(-30);

            var query = _context.ChiTietHoaDons
                .AsNoTracking()
                .Where(ct => ct.HoaDon.TrangThai == "Đã thanh toán"
                          && ct.HoaDon.NgayLapHoaDon >= fromDate)
                .Select(ct => new
                {
                    AirlineId = ct.VeKhachHang.Ve.KhoVe.ChuyenBay.HangHangKhong.MaHangHangKhong,
                    Amount = ct.GiaSauKhuyenMai
                });

            var baseQuery = query
    .Select(x => new
    {
        x.AirlineId,
        x.Amount
    });
            var revenueByAirline = await baseQuery
    .GroupBy(x => x.AirlineId)
    .Select(g => new ChartDataPoint<string, decimal>
    {
        Label = g.Key.ToString(),
        Value = g.Sum(x => x.Amount)
    })
    .OrderByDescending(x => x.Value)
    .Take(10)
    .ToListAsync();
            vm.Charts.RevenueByAirlineBar = revenueByAirline;

            // -----------------------------------------------------------------
            // 🔵 ROW 4: VẬN HÀNH HỆ THỐNG
            // -----------------------------------------------------------------
            // Nhân sự
            vm.Operations.Hr.TotalEmployees = await _context.NhanViens
    .CountAsync(n => n.TrangThai == TrangThaiNhanVien.DangLam);
            vm.Operations.Hr.WorkingToday = vm.Operations.Hr.TotalEmployees - 3; // Trừ số người nghỉ

            // CRM (Khách hàng)
            vm.Operations.Crm.NewCustomersThisMonth = await _context.KhachHangs
                .Where(k => k.TrangThai == "Active") // Thêm điều kiện ngày tạo nếu DB có
                .CountAsync();

            vm.Operations.Crm.VipCustomers = await _context.KhachHangs
                .CountAsync(k => k.MaHangKH == 3 || k.MaHangKH == 4); // 3: Bạch Kim, 4: Kim Cương

            // Kho vé
            vm.Operations.Inventory.TotalTicketsInStock = await _context.KhoVes.SumAsync(k => k.TongVe - k.VeDaBan);
            vm.Operations.Inventory.TicketsNearEmpty = vm.ActionRequired.LowStockTicketsCount;
            vm.Operations.Inventory.TopSellingRoutes = new List<string> { "SGN - HAN", "SGN - DAD", "HAN - PQC" };

            // -----------------------------------------------------------------
            // 🧾 ROW 5: ACTIVITY + QUICK ACTION
            // -----------------------------------------------------------------
            // Lấy Log từ bảng NhatKyHeThongs
            var logs = await _context.NhatKyHeThongs
    .AsNoTracking()
    .OrderByDescending(n => n.ThoiGian)
    .Take(10)
    .Select(n => new
    {
        n.ThoiGian,
        n.NguoiThucHien,
        n.HanhDong,
        n.TenBang
    })
    .ToListAsync();

            vm.ActivityData.RecentActivities = logs
     .Select(n => new ActivityLogItem
     {
         TimeAgo = CalculateTimeAgo(n.ThoiGian),
         ActionDescription = $"{n.NguoiThucHien} {n.HanhDong} tại {n.TenBang}",
         ModuleColor = GetColorByAction(n.HanhDong)
     })
     .ToList();

            // Quick Actions theo Role (Giả lập kiểm tra Role Manager)
            // Phân quyền chi tiết Manager vs Admin
            var userRoles = new List<string> { "Manager" };
            if (userRoles.Contains("Admin"))
            {
                vm.ActivityData.AllowedQuickActions = new[] { "Thêm nhân viên", "Cấu hình hệ thống", "Xem Log Lỗi", "Duyệt nghỉ phép" };
            }
            else if (userRoles.Contains("Manager"))
            {
                vm.ActivityData.AllowedQuickActions = new[] { "Tạo đơn", "Nhập kho vé", "Duyệt nghỉ phép" };
            }

            return View("~/Views/Manager/Dashboard/Index.cshtml", vm);
        }

        // --- HÀM HỖ TRỢ (HELPER METHODS) ---

        private double CalculatePercentage(decimal current, decimal previous)
        {
            if (previous == 0) return current > 0 ? 100 : 0;
            return (double)Math.Round(((current - previous) / previous) * 100, 2);
        }

        private string CalculateTimeAgo(DateTime pastDate)
        {
            var timeSpan = DateTime.Now - pastDate;
            if (timeSpan.TotalMinutes < 60) return $"{(int)timeSpan.TotalMinutes} phút trước";
            if (timeSpan.TotalHours < 24) return $"{(int)timeSpan.TotalHours} giờ trước";
            return $"{(int)timeSpan.TotalDays} ngày trước";
        }

        private string GetColorByAction(string action)
        {
            action = action.ToLower();
            if (action.Contains("thêm") || action.Contains("tạo")) return "bg-success"; // Xanh lá
            if (action.Contains("xóa") || action.Contains("hủy")) return "bg-danger"; // Đỏ
            if (action.Contains("cập nhật") || action.Contains("duyệt")) return "bg-warning"; // Vàng
            return "bg-info"; // Xanh dương
        }
    }
}