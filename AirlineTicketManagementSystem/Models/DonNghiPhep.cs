using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AirlineTicketManagementSystem.Enums; // Thêm dòng này để gọi Enum

namespace AirlineTicketManagementSystem.Models
{
    [Table("DonNghiPhep")]
    public class DonNghiPhep
    {
        [Key]
        public int MaDonNghiPhep { get; set; }

        [Required]
        public int MaNV { get; set; }

        [Required]
        [Column(TypeName = "date")]
        public DateTime NgayBatDau { get; set; }

        [Required]
        [Column(TypeName = "date")]
        public DateTime NgayKetThuc { get; set; }

        // Dùng decimal để hỗ trợ nhân viên xin nghỉ nửa ngày (Ví dụ: 0.5, 1.5 ngày)
        [Required]
        [Column(TypeName = "decimal(5,1)")]
        public decimal SoNgayNghi { get; set; }

        [Required]
        // Đã chuyển sang dùng Enum LoaiNghiPhep
        public LoaiNghiPhep LoaiNghi { get; set; }

        [Required]
        [MaxLength(500)]
        public string LyDo { get; set; }

        public DateTime NgayTaoDon { get; set; } = DateTime.Now;

        [Required]
        // Đã chuyển sang dùng Enum TrangThaiDonNghiPhep với giá trị mặc định là ChoDuyet
        public TrangThaiDonNghiPhep TrangThai { get; set; } = TrangThaiDonNghiPhep.ChoDuyet;

        public DateTime? NgayDuyet { get; set; }

        public int? MaNVDuyet { get; set; }

        [MaxLength(500)]
        // Quản lý ghi chú lý do từ chối hoặc yêu cầu nhân viên sửa lại đơn
        public string? PhanHoiCuaQuanLy { get; set; }

        // ======================
        // Navigation Properties
        // ======================

        [ForeignKey("MaNV")]
        public NhanVien NhanVien { get; set; }

        [ForeignKey("MaNVDuyet")]
        public NhanVien NhanVienDuyet { get; set; }

        // Mối quan hệ 1-N: 1 Đơn nghỉ phép khi được duyệt sẽ sinh ra nhiều dòng Chấm công
        // Ví dụ: Nghỉ 3 ngày (Thứ 2, 3, 4) sẽ tạo ra 3 record trong bảng ChamCong gắn với đơn này
        public ICollection<ChamCong> ChiTietChamCongs { get; set; }
    }
}