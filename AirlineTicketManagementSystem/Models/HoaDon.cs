using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AirlineTicketManagementSystem.Models
{
    [Table("HoaDon")]
    public class HoaDon
    {
        [Key]
        public int MaHoaDon { get; set; }

        [Required]
        public int? MaKH { get; set; }

        [Required]
        public int MaNV { get; set; }

        public DateTime NgayLapHoaDon { get; set; }

        public decimal TongTien { get; set; }

        public decimal TongTienKM { get; set; }

        public decimal ThanhTien { get; set; }

        [Required]
        [MaxLength(10)]
        public string PNR { get; set; } // Mã đặt chỗ Hàng không (VD: PNR69X)

        [MaxLength(50)]
        public string PhuongThucThanhToan { get; set; } // Cash, BankTransfer, Hold

        [MaxLength(50)]
        public string TrangThai { get; set; }

        // =========================
        // Navigation Properties
        // =========================

        [ForeignKey("MaKH")]
        public KhachHang KhachHang { get; set; }

        [ForeignKey("MaNV")]
        public NhanVien NhanVien { get; set; }

        public ICollection<ChiTietHoaDon> ChiTietHoaDons { get; set; }
    }
}