using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.Enums;
using AirlineTicketManagementSystem.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AirlineTicketManagementSystem.Controllers.Admin
{
    [Area("Admin")]
    public class DashboardController : Controller
    {
        private readonly AppDbContext _context;

        public DashboardController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var today = DateTime.Today;
            var firstDayOfMonth = new DateTime(today.Year, today.Month, 1);
            var firstDayNextMonth = firstDayOfMonth.AddMonths(1);
            var firstDayLastMonth = firstDayOfMonth.AddMonths(-1);

            var vm = new AdminDashboardVM();

            // ================= BASE QUERY =================
            var hoaDonQuery = _context.HoaDons
                .AsNoTracking()
                .Where(x => x.TrangThai == "Đã thanh toán");

            // ================= 1. LOAD ALL REVENUE ONCE =================
            var hoaDonData = await hoaDonQuery
    .AsNoTracking() // 🔥 giảm tracking overhead
    .Where(x => x.NgayLapHoaDon >= firstDayLastMonth)
    .Select(x => new
    {
        x.NgayLapHoaDon, // 🔥 tránh gọi .Date nhiều lần
        x.ThanhTien
    })
    .ToListAsync();


            var currentMonth = hoaDonData
    .Where(x => x.NgayLapHoaDon >= firstDayOfMonth && x.NgayLapHoaDon < firstDayNextMonth)
    .ToList();

// Tháng trước
var lastMonth = hoaDonData
    .Where(x => x.NgayLapHoaDon >= firstDayLastMonth && x.NgayLapHoaDon < firstDayOfMonth)
    .ToList();

vm.DoanhThuThang = currentMonth.Sum(x => x.ThanhTien);
vm.DoanhThuThangTruoc = lastMonth.Sum(x => x.ThanhTien);

vm.TyLeTangTruongDoanhThu = vm.DoanhThuThangTruoc == 0
    ? 0
    : (double)((vm.DoanhThuThang - vm.DoanhThuThangTruoc) * 100 / vm.DoanhThuThangTruoc);

            var last7Days = Enumerable.Range(0, 7)
    .Select(i => today.AddDays(-6 + i).Date)
    .ToList();

            var dictRevenue = hoaDonData
                .GroupBy(x => x.NgayLapHoaDon.Date)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.ThanhTien));


            vm.Revenue7Days = last7Days
    .Select(d =>
    {
        if (dictRevenue.TryGetValue(d.Date, out var val))
            return (double)val;

        return 0;
    })
    .ToList();
            var khoData = await _context.KhoVes
    .AsNoTracking()
    .Select(x => new { x.TongVe, x.VeDaBan })
    .ToListAsync();

            vm.TongVe = khoData.Sum(x => x.TongVe);
            vm.TongVeDaBan = khoData.Sum(x => x.VeDaBan);
            vm.TongVeCon = vm.TongVe - vm.TongVeDaBan;

            vm.TyLeLapDay = vm.TongVe == 0 ? 0 : (double)vm.TongVeDaBan / vm.TongVe * 100;
            vm.CanhBaoSapHetVe = vm.TongVeCon < vm.TongVe * 0.1;

            vm.SoLuongVeNhap = await (
    from ct in _context.ChiTietPhieuNhaps
    join pn in _context.PhieuNhapVes on ct.MaPhieuNhap equals pn.MaPhieuNhap
    where pn.NgayNhap >= firstDayOfMonth
    select ct.SoLuong
).SumAsync();

            vm.TongTienNhap = await _context.PhieuNhapVes
                .Where(x => x.NgayNhap >= firstDayOfMonth)
                .SumAsync(x => (decimal?)x.TongTien) ?? 0;

            var staffStats = await _context.NhanViens
    .AsNoTracking()
    .Select(x => 1)
    .GroupBy(x => 1)
    .Select(g => new
    {
        Total = g.Count(),
        Active = g.Count(x => _context.NhanViens.Any(n => n.TrangThai == TrangThaiNhanVien.DangLam))
    })
    .FirstOrDefaultAsync();

            vm.TongNhanVien = staffStats?.Total ?? 0;
            vm.NhanVienDangHoatDong = staffStats?.Active ?? 0;

            var tkStats = await _context.TaiKhoans
    .AsNoTracking()
    .GroupBy(x => 1)
    .Select(g => new
    {
        Tong = g.Count(),
        BiKhoa = g.Count(x => x.TrangThai == false)
    })
    .FirstOrDefaultAsync();

            vm.TongTaiKhoan = tkStats?.Tong ?? 0;
            vm.TaiKhoanBiKhoa = tkStats?.BiKhoa ?? 0;

            vm.TongTaiKhoan = tkStats?.Tong ?? 0;
            vm.TaiKhoanBiKhoa = tkStats?.BiKhoa ?? 0;
            var last7DaysUser = Enumerable.Range(0, 7)
    .Select(i => today.AddDays(-6 + i).Date)
    .ToList();

            var startDate = DateTime.Today.AddDays(-6);

            var userData = await _context.TaiKhoans
                .AsNoTracking()
                .Where(x => x.NgayTao >= startDate)
                .GroupBy(x => new { x.NgayTao.Year, x.NgayTao.Month, x.NgayTao.Day })
                .Select(g => new
                {
                    Date = new DateTime(g.Key.Year, g.Key.Month, g.Key.Day),
                    Count = g.Count()
                })
                .ToDictionaryAsync(x => x.Date, x => x.Count);

            vm.TaiKhoanMoi7Ngay = last7DaysUser
                .Select(d => userData.ContainsKey(d) ? userData[d] : 0)
                .ToList();

            vm.TaiKhoanMoi = vm.TaiKhoanMoi7Ngay.Last();

            // =========================================
            // 2. XỬ LÝ DỮ LIỆU BIỂU ĐỒ (TỐI ƯU HÓA)
            // =========================================
            /// =========================================
            // 2. XỬ LÝ DỮ LIỆU BIỂU ĐỒ (CHUẨN HOÁ - 1 NGUỒN)
            // =========================================

            // Tạo danh sách ngày trong tháng
            var daysInMonth = Enumerable.Range(1, DateTime.DaysInMonth(today.Year, today.Month))
    .Select(d => new DateTime(today.Year, today.Month, d))
    .ToList();

            vm.NgayTrongThang = daysInMonth.Select(d => d.ToString("dd/MM")).ToList();

            var dictMonthRevenue = currentMonth
                .GroupBy(x => x.NgayLapHoaDon.Date)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.ThanhTien));

            vm.DoanhThuTheoNgay = daysInMonth
                .Select(d => dictMonthRevenue.ContainsKey(d) ? dictMonthRevenue[d] : 0)
                .ToList();

            // 🔥 LUỒNG 1: Lấy TỔNG DOANH THU trực tiếp từ bảng HoaDon
            var dictDoanhThuTong = await _context.HoaDons
    .Where(h => h.TrangThai == "Đã thanh toán"
             && h.NgayLapHoaDon >= firstDayOfMonth)
    .GroupBy(h => EF.Functions.DateDiffDay(firstDayOfMonth, h.NgayLapHoaDon))
    .Select(g => new
    {
        DayOffset = g.Key,
        Total = g.Sum(x => (decimal?)x.ThanhTien) ?? 0
    })
    .ToDictionaryAsync(
        x => firstDayOfMonth.AddDays(x.DayOffset),
        x => x.Total
    );

            var rawDataHangVe = await _context.ChiTietHoaDons
    .AsNoTracking()
    .Where(ct =>
        ct.HoaDon.TrangThai == "Đã thanh toán" &&
        ct.HoaDon.NgayLapHoaDon >= firstDayOfMonth &&
        ct.HoaDon.NgayLapHoaDon < firstDayNextMonth
    )
    .GroupBy(ct => new
    {
        Ngay = ct.HoaDon.NgayLapHoaDon.Date,
        MaHang = ct.VeKhachHang.Ve.KhoVe.MaHangDichVu
    })
    .Select(g => new
    {
        g.Key.Ngay,
        g.Key.MaHang,
        Tong = g.Sum(x => (decimal?)x.GiaSauKhuyenMai) ?? 0
    })
    .ToListAsync();
            // CHUYỂN SANG DICTIONARY LỒNG NHAU (O(1))
            var lookupHangVe = rawDataHangVe
    .GroupBy(x => x.Ngay)
    .ToDictionary(
        g => g.Key,
        g => g.ToDictionary(x => x.MaHang, x => x.Tong)
    );

// 🔥 KHỞI TẠO LIST KẾT QUẢ
vm.DoanhThuTheoNgay = new List<decimal>();
vm.DoanhThuPhoThong = new List<decimal>();
vm.DoanhThuPhoThongCaoCap = new List<decimal>();
vm.DoanhThuThuongGia = new List<decimal>();
vm.DoanhThuHangNhat = new List<decimal>();


            // 🔥 4. MAP DATA (KHÔNG Where lặp)
            foreach (var day in daysInMonth)
            {
                if (!lookupHangVe.TryGetValue(day.Date, out var hangDict))
                {
                    vm.DoanhThuTheoNgay.Add(0);
                    vm.DoanhThuPhoThong.Add(0);
                    vm.DoanhThuPhoThongCaoCap.Add(0);
                    vm.DoanhThuThuongGia.Add(0);
                    vm.DoanhThuHangNhat.Add(0);
                    continue;
                }

                var pt = hangDict.ContainsKey(1) ? hangDict[1] : 0;
                var ptcc = hangDict.ContainsKey(2) ? hangDict[2] : 0;
                var tg = hangDict.ContainsKey(3) ? hangDict[3] : 0;
                var hn = hangDict.ContainsKey(4) ? hangDict[4] : 0;

                vm.DoanhThuPhoThong.Add(pt);
                vm.DoanhThuPhoThongCaoCap.Add(ptcc);
                vm.DoanhThuThuongGia.Add(tg);
                vm.DoanhThuHangNhat.Add(hn);

                vm.DoanhThuTheoNgay.Add(pt + ptcc + tg + hn);
            }
            vm.VeDaBan = vm.TongVeDaBan;
            vm.VeConTrong = vm.TongVeCon;

            // =========================================
            // 5. TOP CHUYẾN BAY
            // =========================================
            vm.TopChuyenBays = await _context.KhoVes
    .Where(x => x.ChuyenBay != null)
    .GroupBy(x => new { x.ChuyenBay.MaChuyenBay, x.ChuyenBay.Ten })
    .Select(g => new TopChuyenBayVM
    {
        TenChuyenBay = g.Key.Ten,
        SoVeDaBan = g.Sum(x => x.VeDaBan)
    })
    .OrderByDescending(x => x.SoVeDaBan)
    .Take(5)
    .ToListAsync();
            // =========================================
            // 6. HÓA ĐƠN GẦN ĐÂY
            // =========================================
            vm.HoaDonGanDays = await _context.HoaDons
    .AsNoTracking()
    .OrderByDescending(x => x.NgayLapHoaDon)
    .Take(10)
    .Select(x => new HoaDonGanDayVM
    {
        MaHoaDon = x.MaHoaDon,

        TenKhachHang = x.KhachHang != null
            ? (x.KhachHang.Ho + " " + x.KhachHang.Ten).Trim()
            : "N/A",

        TenNhanVien = x.NhanVien != null
            ? (x.NhanVien.Ho + " " + x.NhanVien.Ten).Trim()
            : "N/A",

        NgayLap = x.NgayLapHoaDon,
        ThanhTien = x.ThanhTien,
        TrangThai = x.TrangThai
    })
    .ToListAsync();

            // =========================================
            // 7. CHUYẾN BAY SẮP BAY
            // =========================================
            var chuyenBayData = await _context.ChuyenBays
    .AsNoTracking()
    .Where(x => x.NgayBay >= today)
    .OrderBy(x => x.NgayBay)
    .Take(5)
    .Select(x => new
    {
        x.Ten,
        x.NgayBay,
        SanBayDi = x.SanBayDi.Ten,
        SanBayDen = x.SanBayDen.Ten,
        VeConLai = x.KhoVes.Sum(k => (int?)(k.TongVe - k.VeDaBan)) ?? 0
    })
    .ToListAsync();

            vm.ChuyenBaySapBays = chuyenBayData.Select(x => new ChuyenBaySapBayVM
            {
                TenChuyenBay = x.Ten,
                TuyenBay = $"{x.SanBayDi} - {x.SanBayDen}",
                NgayBay = x.NgayBay,
                VeConLai = x.VeConLai
            }).ToList();

            // =========================================
            // 8. CẢNH BÁO (TÍCH HỢP AUDIT LOG)
            // =========================================

            vm.CanhBaos = new List<CanhBaoVM>();

            // =========================
            // 1. CONFIG
            // =========================

            var bangNhayCam = new[]
            {
        "taikhoan",
        "nhanvien",
        "luong",
        "phanquyen",
        "vaitro"
    };

            // =========================
            // 2. QUERY DB
            // =========================

            var rawLogs = await _context.NhatKyHeThongs
                .AsNoTracking()
                .Where(x =>
                    x.HanhDong == "DELETE" ||
                    x.HanhDong == "CREATE" ||
                    bangNhayCam.Contains(x.TenBang.ToLower())
                )
                .OrderByDescending(x => x.ThoiGian)
                .Take(10)
                .Select(x => new
                {
                    x.HanhDong,
                    x.TenBang,
                    x.ThoiGian,
                    x.NguoiThucHien,
                    x.KhoaChinh
                })
                .ToListAsync();

            // =========================
            // 3. MAP VIEWMODEL
            // =========================

            var logsSystem = rawLogs.Select(x => new CanhBaoVM
            {
                Loai = IsSecurity(x) ? "Bảo mật" : "Hệ thống",

                NoiDung = BuildNoiDung(x),

                MucDo = GetSeverity(x),

                HanhDong = x.HanhDong,

                ThoiGian = x.ThoiGian,

                NguoiThucHien = string.IsNullOrWhiteSpace(x.NguoiThucHien)
                    ? "Hệ thống"
                    : x.NguoiThucHien
            }).ToList();

            vm.CanhBaos.AddRange(logsSystem);

            // =========================
            // 4. CẢNH BÁO KHO (BUSINESS RULE)
            // =========================

            if (vm.CanhBaoSapHetVe)
            {
                vm.CanhBaos.Add(new CanhBaoVM
                {
                    Loai = "Kho",
                    NoiDung = "Cảnh báo: Lượng vé tồn kho đã xuống dưới 10%.",
                    MucDo = "Cao",
                    HanhDong = "WARNING",
                    ThoiGian = DateTime.Now,
                    NguoiThucHien = "Hệ thống"
                });
            }

            // =========================
            // 5. EMPTY STATE
            // =========================

            if (!vm.CanhBaos.Any())
            {
                vm.CanhBaos.Add(new CanhBaoVM
                {
                    Loai = "Thông báo",
                    NoiDung = "Hệ thống đang hoạt động ổn định.",
                    MucDo = "Thap",
                    HanhDong = "INFO",
                    ThoiGian = DateTime.Now,
                    NguoiThucHien = "System"
                });
            }

            // =========================
            // 6. SORT FINAL
            // =========================

            vm.CanhBaos = vm.CanhBaos
                .OrderByDescending(x => x.ThoiGian)
                .ToList();


            // =========================================================
            // 🔥 LOCAL FUNCTIONS (CLEAN + SAFE)
            // =========================================================

            bool IsSecurity(dynamic x)
            {
                var table = Normalize(x.TenBang);

                return x.HanhDong == "DELETE" ||
                       table == "phanquyen" ||
                       table == "taikhoan";
            }

            string GetSeverity(dynamic x)
            {
                return x.HanhDong switch
                {
                    "DELETE" => "Cao",
                    "UPDATE" => "TrungBinh",
                    "CREATE" => "Thap",
                    _ => "Thap"
                };
            }

            string BuildNoiDung(dynamic x)
            {
                var tableName = DichTenBang(x.TenBang);

                return x.HanhDong switch
                {
                    "CREATE" => $"Tạo mới {tableName}",
                    "UPDATE" => $"Chỉnh sửa {tableName} (ID: {x.KhoaChinh})",
                    "DELETE" => $"Xóa {tableName} (ID: {x.KhoaChinh})",
                    _ => $"{DichHanhDong(x.HanhDong)} {tableName}"
                };
            }

            string DichHanhDong(string? action)
            {
                if (string.IsNullOrWhiteSpace(action))
                    return "Thao tác";

                return action switch
                {
                    "CREATE" => "Tạo mới",
                    "UPDATE" => "Chỉnh sửa",
                    "DELETE" => "Xóa",
                    "LOGIN" => "Đăng nhập",
                    "LOGOUT" => "Đăng xuất",
                    _ => action
                };
            }

            string DichTenBang(string? table)
            {
                var key = Normalize(table);

                return key switch
                {
                    "taikhoan" => "tài khoản người dùng",
                    "nhanvien" => "hồ sơ nhân viên",
                    "luong" => "bảng lương",
                    "phanquyen" => "quyền truy cập",
                    "vaitro" => "vai trò hệ thống",
                    _ => table ?? "dữ liệu hệ thống"
                };
            }

            string Normalize(string? input)
            {
                return string.IsNullOrWhiteSpace(input)
                    ? ""
                    : input.Trim().ToLower();
            }

            // =========================================
            // 9. TỒN KHO
            // =========================================
            vm.TonKhoTheoChuyenBay = await _context.KhoVes
                .Select(x => new TonKhoVM
                {
                    TenChuyenBay = x.ChuyenBay.Ten,
                    TongVe = x.TongVe,
                    VeDaBan = x.VeDaBan
                })
                .ToListAsync();

            return View("~/Views/Admin/Dashboard/Index.cshtml", vm);
        }
    }
}