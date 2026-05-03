using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Text.Json;

namespace AirlineTicketManagementSystem.Controllers.Admin
{
    [Area("Admin")]
    [Route("api/admin/baocao")]
    [ApiController]
    public class BaoCaoController : Controller
    {
        private readonly AppDbContext _context;

        public BaoCaoController(AppDbContext context)
        {
            _context = context;
        }

        // =========================================================
        // 🌐 VIEW CHÍNH
        // =========================================================
        [HttpGet("index")]
        public IActionResult Index()
        {
            return View("~/Views/Admin/BaoCao/Index.cshtml");
        }

        #region MODULE 1: VÉ & KHO (INVENTORY & SALES)
        // =========================================================
        // 1. Lấy danh sách Vé (Báo cáo doanh thu & Lợi nhuận)
        // =========================================================
        [HttpGet("tickets")]
        public async Task<ActionResult<ApiResponse<List<TicketGridVM>>>> GetTickets([FromQuery] TicketFilterVM filter)
        {
            var response = new ApiResponse<List<TicketGridVM>>();
            try
            {
                // SỬA LỖI LEFT JOIN CỦA EF CORE: Thêm điều kiện check null an toàn cho khoá ngoại
                var query = from v in _context.Ves
                            join kv in _context.KhoVes on v.MaKhoVe equals kv.MaKhoVe
                            join cb in _context.ChuyenBays on kv.MaChuyenBay equals cb.MaChuyenBay
                            join hdv in _context.HangDichVus on kv.MaHangDichVu equals hdv.MaHangDichVu

                            // Left join VeKhachHang
                            join vkh in _context.VeKhachHangs on v.MaVe equals vkh.MaVe into vkhGroup
                            from vkh in vkhGroup.DefaultIfEmpty()

                                // Left join ChiTietHoaDon
                            join cthd in _context.ChiTietHoaDons on (vkh != null ? vkh.MaVeKhachHang : 0) equals cthd.MaVeKhachHang into cthdGroup
                            from cthd in cthdGroup.DefaultIfEmpty()

                                // Left join HoaDon
                            join hd in _context.HoaDons on (cthd != null ? cthd.MaHoaDon : 0) equals hd.MaHoaDon into hdGroup
                            from hd in hdGroup.DefaultIfEmpty()

                                // Left join NhanVien
                            join nv in _context.NhanViens on (hd != null ? hd.MaNV : 0) equals nv.MaNV into nvGroup
                            from nv in nvGroup.DefaultIfEmpty()

                            select new
                            {
                                v.MaVe,
                                v.SoGhe,
                                cb.MaChuyenBay,
                                ChuyenBayInfo = cb.SoHieuMayBay + " - " + cb.Ten,
                                HangGhe = hdv.TenHang,
                                NgayNhap = kv.NgayCapNhat,
                                NgayBan = hd != null ? (DateTime?)hd.NgayLapHoaDon : null,
                                GiaVon = v.TienThue,
                                GiaBan = cthd != null ? (decimal?)cthd.GiaSauKhuyenMai : null,
                                MaNguoiBan = nv != null ? nv.MaNV : (int?)null,
                                NguoiBan = nv != null ? (nv.Ho + " " + nv.Ten) : "Chưa bán",
                                TrangThai = hd != null ? "Đã bán" : "Còn trống" // Khớp với HTML Select
                            };

                // --- ÁP DỤNG BỘ LỌC (FILTER MODEL) ---
                if (!string.IsNullOrEmpty(filter.TicketCode))
                    query = query.Where(q => q.SoGhe.Contains(filter.TicketCode));

                if (filter.FlightId.HasValue)
                    query = query.Where(q => q.MaChuyenBay == filter.FlightId);

                // Fix lỗi mảng rỗng
                if (filter.Statuses != null && filter.Statuses.Any(s => !string.IsNullOrEmpty(s)))
                {
                    var validStatuses = filter.Statuses.Where(s => !string.IsNullOrEmpty(s)).ToList();
                    if (validStatuses.Any())
                        query = query.Where(q => validStatuses.Contains(q.TrangThai));
                }

                if (filter.SellerId.HasValue) query = query.Where(q => q.MaNguoiBan == filter.SellerId);
                if (filter.MinCostPrice.HasValue) query = query.Where(q => q.GiaVon >= filter.MinCostPrice.Value);
                if (filter.MaxCostPrice.HasValue) query = query.Where(q => q.GiaVon <= filter.MaxCostPrice.Value);
                if (filter.MinSellPrice.HasValue) query = query.Where(q => q.GiaBan >= filter.MinSellPrice.Value);
                if (filter.MaxSellPrice.HasValue) query = query.Where(q => q.GiaBan <= filter.MaxSellPrice.Value);

                // FIX LỖI NGÀY THÁNG (Bao phủ đến 23:59:59 của ToDate)
                if (filter.FromDate.HasValue && filter.ToDate.HasValue)
                {
                    var fromDate = filter.FromDate.Value.Date;
                    var toDate = filter.ToDate.Value.Date.AddDays(1).AddTicks(-1);

                    if (filter.DateFilterType == "SellDate")
                        query = query.Where(q => q.NgayBan != null && q.NgayBan >= fromDate && q.NgayBan <= toDate);
                    else
                        query = query.Where(q => q.NgayNhap >= fromDate && q.NgayNhap <= toDate);
                }

                // Dùng Take(1000) để giới hạn số lượng, tránh crash nếu database quá lớn
                var result = await query.OrderByDescending(q => q.NgayBan ?? q.NgayNhap).Take(1000).Select(q => new TicketGridVM
                {
                    TicketId = q.MaVe,
                    TicketCode = q.SoGhe,
                    FlightInfo = q.ChuyenBayInfo,
                    SeatClass = q.HangGhe,
                    ImportDate = q.NgayNhap,
                    SellDate = q.NgayBan,
                    CostPrice = q.GiaVon,
                    SellPrice = q.GiaBan,
                    SellerName = q.NguoiBan,
                    Status = q.TrangThai
                }).ToListAsync();

                response.IsSuccess = true;
                response.Data = result;
            }
            catch (Exception ex)
            {
                response.IsSuccess = false;
                response.ErrorMessage = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
            }
            return Ok(response);
        }

        // =========================================================
        // 2. Chi tiết vòng đời 1 vé (Drill-down)
        // =========================================================
        [HttpGet("tickets/{id}")]
        public async Task<ActionResult<ApiResponse<TicketDetailVM>>> GetTicketDetail(int id)
        {
            var response = new ApiResponse<TicketDetailVM>();
            try
            {
                var ticket = await (from v in _context.Ves
                                    join kv in _context.KhoVes on v.MaKhoVe equals kv.MaKhoVe
                                    join vkh in _context.VeKhachHangs on v.MaVe equals vkh.MaVe into vkhGroup
                                    from vkh in vkhGroup.DefaultIfEmpty()
                                    join kh in _context.KhachHangs on (vkh != null ? vkh.MaKhachHang : 0) equals kh.MaKH into khGroup
                                    from kh in khGroup.DefaultIfEmpty()
                                    join cthd in _context.ChiTietHoaDons on (vkh != null ? vkh.MaVeKhachHang : 0) equals cthd.MaVeKhachHang into cthdGroup
                                    from cthd in cthdGroup.DefaultIfEmpty()
                                    join hd in _context.HoaDons on (cthd != null ? cthd.MaHoaDon : 0) equals hd.MaHoaDon into hdGroup
                                    from hd in hdGroup.DefaultIfEmpty()
                                    join nv in _context.NhanViens on (hd != null ? hd.MaNV : 0) equals nv.MaNV into nvGroup
                                    from nv in nvGroup.DefaultIfEmpty()
                                    where v.MaVe == id
                                    select new TicketDetailVM
                                    {
                                        TicketId = v.MaVe,
                                        TicketCode = v.SoGhe,
                                        ImportDate = kv.NgayCapNhat,
                                        ImporterName = "Hệ thống",
                                        SellDate = hd != null ? hd.NgayLapHoaDon : null,
                                        SellerName = nv != null ? nv.Ho + " " + nv.Ten : null,
                                        CustomerName = kh != null ? kh.Ho + " " + kh.Ten : "Khách vãng lai"
                                    }).FirstOrDefaultAsync();

                if (ticket == null) throw new Exception("Không tìm thấy vé");

                ticket.AuditLogs.Add(new TicketAuditLogVM { ActionDate = ticket.ImportDate, ActionType = "Nhập kho", ActorName = ticket.ImporterName, Notes = "Tạo vé từ kho" });
                if (ticket.SellDate.HasValue)
                {
                    ticket.AuditLogs.Add(new TicketAuditLogVM { ActionDate = ticket.SellDate.Value, ActionType = "Bán vé", ActorName = ticket.SellerName, Notes = $"Bán cho {ticket.CustomerName}" });
                }

                response.IsSuccess = true;
                response.Data = ticket;
            }
            catch (Exception ex) { response.IsSuccess = false; response.ErrorMessage = ex.Message; }
            return Ok(response);
        }
        #endregion

        #region MODULE 2: QUẢN LÝ XUẤT NHẬP (INVENTORY MOVEMENT)
        // =========================================================
        // 1. Lấy danh sách phiếu nhập
        // =========================================================
        [HttpGet("inventory-movements")]
        public async Task<ActionResult<ApiResponse<List<InventoryTransactionVM>>>> GetMovements([FromQuery] InventoryMovementFilterVM filter)
        {
            var response = new ApiResponse<List<InventoryTransactionVM>>();
            try
            {
                var query = _context.PhieuNhapVes
                    .Include(p => p.NhanVien)
                    .Include(p => p.ChiTietPhieuNhaps)
                    .AsQueryable();

                // FIX LỖI NGÀY THÁNG
                if (filter.FromDate.HasValue && filter.ToDate.HasValue)
                {
                    var fromDate = filter.FromDate.Value.Date;
                    var toDate = filter.ToDate.Value.Date.AddDays(1).AddTicks(-1);
                    query = query.Where(q => q.NgayNhap >= fromDate && q.NgayNhap <= toDate);
                }

                if (!string.IsNullOrEmpty(filter.ReceiptCode))
                    query = query.Where(q => ("PN-" + q.MaPhieuNhap).Contains(filter.ReceiptCode));

                if (filter.ActorId.HasValue) query = query.Where(q => q.MaNV == filter.ActorId);
                if (!string.IsNullOrEmpty(filter.Reason)) query = query.Where(q => q.GhiChu.Contains(filter.Reason));

                if (!string.IsNullOrEmpty(filter.TransactionType) && filter.TransactionType != "Import")
                {
                    response.IsSuccess = true;
                    response.Data = new List<InventoryTransactionVM>();
                    return Ok(response);
                }

                var data = await query.OrderByDescending(q => q.NgayNhap).Take(500).Select(q => new InventoryTransactionVM
                {
                    TransactionId = q.MaPhieuNhap,
                    ReceiptCode = "PN-" + q.MaPhieuNhap.ToString("D4"),
                    TransactionType = "Nhập kho",
                    ItemType = "Lô vé",
                    TotalQuantity = q.ChiTietPhieuNhaps.Sum(c => c.SoLuong),
                    TransactionDate = q.NgayNhap,
                    ActorName = q.NhanVien.Ho + " " + q.NhanVien.Ten,
                    Reason = q.GhiChu,
                    Status = q.TrangThai.ToString()
                }).ToListAsync();

                response.IsSuccess = true;
                response.Data = data;
            }
            catch (Exception ex) { response.IsSuccess = false; response.ErrorMessage = ex.Message; }
            return Ok(response);
        }

        // =========================================================
        // 2. Chi tiết 1 phiếu nhập (Drill-down)
        // =========================================================
        [HttpGet("inventory-movements/{id}")]
        public async Task<ActionResult<ApiResponse<TransactionDetailVM>>> GetMovementDetail(int id)
        {
            var response = new ApiResponse<TransactionDetailVM>();
            try
            {
                var receipt = await _context.PhieuNhapVes
                    .Include(p => p.NhanVien)
                    .Include(p => p.ChiTietPhieuNhaps)
                        .ThenInclude(ct => ct.KhoVe)
                            .ThenInclude(kv => kv.HangDichVu)
                    .FirstOrDefaultAsync(p => p.MaPhieuNhap == id);

                if (receipt == null) throw new Exception("Không tìm thấy phiếu nhập");

                var detail = new TransactionDetailVM
                {
                    TransactionId = receipt.MaPhieuNhap,
                    ReceiptCode = "PN-" + receipt.MaPhieuNhap.ToString("D4"),
                    TransactionType = "Nhập kho",
                    ActorName = receipt.NhanVien.Ho + " " + receipt.NhanVien.Ten,
                    TransactionDate = receipt.NgayNhap,
                    AuditNotes = receipt.GhiChu,
                    Items = receipt.ChiTietPhieuNhaps.Select(ct => new TransactionItemVM
                    {
                        TicketCode = "Lô kho: " + ct.MaKhoVe,
                        SeatClass = ct.KhoVe?.HangDichVu?.TenHang ?? "N/A",
                        UnitPrice = ct.DonGia
                    }).ToList()
                };

                response.IsSuccess = true;
                response.Data = detail;
            }
            catch (Exception ex) { response.IsSuccess = false; response.ErrorMessage = ex.Message; }
            return Ok(response);
        }
        #endregion

        #region MODULE 3: NHÂN SỰ & LƯƠNG (HR & PAYROLL)
        // =========================================================
        // 1. Lấy danh sách Lương tổng hợp
        // =========================================================
        [HttpGet("payroll")]
        public async Task<ActionResult<ApiResponse<List<EmployeePayrollVM>>>> GetPayroll([FromQuery] PayrollFilterVM filter)
        {
            var response = new ApiResponse<List<EmployeePayrollVM>>();
            try
            {
                var query = _context.Luongs.Include(l => l.NhanVien).AsQueryable();

                if (filter.Month.HasValue) query = query.Where(q => q.Thang == filter.Month);
                if (filter.Year.HasValue) query = query.Where(q => q.Nam == filter.Year);
                if (filter.EmployeeId.HasValue) query = query.Where(q => q.MaNV == filter.EmployeeId);

                if (filter.MinSalary.HasValue) query = query.Where(q => q.TongLuong >= filter.MinSalary.Value);
                if (filter.MaxSalary.HasValue) query = query.Where(q => q.TongLuong <= filter.MaxSalary.Value);

                var data = await query.Select(q => new EmployeePayrollVM
                {
                    PayrollId = q.MaLuong,
                    EmployeeId = q.MaNV,
                    EmployeeName = q.NhanVien.Ho + " " + q.NhanVien.Ten,
                    Department = "Kinh doanh / Dịch vụ",
                    BaseSalary = q.LuongCoBan,
                    Bonus = q.Thuong,
                    Commission = q.PhuCap,
                    Deductions = q.KhauTru,
                    TicketsSold = _context.HoaDons.Count(h => h.MaNV == q.MaNV && h.NgayLapHoaDon.Month == q.Thang && h.NgayLapHoaDon.Year == q.Nam && h.TrangThai == "Đã thanh toán"),
                    Status = q.TrangThai
                }).ToListAsync();

                if (filter.MinTicketsSold.HasValue)
                {
                    data = data.Where(d => d.TicketsSold >= filter.MinTicketsSold.Value).ToList();
                }

                response.IsSuccess = true;
                response.Data = data;
            }
            catch (Exception ex) { response.IsSuccess = false; response.ErrorMessage = ex.Message; }
            return Ok(response);
        }

        // =========================================================
        // 2. Chi tiết lương và hiệu suất 1 nhân viên
        // =========================================================
        [HttpGet("payroll/{employeeId}/{month}/{year}")]
        public async Task<ActionResult<ApiResponse<PayrollDetailVM>>> GetPayrollDetail(int employeeId, int month, int year)
        {
            var response = new ApiResponse<PayrollDetailVM>();
            try
            {
                var payroll = await _context.Luongs
                    .Include(l => l.NhanVien)
                    .FirstOrDefaultAsync(l => l.MaNV == employeeId && l.Thang == month && l.Nam == year);

                if (payroll == null) throw new Exception("Không tìm thấy bảng lương");

                var soldTickets = await _context.ChiTietHoaDons
                    .Include(ct => ct.HoaDon)
                    .Include(ct => ct.VeKhachHang).ThenInclude(vkh => vkh.Ve)
                    .Where(ct => ct.HoaDon.MaNV == employeeId
                              && ct.HoaDon.NgayLapHoaDon.Month == month
                              && ct.HoaDon.NgayLapHoaDon.Year == year
                              && ct.HoaDon.TrangThai == "Đã thanh toán")
                    .Select(ct => new SoldTicketLogVM
                    {
                        TicketCode = ct.VeKhachHang.Ve.SoGhe,
                        SellDate = ct.HoaDon.NgayLapHoaDon,
                        TicketPrice = ct.GiaSauKhuyenMai,
                        CommissionEarned = ct.GiaSauKhuyenMai * 0.05m
                    }).ToListAsync();

                var detail = new PayrollDetailVM
                {
                    EmployeeId = payroll.MaNV,
                    EmployeeName = payroll.NhanVien.Ho + " " + payroll.NhanVien.Ten,
                    Month = payroll.Thang,
                    Year = payroll.Nam,
                    SoldTickets = soldTickets,
                    PaymentInfo = new PaymentHistoryVM
                    {
                        PaymentDate = payroll.NgayTinhLuong,
                        PaymentMethod = "Chuyển khoản",
                        Status = payroll.TrangThai
                    }
                };

                response.IsSuccess = true;
                response.Data = detail;
            }
            catch (Exception ex) { response.IsSuccess = false; response.ErrorMessage = ex.Message; }
            return Ok(response);
        }
        #endregion

        #region MODULE CHUNG: EXPORT
        [HttpPost("export")]
        public async Task<IActionResult> ExportReport([FromBody] ExportRequestVM request)
        {
            try
            {
                ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
                using var package = new ExcelPackage();
                var worksheet = package.Workbook.Worksheets.Add(request.ModuleName);

                worksheet.Cells[1, 1].Value = "BÁO CÁO HỆ THỐNG - " + request.ModuleName.ToUpper();
                worksheet.Cells[1, 1].Style.Font.Bold = true;
                worksheet.Cells[1, 1].Style.Font.Size = 14;
                worksheet.Cells[1, 1, 1, 5].Merge = true;
                worksheet.Cells[2, 1].Value = $"Ngày xuất: {DateTime.Now:dd/MM/yyyy HH:mm}";

                int rowStart = 4;
                for (int i = 0; i < request.SelectedColumns.Count; i++)
                {
                    worksheet.Cells[rowStart, i + 1].Value = request.SelectedColumns[i];
                    worksheet.Cells[rowStart, i + 1].Style.Font.Bold = true;
                    worksheet.Cells[rowStart, i + 1].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    worksheet.Cells[rowStart, i + 1].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
                }

                worksheet.Cells.AutoFitColumns();

                var fileBytes = package.GetAsByteArray();
                string fileName = $"{request.ModuleName}_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";

                return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
            catch (Exception ex)
            {
                return BadRequest($"Lỗi xuất file: {ex.Message}");
            }
        }
        #endregion
    }
}