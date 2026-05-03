using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.Models;
using BCrypt.Net;
using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;
using System.Linq;

namespace AirlineTicketManagementSystem.Controllers
{
    public class AccountController : Controller
    {
        private readonly AppDbContext _context;

        public AccountController(AppDbContext context)
        {
            _context = context;
        }

        // =========================
        // VIEW LOGIN
        // =========================
        public IActionResult DangNhap()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> DangNhap(string tenDangNhap, string matKhau)
        {
            if (string.IsNullOrWhiteSpace(tenDangNhap))
                return Json(new { success = false, message = "Vui lòng nhập tên đăng nhập" });

            if (string.IsNullOrWhiteSpace(matKhau))
                return Json(new { success = false, message = "Vui lòng nhập mật khẩu" });

            // 1. Xác thực tài khoản
            var user = await _context.TaiKhoans
    .AsNoTracking()
    .Where(x => x.Username == tenDangNhap)
    .Select(x => new
    {
        x.MaTK,
        x.Username,
        x.TrangThai,
        VaiTro = x.VaiTro.TenVaiTro,
        PasswordHash = x.Password
    })
    .FirstOrDefaultAsync();

            if (user == null)
                return Json(new { success = false, message = "Tên đăng nhập không tồn tại" });

            if (!user.TrangThai)
                return Json(new { success = false, message = "Tài khoản đã bị vô hiệu hóa" });

            if (!BCrypt.Net.BCrypt.Verify(matKhau, user.PasswordHash))
                return Json(new { success = false, message = "Mật khẩu không đúng" });

            // ✅ Login OK - Lưu thông tin cơ bản vào Session
            HttpContext.Session.SetInt32("MaTK", user.MaTK);
            HttpContext.Session.SetString("Username", user.Username);
            HttpContext.Session.SetString("VaiTro", user.VaiTro ?? "");

            // 2. Map sang NhanVien (Flow mới được thêm vào)
            // Lấy thông tin nhân viên có liên kết với tài khoản này
            var nhanVien = await _context.NhanViens
        .AsNoTracking()
        .FirstOrDefaultAsync(nv => nv.MaTaiKhoan == user.MaTK);

            // Nếu người dùng đăng nhập là Nhân Viên, lưu MaNV vào session
            if (nhanVien != null)
            {
                // Lưu Mã nhân viên
                HttpContext.Session.SetInt32("MaNhanVien", nhanVien.MaNV);

                // Nối cột Ho và Ten từ Database để tạo thành họ tên đầy đủ
                string hoTenDayDu = $"{nhanVien.Ho} {nhanVien.Ten}".Trim();

                // Lưu Tên Nhân Viên để hiển thị lên Header 
                if (!string.IsNullOrEmpty(hoTenDayDu))
                {
                    HttpContext.Session.SetString("TenNhanVien", hoTenDayDu);
                }
            }

            return Json(new
            {
                success = true,
                role = user.VaiTro,
                message = "Đăng nhập thành công"
            });
        }

        // =========================
        // REGISTER
        // =========================
        [HttpPost]
        public IActionResult DangKy(TaiKhoan model)
        {
            if (string.IsNullOrWhiteSpace(model.Username))
                return Json(new { success = false, message = "Vui lòng nhập tên đăng nhập" });

            if (string.IsNullOrWhiteSpace(model.Email))
                return Json(new { success = false, message = "Vui lòng nhập email" });

            if (string.IsNullOrWhiteSpace(model.Password))
                return Json(new { success = false, message = "Vui lòng nhập mật khẩu" });

            if (model.Password.Length < 3)
                return Json(new { success = false, message = "Mật khẩu tối thiểu 3 ký tự" });

            if (_context.TaiKhoans.Any(x => x.Username == model.Username))
                return Json(new { success = false, message = "Tên đăng nhập đã tồn tại" });

            if (_context.TaiKhoans.Any(x => x.Email == model.Email))
                return Json(new { success = false, message = "Email đã được sử dụng" });

            model.Password = BCrypt.Net.BCrypt.HashPassword(model.Password);
            model.TrangThai = true;
            model.MaVaiTro = 3; // Mặc định là Khách hàng (hoặc role bạn setup)

            try
            {
                _context.TaiKhoans.Add(model);
                _context.SaveChanges();

                return Json(new { success = true });
            }
            catch
            {
                return Json(new { success = false, message = "Lỗi database" });
            }
        }

        // =========================
        // LOGOUT
        // =========================
        public IActionResult DangXuat()
        {
            // Xóa sạch toàn bộ Session (bao gồm cả MaNhanVien vừa thiết lập)
            HttpContext.Session.Clear();
            return RedirectToAction("DangNhap");
        }

        // =========================
        // PROFILE
        // =========================
        public IActionResult ThongTinTaiKhoan()
        {
            var maTK = HttpContext.Session.GetInt32("MaTK");

            if (maTK == null)
            {
                TempData["LoginError"] = "Phiên đăng nhập đã hết hạn";
                return RedirectToAction("DangNhap");
            }

            var user = _context.TaiKhoans
                .Include(x => x.VaiTro)
                .FirstOrDefault(x => x.MaTK == maTK);

            return View(user);
        }

        // =========================
        // CHANGE PASSWORD
        // =========================
        [HttpPost]
        public IActionResult DoiMatKhau(string matKhauCu, string matKhauMoi)
        {
            var maTK = HttpContext.Session.GetInt32("MaTK");

            if (maTK == null)
            {
                TempData["LoginError"] = "Bạn chưa đăng nhập";
                return RedirectToAction("DangNhap");
            }

            var user = _context.TaiKhoans
                .FirstOrDefault(x => x.MaTK == maTK);

            if (!BCrypt.Net.BCrypt.Verify(matKhauCu, user.Password))
            {
                TempData["Error"] = "Mật khẩu cũ không đúng";
                return RedirectToAction("ThongTinTaiKhoan");
            }

            if (matKhauMoi.Length < 6)
            {
                TempData["Error"] = "Mật khẩu mới phải tối thiểu 6 ký tự";
                return RedirectToAction("ThongTinTaiKhoan");
            }

            user.Password = BCrypt.Net.BCrypt.HashPassword(matKhauMoi);

            _context.SaveChanges();

            TempData["Success"] = "Đổi mật khẩu thành công";

            return RedirectToAction("ThongTinTaiKhoan");
        }
    }
}