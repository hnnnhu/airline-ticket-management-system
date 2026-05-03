using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.Models;
using AirlineTicketManagementSystem.ViewModels.HR;
using AirlineTicketManagementSystem.Enums;
using Microsoft.AspNetCore.Http; // Bắt buộc để dùng Session
using System.Text;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.ComponentModel;

namespace AirlineTicketManagementSystem.Controllers.Manager.HR
{
    // =====================================================
    // HELPER CỤC BỘ ĐỂ ĐỌC [DESCRIPTION] CỦA ENUM
    // =====================================================
    public static class EnumExtensions
    {
        public static string GetDescription(this Enum value)
        {
            var field = value.GetType().GetField(value.ToString());
            if (field == null) return value.ToString();

            var attribute = Attribute.GetCustomAttribute(field, typeof(DescriptionAttribute)) as DescriptionAttribute;
            return attribute == null ? value.ToString() : attribute.Description;
        }
    }

    [Area("Manager")]
    [Route("hr/leave")]
    public class LeaveController : Controller
    {
        private readonly AppDbContext _context;

        public LeaveController(AppDbContext context)
        {
            _context = context;
        }

        // =====================================================
        // HELPER: LẤY SESSION NGƯỜI QUẢN LÝ (VAI TRÒ = 2)
        // =====================================================
        private int GetCurrentManagerId()
        {
            /* TẠM ĐÓNG KIỂM TRA SESSION ĐỂ TEST GIAO DIỆN
            var sessionUserId = HttpContext.Session.GetInt32("MaNhanVien");
            var sessionRoleId = HttpContext.Session.GetInt32("MaVaiTro");

            if (!sessionUserId.HasValue || sessionRoleId != 2)
            {
                throw new UnauthorizedAccessException("Phiên đăng nhập đã hết hạn...");
            }
            return sessionUserId.Value;
            */

            // Trả về cứng 1 mã Nhân viên Quản lý có thật trong DB của bạn (ví dụ: 130)
            return 134;
        }
        // =====================================================
        // HELPER: BUILD QUERY (REUSABLE)
        // =====================================================
        private IQueryable<DonNghiPhep> BuildQuery(LeaveViewModels.Filter filter)
        {
            var query = _context.DonNghiPheps
                .AsNoTracking()
                .Include(x => x.NhanVien)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(filter.Keyword))
            {
                query = query.Where(x =>
                    (x.NhanVien.Ho + " " + x.NhanVien.Ten)
                    .Contains(filter.Keyword));
            }

            if (!string.IsNullOrEmpty(filter.TrangThai) && Enum.TryParse<TrangThaiDonNghiPhep>(filter.TrangThai, out var parsedTrangThai))
            {
                query = query.Where(x => x.TrangThai == parsedTrangThai);
            }

            if (!string.IsNullOrEmpty(filter.LoaiNghi) && Enum.TryParse<LoaiNghiPhep>(filter.LoaiNghi, out var parsedLoaiNghi))
            {
                query = query.Where(x => x.LoaiNghi == parsedLoaiNghi);
            }

            if (filter.TuNgay.HasValue)
                query = query.Where(x => x.NgayBatDau >= filter.TuNgay.Value);

            if (filter.DenNgay.HasValue)
                query = query.Where(x => x.NgayKetThuc <= filter.DenNgay.Value);

            return query;
        }

        // =====================================================
        // 1. DASHBOARD + LIST + CALENDAR
        // =====================================================
        [HttpGet("")]
        public async Task<IActionResult> Index([FromQuery] LeaveViewModels.Filter filter)
        {
            try
            {
                // Kiểm tra Session ngay từ đầu
                int managerId = GetCurrentManagerId();

                filter ??= new LeaveViewModels.Filter();
                var query = BuildQuery(filter);
                var today = DateTime.Today;

                // ================= KPI =================
                var kpis = await query
                    .GroupBy(x => 1)
                    .Select(g => new LeaveViewModels.Kpi
                    {
                        TongDon = g.Count(),
                        ChoDuyet = g.Count(x => x.TrangThai == TrangThaiDonNghiPhep.ChoDuyet),
                        DaDuyet = g.Count(x => x.TrangThai == TrangThaiDonNghiPhep.DaDuyet),
                        TuChoi = g.Count(x => x.TrangThai == TrangThaiDonNghiPhep.TuChoi),
                        NhanVienNghiHomNay = g.Count(x => x.TrangThai == TrangThaiDonNghiPhep.DaDuyet
                                                       && x.NgayBatDau.Date <= today
                                                       && x.NgayKetThuc.Date >= today)
                    })
                    .FirstOrDefaultAsync() ?? new LeaveViewModels.Kpi();

                // ================= ANALYTICS =================
                var fromDate = DateTime.Now.AddDays(-30);
                var analytics = await _context.DonNghiPheps
                    .Where(x => x.NgayTaoDon >= fromDate)
                    .GroupBy(x => 1)
                    .Select(g => new LeaveViewModels.Analytics
                    {
                        TongDon30Ngay = g.Count(),
                        ChoDuyet = g.Count(x => x.TrangThai == TrangThaiDonNghiPhep.ChoDuyet),
                        DaDuyet = g.Count(x => x.TrangThai == TrangThaiDonNghiPhep.DaDuyet),
                        TuChoi = g.Count(x => x.TrangThai == TrangThaiDonNghiPhep.TuChoi)
                    })
                    .FirstOrDefaultAsync() ?? new LeaveViewModels.Analytics();

                // ================= PAGINATION =================
                var totalItems = await query.CountAsync();
                var pagination = new LeaveViewModels.Pagination
                {
                    CurrentPage = filter.Page,
                    PageSize = filter.PageSize,
                    TotalItems = totalItems
                };

                // ================= DATA =================
                var dataResult = await query
                    .OrderByDescending(x => x.NgayTaoDon)
                    .Skip((filter.Page - 1) * filter.PageSize)
                    .Take(filter.PageSize)
                    .Select(x => new
                    {
                        x.MaDonNghiPhep,
                        x.MaNV,
                        TenNhanVien = x.NhanVien.Ho + " " + x.NhanVien.Ten,
                        x.NhanVien.Email,
                        x.LoaiNghi,
                        x.NgayBatDau,
                        x.NgayKetThuc,
                        x.SoNgayNghi,
                        x.NgayTaoDon,
                        x.TrangThai
                    })
                    .ToListAsync();

                var data = dataResult.Select(x => new LeaveViewModels.ListItem
                {
                    MaDonNghiPhep = x.MaDonNghiPhep,
                    MaNV = x.MaNV,
                    TenNhanVien = x.TenNhanVien,
                    Email = x.Email,
                    LoaiNghi = x.LoaiNghi.GetDescription(),
                    NgayBatDau = x.NgayBatDau,
                    NgayKetThuc = x.NgayKetThuc,
                    SoNgayNghi = x.SoNgayNghi,
                    NgayTaoDon = x.NgayTaoDon,
                    TrangThai = x.TrangThai.ToString()
                }).ToList();

                // ================= CALENDAR VIEW =================
                var firstDayOfMonth = new DateTime(today.Year, today.Month, 1);
                var lastDayOfMonth = firstDayOfMonth.AddMonths(1).AddDays(-1);

                var approvedLeaves = await _context.DonNghiPheps
                    .Include(x => x.NhanVien)
                    .Where(x => x.TrangThai == TrangThaiDonNghiPhep.DaDuyet
                             && x.NgayBatDau <= lastDayOfMonth
                             && x.NgayKetThuc >= firstDayOfMonth)
                    .ToListAsync();

                var lichNghi = new List<LeaveViewModels.CalendarEvent>();
                for (var date = firstDayOfMonth; date <= lastDayOfMonth; date = date.AddDays(1))
                {
                    var empsOnThisDate = approvedLeaves
                        .Where(x => date >= x.NgayBatDau.Date && date <= x.NgayKetThuc.Date)
                        .Select(x => new LeaveViewModels.EmployeeShort
                        {
                            MaNV = x.MaNV,
                            HoTen = x.NhanVien.Ho + " " + x.NhanVien.Ten,
                            Email = x.NhanVien.Email
                        }).ToList();

                    if (empsOnThisDate.Any())
                    {
                        lichNghi.Add(new LeaveViewModels.CalendarEvent { Ngay = date, NhanVienNghi = empsOnThisDate });
                    }
                }

                var vm = new LeaveViewModels.Dashboard
                {
                    Kpis = kpis,
                    AnalyticsData = analytics,
                    Filter = filter,
                    PaginationInfo = pagination,
                    DanhSachDon = data,
                    LichNghi = lichNghi
                };

                return View("~/Views/Manager/HR/Leave/Index.cshtml", vm);
            }
            catch (UnauthorizedAccessException)
            {
                // Nếu không có session hoặc không phải Manager, đẩy về trang đăng nhập
                return RedirectToAction("DangNhap", "Account", new { area = "" });
            }
        }

        // =====================================================
        // 2. EXPORT CSV
        // =====================================================
        [HttpGet("export")]
        public async Task<IActionResult> Export([FromQuery] LeaveViewModels.Filter filter)
        {
            try
            {
                int managerId = GetCurrentManagerId(); // Kiểm tra quyền

                var query = BuildQuery(filter);
                var data = await query.OrderByDescending(x => x.NgayTaoDon).ToListAsync();

                var builder = new StringBuilder();
                builder.AppendLine("\uFEFFMã Đơn,Nhân Viên,Loại Nghỉ,Từ Ngày,Đến Ngày,Số Ngày,Trạng Thái,Ngày Tạo");

                foreach (var item in data)
                {
                    builder.AppendLine(
                        $"{item.MaDonNghiPhep}," +
                        $"\"{item.NhanVien.Ho} {item.NhanVien.Ten}\"," +
                        $"\"{item.LoaiNghi.GetDescription()}\"," +
                        $"{item.NgayBatDau:dd/MM/yyyy}," +
                        $"{item.NgayKetThuc:dd/MM/yyyy}," +
                        $"{item.SoNgayNghi}," +
                        $"\"{item.TrangThai.GetDescription()}\"," +
                        $"{item.NgayTaoDon:dd/MM/yyyy HH:mm}"
                    );
                }

                return File(Encoding.UTF8.GetBytes(builder.ToString()), "text/csv", $"DonNghiPhep_{DateTime.Now:yyyyMMdd}.csv");
            }
            catch (UnauthorizedAccessException)
            {
                return RedirectToAction("DangNhap", "Account", new { area = "" });
            }
        }

        // =====================================================
        // 3. DETAIL (AJAX DRAWER)
        // =====================================================
        [HttpGet("detail/{id}")]
        public async Task<IActionResult> Detail(int id)
        {
            try
            {
                int managerId = GetCurrentManagerId(); // Chặn truy cập trái phép qua URL API

                var don = await _context.DonNghiPheps
                    .AsNoTracking()
                    .Where(x => x.MaDonNghiPhep == id)
                    .Select(d => new
                    {
                        d.MaDonNghiPhep,
                        d.LoaiNghi,
                        d.LyDo,
                        d.NgayBatDau,
                        d.NgayKetThuc,
                        d.SoNgayNghi,
                        d.TrangThai,
                        d.NgayTaoDon,
                        d.NgayDuyet,
                        d.PhanHoiCuaQuanLy,
                        NhanVien = new { d.NhanVien.MaNV, HoTen = d.NhanVien.Ho + " " + d.NhanVien.Ten, d.NhanVien.Email },
                        NguoiDuyet = d.NhanVienDuyet != null ? d.NhanVienDuyet.Ho + " " + d.NhanVienDuyet.Ten : null,
                        ChamCongs = d.ChiTietChamCongs.Select(c => new { c.NgayLamViec, TrangThai = c.TrangThai.ToString() }).ToList()
                    })
                    .FirstOrDefaultAsync();

                if (don == null) return NotFound();

                var currentYear = DateTime.Now.Year;
                var daNghiTrongNam = await _context.DonNghiPheps
                    .Where(x => x.MaNV == don.NhanVien.MaNV
                             && x.TrangThai == TrangThaiDonNghiPhep.DaDuyet
                             && x.NgayBatDau.Year == currentYear
                             && x.LoaiNghi == LoaiNghiPhep.NghiPhepNam)
                    .SumAsync(x => x.SoNgayNghi);

                decimal tongPhep = 12;

                var vm = new LeaveViewModels.Detail
                {
                    MaDonNghiPhep = don.MaDonNghiPhep,
                    LoaiNghi = don.LoaiNghi.GetDescription(),
                    LyDo = don.LyDo,
                    NgayBatDau = don.NgayBatDau,
                    NgayKetThuc = don.NgayKetThuc,
                    SoNgayNghi = don.SoNgayNghi,
                    TrangThai = don.TrangThai.ToString(),
                    NgayTaoDon = don.NgayTaoDon,
                    NgayDuyet = don.NgayDuyet,
                    PhanHoiCuaQuanLy = don.PhanHoiCuaQuanLy,
                    NguoiDuyet = don.NguoiDuyet,
                    NhanVien = new LeaveViewModels.EmployeeShort
                    {
                        MaNV = don.NhanVien.MaNV,
                        HoTen = don.NhanVien.HoTen,
                        Email = don.NhanVien.Email,
                    },
                    QuyPhep = new LeaveViewModels.Balance
                    {
                        TongPhep = tongPhep,
                        DaNghi = daNghiTrongNam,
                        ConLai = tongPhep - daNghiTrongNam
                    },
                    DinhKem = new List<LeaveViewModels.Attachment>(),
                    ChamCongs = don.ChamCongs.Select(c => new LeaveViewModels.ChamCongItem
                    {
                        Ngay = c.NgayLamViec,
                        TrangThai = c.TrangThai
                    }).ToList(),
                    LichSu = new List<LeaveViewModels.History>
                    {
                        new LeaveViewModels.History { ThoiGian = don.NgayTaoDon, HanhDong = "Tạo đơn", NguoiThucHien = don.NhanVien.HoTen },
                        don.NgayDuyet.HasValue ? new LeaveViewModels.History { ThoiGian = don.NgayDuyet.Value, HanhDong = don.TrangThai.GetDescription(), NguoiThucHien = don.NguoiDuyet ?? "" } : null
                    }.Where(x => x != null).ToList()
                };

                return Json(vm);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new { message = ex.Message });
            }
        }

        // =====================================================
        // 4. CREATE (THÊM ĐƠN MỚI CỦA MANAGER)
        // =====================================================
        [HttpGet("create")]
        public IActionResult Create()
        {
            try
            {
                int managerId = GetCurrentManagerId();
                return View("~/Views/Manager/HR/Leave/Create.cshtml");
            }
            catch (UnauthorizedAccessException)
            {
                return RedirectToAction("DangNhap", "Account", new { area = "" });
            }
        }

        [HttpPost("create")]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> Create([FromForm] DonNghiPhep model)
        {
            try
            {
                // Bắt buộc lấy ID từ Session thay vì cho phép User tự truyền từ Form
                int managerId = GetCurrentManagerId();

                ModelState.Remove("NhanVien");
                ModelState.Remove("NhanVienDuyet");

                if (!ModelState.IsValid)
                {
                    return BadRequest("Dữ liệu không hợp lệ.");
                }

                model.NgayTaoDon = DateTime.Now;
                model.TrangThai = TrangThaiDonNghiPhep.ChoDuyet;

                // Gán đúng ID của người đang đăng nhập (Manager xin nghỉ cho chính họ)
                model.MaNV = managerId;

                if (model.SoNgayNghi == 0)
                {
                    model.SoNgayNghi = (decimal)(model.NgayKetThuc - model.NgayBatDau).TotalDays + 1;
                }

                _context.DonNghiPheps.Add(model);

                // AUDIT LOG
                var log = new NhatKyHeThong
                {
                    HanhDong = "Tạo đơn",
                    TenBang = "DonNghiPhep",
                    NguoiThucHien = "Quản lý ID: " + managerId,
                    ThoiGian = DateTime.Now,
                    GiaTriMoi = $"Tạo đơn nghỉ {model.LoaiNghi.GetDescription()} ({model.SoNgayNghi} ngày)"
                };
                _context.NhatKyHeThongs.Add(log);

                await _context.SaveChangesAsync();
                return Redirect("/hr/leave");
            }
            catch (UnauthorizedAccessException ex)
            {
                return BadRequest(ex.Message); // JS Swal.fire sẽ hiện thông báo này
            }
        }

        // =====================================================
        // 5. APPROVE / REJECT
        // =====================================================
        [HttpPost("action")]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> Action([FromBody] LeaveViewModels.Action vm)
        {
            try
            {
                // Lấy ID người duyệt từ Session
                int managerId = GetCurrentManagerId();

                if (!ModelState.IsValid) return BadRequest("Dữ liệu không hợp lệ.");

                var don = await _context.DonNghiPheps
                    .Include(x => x.NhanVien)
                    .FirstOrDefaultAsync(x => x.MaDonNghiPhep == vm.MaDonNghiPhep);

                if (don == null) return NotFound("Không tìm thấy đơn.");

                if (don.TrangThai != TrangThaiDonNghiPhep.ChoDuyet)
                    return BadRequest("Đơn này đã được xử lý trước đó.");

                string actionName = "";

                if (vm.Type == "Approve")
                {
                    don.TrangThai = TrangThaiDonNghiPhep.DaDuyet;
                    actionName = "Phê duyệt đơn";
                }
                else if (vm.Type == "Reject")
                {
                    if (string.IsNullOrWhiteSpace(vm.PhanHoi))
                        return BadRequest("Phải nhập lý do từ chối.");

                    don.TrangThai = TrangThaiDonNghiPhep.TuChoi;
                    don.PhanHoiCuaQuanLy = vm.PhanHoi;
                    actionName = "Từ chối đơn";
                }

                don.NgayDuyet = DateTime.Now;

                // Gán đúng ID người duyệt
                don.MaNVDuyet = managerId;

                // AUDIT LOG
                var log = new NhatKyHeThong
                {
                    HanhDong = actionName,
                    TenBang = "DonNghiPhep",
                    KhoaChinh = don.MaDonNghiPhep.ToString(),
                    NguoiThucHien = "Quản lý ID: " + managerId,
                    ThoiGian = DateTime.Now,
                    GiaTriMoi = $"Đã {actionName.ToLower()} của NV: {don.NhanVien.Ho} {don.NhanVien.Ten}. Lý do: {vm.PhanHoi}"
                };
                _context.NhatKyHeThongs.Add(log);

                await _context.SaveChangesAsync();
                return Ok();
            }
            catch (UnauthorizedAccessException ex)
            {
                // Frontend JS sẽ chụp lỗi này và hiển thị SweetAlert
                return BadRequest(ex.Message);
            }
        }

        // =====================================================
        // 6. BULK ACTION (DUYỆT HÀNG LOẠT)
        // =====================================================
        [HttpPost("bulk-action")]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> BulkAction([FromBody] LeaveViewModels.BulkAction vm)
        {
            try
            {
                // Lấy ID người duyệt từ Session
                int managerId = GetCurrentManagerId();

                if (vm.Ids == null || !vm.Ids.Any())
                    return BadRequest("Danh sách rỗng.");

                var dons = await _context.DonNghiPheps
                    .Include(x => x.NhanVien)
                    .Where(x => vm.Ids.Contains(x.MaDonNghiPhep) && x.TrangThai == TrangThaiDonNghiPhep.ChoDuyet)
                    .ToListAsync();

                foreach (var don in dons)
                {
                    string actionName = "";

                    if (vm.Type == "Approve")
                    {
                        don.TrangThai = TrangThaiDonNghiPhep.DaDuyet;
                        actionName = "Phê duyệt đơn (Hàng loạt)";
                    }
                    else if (vm.Type == "Reject")
                    {
                        don.TrangThai = TrangThaiDonNghiPhep.TuChoi;
                        actionName = "Từ chối đơn (Hàng loạt)";
                    }

                    don.NgayDuyet = DateTime.Now;

                    // Gán đúng ID người duyệt
                    don.MaNVDuyet = managerId;

                    // AUDIT LOG CHO TỪNG ĐƠN
                    var log = new NhatKyHeThong
                    {
                        HanhDong = actionName,
                        TenBang = "DonNghiPhep",
                        KhoaChinh = don.MaDonNghiPhep.ToString(),
                        NguoiThucHien = "Quản lý ID: " + managerId,
                        ThoiGian = DateTime.Now,
                        GiaTriMoi = $"Xử lý hàng loạt NV: {don.NhanVien.Ho} {don.NhanVien.Ten}."
                    };
                    _context.NhatKyHeThongs.Add(log);
                }

                await _context.SaveChangesAsync();
                return Ok();
            }
            catch (UnauthorizedAccessException ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}