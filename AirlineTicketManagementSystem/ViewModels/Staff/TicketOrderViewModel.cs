using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AirlineTicketManagementSystem.ViewModels.Staff
{
    public class TicketOrderViewModel
    {
        public Guid OrderSessionId { get; set; } = Guid.NewGuid();
        public int CurrentStep { get; set; } = 1;

        // BƯỚC 1: TÌM CHUYẾN
        public FlightSearchViewModel Step1_SearchData { get; set; } = new FlightSearchViewModel();

        // BƯỚC 2: XÁC NHẬN CHUYẾN BAY
        public Step2_FlightConfirmVM FlightConfirm { get; set; } = new Step2_FlightConfirmVM();

        // BƯỚC 3: THÔNG TIN HÀNH KHÁCH
        public Step3_PassengerInfoVM PassengerInfo { get; set; } = new Step3_PassengerInfoVM();

        // BƯỚC 4: THANH TOÁN
        // Sửa tên cho khớp với Index.cshtml bạn gửi: Model.Step4_Checkout
        public Step4_CheckoutVM Step4_Checkout { get; set; } = new Step4_CheckoutVM();

        // Bổ sung Step 5: Lưu kết quả sau khi xuất vé thành công
        public Step5_FinalizeVM Step5_FinalResult { get; set; } = new Step5_FinalizeVM();
    }

    #region --- BƯỚC 2: XÁC NHẬN CHUYẾN BAY ---
    public class Step2_FlightConfirmVM
    {
        [Required(ErrorMessage = "Mã chuyến bay không được để trống")]
        public int MaChuyenBay { get; set; }

        [Required(ErrorMessage = "Mã kho vé không được để trống")]
        public int MaKhoVe { get; set; }

        [Required(ErrorMessage = "Số lượng hành khách không hợp lệ")]
        public int TongSoHanhKhach { get; set; }

        public decimal GiaVeCoBanTieuChuan { get; set; }

        // --- Các trường thông tin bổ sung sẽ được Backend tự động điền từ DB ---
        public string TuyenBay { get; set; }
        public string TenHangHangKhong { get; set; }
        public DateTime NgayBay { get; set; }
        public TimeSpan GioBay { get; set; }
        public TimeSpan GioDen { get; set; }
    }
    #endregion

    #region --- BƯỚC 3: THÔNG TIN HÀNH KHÁCH ---
    public class Step3_PassengerInfoVM

    {

        public int? MaKH { get; set; }
        [Required]
        public ContactPersonVM NguoiLienHe { get; set; } = new ContactPersonVM();

        [Required]
        public List<PassengerDetailVM> DanhSachHanhKhach { get; set; } = new List<PassengerDetailVM>();
    }

    public class ContactPersonVM
    {
        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        public string HoTen { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [Phone(ErrorMessage = "Số điện thoại không đúng định dạng")]
        public string SDT { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập Email")]
        [EmailAddress(ErrorMessage = "Email không đúng định dạng")]
        public string Email { get; set; }
    }

    public class PassengerDetailVM
    {
        public int TemporaryId { get; set; }
        public int? MaKHCusToMer { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn danh xưng")]
        public string DanhXung { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập Họ")]
        public string Ho { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập Tên")]
        public string Ten { get; set; }

        public DateTime? NgaySinh { get; set; }
        public string CCCD_Passport { get; set; }
    }
    #endregion

    #region --- BƯỚC 4: THANH TOÁN ---
    public class Step4_CheckoutVM
    {
        public decimal TongTienVeCoBan { get; set; }
        public string MaKhuyenMaiInput { get; set; }
        public decimal SoTienDuocGiam { get; set; }
        public decimal TotalPayable { get; set; }
        [Required] public int PhuongThucThanhToan { get; set; } // 1: Tiền mặt, 2: Chuyển khoản...
        public string GhiChuDonHang { get; set; }
    }
    #endregion

    #region --- BƯỚC 5: KẾT QUẢ XUẤT VÉ ---
    public class Step5_FinalizeVM
    {
        public bool IsSuccess { get; set; }
        public string Message { get; set; }
        public int MaHoaDon { get; set; }
        public string PNRCode { get; set; }
        public DateTime NgayXuatVe { get; set; }

        // --- THÊM CÁC TRƯỜNG LẤY TỪ DATABASE ĐỂ RENDER VÉ ---
        public string TenHangHangKhong { get; set; }
        public string SanBayDi { get; set; }
        public string SanBayDen { get; set; }
        public string GioBay { get; set; }
        public string GioDen { get; set; }
        public string NgayBay { get; set; }
        public string TenHanhKhach { get; set; }
        public string EmailLienHe { get; set; }
        public string CCCD { get; set; }
        public decimal TongThanhToan { get; set; }
    }
    #endregion
}