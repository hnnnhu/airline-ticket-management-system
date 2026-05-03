using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.Enums;
using AirlineTicketManagementSystem.Models;
using AirlineTicketManagementSystem.ViewModels.HR;
using AirlineTicketManagementSystem.ViewModels.HR.Audit;
using AirlineTicketManagementSystem.ViewModels.HR.Dashboard;
using AirlineTicketManagementSystem.ViewModels.HR.Payroll;
using AirlineTicketManagementSystem.ViewModels.HR.Requests;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace AirlineTicketManagementSystem.Controllers.Manager.HR
{
    [Area("Manager")]
    [Route("[area]/hr/payroll")]
    public class PayrollController : Controller
    {
        private readonly AppDbContext _context;

        public PayrollController(AppDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // 0. VIEW TRANG CHỦ
        // ==========================================
        [HttpGet("")]
        public IActionResult Index()
        {
            ViewBag.CurrentMonth = DateTime.Now.Month;
            ViewBag.CurrentYear = DateTime.Now.Year;

            return View("~/Views/Manager/HR/Payroll/Index.cshtml");
        }

        // ==========================================
        // 1. POST: SYNC DATA
        // ==========================================
        [HttpPost("sync")]
        public async Task<IActionResult> SyncPayrollData([FromBody] SyncPayrollDataRequest request)
        {
            var isLocked = await _context.Luongs.AnyAsync(l => l.Thang == request.Thang && l.Nam == request.Nam && l.TrangThai == "DaChot");
            if (isLocked)
            {
                return Json(new { success = false, message = "Bảng lương tháng này đã bị khóa, không thể đồng bộ lại." });
            }

            // ĐÃ FIX LỖI CS0019: So sánh bằng Enum TrangThaiNhanVien.DangLam
            var danhSachNhanVien = await _context.NhanViens.Where(nv => nv.TrangThai == TrangThaiNhanVien.DangLam).ToListAsync();

            int syncCount = 0;

            foreach (var nv in danhSachNhanVien)
            {
                var luong = await _context.Luongs.FirstOrDefaultAsync(l => l.MaNV == nv.MaNV && l.Thang == request.Thang && l.Nam == request.Nam);

                if (luong == null)
                {
                    luong = new Luong
                    {
                        MaNV = nv.MaNV,
                        Thang = request.Thang,
                        Nam = request.Nam,
                        TrangThai = "MoiTao",
                        // ĐÃ FIX LỖI CS0266 & CS8629: Xử lý giá trị null cho Lương cơ bản
                        LuongCoBan = nv.LuongCoBan ?? 0,
                        SoNgayCongChuan = 22
                    };
                    _context.Luongs.Add(luong);
                }

                if (request.SyncChamCong)
                {
                    luong.SoNgayDiLam = 22;
                    luong.SoNgayVangMat = 0;
                }

                luong.TongLuong = (luong.LuongCoBan / luong.SoNgayCongChuan * luong.SoNgayDiLam) + luong.PhuCap + luong.Thuong - luong.KhauTru;
                syncCount++;
            }

            await _context.SaveChangesAsync();
            return Json(new { success = true, message = $"Đã đồng bộ thành công {syncCount} nhân viên." });
        }


        // ==========================================
        // 2. GET: DỮ LIỆU DASHBOARD
        // ==========================================
        [HttpGet("dashboard-data")]
        public async Task<IActionResult> GetDashboardData(int thang, int nam)
        {
            // 1. Query projection (KHÔNG Include)
            var query = _context.Luongs
                .Where(l => l.Thang == thang && l.Nam == nam)
                .Select(l => new
                {
                    l.MaNV,
                    l.TongLuong,
                    l.Thuong,
                    l.KhauTru,
                    l.SoNgayDiLam,
                    l.TrangThai,
                    Ho = l.NhanVien.Ho ?? "",
                    Ten = l.NhanVien.Ten ?? ""
                });

            // 2. Aggregate trực tiếp DB (KHÔNG load list)
            var summary = await query
                .GroupBy(x => 1)
                .Select(g => new
                {
                    TongNhanVien = g.Count(),
                    TongChiPhiLuong = g.Sum(x => x.TongLuong),
                    TongThuong = g.Sum(x => x.Thuong),
                    TongKhauTru = g.Sum(x => x.KhauTru),
                    NetPayout = g.Sum(x => x.TongLuong),
                    SoNhanVienChuaChamCong = g.Count(x => x.SoNgayDiLam == 0),
                    SoNhanVienLuongAm = g.Count(x => x.TongLuong < 0)
                })
                .FirstOrDefaultAsync();

            // 3. Lấy alert (chỉ lấy những record cần thiết)
            var alertsData = await query
                .Where(x => x.TongLuong < 0 || x.SoNgayDiLam == 0)
                .Select(x => new
                {
                    x.MaNV,
                    TenNhanVien = (x.Ho + " " + x.Ten).Trim(),
                    x.TongLuong,
                    x.SoNgayDiLam
                })
                .ToListAsync();

            // 4. Map alert
            var alerts = new List<AlertItemViewModel>();

            foreach (var item in alertsData)
            {
                if (item.TongLuong < 0)
                {
                    alerts.Add(new AlertItemViewModel
                    {
                        MaNV = item.MaNV,
                        TenNhanVien = item.TenNhanVien,
                        LoaiCanhBao = MucDoCanhBao.Error,
                        ThongDiep = $"Lương thực nhận đang âm ({item.TongLuong:N0})"
                    });
                }

                if (item.SoNgayDiLam == 0)
                {
                    alerts.Add(new AlertItemViewModel
                    {
                        MaNV = item.MaNV,
                        TenNhanVien = item.TenNhanVien,
                        LoaiCanhBao = MucDoCanhBao.Warning,
                        ThongDiep = "Chưa có dữ liệu chấm công"
                    });
                }
            }

            // 5. Expected employees
            var expectedEmployees = await _context.NhanViens
                .CountAsync(nv => nv.TrangThai == TrangThaiNhanVien.DangLam);

            // 6. Prev month (chỉ lấy aggregate, KHÔNG load list)
            int prevThang = thang == 1 ? 12 : thang - 1;
            int prevNam = thang == 1 ? nam - 1 : nam;

            var prevSummary = await _context.Luongs
                .Where(l => l.Thang == prevThang && l.Nam == prevNam)
                .GroupBy(x => 1)
                .Select(g => new
                {
                    PrevTongNhanVien = g.Count(),
                    PrevNetPayout = g.Sum(x => x.TongLuong)
                })
                .FirstOrDefaultAsync();

            // 7. Final ViewModel
            var dashboard = new PayrollOverviewDashboardViewModel
            {
                Thang = thang,
                Nam = nam,
                TrangThai = ParseTrangThai(query.Select(x => x.TrangThai).FirstOrDefault()),
                TongNhanVien = summary?.TongNhanVien ?? 0,
                TongChiPhiLuong = summary?.TongChiPhiLuong ?? 0,
                TongThuong = summary?.TongThuong ?? 0,
                TongKhauTru = summary?.TongKhauTru ?? 0,
                NetPayout = summary?.NetPayout ?? 0,
                Alerts = alerts,
                SoNhanVienChuaCoChamCong = summary?.SoNhanVienChuaChamCong ?? 0,
                SoNhanVienLuongAm = summary?.SoNhanVienLuongAm ?? 0,
                SoLoiValidation = alerts.Count(a => a.LoaiCanhBao == MucDoCanhBao.Error)
            };

            return Json(new
            {
                success = true,
                data = dashboard,
                expectedEmployees = expectedEmployees,
                prevData = new
                {
                    prevNetPayout = prevSummary?.PrevNetPayout ?? 0,
                    prevTongNhanVien = prevSummary?.PrevTongNhanVien ?? 0
                }
            });
        }

        // ==========================================
        // 3. POST: DANH SÁCH BẢNG LƯƠNG
        // ==========================================
        [HttpPost("list")]
        public async Task<IActionResult> GetPayrollList([FromBody] PayrollListFilterRequest request)
        {
            var query = _context.Luongs
                .Include(l => l.NhanVien)
                .Where(l => l.Thang == request.Thang && l.Nam == request.Nam)
                .AsQueryable();

            if (!string.IsNullOrEmpty(request.SearchTerm))
            {
                var term = request.SearchTerm.ToLower();
                query = query.Where(l => l.NhanVien.Ten.ToLower().Contains(term) || l.NhanVien.Ho.ToLower().Contains(term) || l.MaNV.ToString() == term);
            }

            if (request.TrangThai.HasValue)
            {
                string statusString = ConvertTrangThaiToString(request.TrangThai.Value);
                query = query.Where(l => l.TrangThai == statusString);
            }

            query = request.SortBy switch
            {
                "Name" => request.IsDescending ? query.OrderByDescending(l => l.NhanVien.Ten) : query.OrderBy(l => l.NhanVien.Ten),
                "NetPayout" => request.IsDescending ? query.OrderByDescending(l => l.TongLuong) : query.OrderBy(l => l.TongLuong),
                "Status" => request.IsDescending ? query.OrderByDescending(l => l.TrangThai) : query.OrderBy(l => l.TrangThai),
                _ => query.OrderBy(l => l.MaNV)
            };

            var totalRecords = await query.CountAsync();

            // 1. Lấy dữ liệu thô dạng Anonymous Object (giúp EF Core không bị crash khi map vào Entity)
            var rawData = await query
                .Skip((request.PageNumber - 1) * request.PageSize)
                .Take(request.PageSize)
                .Select(l => new
                {
                    l.MaLuong,
                    l.MaNV,
                    HoNhanVien = l.NhanVien.Ho,   // Có thể null từ DB
                    TenNhanVien = l.NhanVien.Ten, // Có thể null từ DB
                    l.LuongCoBan,
                    l.SoNgayDiLam,
                    l.TongGioOT,
                    l.PhuCap,
                    l.Thuong,
                    l.KhauTru,
                    l.TongLuong,
                    l.TrangThai                   // Có thể null từ DB
                })
                .ToListAsync(); // Không còn crash ở đây nữa!

            // 2. Map sang ViewModel ở trên RAM và xử lý an toàn các giá trị NULL
            var pagedData = rawData.Select(l => new PayrollListItemViewModel
            {
                MaLuong = l.MaLuong,
                MaNV = l.MaNV,
                // Xử lý null an toàn giống như bạn đã làm ở Dashboard
                TenNhanVien = $"{l.HoNhanVien ?? ""} {l.TenNhanVien ?? ""}".Trim(),
                LuongCoBan = l.LuongCoBan,
                SoNgayDiLam = l.SoNgayDiLam,
                TongGioOT = l.TongGioOT,
                PhuCap = l.PhuCap,
                Thuong = l.Thuong,
                KhauTru = l.KhauTru,
                TongLuong = l.TongLuong,
                // Xử lý null cho trạng thái
                TrangThai = ParseTrangThai(l.TrangThai ?? ""),
                HasErrors = l.TongLuong < 0 || l.SoNgayDiLam == 0
            }).ToList();

            return Json(new
            {
                success = true,
                data = pagedData,
                pagination = new
                {
                    totalRecords = totalRecords,
                    pageNumber = request.PageNumber,
                    pageSize = request.PageSize,
                    totalPages = (int)Math.Ceiling((double)totalRecords / request.PageSize)
                }
            });
        }

        // ==========================================
        // 4. GET: CHI TIẾT 1 NHÂN VIÊN
        // ==========================================
        [HttpGet("detail/{maLuong}")]
        public async Task<IActionResult> GetPayrollDetail(int maLuong)
        {
            var luong = await _context.Luongs
                .Include(l => l.NhanVien)
                .FirstOrDefaultAsync(l => l.MaLuong == maLuong);

            if (luong == null)
                return Json(new { success = false, message = "Không tìm thấy dữ liệu lương." });

            var detail = new PayrollDetailViewModel
            {
                MaLuong = luong.MaLuong,
                MaNV = luong.MaNV,
                TenNhanVien = $"{luong.NhanVien.Ho} {luong.NhanVien.Ten}",
                LuongCoBan = luong.LuongCoBan,
                SoNgayDiLam = luong.SoNgayDiLam,
                TongGioOT = luong.TongGioOT,
                PhuCap = luong.PhuCap,
                Thuong = luong.Thuong,
                KhauTru = luong.KhauTru,
                TongLuong = luong.TongLuong,
                TrangThai = ParseTrangThai(luong.TrangThai),
                HasErrors = luong.TongLuong < 0,

                SoNgayCongChuan = luong.SoNgayCongChuan,
                SoNgayNghiCoLuong = luong.SoNgayNghiCoLuong,
                SoNgayNghiKhongLuong = luong.SoNgayNghiKhongLuong,
                SoNgayVangMat = luong.SoNgayVangMat,
                SoLanDiTreVeSom = luong.SoLanDiTreVeSom,
                TienOT = luong.TienOT,
                TienPhepChuaNghi = luong.TienPhepChuaNghi,
                GhiChu = luong.GhiChu
            };

            if (detail.TongLuong < 0)
                detail.Validations.Add(new ValidationResultViewModel { Loai = MucDoCanhBao.Error, TruongDuLieu = "TongLuong", MoTa = "Tổng lương thực nhận đang bị âm." });
            if (detail.KhauTru > detail.LuongCoBan * 0.5m)
                detail.Validations.Add(new ValidationResultViewModel { Loai = MucDoCanhBao.Warning, TruongDuLieu = "KhauTru", MoTa = "Khấu trừ vượt quá 50% lương cơ bản." });
            if (detail.SoNgayDiLam == 0)
                detail.Validations.Add(new ValidationResultViewModel { Loai = MucDoCanhBao.Warning, TruongDuLieu = "SoNgayDiLam", MoTa = "Chưa có dữ liệu chấm công." });

            var logs = await _context.NhatKyHeThongs
                .Where(n => n.TenBang == "Luong" && n.KhoaChinh == maLuong.ToString())
                .OrderByDescending(n => n.ThoiGian)
                .ToListAsync();

            detail.LichSuChinhSua = logs.Select(n => new AuditLogItemViewModel
            {
                AuditId = n.Id,
                UserId = int.TryParse(n.NguoiThucHien, out var id) ? id : 0,
                TenNguoiThucHien = "User " + n.NguoiThucHien,
                Action = n.HanhDong,
                Entity = n.TenBang,
                EntityId = n.KhoaChinh,
                GiaTriCu = n.GiaTriCu,
                GiaTriMoi = n.GiaTriMoi,
                LyDo = n.HanhDong,
                Timestamp = n.ThoiGian
            }).ToList();

            return Json(new { success = true, data = detail });
        }

        // ==========================================
        // 5. POST: INLINE EDIT & TÍNH LẠI
        // ==========================================
        [HttpPost("recalculate")]
        public async Task<IActionResult> RecalculatePayroll([FromBody] UpdatePayrollItemRequest request)
        {
            var luong = await _context.Luongs.FindAsync(request.MaLuong);
            if (luong == null)
                return Json(new { success = false, message = "Không tìm thấy dữ liệu lương." });

            var beforeState = JsonSerializer.Serialize(new { luong.PhuCap, luong.Thuong, luong.KhauTru, luong.TongLuong });

            if (request.PhuCap.HasValue) luong.PhuCap = request.PhuCap.Value;
            if (request.Thuong.HasValue) luong.Thuong = request.Thuong.Value;
            if (request.KhauTru.HasValue) luong.KhauTru = request.KhauTru.Value;
            if (!string.IsNullOrEmpty(request.GhiChu)) luong.GhiChu = request.GhiChu;

            luong.TongLuong = (luong.LuongCoBan / luong.SoNgayCongChuan * luong.SoNgayDiLam)
                              + luong.PhuCap + luong.Thuong + luong.TienOT + luong.TienPhepChuaNghi - luong.KhauTru;

            var afterState = JsonSerializer.Serialize(new { luong.PhuCap, luong.Thuong, luong.KhauTru, luong.TongLuong });

            _context.NhatKyHeThongs.Add(new NhatKyHeThong
            {
                HanhDong = "EDIT_PAYROLL",
                TenBang = "Luong",
                KhoaChinh = luong.MaLuong.ToString(),
                GiaTriCu = beforeState,
                GiaTriMoi = afterState,
                ThoiGian = DateTime.Now,
                NguoiThucHien = request.UserId.ToString()
            });

            await _context.SaveChangesAsync();
            return Json(new { success = true, message = "Cập nhật thành công", netSalary = luong.TongLuong });
        }

        // ==========================================
        // 6. POST: CHỐT LƯƠNG
        // ==========================================
        [HttpPost("lock")]
        public async Task<IActionResult> LockPayroll([FromBody] ChangePayrollStateRequest request)
        {
            if (string.IsNullOrEmpty(request.ChuKyXacNhan))
                return Json(new { success = false, message = "Cần xác nhận chữ ký/mật khẩu." });

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var payrolls = await _context.Luongs
                    .Where(l => l.Thang == request.Thang && l.Nam == request.Nam)
                    .ToListAsync();

                if (payrolls.Any(l => l.TongLuong < 0))
                    return Json(new { success = false, message = "Không thể chốt. Có nhân viên bị âm lương, vui lòng xử lý lỗi (Validation Error)." });

                foreach (var luong in payrolls)
                {
                    luong.TrangThai = "DaChot";
                }

                _context.NhatKyHeThongs.Add(new NhatKyHeThong
                {
                    HanhDong = "LOCK_PAYROLL",
                    TenBang = "Luong",
                    KhoaChinh = $"{request.Thang}/{request.Nam}",
                    ThoiGian = DateTime.Now,
                    NguoiThucHien = request.UserId.ToString(),
                    GiaTriMoi = "Đã chốt bảng lương"
                });

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Json(new { success = true, message = "Bảng lương đã được chốt và khóa thành công." });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Json(new { success = false, message = $"Lỗi hệ thống: {ex.Message}" });
            }
        }

        // ==========================================
        // 7. POST: ÁP DỤNG THƯỞNG KPI HÀNG LOẠT
        // ==========================================
        [HttpPost("bonus/apply")]
        public async Task<IActionResult> ApplyBulkBonus([FromBody] ApplyBonusRuleRequest request)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var payrolls = await _context.Luongs
                    .Include(l => l.NhanVien)
                    .Where(l => l.Thang == request.Thang && l.Nam == request.Nam)
                    .ToListAsync();

                foreach (var luong in payrolls)
                {
                    var before = luong.Thuong;
                    luong.Thuong += (luong.LuongCoBan * request.TyLePhanTram / 100);
                    luong.TongLuong = (luong.LuongCoBan / luong.SoNgayCongChuan * luong.SoNgayDiLam)
                                      + luong.PhuCap + luong.Thuong + luong.TienOT + luong.TienPhepChuaNghi - luong.KhauTru;

                    _context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        HanhDong = "APPLY_BULK_BONUS",
                        TenBang = "Luong",
                        KhoaChinh = luong.MaLuong.ToString(),
                        GiaTriCu = before.ToString(),
                        GiaTriMoi = luong.Thuong.ToString(),
                        ThoiGian = DateTime.Now,
                        NguoiThucHien = request.NguoiThucHienId.ToString()
                    });
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Json(new { success = true, message = $"Đã áp dụng thưởng cho {payrolls.Count} nhân viên." });
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                return Json(new { success = false, message = "Lỗi khi áp dụng thưởng hàng loạt." });
            }
        }

        // ==========================================
        // HELPERS
        // ==========================================
        private static TrangThaiBangLuong ParseTrangThai(string trangThaiDb)
        {
            return trangThaiDb switch
            {
                "MoiTao" => TrangThaiBangLuong.Draft,
                "ChoDuyet" => TrangThaiBangLuong.PendingApproval,
                "DaDuyet" => TrangThaiBangLuong.Approved,
                "DaChot" => TrangThaiBangLuong.Locked,
                "DaThanhToan" => TrangThaiBangLuong.Locked,
                _ => TrangThaiBangLuong.Draft
            };
        }

        private static string ConvertTrangThaiToString(TrangThaiBangLuong trangThai)
        {
            return trangThai switch
            {
                TrangThaiBangLuong.Draft => "MoiTao",
                TrangThaiBangLuong.PendingApproval => "ChoDuyet",
                TrangThaiBangLuong.Approved => "DaDuyet",
                TrangThaiBangLuong.Locked => "DaChot",
                _ => "MoiTao"
            };
        }
    }
}