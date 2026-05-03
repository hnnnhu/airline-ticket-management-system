using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.Services;
using AirlineTicketManagementSystem.ViewModels.Staff;

namespace AirlineTicketManagementSystem.Controllers.Staff
{
    [Area("Staff")]
    // [Authorize] // Đang tạm đóng để test
    public class AttendanceDashboardController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ChamCongService _chamCongService;

        public AttendanceDashboardController(AppDbContext context, ChamCongService chamCongService)
        {
            _context = context;
            _chamCongService = chamCongService;
        }

        #region 1. RENDER GIAO DIỆN CHÍNH (INDEX)

        [HttpGet]
        public async Task<IActionResult> Index(int? month, int? year)
        {
            try
            {
                // 1. Lấy mã nhân viên từ Session
                int maNV = GetCurrentEmployeeId();

                // 2. Nạp dữ liệu Tab "Hôm nay" từ Service
                AttendanceDashboardViewModel viewModel = await _chamCongService.GetTodayDashboardAsync(maNV);

                if (string.IsNullOrEmpty(viewModel.DiaChiIP))
                {
                    viewModel.DiaChiIP = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Không xác định";
                    viewModel.ThietBi = Request.Headers["User-Agent"].ToString() ?? "Không xác định";
                }

                // 3. Nạp dữ liệu Tab "Lịch sử"
                int targetMonth = month ?? DateTime.Now.Month;
                int targetYear = year ?? DateTime.Now.Year;

                viewModel.SelectedMonth = targetMonth;
                viewModel.SelectedYear = targetYear;

                // TRUY VẤN DB: Sử dụng chính xác cột NgayLamViec, GioVao, GioRa theo DB của bạn
                var queryLichSu = await _context.ChamCongs
                    .Where(c => c.MaNV == maNV
                             && c.NgayLamViec.Month == targetMonth
                             && c.NgayLamViec.Year == targetYear)
                    .OrderByDescending(c => c.NgayLamViec)
                    .AsNoTracking()
                    .ToListAsync();

                // Map dữ liệu sang ViewModel
                viewModel.LichSuChamCong = queryLichSu.Select(c => new AttendanceHistoryItem
                {
                    NgayChamCong = c.NgayLamViec,
                    GioVao = c.GioVao, // DB đang lưu TimeSpan
                    GioRa = c.GioRa,   // DB đang lưu TimeSpan?
                    TrangThai = MapTrangThaiEnumToString((int)c.TrangThai) // Convert số thành chữ
                }).ToList();

                // Thống kê nhanh
                viewModel.TongSoNgayDiLam = queryLichSu.Count;
                viewModel.TongSoNgayDiTre = viewModel.LichSuChamCong.Count(c => c.TrangThai.Contains("Trễ"));

                // Tính tổng giờ làm (Trừ GioRa cho GioVao)
                viewModel.TongSoGioLamViec = Math.Round(queryLichSu
    // 1. Điều kiện Where: Đảm bảo cả giờ ra và giờ vào đều có dữ liệu thực tế (tránh lỗi văng app khi .Value bị null)
    .Where(c => c.GioRa.HasValue && c.GioVao.HasValue)

    // 2. Thêm .Value vào c.GioVao để C# hiểu đây là phép trừ giữa 2 TimeSpan thuần túy
    .Sum(c => (c.GioRa.Value - c.GioVao.Value).TotalHours), 1);

                return View("~/Views/Staff/AttendanceDashboard/Index.cshtml", viewModel);
            }
            catch (UnauthorizedAccessException)
            {
                return RedirectToAction("DangNhap", "Account", new { area = "" });
            }
        }

        #endregion

        #region 2. API LẤY LỊCH SỬ CHẤM CÔNG (DÙNG CHO BỘ LỌC AJAX)

        [HttpGet]
        public async Task<IActionResult> GetHistoryData(int month, int year)
        {
            try
            {
                int maNV = GetCurrentEmployeeId();

                var queryLichSu = await _context.ChamCongs
                    .Where(c => c.MaNV == maNV
                             && c.NgayLamViec.Month == month
                             && c.NgayLamViec.Year == year)
                    .OrderByDescending(c => c.NgayLamViec)
                    .AsNoTracking()
                    .ToListAsync();

                var items = queryLichSu.Select(c => new AttendanceHistoryItem
                {
                    NgayChamCong = c.NgayLamViec,
                    GioVao = c.GioVao,
                    GioRa = c.GioRa,
                    TrangThai = MapTrangThaiEnumToString((int)c.TrangThai)
                }).ToList();

                double tongGio = Math.Round(queryLichSu
    .Where(c => c.GioRa.HasValue && c.GioVao.HasValue) // Đảm bảo cả giờ vào và ra đều có dữ liệu
    .Sum(c => (c.GioRa.Value - c.GioVao.Value).TotalHours), 1); // Thêm .Value vào c.GioVao

                return Json(new
                {
                    success = true,
                    data = items,
                    tongSoNgay = items.Count,
                    tongSoTre = items.Count(x => x.TrangThai.Contains("Trễ")),
                    tongSoGio = tongGio
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi tải dữ liệu: " + ex.Message });
            }
        }

        #endregion

        #region 3. API CHECK-IN & CHECK-OUT

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CheckIn()
        {
            try
            {
                int maNV = GetCurrentEmployeeId();
                string ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown IP";
                string deviceInfo = GetShortDeviceName(Request.Headers["User-Agent"].ToString());

                var result = await _chamCongService.CheckInAsync(maNV, ipAddress, deviceInfo);
                return Json(new { success = result.Success, message = result.Message });
            }
            catch (Exception ex)
            {
                var realError = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Json(new { success = false, message = "Lỗi Database: " + realError });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CheckOut()
        {
            try
            {
                int maNV = GetCurrentEmployeeId();
                var result = await _chamCongService.CheckOutAsync(maNV);
                return Json(new { success = result.Success, message = result.Message });
            }
            catch (UnauthorizedAccessException)
            {
                return Json(new { success = false, message = "Phiên đăng nhập đã hết hạn. Vui lòng tải lại trang và đăng nhập lại!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }

        #endregion

        #region 4. CÁC HÀM HỖ TRỢ (HELPERS)

        private int GetCurrentEmployeeId()
        {
            var sessionUserId = HttpContext.Session.GetInt32("MaNhanVien");
            if (!sessionUserId.HasValue)
            {
                throw new UnauthorizedAccessException("Phiên đăng nhập đã hết hạn.");
            }
            return sessionUserId.Value;
        }

        private string GetShortDeviceName(string userAgent)
        {
            if (string.IsNullOrEmpty(userAgent)) return "Unknown Device";
            string os = userAgent.Contains("Windows") ? "Windows" : (userAgent.Contains("Android") ? "Android" : (userAgent.Contains("Mac OS") || userAgent.Contains("iPhone") ? "Mac/iOS" : "Khác"));
            string browser = userAgent.Contains("Chrome") ? "Chrome" : (userAgent.Contains("Safari") ? "Safari" : "Khác");
            return $"{browser} - {os}";
        }

        /// <summary>
        /// Hàm chuyển đổi Enum nguyên thủy trong DB thành Text để hiển thị UI
        /// (LƯU Ý: Bạn hãy chỉnh sửa các con số case 0, 1, 2... cho đúng với quy ước Enum trong hệ thống của bạn)
        /// </summary>
        private string MapTrangThaiEnumToString(int trangThaiDB)
        {
            return trangThaiDB switch
            {
                0 => "Chưa check-out",
                1 => "Hợp lệ",
                2 => "Đi trễ",
                3 => "Về sớm",
                4 => "Trễ & Về sớm",
                5 => "Hoàn tất", // Giả định dựa vào hình DB bạn cung cấp có số 5
                6 => "Nghỉ phép",
                _ => "Không xác định"
            };
        }

        #endregion
    }
}