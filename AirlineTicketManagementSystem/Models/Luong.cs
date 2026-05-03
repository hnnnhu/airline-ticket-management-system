using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AirlineTicketManagementSystem.Models
{
    [Table("Luong")]
    public class Luong
    {
        [Key]
        public int MaLuong { get; set; }

        [Required]
        public int MaNV { get; set; }

        [Required]
        public int Thang { get; set; }

        [Required]
        public int Nam { get; set; }

        // ==========================================
        // 1. THÔNG SỐ NGÀY CÔNG (Lấy từ bảng ChamCong)
        // ==========================================

        [Column(TypeName = "decimal(5,2)")]
        public decimal SoNgayCongChuan { get; set; } // Ngày công quy định của tháng (VD: 22, 24, 26 ngày)

        [Column(TypeName = "decimal(5,2)")]
        public decimal SoNgayDiLam { get; set; } // Tổng ngày đi làm thực tế (Trạng thái: HopLe, NuaNgay...)

        [Column(TypeName = "decimal(5,2)")]
        public decimal SoNgayNghiCoLuong { get; set; } // Tổng ngày nghỉ phép năm, nghỉ lễ (Trạng thái: NghiPhepCoLuong, NghiLe)

        [Column(TypeName = "decimal(5,2)")]
        public decimal SoNgayNghiKhongLuong { get; set; } // Tổng ngày xin nghỉ không lương (Trạng thái: NghiPhepKhongLuong)

        [Column(TypeName = "decimal(5,2)")]
        public decimal SoNgayVangMat { get; set; } // Tổng ngày tự ý nghỉ, không check-in (Trạng thái: VangMat)

        public int SoLanDiTreVeSom { get; set; } = 0; // Đếm số lần đi trễ/về sớm để tính phạt chuyên cần (nếu có)

        // ==========================================
        // 2. THÔNG SỐ OT (Làm thêm giờ)
        // ==========================================

        [Column(TypeName = "decimal(5,2)")]
        public decimal TongGioOT { get; set; } = 0; // Tổng số giờ OT thực tế

        [Column(TypeName = "decimal(18,2)")]
        public decimal TienOT { get; set; } = 0; // Tiền OT sau khi nhân hệ số

        // ==========================================
        // 3. CÁC KHOẢN THU NHẬP & KHẤU TRỪ
        // ==========================================

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal LuongCoBan { get; set; } // Mức lương thỏa thuận trên hợp đồng

        [Column(TypeName = "decimal(18,2)")]
        public decimal PhuCap { get; set; } = 0; // Phụ cấp ăn trưa, đi lại, trách nhiệm...

        [Column(TypeName = "decimal(18,2)")]
        public decimal Thuong { get; set; } = 0; // Thưởng KPI, thưởng nóng...

        [Column(TypeName = "decimal(18,2)")]
        public decimal TienPhepChuaNghi { get; set; } = 0; // Tiền thanh toán phép tồn (Lấy từ NghiPhepNam.SoNgayPhepDaThanhToan x Lương 1 ngày)

        [Column(TypeName = "decimal(18,2)")]
        public decimal KhauTru { get; set; } = 0; // Trừ tiền đi trễ, vắng mặt, bảo hiểm (BHXH, BHYT), thuế TNCN...

        [Column(TypeName = "decimal(18,2)")]
        public decimal TongLuong { get; set; } // Tổng thực lãnh (Net Income)

        // ==========================================
        // 4. THÔNG TIN QUẢN LÝ
        // ==========================================

        public DateTime NgayTinhLuong { get; set; } = DateTime.Now;

        [MaxLength(50)]
        public string TrangThai { get; set; } = "MoiTao"; // Các trạng thái: "MoiTao" (Nháp), "DaChot" (HR đã khóa), "DaThanhToan" (Đã chuyển khoản)

        [MaxLength(500)]
        public string GhiChu { get; set; } // Ghi chú thêm cho kỳ lương này (VD: "Truy thu tiền phạt tháng trước")

        // ==========================================
        // Navigation Properties
        // ==========================================

        [ForeignKey("MaNV")]
        public NhanVien NhanVien { get; set; }
    }
}