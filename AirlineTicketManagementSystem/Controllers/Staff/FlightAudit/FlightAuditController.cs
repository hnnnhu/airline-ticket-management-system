using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.Models;
using AirlineTicketManagementSystem.ViewModels.Staff;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace AirlineTicketManagementSystem.Controllers.Staff
{
    [Area("Staff")]
    [Route("Staff/[controller]")]
    public class FlightAuditController : Controller
    {
        private readonly AppDbContext _context;

        public FlightAuditController(AppDbContext context)
        {
            _context = context;
        }

        #region 1. RENDER VIEW CHÍNH
        [HttpGet]
        public IActionResult Index()
        {
            return View("~/Views/Staff/FlightAudit/Index.cshtml");
        }
        #endregion

        #region 2. API: TRA CỨU & CẬP NHẬT TRẠNG THÁI

        // MỚI: API lấy thông tin gốc của chuyến bay để hiển thị lên Modal Preview
        [HttpGet("GetFlightById/{id}")]
        public async Task<IActionResult> GetFlightById(int id)
        {
            var flight = await _context.ChuyenBays
                .AsNoTracking()
                .FirstOrDefaultAsync(f => f.MaChuyenBay == id);

            if (flight == null) return NotFound(new { message = "Không tìm thấy chuyến bay." });

            return Json(new { 
                flightNumber = $"{flight.SoHieuMayBay} - {flight.Ten}",
                status = flight.TrangThai,
                // Kết hợp ngày và giờ thành chuỗi định dạng ISO để input datetime-local hiểu được
                time = flight.NgayBay.Date.Add(flight.GioBay).ToString("yyyy-MM-ddTHH:mm"),
                gate = "--" // Placeholder vì database chưa có cột Gate
            });
        }

        [HttpPost("UpdateFlightStatus")]
        public async Task<IActionResult> UpdateFlightStatus([FromBody] FlightStatusUpdateReqViewModel model)
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
                return BadRequest(new { message = "Dữ liệu không hợp lệ", errors });
            }

            var flight = await _context.ChuyenBays.FirstOrDefaultAsync(f => f.MaChuyenBay == model.FlightId);
            if (flight == null) return NotFound(new { message = "Không tìm thấy chuyến bay." });

            // Tính toán mốc thời gian hiện tại trong DB
            DateTime currentFlightDateTime = flight.NgayBay.Date.Add(flight.GioBay);

            // Kiểm tra thực tế có thay đổi gì không
            if (flight.TrangThai == model.NewStatus && currentFlightDateTime == (model.NewTime ?? currentFlightDateTime))
            {
                return BadRequest(new { message = "Dữ liệu mới không có sự thay đổi so với hiện tại." });
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Chuẩn bị dữ liệu Audit Log (JSON)
                var oldData = new { Status = flight.TrangThai, Time = flight.GioBay, Date = flight.NgayBay, Gate = "", Reason = "" };
                var newData = new { 
                    Status = model.NewStatus, 
                    Time = model.NewTime?.TimeOfDay ?? flight.GioBay, 
                    Date = model.NewTime?.Date ?? flight.NgayBay, 
                    Gate = model.NewGate ?? "", 
                    Reason = model.Reason 
                };

                string actionType = "ManualUpdate";
                if (!string.IsNullOrEmpty(model.NewStatus))
                {
                    if (model.NewStatus.Contains("Hủy")) actionType = "Cancel";
                    else if (model.NewStatus.Contains("Trễ")) actionType = "Delay";
                }

                string userName = HttpContext.User.Identity?.Name ?? "Staff";

                var auditLog = new NhatKyHeThong
                {
                    TenBang = "ChuyenBay",
                    HanhDong = actionType,
                    KhoaChinh = flight.MaChuyenBay.ToString(),
                    GiaTriCu = JsonSerializer.Serialize(oldData),
                    GiaTriMoi = JsonSerializer.Serialize(newData),
                    ThoiGian = DateTime.Now,
                    NguoiThucHien = userName
                };

                // Cập nhật bảng ChuyenBay
                flight.TrangThai = model.NewStatus;
                if (model.NewTime.HasValue)
                {
                    flight.GioBay = model.NewTime.Value.TimeOfDay;
                    flight.NgayBay = model.NewTime.Value.Date;
                }

                _context.NhatKyHeThongs.Add(auditLog);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new { message = "Cập nhật thành công và đã ghi nhận nhật ký." });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, new { message = "Lỗi hệ thống khi lưu dữ liệu.", error = ex.Message });
            }
        }
        #endregion

        #region 3. API: TRUY VẤN NHẬT KÝ (Audit Trail)
        [HttpPost("GetAuditLogs")]
        public async Task<IActionResult> GetAuditLogs([FromBody] FlightAuditFilterViewModel filter)
        {
            var query = from n in _context.NhatKyHeThongs.AsNoTracking()
                        join f in _context.ChuyenBays.AsNoTracking()
                        on n.KhoaChinh equals f.MaChuyenBay.ToString() into fj
                        from f in fj.DefaultIfEmpty()
                        where n.TenBang == "ChuyenBay"
                        select new { Log = n, Flight = f };

            // Lọc dữ liệu
            if (filter.FlightId.HasValue)
                query = query.Where(x => x.Log.KhoaChinh == filter.FlightId.Value.ToString());

            if (!string.IsNullOrEmpty(filter.ActionType))
                query = query.Where(x => x.Log.HanhDong == filter.ActionType);

            if (filter.FromDate.HasValue) query = query.Where(x => x.Log.ThoiGian >= filter.FromDate.Value);
            if (filter.ToDate.HasValue) query = query.Where(x => x.Log.ThoiGian <= filter.ToDate.Value);

            var totalCount = await query.CountAsync();
            var logsData = await query
                .OrderByDescending(x => x.Log.ThoiGian)
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToListAsync();

            var items = logsData.Select(x =>
            {
                var n = x.Log;
                var f = x.Flight;
                var oldObj = DeserializeAuditData(n.GiaTriCu);
                var newObj = DeserializeAuditData(n.GiaTriMoi);

                return new FlightAuditHistoryViewModel
                {
                    AuditId = n.Id,
                    FlightId = int.Parse(n.KhoaChinh),
                    FlightNumber = f != null ? $"{f.SoHieuMayBay} - {f.Ten}" : $"Chuyến bay #{n.KhoaChinh}",
                    ActionType = n.HanhDong,
                    Reason = !string.IsNullOrEmpty(newObj.Reason) ? newObj.Reason : "Không có lý do",
                    UpdatedByName = n.NguoiThucHien,
                    UserAvatarUrl = $"https://ui-avatars.com/api/?name={Uri.EscapeDataString(n.NguoiThucHien ?? "U")}&background=random",
                    UserRole = (n.NguoiThucHien == "System" || n.NguoiThucHien == "admin") ? "Admin" : "Staff",
                    UpdatedAt = n.ThoiGian,
                    UpdatedAtRelative = GetRelativeTime(n.ThoiGian),
                    StatusChange = new StatusChangeItem<string> { OldValue = oldObj.Status, NewValue = newObj.Status },
                    GateChange = new StatusChangeItem<string> { OldValue = oldObj.Gate, NewValue = newObj.Gate },
                    ScheduleChange = new StatusChangeItem<DateTime?> { 
                        OldValue = oldObj.Date?.Add(oldObj.Time), 
                        NewValue = newObj.Date?.Add(newObj.Time) 
                    }
                };
            }).ToList();

            return Json(new PagedResult<FlightAuditHistoryViewModel> { 
                Items = items, 
                TotalRecords = totalCount, 
                PageSize = filter.PageSize 
            });
        }
        #endregion

        #region 4. API: THỐNG KÊ DASHBOARD
        [HttpGet("GetDashboardStats")]
        public async Task<IActionResult> GetDashboardStats()
        {
            var past24h = DateTime.Now.AddDays(-1);
            var logs = await _context.NhatKyHeThongs
                .Where(n => n.TenBang == "ChuyenBay" && n.ThoiGian >= past24h)
                .ToListAsync();

            int totalFlights = await _context.ChuyenBays.CountAsync(c => c.NgayBay == DateTime.Today);
            if (totalFlights == 0) totalFlights = 1; // Tránh lỗi chia cho 0

            int delays = logs.Count(l => l.HanhDong == "Delay" || l.GiaTriMoi.Contains("Trễ"));
            int cancels = logs.Count(l => l.HanhDong == "Cancel" || l.GiaTriMoi.Contains("Hủy"));

            var dashboard = new FlightAuditDashboardViewModel
            {
                TotalFlights = totalFlights,
                TotalDelays = delays,
                TotalCancels = cancels,
                OnTimeRate = Math.Round((double)(totalFlights - delays - cancels) / totalFlights * 100, 1),
                ActiveAlerts = new List<SystemAlertViewModel>()
            };

            // Logic cảnh báo thông minh
            if (((double)delays / totalFlights) > 0.15)
            {
                dashboard.ActiveAlerts.Add(new SystemAlertViewModel {
                    Title = "🚨 Cảnh báo hệ thống",
                    Message = $"Tỷ lệ trễ chuyến đang ở mức cao ({dashboard.OnTimeRate}% đúng giờ).",
                    Severity = "Critical"
                });
            }

            if (!dashboard.ActiveAlerts.Any())
            {
                dashboard.ActiveAlerts.Add(new SystemAlertViewModel {
                    Title = "Hoạt động ổn định",
                    Message = "Hệ thống vận hành bình thường.",
                    Severity = "Info"
                });
            }

            return Json(dashboard);
        }
        #endregion

        #region Private Helpers

        private (string Status, TimeSpan Time, DateTime? Date, string Gate, string Reason) DeserializeAuditData(string jsonStr)
        {
            if (string.IsNullOrEmpty(jsonStr)) return ("", TimeSpan.Zero, null, "", "");
            try
            {
                using var doc = JsonDocument.Parse(jsonStr);
                var root = doc.RootElement;
                return (
                    root.TryGetProperty("Status", out var s) ? s.GetString() : "",
                    root.TryGetProperty("Time", out var t) ? TimeSpan.Parse(t.GetString() ?? "00:00:00") : TimeSpan.Zero,
                    root.TryGetProperty("Date", out var d) && d.ValueKind != JsonValueKind.Null ? DateTime.Parse(d.GetString()) : (DateTime?)null,
                    root.TryGetProperty("Gate", out var g) ? g.GetString() : "",
                    root.TryGetProperty("Reason", out var r) ? r.GetString() : ""
                );
            }
            catch { return (jsonStr, TimeSpan.Zero, null, "", ""); }
        }

        private string GetRelativeTime(DateTime date)
        {
            var ts = DateTime.Now - date;
            if (ts.TotalMinutes < 1) return "Vừa xong";
            if (ts.TotalHours < 1) return $"{(int)ts.TotalMinutes} phút trước";
            if (ts.TotalDays < 1) return $"{(int)ts.TotalHours} giờ trước";
            return date.ToString("dd/MM/yyyy HH:mm");
        }
        #endregion
    }
}