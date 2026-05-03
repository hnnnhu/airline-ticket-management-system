using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.Models;
using AirlineTicketManagementSystem.ViewModels.Staff;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AirlineTicketManagementSystem.Controllers.Staff
{
    [Area("Staff")]
    public class PayrollController : Controller
    {
        private readonly AppDbContext _context;

        public PayrollController(AppDbContext context)
        {
            _context = context;
        }

        #region 1. GIAO DIỆN CHÍNH: DASHBOARD LƯƠNG

        [HttpGet]
        public async Task<IActionResult> Index(int? month, int? year)
        {
            try
            {
                int maNV = GetCurrentEmployeeId();

                // Bỏ qua các bảng lương đang nháp (MoiTao)
                var payrollQuery = _context.Luongs
                    .AsNoTracking()
                    .Where(l => l.MaNV == maNV && l.TrangThai != "MoiTao");

                var allPayrolls = await payrollQuery
                    .OrderByDescending(l => l.Nam)
                    .ThenByDescending(l => l.Thang)
                    .ToListAsync();

                if (!allPayrolls.Any())
                {
                    return View("~/Views/Staff/Profile/Payroll.cshtml", new SalaryDashboardViewModel
                    {
                        SystemState = new SystemStateViewModel { IsEmpty = true }
                    });
                }

                // Lấy tháng được chọn hoặc mặc định là tháng mới nhất
                var selectedPayroll = allPayrolls.FirstOrDefault(x => x.Thang == month && x.Nam == year) ?? allPayrolls.First();

                var viewModel = new SalaryDashboardViewModel();

                // 1. Bộ lọc
                viewModel.Filter.SelectedMonth = selectedPayroll.Thang;
                viewModel.Filter.SelectedYear = selectedPayroll.Nam;
                viewModel.Filter.AvailableYears = allPayrolls.Select(x => x.Nam).Distinct().ToList();

                // 2. Tóm tắt (Summary)
                viewModel.SummaryCards = new SalarySummaryViewModel
                {
                    TotalGross = selectedPayroll.LuongCoBan + selectedPayroll.PhuCap + selectedPayroll.Thuong + selectedPayroll.TienOT + selectedPayroll.TienPhepChuaNghi,
                    TotalDeductions = selectedPayroll.KhauTru,
                    NetSalary = selectedPayroll.TongLuong,
                    Status = selectedPayroll.TrangThai == "DaThanhToan" ? "Đã thanh toán" : "Đã chốt",
                    StatusCode = selectedPayroll.TrangThai == "DaThanhToan" ? "PAID" : "LOCKED",
                    PayDate = selectedPayroll.TrangThai == "DaThanhToan" ? selectedPayroll.NgayTinhLuong.AddDays(1) : null
                };

                // 3. Phân rã thu nhập/Khấu trừ (Breakdown)
                viewModel.Breakdown.Earnings.Add(new EarningItemViewModel { Type = "basic", Label = "Lương cơ bản", Amount = selectedPayroll.LuongCoBan });
                if (selectedPayroll.PhuCap > 0) viewModel.Breakdown.Earnings.Add(new EarningItemViewModel { Type = "allowance", Label = "Phụ cấp", Amount = selectedPayroll.PhuCap });
                if (selectedPayroll.Thuong > 0) viewModel.Breakdown.Earnings.Add(new EarningItemViewModel { Type = "bonus", Label = "Thưởng", Amount = selectedPayroll.Thuong });
                if (selectedPayroll.TienOT > 0) viewModel.Breakdown.Earnings.Add(new EarningItemViewModel { Type = "ot", Label = "Làm thêm giờ (OT)", Amount = selectedPayroll.TienOT });
                if (selectedPayroll.KhauTru > 0) viewModel.Breakdown.Deductions.Add(new DeductionItemViewModel { Type = "deduction", Label = "Các khoản khấu trừ (BH, Thuế)", Amount = selectedPayroll.KhauTru });

                // 4. Lịch sử nhận lương & Tính toán Trend (So sánh tháng liền trước)
                var historyItems = new List<SalaryHistoryItemViewModel>();
                for (int i = 0; i < allPayrolls.Count; i++)
                {
                    var p = allPayrolls[i];
                    var item = new SalaryHistoryItemViewModel
                    {
                        Id = p.MaLuong,
                        MonthYear = $"{p.Thang:D2}/{p.Nam}",
                        Gross = p.LuongCoBan + p.PhuCap + p.Thuong + p.TienOT + p.TienPhepChuaNghi,
                        Net = p.TongLuong,
                        Status = p.TrangThai == "DaThanhToan" ? "Đã thanh toán" : "Đã chốt",
                        StatusCode = p.TrangThai == "DaThanhToan" ? "PAID" : "LOCKED"
                    };

                    // So sánh với tháng trước đó (i + 1 vì list đang xếp giảm dần theo thời gian)
                    if (i + 1 < allPayrolls.Count)
                    {
                        var prevMonth = allPayrolls[i + 1];
                        item.DifferenceFromLastMonth = p.TongLuong - prevMonth.TongLuong;
                    }
                    else
                    {
                        item.DifferenceFromLastMonth = 0;
                    }

                    historyItems.Add(item);
                }
                viewModel.History = historyItems.Take(12).ToList();

                // 5. Biểu đồ (6 tháng gần nhất)
                var chartData = allPayrolls.Take(6).OrderBy(x => x.Nam).ThenBy(x => x.Thang).ToList();
                viewModel.Charts.Labels = chartData.Select(x => $"{x.Thang:D2}/{x.Nam}").ToList();
                viewModel.Charts.NetTrendData = chartData.Select(x => x.TongLuong).ToList();
                viewModel.Charts.GrossData = chartData.Select(x => x.LuongCoBan + x.PhuCap + x.Thuong + x.TienOT + x.TienPhepChuaNghi).ToList();
                viewModel.Charts.DeductionsData = chartData.Select(x => x.KhauTru).ToList();

                // 🔴 BẮT BUỘC: Ghi Audit Log
                await LogAuditAsync(maNV, "VIEW_PAYROLL_DASHBOARD", selectedPayroll.MaLuong.ToString());

                return View("~/Views/Staff/Profile/Payroll.cshtml", viewModel);
            }
            catch (UnauthorizedAccessException)
            {
                return RedirectToAction("DangNhap", "Account", new { area = "" });
            }
            catch (Exception ex)
            {
                // Bóc tách lớp lỗi sâu nhất của Entity Framework / SQL Server
                Exception realError = ex;
                while (realError.InnerException != null)
                {
                    realError = realError.InnerException;
                }

                return View("~/Views/Staff/Profile/Payroll.cshtml", new SalaryDashboardViewModel
                {
                    SystemState = new SystemStateViewModel
                    {
                        HasError = true,
                        ErrorMessage = "Lỗi Database: " + realError.Message
                    }
                });
            }
        }

        #endregion

        #region 2. API: LẤY CHI TIẾT LƯƠNG (Phục vụ truy xuất nhanh bằng AJAX nếu cần)

        [HttpGet("api/employee/payrolls/{id}")]
        public async Task<IActionResult> GetPayrollDetail(int id)
        {
            try
            {
                int maNV = GetCurrentEmployeeId();

                var payroll = await _context.Luongs
                    .AsNoTracking()
                    .FirstOrDefaultAsync(l => l.MaLuong == id);

                if (payroll == null)
                    return NotFound(new { code = "PAYROLL_NOT_FOUND", message = "Không tìm thấy bảng lương" });

                if (payroll.MaNV != maNV)
                {
                    await LogAuditAsync(maNV, "UNAUTHORIZED_PAYROLL_ACCESS_ATTEMPT", id.ToString());
                    return StatusCode(403, new { code = "ACCESS_DENIED", message = "Bạn không có quyền xem dữ liệu này." });
                }

                if (payroll.TrangThai == "MoiTao")
                    return StatusCode(403, new { code = "PAYROLL_NOT_AVAILABLE", message = "Bảng lương này chưa được chốt." });

                var response = new
                {
                    baseSalary = payroll.LuongCoBan,
                    allowances = new List<object>(),
                    deductions = new List<object>(),
                    netSalary = payroll.TongLuong
                };

                if (payroll.PhuCap > 0) response.allowances.Add(new { name = "Phụ cấp", amount = payroll.PhuCap });
                if (payroll.Thuong > 0) response.allowances.Add(new { name = "Thưởng", amount = payroll.Thuong });
                if (payroll.TienOT > 0) response.allowances.Add(new { name = "Làm thêm giờ", amount = payroll.TienOT });
                if (payroll.KhauTru > 0) response.deductions.Add(new { name = "Khấu trừ (Bảo hiểm, Thuế...)", amount = payroll.KhauTru });

                return Ok(response);
            }
            catch (UnauthorizedAccessException)
            {
                return Unauthorized(new { code = "SESSION_EXPIRED", message = "Phiên đăng nhập đã hết hạn." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { code = "SERVER_ERROR", message = ex.Message });
            }
        }

        #endregion

        #region 3. GIAO DIỆN IN PAYSLIP (TẠO PDF)

        [HttpGet]
        public async Task<IActionResult> PrintPayslip(int id)
        {
            try
            {
                int maNV = GetCurrentEmployeeId();

                // Bắt buộc Include(l => l.NhanVien) để hiển thị tên Nhân viên trên phiếu lương
                var payroll = await _context.Luongs
                    .Include(l => l.NhanVien)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(l => l.MaLuong == id);

                if (payroll == null || payroll.MaNV != maNV) return NotFound("Không tìm thấy dữ liệu hoặc không có quyền truy cập.");
                if (payroll.TrangThai == "MoiTao") return StatusCode(403, "Bảng lương chưa được duyệt.");

                // Ghi Log In phiếu lương
                await LogAuditAsync(maNV, "PRINT_PAYSLIP", id.ToString());

                // Trả về View bản in (File PrintPayslip.cshtml không chứa Layout header/footer)
                return View("~/Views/Staff/Profile/PrintPayslip.cshtml", payroll);
            }
            catch (UnauthorizedAccessException)
            {
                return RedirectToAction("DangNhap", "Account", new { area = "" });
            }
            catch (Exception ex)
            {
                return Content("Đã xảy ra lỗi khi tạo bản in: " + ex.Message);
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

        private async Task LogAuditAsync(int userId, string action, string entityId)
        {
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown IP";
            var userAgent = HttpContext.Request.Headers["User-Agent"].ToString();

            // Nếu userAgent quá dài, cắt bớt để tránh lỗi SQL String Truncated
            if (userAgent.Length > 200) userAgent = userAgent.Substring(0, 200);

            var log = new NhatKyHeThong
            {
                NguoiThucHien = $"NV_{userId}",
                TenBang = "Luong",
                HanhDong = action,
                KhoaChinh = entityId, // Đã fix lỗi NULL KhoaChinh
                GiaTriMoi = $"EntityId: {entityId} | IP: {ipAddress} | Device: {userAgent}",
                ThoiGian = DateTime.Now
            };

            _context.NhatKyHeThongs.Add(log);
            await _context.SaveChangesAsync();
        }

        #endregion
    }
}