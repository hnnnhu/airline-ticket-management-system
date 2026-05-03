using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.Models;
using AirlineTicketManagementSystem.ViewModels.Inventory;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Text.Json;

namespace AirlineTicketManagementSystem.Controllers.Manager.Inventory
{
    [Area("Manager")]
    [Route("manager/ticket-inventory")]
    public class TicketInventoryController : Controller
    {
        private readonly AppDbContext _context;

        public TicketInventoryController(AppDbContext context)
        {
            _context = context;
        }

        // =========================================================================
        // 1. QUẢN LÝ VÉ (INDEX) - HIỂN THỊ DANH SÁCH & KPI
        // =========================================================================
        [HttpGet("")]
        public async Task<IActionResult> Index([FromQuery] TicketInventoryViewModel.TicketFilter filter)
        {
            var viewModel = new TicketInventoryViewModel();
            filter ??= new TicketInventoryViewModel.TicketFilter();

            // Default pagination
            filter.CurrentPage = filter.CurrentPage < 1 ? 1 : filter.CurrentPage;
            filter.PageSize = filter.PageSize < 10 ? 50 : filter.PageSize;

            viewModel.Filter = filter;

            // 1. Lấy Master Data 
            viewModel.Airlines = await _context.HangHangKhongs.AsNoTracking().ToListAsync();
            viewModel.ServiceClasses = await _context.HangDichVus.AsNoTracking().ToListAsync();

            // 2. Tính toán KPI Dashboard (Tránh lỗi Null bằng cách ép kiểu decimal?)
            var today = DateTime.Today;
            var salesToday = await _context.ChiTietHoaDons
                .Where(ct => ct.HoaDon.NgayLapHoaDon >= today)
                .Select(ct => (decimal?)ct.GiaSauKhuyenMai)
                .ToListAsync();

            viewModel.DashboardSummary.TotalTicketsSoldToday = salesToday.Count;
            viewModel.DashboardSummary.TotalRevenueToday = salesToday.Sum() ?? 0;

            var totalTickets = await _context.VeKhachHangs.CountAsync();
            var cancelledTickets = await _context.VeKhachHangs.CountAsync(vk => vk.TrangThai == "Đã hủy");
            viewModel.DashboardSummary.CancellationRate = totalTickets > 0
                ? Math.Round((double)cancelledTickets / totalTickets * 100, 2) : 0;

            // Fix lỗi SUM trên tập rỗng (int?)
            var inventoryStats = await _context.KhoVes
                .GroupBy(x => 1)
                .Select(g => new {
                    TotalCap = g.Sum(k => (int?)k.TongVe) ?? 0,
                    TotalSold = g.Sum(k => (int?)k.VeDaBan) ?? 0
                }).FirstOrDefaultAsync();

            viewModel.DashboardSummary.AverageLoadFactor = (inventoryStats != null && inventoryStats.TotalCap > 0)
                ? Math.Round((double)inventoryStats.TotalSold / inventoryStats.TotalCap * 100, 2) : 0;

            // 3. Truy vấn danh sách Vé
            var query = _context.VeKhachHangs
                .Include(vk => vk.KhachHang)
                .Include(vk => vk.Ve).ThenInclude(v => v.KhoVe).ThenInclude(kv => kv.ChuyenBay).ThenInclude(cb => cb.HangHangKhong)
                .Include(vk => vk.ChiTietHoaDons).ThenInclude(ct => ct.HoaDon)
                .AsQueryable();

            // Áp dụng bộ lọc
            if (!string.IsNullOrEmpty(filter.SearchQuery))
            {
                var search = filter.SearchQuery.ToLower().Trim();
                query = query.Where(vk =>
                    (vk.KhachHang.Ho + " " + vk.KhachHang.Ten).ToLower().Contains(search) ||
                    vk.ChiTietHoaDons.Any(ct => ct.HoaDon.PNR.ToLower().Contains(search)) ||
                    vk.KhachHang.Email.ToLower().Contains(search) ||
                    vk.Ve.KhoVe.ChuyenBay.HangHangKhong.Ten.ToLower().Contains(search));
            }

            if (filter.FromDate.HasValue)
                query = query.Where(vk => vk.Ve.KhoVe.ChuyenBay.NgayBay >= filter.FromDate.Value);
            if (filter.ToDate.HasValue)
                query = query.Where(vk => vk.Ve.KhoVe.ChuyenBay.NgayBay <= filter.ToDate.Value);
            if (filter.MaHangHangKhong.HasValue)
                query = query.Where(vk => vk.Ve.KhoVe.ChuyenBay.MaHangHangKhong == filter.MaHangHangKhong);
            if (!string.IsNullOrEmpty(filter.FlightNumber))
                query = query.Where(vk => vk.Ve.KhoVe.ChuyenBay.SoHieuMayBay.Contains(filter.FlightNumber));
            if (filter.SelectedStatuses != null && filter.SelectedStatuses.Any())
                query = query.Where(vk => filter.SelectedStatuses.Contains(vk.TrangThai));

            // 4. Phân trang và Map dữ liệu
            var totalRecords = await query.CountAsync();
            var ids = await query
    .OrderByDescending(vk => vk.MaVeKhachHang)
    .Select(vk => vk.MaVeKhachHang)
    .Skip((filter.CurrentPage - 1) * filter.PageSize)
    .Take(filter.PageSize)
    .ToListAsync();
            var pagedData = await _context.VeKhachHangs
    .AsNoTracking()
    .Where(vk => ids.Contains(vk.MaVeKhachHang))
    .Select(vk => new
    {
        vk,
        cthd = vk.ChiTietHoaDons
    .OrderByDescending(ct => ct.HoaDon.NgayLapHoaDon)
    .Select(ct => new
    {
        ct.HoaDon.PNR,
        ct.HoaDon.TrangThai,
        GiaSauKhuyenMai = (decimal?)ct.GiaSauKhuyenMai,
        NgayLapHoaDon = (DateTime?)ct.HoaDon.NgayLapHoaDon
    })
    .FirstOrDefault()
    })
.Select(x => new TicketInventoryViewModel.TicketListItemViewModel
{
    MaVeKhachHang = x.vk.MaVeKhachHang,

    PassengerName = (x.vk.KhachHang.Ho ?? "") + " " + (x.vk.KhachHang.Ten ?? ""),

    SeatNumber = x.vk.Ve.SoGhe,
    TicketStatus = x.vk.TrangThai,

    PNR = x.cthd.PNR,
    PaymentStatus = x.cthd.TrangThai,

    TotalPrice = (x.cthd.GiaSauKhuyenMai ?? 0) + x.vk.Ve.TienThue,

    CreatedAt = x.cthd.NgayLapHoaDon,

    AirlineId = x.vk.Ve.KhoVe.ChuyenBay.HangHangKhong.MaHangHangKhong,
    AirlineName = x.vk.Ve.KhoVe.ChuyenBay.HangHangKhong.Ten,
    AirlineCode = x.vk.Ve.KhoVe.ChuyenBay.HangHangKhong.LoaiHang ?? "UNK",
    IsAirlineSuspended = x.vk.Ve.KhoVe.ChuyenBay.HangHangKhong.TrangThai != "Hoạt động",

    FlightInfo = x.vk.Ve.KhoVe.ChuyenBay.Ten + " (" + x.vk.Ve.KhoVe.ChuyenBay.SoHieuMayBay + ")",

    IsFlightCancelled = x.vk.Ve.KhoVe.ChuyenBay.TrangThai == "Đã hủy",

    DepartureTime = x.vk.Ve.KhoVe.ChuyenBay.NgayBay
        .Add(x.vk.Ve.KhoVe.ChuyenBay.GioBay)
})
    .ToListAsync();

            viewModel.PagedTickets = new TicketInventoryViewModel.PagedResult<TicketInventoryViewModel.TicketListItemViewModel>
            {
                Items = pagedData,
                TotalRecords = totalRecords,
                CurrentPage = filter.CurrentPage,
                PageSize = filter.PageSize
            };

            return View("~/Views/Manager/Inventory/TicketInventory/Index.cshtml", viewModel);
        }

        // =========================================================================
        // 2. CHI TIẾT VÉ & HỦY VÉ
        // =========================================================================
        [HttpGet("detail/{id}")]
        public async Task<IActionResult> Detail(int id)
        {
            var vkInfo = await _context.VeKhachHangs
                .Include(vk => vk.KhachHang)
                .Include(vk => vk.Ve).ThenInclude(v => v.KhoVe).ThenInclude(kv => kv.HangDichVu)
                .Include(vk => vk.Ve).ThenInclude(v => v.KhoVe).ThenInclude(kv => kv.ChuyenBay).ThenInclude(cb => cb.HangHangKhong)
                .Include(vk => vk.Ve).ThenInclude(v => v.KhoVe).ThenInclude(kv => kv.ChuyenBay).ThenInclude(cb => cb.SanBayDi)
                .Include(vk => vk.Ve).ThenInclude(v => v.KhoVe).ThenInclude(kv => kv.ChuyenBay).ThenInclude(cb => cb.SanBayDen)
                .Include(vk => vk.ChiTietHoaDons).ThenInclude(ct => ct.HoaDon)
                .AsNoTracking()
                .FirstOrDefaultAsync(vk => vk.MaVeKhachHang == id);

            if (vkInfo == null) return NotFound("Không tìm thấy thông tin vé.");

            // Gán biến an toàn bằng dấu chấm hỏi (?.)
            var cthd = vkInfo.ChiTietHoaDons?.FirstOrDefault();
            var ve = vkInfo.Ve;
            var khoVe = ve?.KhoVe;
            var cb = khoVe?.ChuyenBay;
            var hhk = cb?.HangHangKhong;

            var detailVM = new TicketInventoryViewModel.TicketDetailViewModel
            {
                MaVeKhachHang = vkInfo.MaVeKhachHang,

                // Kiểm tra null ở tất cả các cấp
                PassengerName = vkInfo.KhachHang != null ? $"{vkInfo.KhachHang.Ho} {vkInfo.KhachHang.Ten}" : "Chưa rõ",
                ContactInfo = vkInfo.KhachHang != null ? $"{vkInfo.KhachHang.SDT} | {vkInfo.KhachHang.Email}" : "N/A",
                BaggageAllowance = vkInfo.HanhLy,

                FlightNumber = cb?.SoHieuMayBay ?? "N/A",
                Route = $"{cb?.SanBayDi?.Ten ?? "Chưa rõ"} -> {cb?.SanBayDen?.Ten ?? "Chưa rõ"}",
                Departure = cb != null ? cb.NgayBay.Add(cb.GioBay) : DateTime.Now,
                Arrival = cb != null ? cb.NgayBay.Add(cb.GioDen) : DateTime.Now,
                SeatClass = khoVe?.HangDichVu?.TenHang ?? "N/A",

                AirlineCard = new TicketInventoryViewModel.AirlineCardViewModel
                {
                    AirlineId = hhk?.MaHangHangKhong ?? 0,
                    AirlineName = hhk?.Ten ?? "Hãng bay N/A",
                    IataCode = hhk?.LoaiHang ?? "N/A",
                    Country = "Vietnam",
                    Status = hhk?.TrangThai ?? "N/A",
                    LogoUrl = ""
                },

                PNR = cthd?.HoaDon?.PNR ?? "N/A",
                BaseFare = cthd?.GiaGoc ?? 0,
                DiscountAmount = (cthd?.GiaGoc ?? 0) - (cthd?.GiaSauKhuyenMai ?? 0),
                TaxAndFees = ve?.TienThue ?? 0,
                TotalPaid = (cthd?.GiaSauKhuyenMai ?? 0) + (ve?.TienThue ?? 0),
                PaymentMethod = cthd?.HoaDon?.PhuongThucThanhToan ?? "N/A",

                CanIssueTicket = vkInfo.TrangThai == "Đã đặt" && cthd?.HoaDon?.TrangThai == "Đã thanh toán",
                CanCancel = vkInfo.TrangThai != "Đã hủy" && cb != null && cb.NgayBay > DateTime.Now.AddHours(24),
                CanChangeFlight = vkInfo.TrangThai != "Đã hủy" && cb != null && cb.NgayBay > DateTime.Now.AddHours(24),
                CanRefund = vkInfo.TrangThai == "Đã thanh toán" || vkInfo.TrangThai == "Đã xuất vé"
            };

            detailVM.AuditLog = await _context.NhatKyHeThongs
                .Where(log => log.KhoaChinh == vkInfo.MaVeKhachHang.ToString() && log.TenBang == "VeKhachHang")
                .OrderByDescending(log => log.ThoiGian)
                .Select(log => new TicketInventoryViewModel.TimelineActivity
                {
                    Timestamp = log.ThoiGian,
                    Action = log.HanhDong,
                    PerformedBy = log.NguoiThucHien,
                    Notes = log.GiaTriMoi
                }).ToListAsync();

            return PartialView("~/Views/Manager/Inventory/TicketInventory/_TicketDetailModal.cshtml", detailVM);
        }

        [HttpPost("cancel-ticket/{id}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelTicket(int id, string reason)
        {
            var vk = await _context.VeKhachHangs.Include(v => v.Ve).ThenInclude(v => v.KhoVe).FirstOrDefaultAsync(x => x.MaVeKhachHang == id);
            if (vk == null) return Json(new { success = false, message = "Vé không tồn tại." });

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                vk.TrangThai = "Đã hủy";
                vk.Ve.KhoVe.VeDaBan = Math.Max(0, vk.Ve.KhoVe.VeDaBan - 1);

                _context.NhatKyHeThongs.Add(new NhatKyHeThong
                {
                    TenBang = "VeKhachHang",
                    KhoaChinh = vk.MaVeKhachHang.ToString(),
                    HanhDong = "Hủy vé",
                    GiaTriMoi = $"{{\"LyDo\": \"{reason}\"}}",
                    NguoiThucHien = User.Identity?.Name ?? "System",
                    ThoiGian = DateTime.Now
                });

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                return Json(new { success = true, message = "Đã hủy vé và hoàn ghế vào kho." });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Json(new { success = false, message = $"Lỗi: {ex.Message}" });
            }
        }

        // =========================================================================
        // 3. AIRLINE MANAGEMENT (GET) - HIỂN THỊ DANH SÁCH & CHI TIẾT
        // =========================================================================
        [HttpGet("airlines")]
        public async Task<IActionResult> Airlines([FromQuery] TicketInventoryViewModel.AirlineFilterViewModel filter)
        {
            filter ??= new TicketInventoryViewModel.AirlineFilterViewModel();
            filter.CurrentPage = filter.CurrentPage < 1 ? 1 : filter.CurrentPage;
            filter.PageSize = filter.PageSize < 1 ? 20 : filter.PageSize;

            var query = _context.HangHangKhongs.AsQueryable();

            if (!string.IsNullOrEmpty(filter.SearchQuery))
            {
                var search = filter.SearchQuery.ToLower().Trim();
                query = query.Where(a => a.Ten.ToLower().Contains(search) || a.LoaiHang.ToLower().Contains(search));
            }
            if (!string.IsNullOrEmpty(filter.Status))
            {
                query = query.Where(a => a.TrangThai == filter.Status);
            }

            var totalRecords = await query.CountAsync();

            var pagedAirlines = await query
                .OrderBy(a => a.MaHangHangKhong)
                .Skip((filter.CurrentPage - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(a => new TicketInventoryViewModel.AirlineListItemViewModel
                {
                    AirlineId = a.MaHangHangKhong,
                    AirlineName = a.Ten,
                    IataCode = a.LoaiHang ?? "N/A",
                    Country = "Vietnam", // Dữ liệu Mock vì DB chưa có cột QuocGia
                    TotalFlights = a.ChuyenBays.Count(),
                    // Fix lỗi crash SUM: Dùng (int?)
                    TotalTicketsSold = a.ChuyenBays.SelectMany(cb => cb.KhoVes).Sum(kv => (int?)kv.VeDaBan) ?? 0,
                    Status = a.TrangThai == "Hoạt động" ? "Active" : "Inactive",
                    ConnectivityStatus = "Connected",
                    LastSyncTime = DateTime.Now.AddMinutes(-5),
                    CommissionDisplay = "Dom: 5% | Intl: 3%",
                    HasPendingAudit = false,
                    LogoUrl = ""
                })
                .AsNoTracking()
                .ToListAsync();

            var viewModel = new TicketInventoryViewModel
            {
                AirlineFilter = filter,
                PagedAirlines = new TicketInventoryViewModel.PagedResult<TicketInventoryViewModel.AirlineListItemViewModel>
                {
                    Items = pagedAirlines,
                    TotalRecords = totalRecords,
                    CurrentPage = filter.CurrentPage,
                    PageSize = filter.PageSize
                }
            };

            return View("~/Views/Manager/Inventory/TicketInventory/Airlines.cshtml", viewModel);
        }

        [HttpGet("airline-detail/{id}")]
        public async Task<IActionResult> AirlineDetail(int id)
        {
            // 1. NẾU ID = 0 -> TRẢ VỀ FORM TRỐNG ĐỂ THÊM MỚI
            if (id == 0)
            {
                var newVM = new TicketInventoryViewModel.AirlineDetailViewModel
                {
                    AirlineId = 0,
                    ActiveRoutesCount = 0,
                    TotalFleetSize = 0,
                    TotalTicketsAssociated = 0,
                    GeneralInfo = new TicketInventoryViewModel.GeneralInfoViewModel
                    {
                        AirlineName = "",
                        IataCode = "",
                        Status = "Hoạt động",
                        LogoUrl = "",
                        Country = "",
                        Email = "",
                        PhoneNumber = "",
                        ConnectivityStatus = "Disconnected",
                        ApiEndpointUrl = ""
                    },
                    // KHỞI TẠO CÁC LIST TRỐNG ĐỂ VIEW KHÔNG BỊ LỖI NULL
                    CommercialTermsHistory = new List<TicketInventoryViewModel.CommercialTermsViewModel>(),
                    TicketClassMappings = new List<TicketInventoryViewModel.TicketClassMappingViewModel>(),
                    Fleets = new List<TicketInventoryViewModel.FleetViewModel>(),
                    Routes = new List<TicketInventoryViewModel.RouteViewModel>(),
                    AuditLogs = new List<TicketInventoryViewModel.AuditLogViewModel>()
                };
                return PartialView("~/Views/Manager/Inventory/TicketInventory/_AirlineDetailDrawer.cshtml", newVM);
            }
            
            // 2. NẾU ID > 0 -> LẤY DỮ LIỆU ĐỂ SỬA (Kèm chống Null)
            var airline = await _context.HangHangKhongs
                .Include(a => a.MayBays)
                .Include(a => a.ChuyenBays).ThenInclude(cb => cb.SanBayDi)
                .Include(a => a.ChuyenBays).ThenInclude(cb => cb.SanBayDen)
                .Include(a => a.ChuyenBays).ThenInclude(cb => cb.KhoVes)
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.MaHangHangKhong == id);

            if (airline == null) return NotFound("Hãng hàng không không tồn tại.");

            var detailVM = new TicketInventoryViewModel.AirlineDetailViewModel
            {
                AirlineId = airline.MaHangHangKhong,
                // Dùng ?. và ?? để chống NullReferenceException
                ActiveRoutesCount = airline.ChuyenBays?.GroupBy(cb => new { cb.MaSanBayDi, cb.MaSanBayDen }).Count() ?? 0,
                TotalFleetSize = airline.MayBays?.Count ?? 0,
                TotalTicketsAssociated = airline.ChuyenBays?.SelectMany(cb => cb.KhoVes ?? new List<KhoVe>()).Sum(kv => (int?)kv.VeDaBan) ?? 0,

                GeneralInfo = new TicketInventoryViewModel.GeneralInfoViewModel
                {
                    AirlineName = airline.Ten,
                    IataCode = airline.LoaiHang,
                    Description = airline.MoTa,
                    Status = airline.TrangThai,
                    Country = "Vietnam",
                    Email = $"contact@{(airline.LoaiHang ?? "air").ToLower()}.com",
                    PhoneNumber = "1900 0000",
                    ConnectivityStatus = "Connected",
                    ApiEndpointUrl = $"https://api.{airline.LoaiHang?.ToLower() ?? "gds"}.com/v2/booking",
                    LogoUrl = ""
                }
                // Tạm bỏ qua map Fleets, Routes, Commercial để tránh dài code (chỉ cần GeneralInfo là đủ cho Form Sửa cơ bản)
            };

            detailVM.AuditLogs = await _context.NhatKyHeThongs
                .Where(log => log.KhoaChinh == id.ToString() && log.TenBang == "HangHangKhong")
                .OrderByDescending(log => log.ThoiGian)
                .Select(log => new TicketInventoryViewModel.AuditLogViewModel
                {
                    Action = log.HanhDong,
                    PerformedBy = log.NguoiThucHien,
                    Timestamp = log.ThoiGian,
                    NewValue = log.GiaTriMoi,
                    OldValue = log.GiaTriCu
                }).Take(15).ToListAsync();

            return PartialView("~/Views/Manager/Inventory/TicketInventory/_AirlineDetailDrawer.cshtml", detailVM);
        }

        // =========================================================================
        // 4. AIRLINE MANAGEMENT (POST) - CÁC NGHIỆP VỤ LƯU DỮ LIỆU
        // =========================================================================

        [HttpPost("save-airline")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveAirline([FromBody] TicketInventoryViewModel.SaveAirlineInputModel model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                string actionLog = "";
                if (model.AirlineId == 0)
                {
                    // LƯU Ý LỖI CS1061 TRƯỚC ĐÓ ĐÃ ĐƯỢC FIX Ở ĐÂY
                    // Chỉ gán các cột có thật trong bảng HangHangKhong.cs
                    var newAirline = new HangHangKhong
                    {
                        Ten = model.AirlineName,
                        LoaiHang = model.IataCode,
                        MoTa = model.Description,
                        TrangThai = model.Status,
                        NgayBan = DateTime.Now
                    };
                    _context.HangHangKhongs.Add(newAirline);
                    await _context.SaveChangesAsync(); // Sinh ID

                    actionLog = "Thêm mới hãng hàng không";
                    model.AirlineId = newAirline.MaHangHangKhong;
                }
                else
                {
                    // Cập nhật
                    var existing = await _context.HangHangKhongs.FindAsync(model.AirlineId);
                    if (existing == null) return NotFound("Hãng không tồn tại");

                    existing.Ten = model.AirlineName;
                    existing.LoaiHang = model.IataCode;
                    existing.MoTa = model.Description;
                    existing.TrangThai = model.Status;

                    _context.HangHangKhongs.Update(existing);
                    actionLog = "Cập nhật thông tin chi tiết hãng bay";
                }

                // Ghi Audit Log
                _context.NhatKyHeThongs.Add(new NhatKyHeThong
                {
                    TenBang = "HangHangKhong",
                    KhoaChinh = model.AirlineId.ToString(),
                    HanhDong = actionLog,
                    NguoiThucHien = User.Identity?.Name ?? "Admin",
                    ThoiGian = DateTime.Now
                });

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Json(new { success = true, message = "Lưu thông tin hãng bay thành công." });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }

        [HttpPost("save-commercial-policy")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveCommercialPolicy([FromBody] TicketInventoryViewModel.SaveCommercialPolicyInputModel model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            // Ghi Audit Log (Giả lập logic vì chưa có bảng AirlinePolicy thực tế)
            _context.NhatKyHeThongs.Add(new NhatKyHeThong
            {
                TenBang = "HangHangKhong",
                KhoaChinh = model.AirlineId.ToString(),
                HanhDong = $"Tạo Version Policy Mới (Quốc nội: {model.DomesticCommission}%, Quốc tế: {model.InternationalCommission}%)",
                NguoiThucHien = User.Identity?.Name ?? "Admin",
                ThoiGian = DateTime.Now
            });

            await _context.SaveChangesAsync();
            return Json(new { success = true, message = "Đã lưu và áp dụng Version chính sách mới." });
        }

        [HttpPost("save-fare-rules")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveFareRules([FromBody] TicketInventoryViewModel.SaveFareRulesInputModel model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            // Ghi Audit Log (Giả lập việc lưu JSON)
            _context.NhatKyHeThongs.Add(new NhatKyHeThong
            {
                TenBang = "HangHangKhong",
                KhoaChinh = model.AirlineId.ToString(),
                HanhDong = "Cập nhật Rule Engine (Hoàn/Đổi vé)",
                NguoiThucHien = User.Identity?.Name ?? "Admin",
                ThoiGian = DateTime.Now
            });

            await _context.SaveChangesAsync();
            return Json(new { success = true, message = "Đã lưu cấu trúc JSON Rule Engine thành công." });
        }
    }
}