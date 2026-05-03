using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http; // Bắt buộc cho Session
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.Models;
using AirlineTicketManagementSystem.Enums;
using AirlineTicketManagementSystem.ViewModels;

namespace AirlineTicketManagementSystem.Controllers.Staff
{
    [Area("Staff")]
    // [Authorize] // Mở ra khi bạn đã áp dụng Authentication
    public class LeaveController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public LeaveController(AppDbContext context, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }

        // Hàm hỗ trợ: Lấy ID từ Session giống bên chấm công
        private int? GetCurrentEmployeeId()
        {
            return HttpContext.Session.GetInt32("MaNhanVien");
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            // 1. Kiểm tra đăng nhập
            var maNV = GetCurrentEmployeeId();
            if (!maNV.HasValue)
            {
                // Thay đổi tên Controller "TaiKhoan" cho đúng với luồng Đăng nhập của bạn
                return RedirectToAction("DangNhap", "TaiKhoan", new { area = "" });
            }

            int currentMaNV = maNV.Value;

            // 2. Nạp dữ liệu
            var viewModel = new LeavePageViewModel
            {
                QuotaSummary = await GetQuotaAsync(currentMaNV),
                RecentRequests = await GetHistoryAsync(currentMaNV),
                LeaveForm = await PrepareLeaveFormAsync(currentMaNV)
            };

            return View("~/Views/Staff/Profile/Leave.cshtml", viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitLeave([Bind(Prefix = "LeaveForm")] CreateLeaveRequestViewModel model)
        {
            // 1. Kiểm tra đăng nhập
            var maNV = GetCurrentEmployeeId();
            if (!maNV.HasValue)
            {
                return RedirectToAction("DangNhap", "TaiKhoan", new { area = "" });
            }
            int currentMaNV = maNV.Value;

            // =========================================================================
            // 2. FIX LỖI TÀNG HÌNH: Đã thêm tiền tố "LeaveForm." để khớp với View
            // =========================================================================
            ModelState.Remove("LeaveForm.SoNgayNghi");

            if (!model.NghiNuaNgay)
            {
                ModelState.Remove("LeaveForm.BuoiNghi");
            }
            if (model.LoaiNghi != LoaiNghiPhep.NghiOm)
            {
                ModelState.Remove("LeaveForm.FileDinhKem");
            }

            // 3. Tính số ngày
            decimal calculatedDays = CalculateLeaveDays(model.NgayBatDau, model.NgayKetThuc, model.NghiNuaNgay);

            // Kiểm tra Quota phép năm
            if (ModelState.IsValid && model.LoaiNghi == LoaiNghiPhep.NghiPhepNam)
            {
                var quota = await GetQuotaAsync(currentMaNV);
                if (quota.ConLai < calculatedDays)
                {
                    // Chú ý: AddModelError cũng phải có tiền tố "LeaveForm."
                    ModelState.AddModelError("LeaveForm.NgayKetThuc", $"Số ngày nghỉ ({calculatedDays} ngày) vượt quá số phép năm còn lại ({quota.ConLai} ngày).");
                }
            }

            // 4. Nếu có lỗi -> Trả lại View
            if (!ModelState.IsValid)
            {
                var wrapperModel = new LeavePageViewModel
                {
                    QuotaSummary = await GetQuotaAsync(currentMaNV),
                    RecentRequests = await GetHistoryAsync(currentMaNV),
                    LeaveForm = model
                };

                var prepareData = await PrepareLeaveFormAsync(currentMaNV);
                wrapperModel.LeaveForm.TenNguoiDuyet = prepareData.TenNguoiDuyet;
                wrapperModel.LeaveForm.MaNguoiDuyet = prepareData.MaNguoiDuyet;
                wrapperModel.LeaveForm.SoNgayNghi = calculatedDays;

                return View("~/Views/Staff/Profile/Leave.cshtml", wrapperModel);
            }

            // =========================================================================
            // 5. XỬ LÝ FILE & LƯU VÀO DATABASE
            // =========================================================================
            string fileUrl = null;
            if (model.FileDinhKem != null && model.LoaiNghi == LoaiNghiPhep.NghiOm)
            {
                string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "leaves");
                Directory.CreateDirectory(uploadsFolder);

                string uniqueFileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(model.FileDinhKem.FileName);
                string filePathObj = Path.Combine(uploadsFolder, uniqueFileName);

                using (var fileStream = new FileStream(filePathObj, FileMode.Create))
                {
                    await model.FileDinhKem.CopyToAsync(fileStream);
                }
                fileUrl = "/uploads/leaves/" + uniqueFileName;
            }

            string finalLyDo = model.NghiNuaNgay
                ? $"[Nghỉ nửa ngày - {model.BuoiNghi}] {model.LyDo}"
                : model.LyDo;

            var donNghiPhep = new DonNghiPhep
            {
                MaNV = currentMaNV,
                NgayBatDau = model.NgayBatDau,
                NgayKetThuc = model.NgayKetThuc,
                SoNgayNghi = calculatedDays,
                LoaiNghi = model.LoaiNghi,
                LyDo = finalLyDo,
                TrangThai = TrangThaiDonNghiPhep.ChoDuyet,
                NgayTaoDon = DateTime.Now,

                // Nếu bạn đã chạy Migration sửa lỗi DB rồi thì để null. 
                // Nếu chưa chạy, hãy sửa dòng dưới thành: PhanHoiCuaQuanLy = "" 
                MaNVDuyet = null,
                PhanHoiCuaQuanLy = null
            };

            _context.DonNghiPheps.Add(donNghiPhep);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Đơn nghỉ phép của bạn đã được gửi thành công!";
            return RedirectToAction(nameof(Index));
        }

        // =========================================================================
        // CÁC HÀM HỖ TRỢ BÊN DƯỚI KHÔNG THAY ĐỔI
        // =========================================================================

        private decimal CalculateLeaveDays(DateTime start, DateTime end, bool isHalfDay)
        {
            if (isHalfDay) return 0.5m;
            return (decimal)((end.Date - start.Date).Days + 1);
        }

        private async Task<LeaveQuotaViewModel> GetQuotaAsync(int maNV)
        {
            int currentYear = DateTime.Now.Year;
            var usedLeaves = await _context.DonNghiPheps
                .Where(d => d.MaNV == maNV
                         && d.LoaiNghi == LoaiNghiPhep.NghiPhepNam
                         && d.NgayBatDau.Year == currentYear
                         && d.TrangThai == TrangThaiDonNghiPhep.DaDuyet)
                .SumAsync(d => d.SoNgayNghi);

            return new LeaveQuotaViewModel
            {
                DaDung = usedLeaves,
                NamHienTai = currentYear
            };
        }

        private async Task<List<LeaveRequestHistoryViewModel>> GetHistoryAsync(int maNV)
        {
            return await _context.DonNghiPheps
                .Where(d => d.MaNV == maNV)
                .OrderByDescending(d => d.NgayTaoDon)
                .Take(5)
                .Select(d => new LeaveRequestHistoryViewModel
                {
                    MaDonNghiPhep = d.MaDonNghiPhep,
                    NgayBatDau = d.NgayBatDau,
                    NgayKetThuc = d.NgayKetThuc,
                    SoNgayNghi = d.SoNgayNghi,
                    LoaiNghi = d.LoaiNghi,
                    TrangThai = d.TrangThai
                })
                .ToListAsync();
        }

        private async Task<CreateLeaveRequestViewModel> PrepareLeaveFormAsync(int maNV)
        {
            var form = new CreateLeaveRequestViewModel();

            form.MaNguoiDuyet = 0;
            form.TenNguoiDuyet = "Ban Quản lý / Bộ phận Nhân sự";

            form.NgayBatDau = DateTime.Today;
            form.NgayKetThuc = DateTime.Today;

            return await Task.FromResult(form);
        }
    }
}