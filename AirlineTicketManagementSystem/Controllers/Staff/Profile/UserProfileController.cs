using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.ComponentModel;
using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.ViewModels.Staff;
using AirlineTicketManagementSystem.Enums;

namespace AirlineTicketManagementSystem.Controllers.Staff
{
    [Area("Staff")]
    // [Authorize] 
    [Route("Staff/[controller]")]
    public class UserProfileController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public UserProfileController(AppDbContext context, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }

        #region 1. GET: Hiển thị giao diện Hồ sơ (Index)

        [HttpGet]
        public async Task<IActionResult> Index(int? id)
        {
            try
            {
                int currentMaNV = GetCurrentEmployeeId();
                int targetMaNV = id ?? currentMaNV;

                if (targetMaNV == 0) return NotFound("Không tìm thấy thông tin nhân viên.");

                var nhanVien = await _context.NhanViens
                    .Include(n => n.TaiKhoan)
                        .ThenInclude(t => t.VaiTro)
                    .FirstOrDefaultAsync(n => n.MaNV == targetMaNV);

                if (nhanVien == null) return NotFound("Nhân viên không tồn tại trong hệ thống.");

                string managerName = "Chưa cập nhật";
                if (nhanVien.MaNguoiQuanLy.HasValue)
                {
                    var manager = await _context.NhanViens.FirstOrDefaultAsync(m => m.MaNV == nhanVien.MaNguoiQuanLy);
                    if (manager != null) managerName = $"{manager.Ho} {manager.Ten}";
                }

                var currentMonth = DateTime.Now.Month;
                var currentYear = DateTime.Now.Year;
                var chamCongThangNay = await _context.ChamCongs
                    .Where(c => c.MaNV == targetMaNV && c.NgayLamViec.Month == currentMonth && c.NgayLamViec.Year == currentYear)
                    .OrderByDescending(c => c.NgayLamViec)
                    .ToListAsync();

                var startOfYear = new DateTime(currentYear, 1, 1);
                var endOfYear = startOfYear.AddYears(1);

                var tongNghiPhepDaDuyet = await _context.DonNghiPheps
                    .AsNoTracking()
                    .Where(d => d.MaNV == targetMaNV
                             && d.TrangThai == TrangThaiDonNghiPhep.DaDuyet
                             && d.LoaiNghi == LoaiNghiPhep.NghiPhepNam
                             && d.NgayBatDau >= startOfYear
                             && d.NgayBatDau < endOfYear)
                    .Select(d => (decimal?)d.SoNgayNghi)
                    .SumAsync() ?? 0m;

                var nhatKyLogs = await _context.NhatKyHeThongs
                    .Where(l => l.NguoiThucHien == nhanVien.TaiKhoan.Username)
                    .OrderByDescending(l => l.ThoiGian)
                    .Take(15)
                    .ToListAsync();

                var viewModel = new UserProfileViewModel();

                viewModel.Permissions.IsCurrentUser = (targetMaNV == currentMaNV);
                viewModel.Permissions.CanEditPersonalInfo = viewModel.Permissions.IsCurrentUser;
                viewModel.Permissions.CanViewSalary = viewModel.Permissions.IsCurrentUser;

                viewModel.Header = new ProfileHeaderViewModel
                {
                    FullName = $"{nhanVien.Ho} {nhanVien.Ten}",
                    JobTitle = nhanVien.TaiKhoan?.VaiTro?.TenVaiTro ?? "Nhân viên",
                    // Đã xóa Department
                    StatusCode = (int)nhanVien.TrangThai,
                    AvatarUrl = string.IsNullOrEmpty(nhanVien.Avatar) ? "/images/default-avatar.png" : nhanVien.Avatar,
                    DirectManagerName = managerName
                };

                viewModel.LeftPanel = new LeftPanelViewModel
                {
                    EmployeeCode = $"NV{nhanVien.MaNV:D3}",
                    Email = nhanVien.Email,
                    Phone = nhanVien.SDT,
                    DateOfBirth = nhanVien.NgaySinh,
                    Gender = nhanVien.GioiTinh,
                    JoinDate = nhanVien.NgayVaoLam,
                    DirectManagerName = managerName,
                    WorkingDaysThisMonth = chamCongThangNay.Count(c => c.TrangThai == TrangThaiChamCong.TrucTuyen || c.TrangThai == TrangThaiChamCong.TreoVeSom),
                    RemainingLeaveDays = 12m - tongNghiPhepDaDuyet
                };

                var todayLog = chamCongThangNay.FirstOrDefault(c => c.NgayLamViec.Date == DateTime.Today);
                viewModel.OverviewTab.TodayCheckIn = todayLog?.GioVao;
                viewModel.OverviewTab.TodayCheckOut = todayLog?.GioRa;
                viewModel.OverviewTab.TodayAttendanceStatus = todayLog != null ? GetEnumDescription(todayLog.TrangThai) : "Chưa chấm công";

                viewModel.PersonalInfoTab = new PersonalInfoFormViewModel
                {
                    MaNV = nhanVien.MaNV,
                    Ho = nhanVien.Ho,
                    Ten = nhanVien.Ten,
                    NgaySinh = nhanVien.NgaySinh,
                    GioiTinh = nhanVien.GioiTinh,
                    CCCD = nhanVien.CCCD,
                    DiaChi = nhanVien.DiaChi,
                    Email = nhanVien.Email,
                    SDT = nhanVien.SDT
                };

                viewModel.ChangePasswordTab = new ChangePasswordViewModel { MaNV = nhanVien.MaNV };

                viewModel.WorkInfoTab = new WorkInfoTabViewModel
                {
                    EmployeeCode = $"NV{nhanVien.MaNV:D3}",
                    RoleName = nhanVien.TaiKhoan?.VaiTro?.TenVaiTro,
                    // Đã xóa DepartmentName
                    JoinDate = nhanVien.NgayVaoLam,
                    ContractType = "Toàn thời gian",
                    BaseSalary = viewModel.Permissions.CanViewSalary ? 15000000 : null,
                    WorkStatus = viewModel.Header.StatusName,
                    DirectManagerName = managerName
                };

                viewModel.AttendanceTab.SelectedMonth = currentMonth;
                viewModel.AttendanceTab.SelectedYear = currentYear;
                viewModel.AttendanceTab.TotalPresentDays = chamCongThangNay.Count(c => c.TrangThai == TrangThaiChamCong.TrucTuyen);
                viewModel.AttendanceTab.TotalLateDays = chamCongThangNay.Count(c => c.TrangThai == TrangThaiChamCong.TreoVeSom);

                viewModel.AttendanceTab.Records = chamCongThangNay.Select(c => new AttendanceRecordViewModel
                {
                    Date = c.NgayLamViec,
                    CheckIn = c.GioVao,
                    CheckOut = c.GioRa,
                    Status = (c.TrangThai == TrangThaiChamCong.TreoVeSom) ? "Late" :
                             (c.TrangThai == TrangThaiChamCong.NghiPhepCoLuong || c.TrangThai == TrangThaiChamCong.NghiPhepKhongLuong) ? "Leave" : "Present",
                    Note = c.GhiChu
                }).ToList();

                viewModel.ActivityLogTab.Logs = nhatKyLogs.Select(l => new ActivityItemViewModel
                {
                    Timestamp = l.ThoiGian,
                    ActionType = l.HanhDong,
                    ModuleName = l.TenBang,
                    Description = string.IsNullOrEmpty(l.GiaTriMoi) ? l.HanhDong : $"Cập nhật: {l.GiaTriMoi}"
                }).ToList();

                return View("~/Views/Staff/Profile/UserProfile.cshtml", viewModel);
            }
            catch (UnauthorizedAccessException)
            {
                return RedirectToAction("DangNhap", "Account", new { area = "" });
            }
        }

        #endregion

        #region 2. POST: Cập nhật thông tin cá nhân

        [HttpPost("UpdatePersonalInfo")]
        [ValidateAntiForgeryToken]
        // SỬA LỖI BINDING: Thêm [Bind(Prefix="PersonalInfoTab")]
        public async Task<IActionResult> UpdatePersonalInfo([Bind(Prefix = "PersonalInfoTab")] PersonalInfoFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Dữ liệu không hợp lệ. Vui lòng kiểm tra lại.";
                return RedirectToAction(nameof(Index), new { id = model.MaNV });
            }

            try
            {
                int currentMaNV = GetCurrentEmployeeId();
                if (currentMaNV != model.MaNV)
                {
                    TempData["ErrorMessage"] = "Bạn không có quyền chỉnh sửa hồ sơ của người khác.";
                    return RedirectToAction(nameof(Index), new { id = model.MaNV });
                }

                var nhanVien = await _context.NhanViens.FirstOrDefaultAsync(n => n.MaNV == model.MaNV);
                if (nhanVien == null) return NotFound();

                nhanVien.Ho = model.Ho;
                nhanVien.Ten = model.Ten;
                nhanVien.NgaySinh = model.NgaySinh;
                nhanVien.GioiTinh = model.GioiTinh;
                nhanVien.CCCD = model.CCCD;
                nhanVien.DiaChi = model.DiaChi;
                nhanVien.Email = model.Email;
                nhanVien.SDT = model.SDT;

                _context.Update(nhanVien);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Cập nhật thông tin cá nhân thành công!";
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "Đã xảy ra lỗi hệ thống khi lưu dữ liệu.";
            }

            return RedirectToAction(nameof(Index), new { id = model.MaNV });
        }

        #endregion

        #region 3. POST: Upload Avatar

        [HttpPost("UploadAvatar")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadAvatar(IFormFile avatarFile, int maNV)
        {
            try
            {
                int currentMaNV = GetCurrentEmployeeId();
                if (currentMaNV != maNV) return Unauthorized();

                if (avatarFile != null && avatarFile.Length > 0)
                {
                    var ext = Path.GetExtension(avatarFile.FileName).ToLower();
                    if (ext != ".jpg" && ext != ".jpeg" && ext != ".png")
                    {
                        TempData["ErrorMessage"] = "Chỉ hỗ trợ tải lên file ảnh (.jpg, .jpeg, .png).";
                        return RedirectToAction(nameof(Index), new { id = maNV });
                    }

                    string uploadFolder = Path.Combine(_webHostEnvironment.WebRootPath, "images/avatars");
                    if (!Directory.Exists(uploadFolder)) Directory.CreateDirectory(uploadFolder);

                    string uniqueFileName = $"avatar_nv_{maNV}_{DateTime.Now.Ticks}{ext}";
                    string filePath = Path.Combine(uploadFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await avatarFile.CopyToAsync(fileStream);
                    }

                    var nhanVien = await _context.NhanViens.FindAsync(maNV);
                    if (nhanVien != null)
                    {
                        nhanVien.Avatar = $"/images/avatars/{uniqueFileName}";
                        _context.Update(nhanVien);
                        await _context.SaveChangesAsync();
                        TempData["SuccessMessage"] = "Tải ảnh đại diện thành công!";
                    }
                }
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "Lỗi khi tải ảnh lên.";
            }

            return RedirectToAction(nameof(Index), new { id = maNV });
        }

        #endregion

        #region 4. POST: Đổi mật khẩu

        [HttpPost("ChangePassword")]
        [ValidateAntiForgeryToken]
        // SỬA LỖI BINDING: Thêm [Bind(Prefix="ChangePasswordTab")]
        public async Task<IActionResult> ChangePassword([Bind(Prefix = "ChangePasswordTab")] ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Dữ liệu đổi mật khẩu không hợp lệ.";
                return RedirectToAction(nameof(Index), new { id = model.MaNV });
            }

            try
            {
                int currentMaNV = GetCurrentEmployeeId();
                if (currentMaNV != model.MaNV) return Unauthorized();

                var nhanVien = await _context.NhanViens
                    .Include(n => n.TaiKhoan)
                    .FirstOrDefaultAsync(n => n.MaNV == model.MaNV);

                if (nhanVien == null || nhanVien.TaiKhoan == null) return NotFound();
                var taiKhoan = nhanVien.TaiKhoan;

                bool isPasswordCorrect = BCrypt.Net.BCrypt.Verify(model.OldPassword, taiKhoan.Password); // Chỉnh lại theo DB của bạn là MatKhau hay Password nhé

                if (!isPasswordCorrect)
                {
                    TempData["ErrorMessage"] = "Mật khẩu cũ không chính xác.";
                    return RedirectToAction(nameof(Index), new { id = model.MaNV });
                }

                taiKhoan.Password = BCrypt.Net.BCrypt.HashPassword(model.NewPassword);

                _context.Update(taiKhoan);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Đổi mật khẩu thành công!";
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "Lỗi hệ thống khi đổi mật khẩu.";
            }

            return RedirectToAction(nameof(Index), new { id = model.MaNV });
        }

        #endregion

        #region 5. Helper Methods

        private int GetCurrentEmployeeId()
        {
            var sessionUserId = HttpContext.Session.GetInt32("MaNhanVien");
            if (!sessionUserId.HasValue)
            {
                throw new UnauthorizedAccessException("Phiên đăng nhập đã hết hạn.");
            }
            return sessionUserId.Value;
        }

        private string GetEnumDescription(Enum value)
        {
            var fieldInfo = value.GetType().GetField(value.ToString());
            if (fieldInfo == null) return value.ToString();

            var attribute = (DescriptionAttribute)Attribute.GetCustomAttribute(fieldInfo, typeof(DescriptionAttribute));
            return attribute == null ? value.ToString() : attribute.Description;
        }

        #endregion
    }
}