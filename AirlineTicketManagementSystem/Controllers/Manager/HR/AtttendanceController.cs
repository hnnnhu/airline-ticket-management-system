using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.Models;
using AirlineTicketManagementSystem.ViewModels.HR;
// using AirlineTicketManagementSystem.Enums; 

namespace AirlineTicketManagementSystem.Controllers.Manager.HR
{
    [Area("Manager")]
    [Route("hr/attendance")]
    public class AtttendanceController : Controller
    {
        private readonly AppDbContext _context;

        public AtttendanceController(AppDbContext context)
        {
            _context = context;
        }

        // =====================================================
        // 1. TRANG CHÍNH: MAIN DASHBOARD & DATA TABLE
        // =====================================================
        [HttpGet("")]
        public async Task<IActionResult> Index([FromQuery] AttendanceViewModels.FilterParams filter)
        {
            var viewModel = new AttendanceViewModels.Dashboard();
            filter ??= new AttendanceViewModels.FilterParams();
            viewModel.Filter = filter;

            // --- A. Truy vấn cơ sở (Query Builder) ---
            var query = _context.ChamCongs
                .Include(c => c.NhanVien)
                // .Include(c => c.NhanVien.PhongBan) // Giả định nếu có
                // .Include(c => c.CaLamViec)         // Giả định nếu có
                .AsNoTracking()
                .AsQueryable();

            // --- B. Áp dụng Bộ lọc (Filtering) ---
            query = query.Where(c => c.NgayLamViec.Date >= filter.TuNgay.Date &&
                                     c.NgayLamViec.Date <= filter.DenNgay.Date);

            if (!string.IsNullOrWhiteSpace(filter.Keyword))
            {
                var kw = filter.Keyword.Trim().ToLower();
                query = query.Where(c => c.NhanVien.MaNV.ToString().Contains(kw) ||
                                         (c.NhanVien.Ho + " " + c.NhanVien.Ten).ToLower().Contains(kw) ||
                                         c.NhanVien.Email.ToLower().Contains(kw));
            }


            if (filter.CaLamViecId.HasValue)
            {
                // query = query.Where(c => c.CaLamViecId == filter.CaLamViecId.Value);
            }

            // --- C. Xử lý Sorting theo Smart Toolbar ---
            // Lưu ý: Các trường tính toán (như SoPhutTre) có thể cần Order in-memory hoặc dùng logic DB phù hợp
            if (filter.SortBy == "Date")
            {
                query = filter.IsDescending
                    ? query.OrderByDescending(c => c.NgayLamViec).ThenByDescending(c => c.GioVao)
                    : query.OrderBy(c => c.NgayLamViec).ThenBy(c => c.GioVao);
            }
            else if (filter.SortBy == "OT")
            {
                query = filter.IsDescending ? query.OrderByDescending(c => c.SoGioOT) : query.OrderBy(c => c.SoGioOT);
            }
            else
            {
                // Default fallback
                query = query.OrderByDescending(c => c.NgayLamViec);
            }

            // --- D. Phân trang (Pagination) ---
            var totalItems = await query
    .AsNoTracking()
    .CountAsync();
            viewModel.PaginationInfo = new AttendanceViewModels.Pagination
            {
                CurrentPage = filter.Page,
                PageSize = filter.PageSize,
                TotalItems = totalItems
            };

            var rawRecords = await query
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToListAsync();

            // --- E. Lấy dữ liệu và Ánh xạ (Mapping) ---
            // Thiết lập Ca làm mặc định để Demo tính toán phút
            var defaultShiftStart = new TimeSpan(8, 0, 0);  // 08:00 AM
            var defaultShiftEnd = new TimeSpan(17, 0, 0);   // 17:00 PM
            var gracePeriod = 5; // Cho phép trễ 5 phút

            viewModel.Records = rawRecords.Select(c => {
                // Tính toán phút đi trễ / Về sớm
                int soPhutTre = 0;
                int soPhutVeSom = 0;

                if (c.GioVao.HasValue && c.GioVao.Value > defaultShiftStart.Add(TimeSpan.FromMinutes(gracePeriod)))
                {
                    soPhutTre = (int)(c.GioVao.Value - defaultShiftStart).TotalMinutes;
                }

                if (c.GioRa.HasValue && c.GioRa.Value < defaultShiftEnd)
                {
                    soPhutVeSom = (int)(defaultShiftEnd - c.GioRa.Value).TotalMinutes;
                }

                // Chuyển đổi trạng thái sang text tiếng Anh chuẩn UI
                string mappedStatus = "On-time";
                if (c.TrangThai.ToString() == "VangMatKhongPhep") mappedStatus = "Absent";
                else if (!c.GioRa.HasValue && c.GioVao.HasValue && c.NgayLamViec.Date == DateTime.Today) mappedStatus = "In Progress";
                else if (soPhutTre > 0) mappedStatus = "Late";
                else if (soPhutVeSom > 0) mappedStatus = "Early Leave";

                return new AttendanceViewModels.RecordItem
                {
                    MaChamCong = c.MaChamCong,
                    MaNV = c.MaNV,
                    HoTen = $"{c.NhanVien.Ho} {c.NhanVien.Ten}",
                    Avatar = c.NhanVien.Avatar ?? "/assets/images/avatars/default.png",
                    Email = c.NhanVien.Email,
                    Ngay = c.NgayLamViec,
                    GioVao = c.GioVao,
                    GioRa = c.GioRa,
                    ThoiGianLam = (c.GioVao.HasValue && c.GioRa.HasValue)
                        ? $"{(c.GioRa.Value - c.GioVao.Value).Hours}h {(c.GioRa.Value - c.GioVao.Value).Minutes}m"
                        : "-",
                    CaLam = "Ca sáng (08:00 - 17:00)", // Lấy từ c.CaLamViec.TenCa nếu có
                    WorkMode = "Onsite", // Mock data
                    SoPhutTre = soPhutTre,
                    SoPhutVeSom = soPhutVeSom,
                    GioOT = c.SoGioOT,
                    TrangThai = mappedStatus
                };
            }).ToList();

            // --- F. Build Analytics Layer (KPI Dashboard) ---
            viewModel.KpiDashboard = await BuildKpiDashboardAsync();

            // --- G. Hệ thống Cảnh báo (Alert System) ---
            viewModel.Alerts = GenerateAttendanceAlerts(viewModel.Records);

            return View("~/Views/Manager/HR/Atttendance/Index.cshtml", viewModel);
        }

        // =====================================================
        // 2. CHI TIẾT (AJAX - MỞ RIGHT DRAWER)
        // =====================================================
        [HttpGet("detail/{id}")]
        public async Task<IActionResult> GetDetail(int id)
        {
            var record = await _context.ChamCongs
                .Include(c => c.NhanVien)
                .FirstOrDefaultAsync(c => c.MaChamCong == id);

            if (record == null) return NotFound(new { message = "Không tìm thấy dữ liệu chấm công." });

            var detail = new AttendanceViewModels.DrawerDetail
            {
                MaChamCong = record.MaChamCong,
                HoTen = $"{record.NhanVien.Ho} {record.NhanVien.Ten}",
                ChucVu = "Nhân viên IT", // Mapping: record.NhanVien.ChucVu
                Avatar = record.NhanVien.Avatar ?? "/assets/images/avatars/default.png",

                CaLam = "08:00 - 17:00",
                TrangThai = "Late", // Tính toán logic thực tế như hàm Index
                TongPhutTre = 15,
                TongPhutVeSom = 0,

                DiaChiIP = record.DiaChiIP ?? "192.168.1.1",
                GpsLocation = "12.9716, 77.5946", // Mock GPS
                ThietBi = record.ThietBi ?? "Trình duyệt Web",
                GhiChu = record.GhiChu,

                Timeline = new List<AttendanceViewModels.TimelineEvent>()
            };

            // Build Timeline mượt mà
            if (record.GioVao.HasValue)
            {
                detail.Timeline.Add(new AttendanceViewModels.TimelineEvent
                {
                    ThoiGian = record.GioVao.Value.ToString(@"hh\:mm"),
                    HanhDong = "Check-in",
                    LoaiHanhDong = "success"
                });
            }
            if (record.GioRa.HasValue)
            {
                detail.Timeline.Add(new AttendanceViewModels.TimelineEvent
                {
                    ThoiGian = record.GioRa.Value.ToString(@"hh\:mm"),
                    HanhDong = "Check-out",
                    LoaiHanhDong = "info"
                });
            }

            return Json(detail);
        }

        // =====================================================
        // 3. THAO TÁC HÀNG LOẠT (BULK ACTION)
        // =====================================================
        [HttpPost("bulk-action")]
        public async Task<IActionResult> BulkAction([FromBody] AttendanceViewModels.BulkActionCommand command)
        {
            if (command?.SelectedIds == null || !command.SelectedIds.Any())
                return BadRequest("Vui lòng chọn ít nhất một bản ghi.");

            var records = await _context.ChamCongs
                .Where(c => command.SelectedIds.Contains(c.MaChamCong))
                .ToListAsync();

            foreach (var r in records)
            {
                switch (command.ActionType)
                {
                    case "Approve":
                        // r.TrangThai = TrangThaiChamCong.TrucTuyen; // Set enum hợp lệ
                        r.GhiChu += $" | [Duyệt {DateTime.Now:dd/MM}]: {command.LyDo}";
                        break;
                    case "MarkAbsent":
                        // r.TrangThai = TrangThaiChamCong.VangMatKhongPhep;
                        r.GhiChu += $" | [Đánh vắng {DateTime.Now:dd/MM}]: {command.LyDo}";
                        break;
                    case "AdjustTime":
                        if (command.NewTime.HasValue)
                        {
                            r.GioVao = command.NewTime.Value; // Hoặc set logic tuỳ ý
                            r.GhiChu += $" | [Chỉnh giờ {DateTime.Now:dd/MM}]: {command.LyDo}";
                        }
                        break;
                }
            }

            try
            {
                await _context.SaveChangesAsync();
                return Ok(new { success = true, message = $"Đã xử lý {records.Count} bản ghi thành công!" });
            }
            catch (Exception)
            {
                return StatusCode(500, "Lỗi hệ thống khi cập nhật dữ liệu.");
            }
        }

        // =====================================================
        // HELPERS
        // =====================================================

        /// <summary>
        /// Tạo KPI Dashboard có so sánh với ngày hôm qua (Trend)
        /// </summary>
        private async Task<AttendanceViewModels.DashboardKpis> BuildKpiDashboardAsync()
        {
            var today = DateTime.Today;
            var yesterday = today.AddDays(-1);

            var todayRecords = await _context.ChamCongs.Where(c => c.NgayLamViec.Date == today).ToListAsync();
            var yesterdayRecords = await _context.ChamCongs.Where(c => c.NgayLamViec.Date == yesterday).ToListAsync();

            int todayLate = todayRecords.Count(c => c.GioVao.HasValue && c.GioVao.Value > new TimeSpan(8, 5, 0));
            int yesterdayLate = yesterdayRecords.Count(c => c.GioVao.HasValue && c.GioVao.Value > new TimeSpan(8, 5, 0));

            int lateDiff = todayLate - yesterdayLate;
            var lateTrend = lateDiff > 0 ? AttendanceViewModels.TrendDirection.Up :
                            (lateDiff < 0 ? AttendanceViewModels.TrendDirection.Down : AttendanceViewModels.TrendDirection.Neutral);

            return new AttendanceViewModels.DashboardKpis
            {
                // ROW 1
                TotalEmployees = new AttendanceViewModels.KpiCard { Label = "Tổng nhân sự", Value = "150", SubText = "Active" },
                PresentToday = new AttendanceViewModels.KpiCard { Label = "Có mặt", Value = todayRecords.Count.ToString(), SubText = "Hôm nay" },
                Absent = new AttendanceViewModels.KpiCard { Label = "Vắng mặt", Value = "0", SubText = "người" }, // Đã bổ sung
                NotCheckedOut = new AttendanceViewModels.KpiCard { Label = "Chưa Checkout", Value = todayRecords.Count(c => c.GioVao.HasValue && !c.GioRa.HasValue).ToString(), SubText = "người" },

                // ROW 2
                LateArrivals = new AttendanceViewModels.KpiCard
                {
                    Label = "Đi trễ",
                    Value = todayLate.ToString(),
                    SubText = "nhân viên",
                    Trend = lateTrend,
                    ComparisonText = lateDiff != 0 ? $"{(lateDiff > 0 ? "+" : "")}{lateDiff} vs yesterday" : "Same as yesterday",
                    MiniChartData = new List<int> { 2, 5, 3, 7, todayLate }
                },
                EarlyLeaves = new AttendanceViewModels.KpiCard { Label = "Về sớm", Value = "0", SubText = "nhân viên" }, // Đã bổ sung
                AvgWorkingHours = new AttendanceViewModels.KpiCard { Label = "TB Giờ làm", Value = "8.2", SubText = "giờ/ngày" }, // Đã bổ sung
                OtHours = new AttendanceViewModels.KpiCard { Label = "Tổng OT", Value = "12.5", SubText = "giờ" } // Đã bổ sung
            };
        }

        private List<AttendanceViewModels.SystemAlert> GenerateAttendanceAlerts(List<AttendanceViewModels.RecordItem> records)
        {
            var alerts = new List<AttendanceViewModels.SystemAlert>();

            int missingCheckout = records.Count(r => r.TrangThai == "In Progress");
            if (missingCheckout > 0)
            {
                alerts.Add(new AttendanceViewModels.SystemAlert
                {
                    Severity = AttendanceViewModels.AlertSeverity.Warning,
                    Message = $"⚠️ Có {missingCheckout} nhân viên chưa thực hiện Check-out.",
                    ActionUrl = "#" // Thêm trigger mở drawer danh sách
                });
            }

            int absentCount = records.Count(r => r.TrangThai == "Absent");
            if (absentCount >= 3)
            {
                alerts.Add(new AttendanceViewModels.SystemAlert
                {
                    Severity = AttendanceViewModels.AlertSeverity.Critical,
                    Message = $"🚨 Phát hiện {absentCount} trường hợp vắng mặt. Cần liên hệ quản lý cấp trung.",
                    ActionUrl = "/hr/attendance?TrangThaiId=4" // Filter vắng mặt
                });
            }

            return alerts;
        }
    }
}