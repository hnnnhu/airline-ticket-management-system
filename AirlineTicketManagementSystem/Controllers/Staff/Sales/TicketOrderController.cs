using AirlineTicketManagementSystem.Data;
using AirlineTicketManagementSystem.Enums;
using AirlineTicketManagementSystem.Models;
using AirlineTicketManagementSystem.Services;
using AirlineTicketManagementSystem.ViewModels.Staff;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace AirlineTicketManagementSystem.Controllers.Staff.Sales
{
    [Area("Staff")]
    public class TicketOrderController : Controller
    {
        private readonly AppDbContext _context;
        private readonly EmailService _emailService;

        public TicketOrderController(AppDbContext context, EmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        // ===============================================
        // KHỞI TẠO TRANG (GET) - Load data danh mục
        // ===============================================
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new TicketOrderViewModel();

            model.Step1_SearchData.ListSanBay = await _context.SanBays
                .Where(x => x.TrangThai == "Active" || x.TrangThai == "Hoạt động")
                .Select(x => new SelectListItem { Value = x.MaSanBay.ToString(), Text = $"{x.Ten} ({x.MaIATA})" })
                .ToListAsync();

            model.Step1_SearchData.ListHangDichVu = await _context.HangDichVus
                .Select(x => new SelectListItem { Value = x.MaHangDichVu.ToString(), Text = x.TenHang })
                .ToListAsync();

            model.Step1_SearchData.ListHangHangKhong = await _context.HangHangKhongs
                .Select(x => new SelectListItem { Value = x.MaHangHangKhong.ToString(), Text = x.Ten })
                .ToListAsync();

            model.Step1_SearchData.Request.NgayDi = DateTime.Today.AddDays(1);

            return View("~/Views/Staff/Sales/TicketOrder/Create/Index.cshtml", model);
        }

        // ===============================================
        // THỰC THI TOÀN BỘ FLOW TRONG 1 TRANSACTION
        // Nhận gói Data tổng hợp từ Frontend khi bấm Xác Nhận Cuối Cùng
        // ===============================================
        [HttpPost]
        public async Task<IActionResult> ConfirmBooking([FromBody] TicketOrderViewModel orderData)
        {
            // 1. Validate dữ liệu đầu vào cơ bản
            if (orderData?.FlightConfirm == null || orderData.FlightConfirm.MaChuyenBay == 0)
                return Json(new { success = false, message = "Thiếu thông tin chuyến bay." });

            if (orderData.PassengerInfo == null || !orderData.PassengerInfo.DanhSachHanhKhach.Any())
                return Json(new { success = false, message = "Vui lòng cung cấp danh sách hành khách." });

            // ========================================================
            // 2. LẤY ID NHÂN VIÊN ĐANG ĐĂNG NHẬP 
            // ========================================================
            int maNVThucTe = 130; // <--- ĐANG ÉP CỨNG ĐỂ TEST, SAU NÀY MỞ COMMENT Ở DƯỚI RA

            /* [ĐÃ ĐÓNG BĂNG ĐỂ TEST]
            var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.IsNullOrEmpty(userIdString) && int.TryParse(userIdString, out int parsedId))
            {
                maNVThucTe = parsedId;
            }
            else
            {
                return Json(new { success = false, message = "Phiên làm việc hết hạn hoặc không xác định được nhân viên. Vui lòng đăng nhập lại!" });
            }
            *
            */

            int maKhachVangLai = 1;

            // Bắt đầu Transaction bảo vệ Data
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // 3. Kiểm tra tồn kho vé
                var khoVe = await _context.KhoVes.FirstOrDefaultAsync(k => k.MaKhoVe == orderData.FlightConfirm.MaKhoVe);
                int countPax = orderData.PassengerInfo.DanhSachHanhKhach.Count;

                if (khoVe == null || (khoVe.TongVe - khoVe.VeDaBan) < countPax)
                    return Json(new { success = false, message = "Rất tiếc, chuyến bay vừa hết chỗ trống!" });

                // ========================================================
                // 4. TẠO ĐƠN HÀNG (HÓA ĐƠN) VỚI MaKH = NULL
                // ========================================================


                string pnrCode = "AG" + new Random().Next(100000, 999999).ToString();
                var newHoaDon = new HoaDon
                {
                    MaKH = null, // <--- BÂY GIỜ ĐỂ NULL THOẢI MÁI
                    MaNV = maNVThucTe,
                    NgayLapHoaDon = DateTime.Now,
                    TongTien = orderData.Step4_Checkout.TotalPayable,
                    ThanhTien = orderData.Step4_Checkout.TotalPayable,
                    PhuongThucThanhToan = orderData.Step4_Checkout.PhuongThucThanhToan == 1 ? "Tiền mặt" : "Chuyển khoản",
                    TrangThai = "Đã thanh toán",
                    PNR = pnrCode
                };
                _context.HoaDons.Add(newHoaDon);
                await _context.SaveChangesAsync();

                // ========================================================
                // TẠO VÉ KHÁCH HÀNG (GÁN MaKhachHang = null)
                // ========================================================
                foreach (var passengerVM in orderData.PassengerInfo.DanhSachHanhKhach)
                {
                    // Lấy vé trống và "kéo" theo thông tin KhoVe và HangDichVu
                    var veTrong = await _context.Ves
                        .Include(v => v.KhoVe) // Kết nối sang KhoVe
                            .ThenInclude(k => k.HangDichVu) // Từ KhoVe kết nối tiếp sang HangDichVu
                        .FirstOrDefaultAsync(v => v.MaKhoVe == khoVe.MaKhoVe && v.TrangThai == (int)TrangThaiVe.Available);

                    veTrong.TrangThai = TrangThaiVe.Sold;
                    _context.Ves.Update(veTrong);

                    var veKhachHang = new VeKhachHang
                    {
                        MaKhachHang = null, // <--- BÂY GIỜ ĐỂ NULL THOẢI MÁI
                        MaVe = veTrong.MaVe,
                        TrangThai = "Đã xuất vé"
                    };
                    _context.VeKhachHangs.Add(veKhachHang);
                    await _context.SaveChangesAsync();

                    _context.ChiTietHoaDons.Add(new ChiTietHoaDon
                    {
                        MaHoaDon = newHoaDon.MaHoaDon,
                        MaVeKhachHang = veKhachHang.MaVeKhachHang,
                        GiaGoc = orderData.FlightConfirm.GiaVeCoBanTieuChuan,
                        GiaSauKhuyenMai = orderData.FlightConfirm.GiaVeCoBanTieuChuan
                    });

                    khoVe.VeDaBan += 1;
                }

                // Cập nhật kho vé
                _context.KhoVes.Update(khoVe);
                await _context.SaveChangesAsync();

                // Chốt Transaction
                await transaction.CommitAsync();

                // ========================================================
                // 6. CHUẨN BỊ DỮ LIỆU TRẢ VỀ FRONTEND
                // ========================================================

                var finalResult = new Step5_FinalizeVM
                {
                    IsSuccess = true,
                    MaHoaDon = newHoaDon.MaHoaDon,
                    PNRCode = pnrCode,
                    NgayXuatVe = DateTime.Now,
                    Message = "Chúc mừng! Vé của bạn đã được xuất thành công."
                };

                // Gửi email nền (vẫn gửi được vì lấy từ thông tin liên hệ do nhân viên nhập vào)
                SendConfirmationEmailAsync(orderData, pnrCode);

                return Json(new { success = true, data = finalResult });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();

                // In lỗi chi tiết
                string errorMsg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Json(new { success = false, message = "Lỗi Database: " + errorMsg });
            }
        }
        // ===============================================
        // HELPER METHOD: GỬI MAIL
        // ===============================================
        private void SendConfirmationEmailAsync(TicketOrderViewModel model, string pnr)
        {
            try
            {
                string customerEmail = model.PassengerInfo.NguoiLienHe.Email;
                string customerName = model.PassengerInfo.NguoiLienHe.HoTen;
                string subject = $"[AeroGate] Xác nhận đặt vé thành công - Mã đặt chỗ: {pnr}";
                string body = $@"
                    <div style='font-family: Arial, sans-serif; line-height: 1.6; color: #333;'>
                        <h2 style='color: #2563eb;'>Xác nhận đặt vé thành công!</h2>
                        <p>Chào bạn <b>{customerName}</b>,</p>
                        <p>Cảm ơn bạn đã sử dụng dịch vụ của <b>AeroGate</b>. Chuyến bay đã được xác nhận thành công.</p>
                        <div style='background: #f1f5f9; padding: 20px; border-radius: 12px; border: 1px solid #e2e8f0;'>
                            <p style='margin: 0;'>Mã đặt chỗ (PNR): <span style='font-size: 20px; color: #e11d48; font-weight: bold;'>{pnr}</span></p>
                            <hr style='border: 0; border-top: 1px solid #cbd5e1; margin: 15px 0;'>
                            <p><b>Hành trình:</b> {model.FlightConfirm.TuyenBay}</p>
                            <p><b>Ngày khởi hành:</b> {model.FlightConfirm.NgayBay:dd/MM/yyyy}</p>
                            <p><b>Giờ bay:</b> {model.FlightConfirm.GioBay:hh\:mm}</p>
                        </div>
                    </div>";

                _ = Task.Run(() => _emailService.SendTicketConfirmationAsync(customerEmail, subject, body));
            }
            catch (Exception ex)
            {
                // Log lỗi email ở hệ thống giám sát (Elmah, Serilog...) thay vì console
                Console.WriteLine("Lỗi gửi mail: " + ex.Message);
            }
        }
    }
}