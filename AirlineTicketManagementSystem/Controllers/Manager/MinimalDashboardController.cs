using AirlineTicketManagementSystem.Data;
using DocumentFormat.OpenXml.InkML;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MinimalDashboard.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

// TODO: Đảm bảo 2 using này trỏ đúng vào namespace dự án của bạn
// using AirlineTicketManagementSystem.Models; 
// using MinimalDashboard.ViewModels; 

namespace AirlineTicketManagementSystem.Controllers.Manager
{
    [Route("Manager/MinimalDashboard")] // Route URL thân thiện cho View
    public class MinimalDashboardController : Controller // Đổi thành Controller
    {
        private readonly AppDbContext _context;

        public MinimalDashboardController(AppDbContext context)
        {
            _context = context;

        }

         [HttpGet("")]
        [HttpGet("Index")]
        public async Task<IActionResult> Index(
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate,
            [FromQuery] bool isCompare = false,
            [FromQuery] string activeTab = "hr")
        {
            // 1. Xử lý giá trị mặc định nếu người dùng vừa mới vào trang (chưa chọn ngày)
            DateTime from = fromDate ?? new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1); // Mặc định: Đầu tháng này
            DateTime to = toDate ?? DateTime.Now.Date.AddDays(1).AddTicks(-1); // Mặc định: Cuối ngày hôm nay

            // 2. Tính toán mốc thời gian của kỳ trước để so sánh
            var timeSpan = to - from;
            var prevFromDate = from.AddDays(-timeSpan.TotalDays);
            var prevToDate = from.AddSeconds(-1);

            // 3. Khởi tạo Master ViewModel
            var response = new DashboardResponse
            {
                AppliedFilter = new GlobalFilterViewModel
                {
                    FromDate = from,
                    ToDate = to,
                    IsCompareEnabled = isCompare,
                    TimeRangeType = "Custom"
                }
            };

            // 4. Routing logic: Render data theo Tab đang được Active
            switch (activeTab.ToLower())
            {
                case "hr":
                    response.HRData = await GetHRDataAsync(from, to, prevFromDate, prevToDate, isCompare);
                    break;
                case "product":
                    response.ProductData = await GetFlightSalesDataAsync(from, to, prevFromDate, prevToDate, isCompare);
                    break;
                case "inventory":
                    response.InventoryData = await GetTicketInventoryDataAsync(from, to, prevFromDate, prevToDate, isCompare);
                    break;
                case "profit":
                    response.ProfitData = await GetProfitDataAsync(from, to, prevFromDate, prevToDate, isCompare);
                    break;
                default:
                    // Fallback về tab HR nếu param lỗi
                    activeTab = "hr";
                    response.HRData = await GetHRDataAsync(from, to, prevFromDate, prevToDate, isCompare);
                    break;
            }

            // Gửi tab hiện tại xuống View qua ViewBag để UI biết cần active thẻ nào
            ViewBag.ActiveTab = activeTab.ToLower();

            // 5. Trả về đúng file View theo yêu cầu
            // Lưu ý: Đảm bảo file MinimalDashboard.cshtml hoặc thư mục tương ứng tồn tại
            return View("~/Views/Manager/MinimalDashboard/Index.cshtml", response);
        }

        // ==========================================
        // 1. LOGIC TAB NHÂN SỰ (LƯƠNG & THƯỞNG)
        // ==========================================
        private async Task<HRDashboardViewModel> GetHRDataAsync(DateTime from, DateTime to, DateTime prevFrom, DateTime prevTo, bool isCompare)
        {
            var data = new HRDashboardViewModel();

            var currentSalaries = await _context.Luongs
                .Where(l => l.NgayTinhLuong >= from && l.NgayTinhLuong <= to && l.TrangThai == "DaThanhToan")
                .ToListAsync();

            decimal currentTotalSalary = currentSalaries.Sum(l => l.TongLuong);
            decimal currentTotalBonus = currentSalaries.Sum(l => l.Thuong);
            int currentHeadcount = await _context.NhanViens.CountAsync(nv => nv.TrangThai == 0);
            decimal currentAvgSalary = currentHeadcount > 0 ? currentTotalSalary / currentHeadcount : 0;

            decimal? prevTotalSalary = null, prevTotalBonus = null, prevAvgSalary = null;
            int? prevHeadcount = null;

            if (isCompare)
            {
                var prevSalaries = await _context.Luongs
                    .Where(l => l.NgayTinhLuong >= prevFrom && l.NgayTinhLuong <= prevTo && l.TrangThai == "DaThanhToan")
                    .ToListAsync();

                prevTotalSalary = prevSalaries.Sum(l => l.TongLuong);
                prevTotalBonus = prevSalaries.Sum(l => l.Thuong);
                prevHeadcount = await _context.NhanViens.CountAsync(nv => nv.NgayVaoLam <= prevTo && nv.TrangThai == 0);
                prevAvgSalary = prevHeadcount > 0 ? prevTotalSalary / prevHeadcount : 0;
            }

            data.TotalSalary = CalculateTrend(currentTotalSalary, prevTotalSalary);
            data.TotalBonus = CalculateTrend(currentTotalBonus, prevTotalBonus);
            data.AverageSalary = CalculateTrend(currentAvgSalary, prevAvgSalary);
            data.Headcount = CalculateTrend(currentHeadcount, prevHeadcount);

            data.EmployeeTable = await _context.Luongs
                .Where(l => l.NgayTinhLuong >= from && l.NgayTinhLuong <= to)
                .Include(l => l.NhanVien)
                .Select(l => new HREmployeeRow
                {
                    EmployeeName = l.NhanVien.Ho + " " + l.NhanVien.Ten,
                    Salary = l.LuongCoBan,
                    Bonus = l.Thuong
                })
                .Take(50)
                .ToListAsync();

            return data;
        }

        // ==========================================
        // 2. LOGIC TAB KINH DOANH VÉ (PRODUCT)
        // ==========================================
        private async Task<ProductDashboardViewModel> GetFlightSalesDataAsync(DateTime from, DateTime to, DateTime prevFrom, DateTime prevTo, bool isCompare)
        {
            var data = new ProductDashboardViewModel();

            var currentInvoices = await _context.HoaDons
                .Where(h => h.NgayLapHoaDon >= from && h.NgayLapHoaDon <= to && h.TrangThai == "Đã thanh toán")
                .ToListAsync();

            var currentRevenue = currentInvoices.Sum(h => h.ThanhTien);
            var currentTicketsSold = await _context.ChiTietHoaDons
                .Where(c => c.HoaDon.NgayLapHoaDon >= from && c.HoaDon.NgayLapHoaDon <= to && c.HoaDon.TrangThai == "Đã thanh toán")
                .CountAsync();

            decimal? prevRevenue = null;
            decimal? prevTicketsSold = null;

            if (isCompare)
            {
                var prevInvoices = await _context.HoaDons
                    .Where(h => h.NgayLapHoaDon >= prevFrom && h.NgayLapHoaDon <= prevTo && h.TrangThai == "Đã thanh toán")
                    .ToListAsync();

                prevRevenue = prevInvoices.Sum(h => h.ThanhTien);
                prevTicketsSold = await _context.ChiTietHoaDons
                    .Where(c => c.HoaDon.NgayLapHoaDon >= prevFrom && c.HoaDon.NgayLapHoaDon <= prevTo && c.HoaDon.TrangThai == "Đã thanh toán")
                    .CountAsync();
            }

            data.TotalRevenue = CalculateTrend(currentRevenue, prevRevenue);
            data.TotalSoldQty = CalculateTrend(currentTicketsSold, prevTicketsSold);

            var topFlights = await _context.ChiTietHoaDons
                .Where(c => c.HoaDon.NgayLapHoaDon >= from && c.HoaDon.NgayLapHoaDon <= to && c.HoaDon.TrangThai == "Đã thanh toán")
                .GroupBy(c => c.VeKhachHang.Ve.KhoVe.ChuyenBay.Ten)
                .Select(g => new ProductRow
                {
                    ProductName = g.Key,
                    SoldQuantity = g.Count(),
                    Revenue = g.Sum(x => x.GiaSauKhuyenMai)
                })
                .OrderByDescending(x => x.Revenue)
                .Take(10)
                .ToListAsync();

            data.ProductTable = topFlights;
            data.TopProductName = topFlights.FirstOrDefault()?.ProductName ?? "Chưa có dữ liệu";

            return data;
        }

        // ==========================================
        // 3. LOGIC TAB QUẢN LÝ KHO VÉ (INVENTORY)
        // ==========================================
        private async Task<InventoryDashboardViewModel> GetTicketInventoryDataAsync(DateTime from, DateTime to, DateTime prevFrom, DateTime prevTo, bool isCompare)
        {
            var data = new InventoryDashboardViewModel();

            var currentImports = await _context.PhieuNhapVes
                .Where(p => p.NgayNhap >= from && p.NgayNhap <= to)
                .Include(p => p.ChiTietPhieuNhaps)
                .ToListAsync();

            var currentTotalTickets = currentImports.SelectMany(p => p.ChiTietPhieuNhaps).Sum(c => c.SoLuong);
            var currentTotalImportCost = currentImports.Sum(p => p.TongTien);

            decimal? prevTotalTickets = null;
            if (isCompare)
            {
                prevTotalTickets = await _context.ChiTietPhieuNhaps
                    .Where(c => c.PhieuNhapVe.NgayNhap >= prevFrom && c.PhieuNhapVe.NgayNhap <= prevTo)
                    .SumAsync(c => (int?)c.SoLuong) ?? 0;
            }

            data.TotalTickets = CalculateTrend(currentTotalTickets, prevTotalTickets);
            data.TotalExportQty = CalculateTrend(currentTotalImportCost, null);

            data.TicketTable = await _context.ChiTietPhieuNhaps
                .Where(c => c.PhieuNhapVe.NgayNhap >= from && c.PhieuNhapVe.NgayNhap <= to)
                .Select(c => new InventoryTicketRow
                {
                    TicketCode = "PN" + c.MaPhieuNhap,
                    ProductName = c.KhoVe.ChuyenBay.Ten,
                    Quantity = c.SoLuong,
                    ExportDate = c.PhieuNhapVe.NgayNhap 
                })
                .OrderByDescending(x => x.ExportDate)
                .Take(50)
                .ToListAsync();

            return data;
        }

        // ==========================================
        // 4. LOGIC TAB LỢI NHUẬN (PROFIT)
        // ==========================================
        private async Task<ProfitDashboardViewModel> GetProfitDataAsync(DateTime from, DateTime to, DateTime prevFrom, DateTime prevTo, bool isCompare)
        {
            var data = new ProfitDashboardViewModel();

            decimal currentRevenue = await _context.HoaDons
                .Where(h => h.NgayLapHoaDon >= from && h.NgayLapHoaDon <= to && h.TrangThai == "Đã thanh toán")
                .SumAsync(h => (decimal?)h.ThanhTien) ?? 0;

            decimal currentImportCost = await _context.PhieuNhapVes
                .Where(p => p.NgayNhap >= from && p.NgayNhap <= to)
                .SumAsync(p => (decimal?)p.TongTien) ?? 0;

            decimal currentSalaryCost = await _context.Luongs
                .Where(l => l.NgayTinhLuong >= from && l.NgayTinhLuong <= to)
                .SumAsync(l => (decimal?)l.TongLuong) ?? 0;

            decimal currentTotalCost = currentImportCost + currentSalaryCost;
            decimal currentProfit = currentRevenue - currentTotalCost;

            decimal? prevRevenue = null, prevTotalCost = null, prevProfit = null;
            if (isCompare)
            {
                prevRevenue = await _context.HoaDons
                    .Where(h => h.NgayLapHoaDon >= prevFrom && h.NgayLapHoaDon <= prevTo && h.TrangThai == "Đã thanh toán")
                    .SumAsync(h => (decimal?)h.ThanhTien) ?? 0;

                decimal prevImportCost = await _context.PhieuNhapVes
                    .Where(p => p.NgayNhap >= prevFrom && p.NgayNhap <= prevTo)
                    .SumAsync(p => (decimal?)p.TongTien) ?? 0;

                decimal prevSalaryCost = await _context.Luongs
                    .Where(l => l.NgayTinhLuong >= prevFrom && l.NgayTinhLuong <= prevTo)
                    .SumAsync(l => (decimal?)l.TongLuong) ?? 0;

                prevTotalCost = prevImportCost + prevSalaryCost;
                prevProfit = prevRevenue - prevTotalCost;
            }

            data.TotalRevenue = CalculateTrend(currentRevenue, prevRevenue);
            data.TotalCost = CalculateTrend(currentTotalCost, prevTotalCost);
            data.TotalProfit = CalculateTrend(currentProfit, prevProfit);

            data.ProfitTable = new List<ProfitReportRow>
            {
                new ProfitReportRow {
                    Period = $"{from:dd/MM} - {to:dd/MM/yyyy}",
                    Revenue = currentRevenue,
                    Cost = currentTotalCost
                }
            };

            return data;
        }

        // ==========================================
        // UTILS: HÀM TÍNH TOÁN TREND (% TĂNG GIẢM)
        // ==========================================
        private TrendValue CalculateTrend(decimal current, decimal? previous)
        {
            var trend = new TrendValue
            {
                CurrentValue = current,
                PreviousValue = previous
            };

            if (previous.HasValue && previous.Value != 0)
            {
                trend.ChangePercentage = Math.Round((double)((current - previous.Value) / previous.Value * 100), 2);
            }
            else if (previous.HasValue && previous.Value == 0 && current > 0)
            {
                trend.ChangePercentage = 100;
            }
            else
            {
                trend.ChangePercentage = null;
            }

            return trend;
        }
    }
}