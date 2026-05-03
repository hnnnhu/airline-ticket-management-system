using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.Enums;
using AirlineTicketManagementSystem.Models;
using AirlineTicketManagementSystem.ViewModels.HR;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace AirlineTicketManagementSystem.Controllers.Manager.HR
{
    [Area("Manager")]
    [Route("hr/position")]
    public class PositionController : Controller
    {
        private readonly AppDbContext _context;

        public PositionController(AppDbContext context)
        {
            _context = context;
        }

        // =====================================================
        // HELPER: Hàm tự động phân loại Role chuẩn SaaS
        // =====================================================
        private int GetRoleType(string roleName)
        {
            if (string.IsNullOrWhiteSpace(roleName)) return 4; // Mặc định Nhân viên
            string lowerName = roleName.ToLower();

            if (lowerName.Contains("admin") || lowerName.Contains("quản trị")) return 1;
            if (lowerName.Contains("quản lý") || lowerName.Contains("trưởng") || lowerName.Contains("manager")) return 2;

            return 4; // 4 = Nhân viên
        }

        // =====================================================
        // 1. INDEX: DANH SÁCH CHỨC VỤ
        // =====================================================
        [HttpGet("")]
        public async Task<IActionResult> Index(PositionFilterVM filter, int page = 1, int pageSize = 10)
        {
            var query = _context.VaiTros.AsNoTracking().AsQueryable();

            // 1. LỌC CƠ BẢN DƯỚI SQL (Tuyệt đối bỏ .ToLower() vì SQL Server đã tự động Case-Insensitive)
            query = query.Where(x => !x.TenVaiTro.Contains("khách hàng")
                                  && !x.TenVaiTro.Contains("customer"));

            if (!string.IsNullOrWhiteSpace(filter.Keyword))
            {
                var keyword = filter.Keyword.Trim();
                query = query.Where(x => x.TenVaiTro.Contains(keyword));
            }

            if (filter.TrangThai.HasValue)
            {
                query = query.Where(x => x.TrangThai == filter.TrangThai.Value);
            }

            // 2. DỊCH LOGIC HÀM "GetRoleType" XUỐNG DƯỚI DATABASE
            if (filter.LoaiVaiTro.HasValue)
            {
                if (filter.LoaiVaiTro == 1) // Quản trị viên
                {
                    query = query.Where(x => x.TenVaiTro.Contains("admin") || x.TenVaiTro.Contains("quản trị"));
                }
                else if (filter.LoaiVaiTro == 2) // Quản lý
                {
                    query = query.Where(x => x.TenVaiTro.Contains("quản lý") || x.TenVaiTro.Contains("trưởng") || x.TenVaiTro.Contains("manager"));
                }
                else if (filter.LoaiVaiTro == 4) // Nhân viên (Không chứa các từ của Admin và Quản lý)
                {
                    query = query.Where(x => !x.TenVaiTro.Contains("admin") && !x.TenVaiTro.Contains("quản trị")
                                          && !x.TenVaiTro.Contains("quản lý") && !x.TenVaiTro.Contains("trưởng") && !x.TenVaiTro.Contains("manager"));
                }
            }

            // 3. ĐẾM TỔNG SỐ LƯỢNG (SQL đếm rất nhanh vì đã bỏ .ToLower)
            var totalItems = await _context.VaiTros
    .AsNoTracking()
    .Where(x => x.TrangThai == filter.TrangThai) // filter đơn giản thôi
    .CountAsync();

            // 4. PHÂN TRANG VÀ LẤY DỮ LIỆU TỪ SQL (Chỉ lấy đúng 10 dòng)
            var dbItems = await query
                .OrderByDescending(x => x.MaVaiTro)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new
                {
                    x.MaVaiTro,
                    x.TenVaiTro,
                    x.TrangThai,
                    x.MoTa
                })
                .ToListAsync();

            // 5. MAP SANG VIEW MODEL (Trên RAM, an toàn tuyệt đối)
            var items = dbItems.Select(x => new PositionItemVM
            {
                Id = x.MaVaiTro,
                TenVaiTro = x.TenVaiTro,
                LoaiVaiTro = GetRoleType(x.TenVaiTro), // Vẫn gọi lại hàm của bạn để gán Label UI
                TrangThai = x.TrangThai,
                MoTa = x.MoTa
            }).ToList();

            // 6. GHÉP CODE ĐẾM NHÂN SỰ DÙNG DICTIONARY (Của bạn)
            if (items.Any())
            {
                var positionIds = items.Select(x => x.Id).ToList();

                var countsDict = await _context.TaiKhoans
                    .AsNoTracking()
                    .Where(x => positionIds.Contains(x.MaVaiTro))
                    .GroupBy(x => x.MaVaiTro)
                    .Select(g => new { RoleId = g.Key, Count = g.Count() })
                    .ToDictionaryAsync(x => x.RoleId, x => x.Count);

                foreach (var item in items)
                {
                    item.SoNhanVien = countsDict.TryGetValue(item.Id, out var count) ? count : 0;
                }
            }

            // 7. TRẢ KẾT QUẢ CHO VIEW
            var vm = new PositionPageVM
            {
                Items = items,
                Filter = filter,

                // Tận dụng luôn biến totalItems đã đếm ở trên, không gọi query.Count() nữa
                TotalItems = totalItems,

                // Nếu TrangThai trong DB là kiểu int thì dùng (int)TrangThaiVaiTro.HoatDong
                // Nếu TrangThai đã map sang Enum thì bỏ (int) đi cho code sạch
                ActiveCount = query.Count(x => x.TrangThai == TrangThaiVaiTro.HoatDong),

                Pagination = new PaginationVM
                {
                    Page = page,
                    PageSize = pageSize,
                    TotalItems = totalItems
                }
            };

            return View("~/Views/Manager/HR/Position/Index.cshtml", vm);
        }
        // =====================================================
        // 2. DETAIL: XEM CHI TIẾT & DANH SÁCH NHÂN SỰ
        // =====================================================
        [HttpGet("detail/{id}")]
        public async Task<IActionResult> Detail(int id)
        {
            var role = await _context.VaiTros.AsNoTracking().FirstOrDefaultAsync(x => x.MaVaiTro == id);
            if (role == null) return NotFound("Không tìm thấy chức vụ trên hệ thống.");

            // 1. Load danh sách nhân sự (Giữ nguyên logic của bạn)
            var employees = await (
                from tk in _context.TaiKhoans
                join nv in _context.NhanViens on tk.MaTK equals nv.MaTaiKhoan into tk_nv
                from nv in tk_nv.DefaultIfEmpty()
                where tk.MaVaiTro == id
                select new EmployeeInRoleVM
                {
                    Id = nv != null ? nv.MaNV : tk.MaTK,
                    HoTen = nv != null ? ((nv.Ho ?? "") + " " + (nv.Ten ?? "")).Trim() : "Chưa cập nhật hồ sơ",
                    Email = tk.Email ?? tk.Username,
                    TrangThai = nv != null ? nv.TrangThai : TrangThaiNhanVien.DangLam
                }
            ).ToListAsync();

            // 2. Load NHẬT KÝ HỆ THỐNG (Dữ liệu thật)
            // Tìm các log liên quan đến bảng VaiTro và có chứa ID của vai trò này trong chuỗi JSON
            var logs = await _context.NhatKyHeThongs
                .AsNoTracking()
                .Where(x => x.TenBang == "VaiTro" && (x.GiaTriMoi.Contains($"\"MaVaiTro\":{id}") || x.GiaTriCu.Contains($"\"MaVaiTro\":{id}")))
                .OrderByDescending(x => x.ThoiGian)
                .Take(20) // Giới hạn 20 log gần nhất để Drawer không bị quá nặng
                .Select(x => new PositionHistoryVM
                {
                    ThoiGian = x.ThoiGian,
                    NguoiThucHien = x.NguoiThucHien ?? "Hệ thống",
                    HanhDong = x.HanhDong,
                    NoiDung = x.HanhDong == "CREATE" ? "Đã khởi tạo chức vụ mới" :
                              x.HanhDong == "UPDATE" ? "Đã cập nhật thông tin chức vụ" :
                              x.HanhDong == "SOFT_DELETE" ? "Đã ngưng sử dụng chức vụ" : "Đã thay đổi dữ liệu"
                }).ToListAsync();

            var vm = new PositionDetailVM
            {
                Id = role.MaVaiTro,
                TenVaiTro = role.TenVaiTro,
                TrangThai = role.TrangThai,
                MoTa = role.MoTa,
                Employees = employees,
                TongNhanVien = employees.Count,
                DangHoatDong = employees.Count(x => x.TrangThai == TrangThaiNhanVien.DangLam),
                NgungHoatDong = employees.Count(x => x.TrangThai != TrangThaiNhanVien.DangLam),
                NhatKy = logs // Truyền log ra View
            };

            return PartialView("~/Views/Manager/HR/Position/_Detail.cshtml", vm);
        }

        // =====================================================
        // 3. CREATE: TẠO CHỨC VỤ MỚI
        // =====================================================
        [HttpPost("create")]
        public async Task<IActionResult> Create([FromBody] PositionFormVM model)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { success = false, message = "Vui lòng nhập đầy đủ thông tin bắt buộc." });

            try
            {
                bool isExist = await _context.VaiTros.AnyAsync(x => x.TenVaiTro.ToLower().Trim() == model.TenVaiTro.ToLower().Trim());
                if (isExist) return BadRequest(new { success = false, message = $"Chức vụ '{model.TenVaiTro}' đã tồn tại." });

                var entity = new VaiTro
                {
                    TenVaiTro = model.TenVaiTro.Trim(),
                    MoTa = model.MoTa?.Trim(),
                    TrangThai = model.TrangThai
                };

                _context.VaiTros.Add(entity);
                await _context.SaveChangesAsync();
                await LogActionAsync("CREATE", "VaiTro", null, JsonSerializer.Serialize(entity));

                return Ok(new { success = true, message = "Đã tạo chức vụ mới thành công!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }

        // =====================================================
        // 4. UPDATE: CHỈNH SỬA CHỨC VỤ
        // =====================================================
        [HttpPost("update")]
        public async Task<IActionResult> Update([FromBody] PositionFormVM model)
        {
            if (!ModelState.IsValid || model.Id == null)
                return BadRequest(new { success = false, message = "Dữ liệu cập nhật không hợp lệ." });

            try
            {
                var entity = await _context.VaiTros.FindAsync(model.Id);
                if (entity == null)
                    return NotFound(new { success = false, message = "Không tìm thấy chức vụ này." });

                bool isExist = await _context.VaiTros.AnyAsync(x => x.MaVaiTro != model.Id && x.TenVaiTro.ToLower() == model.TenVaiTro.ToLower().Trim());
                if (isExist)
                    return BadRequest(new { success = false, message = $"Tên chức vụ '{model.TenVaiTro}' đã được sử dụng." });

                var oldValues = JsonSerializer.Serialize(entity);

                entity.TenVaiTro = model.TenVaiTro.Trim();
                entity.MoTa = model.MoTa?.Trim();
                entity.TrangThai = model.TrangThai;

                await _context.SaveChangesAsync();
                await LogActionAsync("UPDATE", "VaiTro", oldValues, JsonSerializer.Serialize(entity));

                return Ok(new { success = true, message = "Cập nhật chức vụ thành công!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Lỗi xử lý: " + ex.Message });
            }
        }

        // =====================================================
        // 5. DELETE: XÓA (NGƯNG HOẠT ĐỘNG) CHỨC VỤ
        // =====================================================
        [HttpPost("delete/{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var entity = await _context.VaiTros.FindAsync(id);
            if (entity == null) return NotFound(new { success = false, message = "Chức vụ không tồn tại." });

            bool isUsed = await _context.TaiKhoans.AnyAsync(x => x.MaVaiTro == id);
            if (isUsed)
            {
                return BadRequest(new { success = false, message = $"Không thể xóa! Có nhân sự đang đảm nhiệm chức vụ '{entity.TenVaiTro}'." });
            }

            var oldValues = JsonSerializer.Serialize(entity);
            entity.TrangThai = TrangThaiVaiTro.NgungHoatDong;
            await _context.SaveChangesAsync();
            await LogActionAsync("SOFT_DELETE", "VaiTro", oldValues, JsonSerializer.Serialize(entity));

            return Ok(new { success = true, message = "Đã vô hiệu hóa chức vụ thành công!" });
        }

        // =====================================================
        // 6. ASSIGN & 7. EXPORT & LOG
        // =====================================================
        public class AssignRequestDTO { public int PositionId { get; set; } public string AccountIdentifiers { get; set; } = string.Empty; }

        [HttpPost("assign")]
        public async Task<IActionResult> AssignEmployee([FromBody] AssignRequestDTO data)
        {
            if (data == null || data.PositionId <= 0 || string.IsNullOrWhiteSpace(data.AccountIdentifiers))
                return BadRequest(new { success = false, message = "Vui lòng nhập Email hoặc Username để gán." });

            try
            {
                var identifiers = data.AccountIdentifiers.Split(new[] { ',', ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)
                                                         .Select(x => x.Trim().ToLower()).ToList();

                if (!identifiers.Any()) return BadRequest(new { success = false, message = "Dữ liệu không hợp lệ." });

                var targetAccounts = await _context.TaiKhoans
                    .Where(t => identifiers.Contains(t.Username.ToLower()) || (t.Email != null && identifiers.Contains(t.Email.ToLower())))
                    .ToListAsync();

                if (!targetAccounts.Any()) return BadRequest(new { success = false, message = "Không tìm thấy nhân sự trùng khớp." });

                int updatedCount = 0;
                foreach (var acc in targetAccounts)
                {
                    if (acc.MaVaiTro != data.PositionId)
                    {
                        acc.MaVaiTro = data.PositionId;
                        updatedCount++;
                    }
                }

                if (updatedCount > 0)
                {
                    await _context.SaveChangesAsync();
                    return Ok(new { success = true, message = $"Đã gán thành công {updatedCount} nhân sự." });
                }

                return Ok(new { success = true, message = "Các tài khoản nhập vào đều đã thuộc chức vụ này." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Lỗi xử lý: " + ex.Message });
            }
        }

        [HttpGet("export-employees")]
        public async Task<IActionResult> ExportEmployees(int positionId)
        {
            var role = await _context.VaiTros
    .AsNoTracking()
    .FirstOrDefaultAsync(x => x.MaVaiTro == positionId);
            if (role == null) return NotFound("Chức vụ không tồn tại.");

            var employees = await (
                from tk in _context.TaiKhoans
                join nv in _context.NhanViens on tk.MaTK equals nv.MaTaiKhoan into tk_nv
                from nv in tk_nv.DefaultIfEmpty()
                where tk.MaVaiTro == positionId
                select new
                {
                    HoTen = nv != null ? (nv.Ho + " " + nv.Ten).Trim() : "Chưa có tên",
                    Email = tk.Email ?? tk.Username,
                    Phone = nv != null ? nv.SDT : "N/A",
                    TrangThai = nv != null && nv.TrangThai == TrangThaiNhanVien.DangLam ? "Đang làm" : "Đã nghỉ"
                }
            ).ToListAsync();

            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("NhanSu");

            ws.Cell(1, 1).Value = $"DANH SÁCH NHÂN SỰ - CHỨC VỤ: {role.TenVaiTro.ToUpper()}";
            ws.Range("A1:D1").Merge().Style.Font.SetBold().Font.SetFontSize(14).Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

            ws.Cell(3, 1).Value = "STT";
            ws.Cell(3, 2).Value = "Họ Tên";
            ws.Cell(3, 3).Value = "Email / Tài khoản";
            ws.Cell(3, 4).Value = "Trạng thái";

            var headerRow = ws.Row(3);
            headerRow.Style.Font.Bold = true;
            headerRow.Style.Fill.BackgroundColor = XLColor.LightBlue;

            for (int i = 0; i < employees.Count; i++)
            {
                ws.Cell(i + 4, 1).Value = i + 1;
                ws.Cell(i + 4, 2).Value = employees[i].HoTen;
                ws.Cell(i + 4, 3).Value = employees[i].Email;
                ws.Cell(i + 4, 4).Value = employees[i].TrangThai;
            }

            ws.Columns().AdjustToContents();
            using var stream = new MemoryStream();
            wb.SaveAs(stream);
            return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"DSNhanSu_{role.TenVaiTro}_{DateTime.Now:yyyyMMdd}.xlsx");
        }

        private async Task LogActionAsync(string hanhDong, string tenBang, string? giaTriCu, string? giaTriMoi)
        {
            try
            {
                var log = new NhatKyHeThong
                {
                    ThoiGian = DateTime.Now,
                    HanhDong = hanhDong,
                    TenBang = tenBang,
                    GiaTriCu = giaTriCu,
                    GiaTriMoi = giaTriMoi,
                    NguoiThucHien = "Admin"
                };
                _context.NhatKyHeThongs.Add(log);
                await _context.SaveChangesAsync();
            }
            catch { /* Skip log error */ }
        }
    }
}