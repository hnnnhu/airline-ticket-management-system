using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AirlineTicketManagementSystem.Controllers.Admin
{
    [Area("Admin")]
    public class HeThongController : Controller
    {
        private readonly AppDbContext _context;

        public HeThongController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string module)
        {
            var model = new AdminSystemViewModel();

            // 1. LẤY CHỈ SỐ TRẠNG THÁI (Lấy trực tiếp số lượng từ DB)
            model.TongSoTaiKhoan = await _context.TaiKhoans
    .AsNoTracking()
    .CountAsync(x => x.TrangThai == true);
            model.TaiKhoanDangHoatDong = await _context.TaiKhoans.CountAsync(x => x.TrangThai == true);
            model.NhanVienMoiTrongThang = await _context.NhanViens
                .CountAsync(nv => nv.NgayVaoLam.Month == DateTime.Now.Month);
            model.DoanhThuHeThong = await _context.HoaDons.SumAsync(h => h.ThanhTien);

            // 2. TỔNG HỢP HOẠT ĐỘNG GẦN ĐÂY (Recent Activity)
            // Lấy dữ liệu thô từ các bảng chính trước khi Map sang ViewModel
            var topHoaDons = await _context.HoaDons.Include(h => h.NhanVien)
                .OrderByDescending(h => h.NgayLapHoaDon).Take(10).ToListAsync();

            var topPhieuNhaps = await _context.PhieuNhapVes.Include(p => p.NhanVien)
                .OrderByDescending(p => p.NgayNhap).Take(10).ToListAsync();

            // Mapping dữ liệu sau khi đã lấy từ DB về bộ nhớ (Tránh lỗi dịch SQL)
            model.DanhSachHoatDong = topHoaDons.Select(h => new SystemActivityItem
            {
                ThoiGian = h.NgayLapHoaDon,
                NguoiThucHien = h.NhanVien?.Ten ?? "Hệ thống",
                Module = "Tài Chính",
                HanhDong = "Lập hóa đơn",
                NoiDung = $"Hóa đơn #{h.MaHoaDon} - Thành tiền: {h.ThanhTien:N0}đ",
                MucDo = "success"
            }).Concat(topPhieuNhaps.Select(p => new SystemActivityItem
            {
                ThoiGian = p.NgayNhap,
                NguoiThucHien = p.NhanVien?.Ten ?? "Hệ thống",
                Module = "Kho Vé",
                HanhDong = "Nhập vé",
                NoiDung = $"Phiếu nhập #{p.MaPhieuNhap} - Tổng vốn: {p.TongTien:N0}đ",
                MucDo = "warning"
            })).OrderByDescending(a => a.ThoiGian).Take(15).ToList();

            // 3. NHẬT KÝ TRUY CẬP (Audit Logs)
            // Lấy thông tin tài khoản và nhân viên trực tiếp từ DB
            var accountLogs = await _context.TaiKhoans
                .Include(t => t.NhanVien)
                .OrderByDescending(t => t.MaTK)
                .Take(10)
                .ToListAsync();

            model.NhatKyTruyCap = accountLogs.Select(t => new AccessLogItem
            {
                Username = t.Username,
                TenNhanVien = t.NhanVien != null ? $"{t.NhanVien.Ho} {t.NhanVien.Ten}" : "Quản trị viên",
                ThoiGianVao = DateTime.Now, // Thực tế nên có cột LastLogin trong bảng TaiKhoan
                IPAddress = "127.0.0.1", // IP giả lập
                TrangThai = t.TrangThai ? "Thành công" : "Bị chặn"
            }).ToList();

            // 4. KHỞI TẠO BỘ LỌC
            model.DanhSachModules = new List<string> { "Tài Chính", "Kho Vé", "Nhân Sự", "Hệ Thống" };
            model.FilterModule = module;

            return View("~/Views/Admin/HeThong/Index.cshtml", model);
        }
    }
}