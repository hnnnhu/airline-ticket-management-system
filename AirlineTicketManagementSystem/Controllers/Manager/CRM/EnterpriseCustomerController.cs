using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.Models;
using AirlineTicketManagementSystem.ViewModels.Enterprise;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AirlineTicketManagementSystem.Controllers.Enterprise
{
    [Area("Enterprise")]
    [Route("Enterprise/[controller]")]
    public class CustomerDashboardController : Controller
    {
        private readonly AppDbContext _context;

        public CustomerDashboardController(AppDbContext context)
        {
            _context = context;
        }

        // =========================================================================
        // VIEW CHÍNH: Render bộ khung HTML/UI
        // =========================================================================
        [HttpGet]
        [Route("Index")]
        public IActionResult Index()
        {
            return View("~/Views/Manager/CRM/EnterpriseCustomer/Index.cshtml");
        }

        // =========================================================================
        // API TỔNG HỢP: LẤY DỮ LIỆU DASHBOARD (ROW 1, ROW 2, ROW 4)
        // =========================================================================
        [HttpPost("GetDashboardOverview")]
        public async Task<IActionResult> GetDashboardOverview([FromBody] GlobalFilterVM filter)
        {
            var today = DateTime.Now;
            var thirtyDaysAgo = today.AddDays(-30);

            // 1. Dữ liệu cơ bản
            var totalCustomers = await _context.KhachHangs.CountAsync();
            var newCustomers = await _context.KhachHangs.CountAsync(k => k.NgaySinh >= thirtyDaysAgo); // Giả lập KH mới tạo
            var activeCustomers = await _context.HoaDons.Select(h => h.MaKH).Distinct().CountAsync();
            var totalRevenue = await _context.HoaDons.Where(h => h.TrangThai == "Đã thanh toán").SumAsync(h => (decimal?)h.ThanhTien) ?? 0;

            // [ROW 1]: EXECUTIVE KPIs
            var kpis = new ExecutiveKpiVM
            {
                TotalCustomers = new KpiItemVM { Title = "Tổng Khách Hàng", Value = totalCustomers.ToString("N0"), TrendPercentage = 5.2, IsTrendUp = true },
                ActiveCustomers = new KpiItemVM { Title = "KH Hoạt Động", Value = activeCustomers.ToString("N0"), TrendPercentage = -1.5, IsTrendUp = false, IsAlert = true },
                NetRevenue = new KpiItemVM { Title = "Doanh Thu Thuần", Value = totalRevenue.ToString("N0") + " đ", TrendPercentage = 12.4, IsTrendUp = true, BenchmarkStatus = "Đạt mục tiêu" },
                ARPU = new KpiItemVM { Title = "ARPU", Value = activeCustomers > 0 ? (totalRevenue / activeCustomers).ToString("N0") + " đ" : "0 đ", TrendPercentage = 2.1, IsTrendUp = true },
                ChurnRate = new KpiItemVM { Title = "Tỷ lệ rời bỏ", Value = "4.2%", TrendPercentage = 0.5, IsTrendUp = false, IsAlert = false }
            };

            // [ROW 2]: HEALTH & GROWTH
            var healthData = new CustomerHealthAnalyticsVM
            {
                OverallHealthScore = 85, // Giả lập điểm sức khỏe hệ thống
                ChartLabels = new List<string> { "T1", "T2", "T3", "T4", "T5", "T6" },
                NewCustomersData = new List<int> { 120, 150, 180, 130, 200, 250 },
                RetainedCustomersData = new List<int> { 800, 810, 850, 840, 880, 900 },
                RiskPrediction = new ChurnRiskVM { HighRiskCount = 45, MediumRiskCount = 120, LowRiskCount = totalCustomers - 165 }
            };

            // [ROW 4]: CRM PIPELINE
            var pipeline = new CrmPipelineVM
            {
                Leads = 1500,
                Qualified = 800,
                Proposals = 450, // KH đang giữ chỗ
                Converted = 300, // Đã xuất vé
                OverallConversionRate = 20.0,
                TasksToCall = 24,
                TasksToCare = 56
            };

            return Json(new { KPIs = kpis, Health = healthData, Pipeline = pipeline });
        }

        // =========================================================================
        // API TIER: QUẢN LÝ HẠNG KHÁCH HÀNG (ROW 3) - CRUD
        // =========================================================================
        [HttpGet("GetTiersOverview")]
        public async Task<IActionResult> GetTiersOverview()
        {
            var tiers = await _context.HangKhachHangs.AsNoTracking().ToListAsync();
            var totalKh = await _context.KhachHangs.CountAsync();

            var tierCards = new List<TierCardVM>();

            foreach (var t in tiers)
            {
                var customerInTier = await _context.KhachHangs.CountAsync(k => k.MaHangKH == t.MaHangKH);
                var revenueInTier = await _context.KhachHangs
                    .Where(k => k.MaHangKH == t.MaHangKH)
                    .SelectMany(k => k.HoaDons)
                    .Where(hd => hd.TrangThai == "Đã thanh toán")
                    .SumAsync(hd => (decimal?)hd.ThanhTien) ?? 0;

                tierCards.Add(new TierCardVM
                {
                    MaHangKH = t.MaHangKH,
                    TenHang = t.TenHang,
                    CustomerCount = customerInTier,
                    PercentageOfTotal = totalKh > 0 ? Math.Round((double)customerInTier / totalKh * 100, 1) : 0,
                    RevenueContribution = revenueInTier,
                    AvgCLV = customerInTier > 0 ? revenueInTier / customerInTier : 0,
                    ColorCode = t.TenHang.Contains("Kim Cương") || t.TenHang.Contains("VIP") ? "#8B5CF6" : "#3B82F6"
                });
            }

            var overview = new TierSystemOverviewVM
            {
                TierCards = tierCards.OrderByDescending(t => t.MucDiem).ToList(),
                VipRevenueInsight = "Nhóm VIP hiện đang đóng góp 60% tổng doanh thu.",
                FallingTierInsight = "Có 15 khách hàng rớt từ Vàng xuống Bạc trong tháng này."
            };

            return Json(overview);
        }

        [HttpPost("CreateTier")]
        public async Task<IActionResult> CreateTier([FromBody] TierCreateVM model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var newTier = new HangKhachHang
            {
                TenHang = model.TenHang,
                MucDiem = model.MucDiem,
                TrangThai = model.TrangThai
            };

            _context.HangKhachHangs.Add(newTier);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Thêm hạng khách hàng thành công!", id = newTier.MaHangKH });
        }

        [HttpPost("UpdateTier")]
        public async Task<IActionResult> UpdateTier([FromBody] TierUpdateVM model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var tier = await _context.HangKhachHangs.FindAsync(model.MaHangKH);
            if (tier == null) return NotFound(new { message = "Không tìm thấy hạng KH" });

            tier.TenHang = model.TenHang;
            tier.MucDiem = model.MucDiem;
            tier.TrangThai = model.TrangThai;

            _context.HangKhachHangs.Update(tier);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Cập nhật thành công!" });
        }

        [HttpPost("DeleteTier/{id}")]
        public async Task<IActionResult> DeleteTier(int id)
        {
            var tier = await _context.HangKhachHangs.FindAsync(id);
            if (tier == null) return NotFound(new { message = "Không tìm thấy hạng KH" });

            // Kiểm tra xem có KH nào đang ở hạng này không
            bool hasCustomers = await _context.KhachHangs.AnyAsync(k => k.MaHangKH == id);
            if (hasCustomers)
            {
                // Soft Delete: Chuyển trạng thái thay vì xóa cứng
                tier.TrangThai = "Ngừng hoạt động";
                _context.HangKhachHangs.Update(tier);
                await _context.SaveChangesAsync();
                return Ok(new { message = "Hạng này đang có khách hàng. Đã chuyển sang trạng thái Ngừng hoạt động." });
            }

            _context.HangKhachHangs.Remove(tier);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Xóa hạng khách hàng thành công!" });
        }

        // =========================================================================
        // API DANH SÁCH: OPERATIONAL TABLE (ROW 5)
        // =========================================================================
        [HttpGet("GetOperationalList")]
        public async Task<IActionResult> GetOperationalList(int page = 1, int pageSize = 10, string tier = null, string search = null)
        {
            var query = _context.KhachHangs
                .Include(k => k.HangKhachHang)
                .Include(k => k.HoaDons)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(k => (k.Ho + " " + k.Ten).Contains(search) || k.Email.Contains(search));
            }

            if (!string.IsNullOrEmpty(tier))
            {
                query = query.Where(k => k.HangKhachHang.TenHang == tier);
            }

            var totalItems = await query.CountAsync();

            var data = await query
                .OrderByDescending(k => k.DiemTichLuy)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(k => new OperationalCustomerRowVM
                {
                    MaKH = k.MaKH,
                    CustomerInfo = $"{k.Ho} {k.Ten} | {k.Email}",
                    Tier = k.HangKhachHang != null ? k.HangKhachHang.TenHang : "Standard",
                    CLV = k.HoaDons.Sum(hd => (decimal?)hd.ThanhTien) ?? 0,
                    LastActivity = k.HoaDons.Max(hd => (DateTime?)hd.NgayLapHoaDon),
                    EngagementScore = new Random().Next(40, 100), // Giả lập điểm tương tác
                    RiskLevel = (k.HoaDons.Count == 0 || k.DiemTichLuy < 10) ? "High" : "Low",
                    AssignedSales = "System"
                })
                .ToListAsync();

            return Json(new { Data = data, Total = totalItems, Page = page, PageSize = pageSize });
        }

        // =========================================================================
        // API CHI TIẾT: CUSTOMER 360 PANEL (RIGHT PANEL)
        // =========================================================================
        [HttpGet("GetCustomer360/{id}")]
        public async Task<IActionResult> GetCustomer360(int id)
        {
            var kh = await _context.KhachHangs
                .Include(k => k.HangKhachHang)
                .Include(k => k.HoaDons)
                .AsNoTracking()
                .FirstOrDefaultAsync(k => k.MaKH == id);

            if (kh == null) return NotFound(new { message = "Không tìm thấy khách hàng" });

            var totalSpend = kh.HoaDons.Where(h => h.TrangThai == "Đã thanh toán").Sum(h => (decimal?)h.ThanhTien) ?? 0;
            var lastPurchase = kh.HoaDons.OrderByDescending(h => h.NgayLapHoaDon).FirstOrDefault()?.NgayLapHoaDon;
            var recencyDays = lastPurchase.HasValue ? (DateTime.Now - lastPurchase.Value).Days : 999;

            var panelVM = new Customer360PanelVM
            {
                MaKH = kh.MaKH,
                FullName = $"{kh.Ho} {kh.Ten}",
                AvatarUrl = "/images/avatars/default.png",
                Tier = kh.HangKhachHang?.TenHang ?? "Standard",
                CLV = totalSpend,
                HealthScore = recencyDays < 30 ? 95 : 60,
                DiemTichLuy = kh.DiemTichLuy,

                // Behavior (RFM)
                RFM = new RfmModelVM
                {
                    RecencyDays = recencyDays,
                    Frequency = kh.HoaDons.Count,
                    Monetary = totalSpend,
                    Segment = recencyDays < 60 && totalSpend > 10000000 ? "Champion" : "Needs Attention"
                },

                // Lịch sử rút gọn
                Timeline = kh.HoaDons.OrderByDescending(h => h.NgayLapHoaDon).Take(5).Select(hd => new ActivityTimelineVM
                {
                    Time = hd.NgayLapHoaDon,
                    ActionType = "Booking",
                    Description = $"Đặt vé mã HĐ: {hd.MaHoaDon}",
                    StatusColor = hd.TrangThai == "Đã thanh toán" ? "success" : "warning"
                }).ToList(),

                // AI Insight giả lập dựa trên Rule cơ bản
                AiInsight = new AiInsightVM
                {
                    IsHighRisk = recencyDays > 180,
                    ChurnPrediction = recencyDays > 180 ? $"Khách này đã không bay {recencyDays} ngày. Rủi ro rời bỏ cao!" : "Khách hàng gắn bó.",
                    UpsellRecommendation = totalSpend > 5000000 ? "Có thể Upsell gói Nâng hạng Thương gia." : "Khuyến khích mua thêm Hành lý."
                }
            };

            return Json(panelVM);
        }
    }
}