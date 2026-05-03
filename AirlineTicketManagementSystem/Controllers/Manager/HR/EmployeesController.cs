using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.Enums;
using AirlineTicketManagementSystem.Models;
using AirlineTicketManagementSystem.ViewModels.HR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ClosedXML.Excel;

namespace AirlineTicketManagementSystem.Controllers.Manager.HR
{
    [Area("Manager")]
    [Route("hr/employees")]
    public class EmployeesController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;

        public EmployeesController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index([FromQuery] EmployeeFilterVM filter)
        {
            var query = _context.NhanViens
                .Include(n => n.TaiKhoan).ThenInclude(t => t.VaiTro)
                .Include(n => n.NguoiQuanLy)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(filter.Keyword))
            {
                var kw = filter.Keyword.ToLower();
                query = query.Where(n =>
                    (n.Ho + " " + n.Ten).ToLower().Contains(kw) ||
                    n.Email.ToLower().Contains(kw) ||
                    n.SDT.Contains(kw) ||
                    n.CCCD.Contains(kw));
            }

            if (filter.MaVaiTro.HasValue)
            {
                query = query.Where(n => n.TaiKhoan.MaVaiTro == filter.MaVaiTro.Value);
            }

            if (filter.TrangThai.HasValue)
            {
                query = query.Where(n => n.TrangThai == filter.TrangThai.Value);
            }

            var allStatuses = await _context.NhanViens.Select(n => n.TrangThai).ToListAsync();
            var summary = new EmployeeSummaryVM
            {
                TongNhanVien = allStatuses.Count,
                DangLam = allStatuses.Count(s => s == TrangThaiNhanVien.DangLam),
                NghiViec = allStatuses.Count(s => s == TrangThaiNhanVien.NghiViec),
                TamNghi = allStatuses.Count(s => s == TrangThaiNhanVien.TamNghi)
            };

            var skip = (filter.Page - 1) * filter.PageSize;

            // ================= PHASE 1: QUERY =================
            var rawData = await query
                .AsNoTracking()
                .OrderByDescending(n => n.MaNV)
                .Skip(skip)
                .Take(filter.PageSize)
                .Select(n => new
                {
                    n.MaNV,
                    n.Ho,
                    n.Ten,
                    n.Email,
                    n.SDT,
                    VaiTro = n.TaiKhoan != null ? n.TaiKhoan.VaiTro.TenVaiTro : null,
                    n.NgayVaoLam,
                    QuanLyHo = n.NguoiQuanLy != null ? n.NguoiQuanLy.Ho : null,
                    QuanLyTen = n.NguoiQuanLy != null ? n.NguoiQuanLy.Ten : null,
                    n.TrangThai,
                    n.MaTaiKhoan
                })
                .ToListAsync();

            // ================= PHASE 2: MAP =================
            var employees = rawData.Select(x => new EmployeeListItemVM
            {
                MaNV = x.MaNV,
                HoTen = $"{x.Ho} {x.Ten}",
                Email = x.Email,
                SDT = x.SDT,
                ChucVu = x.VaiTro ?? "Chưa gắn",
                NgayVaoLam = x.NgayVaoLam,
                TenNguoiQuanLy = x.QuanLyHo != null
                    ? $"{x.QuanLyHo} {x.QuanLyTen}"
                    : "Không có",
                TrangThai = x.TrangThai,
                MaTaiKhoan = x.MaTaiKhoan
            }).ToList();

            var viewModel = new EmployeePageVM { Filter = filter, Employees = employees, Summary = summary };

            // Bỏ "Khách hàng" khỏi danh sách lọc
            ViewBag.VaiTros = await _context.VaiTros
                .Where(v => !v.TenVaiTro.ToLower().Contains("khách"))
                .ToListAsync();

            return View("~/Views/Manager/HR/Employees/Index.cshtml", viewModel);
        }

        [HttpGet("{id}/details")]
        public async Task<IActionResult> Details(int id)
        {
            var nv = await _context.NhanViens
                .Include(n => n.NghiPhepNams)
                .Include(n => n.DonXinNghis).ThenInclude(d => d.NhanVienDuyet)
                .Include(n => n.ChamCongs)
                .Include(n => n.Luongs)
                .Include(n => n.TaiKhoan).ThenInclude(t => t.VaiTro)
                .Include(n => n.NguoiQuanLy)
                .FirstOrDefaultAsync(n => n.MaNV == id);

            if (nv == null) return NotFound();

            var currentYear = DateTime.Now.Year;
            var leaveQuota = nv.NghiPhepNams.FirstOrDefault(q => q.Nam == currentYear);

            var viewModel = new EmployeeTabsVM
            {
                LeaveQuota = leaveQuota != null ? new EmployeeLeaveQuotaVM
                {
                    Nam = leaveQuota.Nam,
                    SoNgayPhepToiDa = leaveQuota.SoNgayPhepToiDa,
                    SoNgayDaSuDung = leaveQuota.SoNgayDaSuDung,
                    SoNgayPhepDaThanhToan = leaveQuota.SoNgayPhepDaThanhToan,
                    SoNgayPhepHienTai = leaveQuota.SoNgayPhepHienTai
                } : new EmployeeLeaveQuotaVM { Nam = currentYear },

                Leaves = nv.DonXinNghis.OrderByDescending(d => d.NgayTaoDon).Select(d => new EmployeeLeaveVM
                {
                    NgayBatDau = d.NgayBatDau,
                    NgayKetThuc = d.NgayKetThuc,
                    SoNgayNghi = d.SoNgayNghi,
                    LoaiNghi = d.LoaiNghi.ToString(),  // SỬA Ở ĐÂY
                    LyDo = d.LyDo,
                    TrangThai = d.TrangThai.ToString(), // SỬA Ở ĐÂY
                    NguoiDuyet = d.NhanVienDuyet != null ? d.NhanVienDuyet.Ho + " " + d.NhanVienDuyet.Ten : "",
                }).ToList(),

                Attendances = nv.ChamCongs.OrderByDescending(c => c.NgayLamViec).Select(c => new EmployeeAttendanceVM
                {
                    NgayLamViec = c.NgayLamViec,
                    GioVao = c.GioVao,
                    GioRa = c.GioRa,
                    TrangThai = c.TrangThai
                }).ToList(),

                Salaries = nv.Luongs.OrderByDescending(l => l.Nam).ThenByDescending(l => l.Thang).Select(l => new EmployeeSalaryVM
                {
                    Thang = l.Thang,
                    Nam = l.Nam,
                    LuongCoBan = l.LuongCoBan,
                    TongLuong = l.TongLuong,
                    TrangThai = l.TrangThai
                }).ToList()
            };

            ViewBag.Employee = nv;
            return View("~/Views/Manager/HR/Employees/Details.cshtml", viewModel);
        }

        [HttpGet("create")]
        public async Task<IActionResult> Create()
        {
            await LoadDropdownData();
            return View("~/Views/Manager/HR/Employees/Form.cshtml", new EmployeeFormVM { TrangThai = TrangThaiNhanVien.DangLam, NgayVaoLam = DateTime.Now });
        }

        [HttpPost("create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(EmployeeFormVM model)
        {
            // 1. Validate ngày sinh không được ở hiện tại hoặc tương lai
            if (model.NgaySinh >= DateTime.Today)
            {
                ModelState.AddModelError("NgaySinh", "Ngày sinh phải là một ngày trong quá khứ.");
            }

            if (!ModelState.IsValid)
            {
                await LoadDropdownData();
                return View("~/Views/Manager/HR/Employees/Form.cshtml", model);
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                int maTaiKhoan = 0;

                // VÌ DATABASE BẮT BUỘC PHẢI CÓ TÀI KHOẢN (int MaTaiKhoan KHÔNG NULL)
                // CHÚNG TA SẼ LUÔN TẠO TÀI KHOẢN BẤT KỂ NGƯỜI DÙNG CÓ TÍCH CHECKBOX HAY KHÔNG
                if (model.TaoTaiKhoan && !string.IsNullOrEmpty(model.Username) && !string.IsNullOrEmpty(model.Password))
                {
                    // Trường hợp 1: Tạo tài khoản THẬT theo ý người dùng
                    var taiKhoan = new TaiKhoan
                    {
                        Username = model.Username,
                        Password = BCrypt.Net.BCrypt.HashPassword(model.Password),
                        Email = model.Email,
                        MaVaiTro = model.MaVaiTro ?? 0,
                        TrangThai = true, // Cho phép đăng nhập
                        NgayTao = DateTime.Now
                    };
                    _context.TaiKhoans.Add(taiKhoan);
                    await _context.SaveChangesAsync();
                    maTaiKhoan = taiKhoan.MaTK;
                }
                else
                {
                    // Trường hợp 2: Người dùng KHÔNG tích tạo tài khoản -> Tự sinh Tài khoản ẢO bị khóa
                    var dummyAccount = new TaiKhoan
                    {
                        Username = "nv_temp_" + DateTime.Now.Ticks.ToString(), // Tự sinh username không trùng lặp
                        Password = BCrypt.Net.BCrypt.HashPassword("123456"), // Mật khẩu rác
                        Email = model.Email,
                        MaVaiTro = model.MaVaiTro ?? 0,
                        TrangThai = false, // KHÓA NGAY LẬP TỨC, KHÔNG THỂ ĐĂNG NHẬP
                        NgayTao = DateTime.Now
                    };
                    _context.TaiKhoans.Add(dummyAccount);
                    await _context.SaveChangesAsync();
                    maTaiKhoan = dummyAccount.MaTK;
                }

                // Tạo Nhân Viên
                var nv = new NhanVien
                {
                    MaTaiKhoan = maTaiKhoan, // Truyền ID hợp lệ vào, không bao giờ bị lỗi Foreign Key nữa
                    MaNguoiQuanLy = model.MaNguoiQuanLy,
                    Ho = model.Ho,
                    Ten = model.Ten,
                    NgaySinh = model.NgaySinh,
                    GioiTinh = model.GioiTinh,
                    Email = model.Email,
                    SDT = model.SDT,
                    CCCD = model.CCCD,
                    DiaChi = model.DiaChi,
                    TrangThai = model.TrangThai ?? TrangThaiNhanVien.DangLam
                };
                _context.NhanViens.Add(nv);
                await _context.SaveChangesAsync();

                // Tạo quỹ phép mặc định
                var leaveQuota = new NghiPhepNam { MaNV = nv.MaNV, Nam = DateTime.Now.Year, SoNgayPhepToiDa = 12 };
                _context.NghiPhepNams.Add(leaveQuota);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["Success"] = "Thêm nhân sự thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                string error = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                ModelState.AddModelError("", "Lỗi Database: " + error);
                await LoadDropdownData();
                return View("~/Views/Manager/HR/Employees/Form.cshtml", model);
            }
        }


        [HttpPost("{id}/delete")]
        public async Task<IActionResult> Delete(int id)
        {
            var nv = await _context.NhanViens.FindAsync(id);
            if (nv == null) return Json(new { success = false, message = "Không tìm thấy nhân viên" });

            try
            {
                _context.NhanViens.Remove(nv);
                await _context.SaveChangesAsync();
                return Json(new { success = true, message = "Đã xóa nhân sự thành công!" });
            }
            catch (DbUpdateException) // Bắt lỗi ràng buộc dữ liệu (FK) khi xóa
            {
                return Json(new { success = false, message = "LỖI: Nhân viên này đã có lịch sử hệ thống (hóa đơn, chấm công). Vui lòng đổi trạng thái thành 'Nghỉ việc' thay vì xóa hẳn!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi hệ thống khi xóa: " + ex.Message });
            }
        }


        private async Task LoadDropdownData()
        {
            // Lấy chức vụ NHƯNG BỎ QUA "Khách hàng"
            var roles = await _context.VaiTros
                .Where(v => !v.TenVaiTro.ToLower().Contains("khách"))
                .ToListAsync();
            ViewBag.VaiTros = new SelectList(roles, "MaVaiTro", "TenVaiTro");

            // Lấy danh sách Người quản lý trực tiếp (Chỉ lấy nhân viên đang làm & có vai trò Quản lý)
            var managers = await _context.NhanViens
    .Where(n => n.TrangThai == TrangThaiNhanVien.DangLam)
    .OrderBy(n => n.MaNV)
    .Take(100) // 🚀 GIỚI HẠN
    .Select(n => new { n.MaNV, HoTen = n.Ho + " " + n.Ten })
    .AsNoTracking()
    .ToListAsync();

            ViewBag.Managers = new SelectList(managers, "MaNV", "HoTen");
        }

        [HttpGet("{id}/edit")]
        public async Task<IActionResult> Edit(int id)
        {
            var nv = await _context.NhanViens.Include(n => n.TaiKhoan).FirstOrDefaultAsync(n => n.MaNV == id);
            if (nv == null) return NotFound();

            var model = new EmployeeFormVM
            {
                MaNV = nv.MaNV,
                Ho = nv.Ho,
                Ten = nv.Ten,
                NgaySinh = nv.NgaySinh ?? DateTime.MinValue,
                GioiTinh = nv.GioiTinh,
                Email = nv.Email,
                SDT = nv.SDT,
                DiaChi = nv.DiaChi,
                CCCD = nv.CCCD,
                NgayVaoLam = nv.NgayVaoLam,
                MaNguoiQuanLy = nv.MaNguoiQuanLy,
                TrangThai = nv.TrangThai,
                MaVaiTro = nv.TaiKhoan?.MaVaiTro ?? 0
            };

            await LoadDropdownData();
            return View("~/Views/Manager/HR/Employees/Form.cshtml", model);
        }

        [HttpPost("{id}/edit")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, EmployeeFormVM model)
        {
            if (id != model.MaNV) return BadRequest();
            if (!ModelState.IsValid)
            {
                await LoadDropdownData();
                return View("~/Views/Manager/HR/Employees/Form.cshtml", model);
            }

            var nv = await _context.NhanViens.Include(n => n.TaiKhoan).FirstOrDefaultAsync(n => n.MaNV == id);
            if (nv == null) return NotFound();

            nv.Ho = model.Ho; nv.Ten = model.Ten; nv.NgaySinh = model.NgaySinh; nv.GioiTinh = model.GioiTinh;
            nv.Email = model.Email; nv.SDT = model.SDT; nv.CCCD = model.CCCD; nv.DiaChi = model.DiaChi;
            nv.NgaySinh = model.NgaySinh ?? DateTime.Now; nv.MaNguoiQuanLy = model.MaNguoiQuanLy; nv.TrangThai = model.TrangThai ?? TrangThaiNhanVien.DangLam;

            if (nv.TaiKhoan != null)
                nv.TaiKhoan.MaVaiTro = model.MaVaiTro ?? nv.TaiKhoan.MaVaiTro;

            _context.Update(nv);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Cập nhật hồ sơ thành công!";
            return RedirectToAction(nameof(Index));
        }

        

        [HttpGet("export-excel")]
        public async Task<IActionResult> ExportExcel()
        {
            var data = await _context.NhanViens.Include(n => n.TaiKhoan).ThenInclude(t => t.VaiTro).ToListAsync();

            using var workbook = new XLWorkbook();
            var ws = workbook.Worksheets.Add("DanhSachNhanSu");

            // Style Header
            var headerRow = ws.Row(1);
            headerRow.Style.Font.Bold = true;
            headerRow.Style.Font.FontColor = XLColor.White;
            headerRow.Style.Fill.BackgroundColor = XLColor.FromHtml("#2563EB");
            headerRow.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            ws.Cell(1, 1).Value = "ID";
            ws.Cell(1, 2).Value = "Họ Tên";
            ws.Cell(1, 3).Value = "Email";
            ws.Cell(1, 4).Value = "SĐT";
            ws.Cell(1, 5).Value = "Chức vụ";
            ws.Cell(1, 6).Value = "Ngày vào làm";
            ws.Cell(1, 7).Value = "Trạng thái";

            for (int i = 0; i < data.Count; i++)
            {
                int r = i + 2;
                ws.Cell(r, 1).Value = data[i].MaNV;
                ws.Cell(r, 2).Value = data[i].Ho + " " + data[i].Ten;
                ws.Cell(r, 3).Value = data[i].Email;
                ws.Cell(r, 4).Value = data[i].SDT;
                ws.Cell(r, 5).Value = data[i].TaiKhoan?.VaiTro?.TenVaiTro ?? "Chưa gắn";
                ws.Cell(r, 6).Value = data[i].NgayVaoLam.ToString("dd/MM/yyyy");

                string status = data[i].TrangThai == TrangThaiNhanVien.DangLam ? "Đang làm" :
                                data[i].TrangThai == TrangThaiNhanVien.TamNghi ? "Tạm nghỉ" : "Nghỉ việc";
                ws.Cell(r, 7).Value = status;
            }

            ws.Columns().AdjustToContents(); // Auto resize cột

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            stream.Position = 0;

            return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"NhanSu_{DateTime.Now:yyyyMMdd}.xlsx");
        }
    }
}