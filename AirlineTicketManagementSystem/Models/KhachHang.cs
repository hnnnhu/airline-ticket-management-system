using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AirlineTicketManagementSystem.Models
{
    [Table("KhachHang")]
    public class KhachHang
    {
        [Key]
        public int MaKH { get; set; }

        [Required]
        public int? MaTaiKhoan { get; set; }

        public int? MaHangKH { get; set; }

        [MaxLength(20)]
        public string SoHoChieu { get; set; }

        [Required]
        [MaxLength(50)]
        public string Ho { get; set; }

        [Required]
        [MaxLength(50)]
        public string Ten { get; set; }

        [MaxLength(10)]
        public string GioiTinh { get; set; }

        public DateTime? NgaySinh { get; set; }

        [MaxLength(100)]
        public string Email { get; set; }

        [MaxLength(12)]
        public string CCCD { get; set; }

        [MaxLength(50)]
        public string QuocTich { get; set; } // VD: "VN", "US"

        public DateTime? NgayHetHanGiayTo { get; set; } // Để validate hạn Passport

        [MaxLength(15)]
        public string SDT { get; set; }

        [MaxLength(200)]
        public string DiaChi { get; set; }

        public int DiemTichLuy { get; set; } = 0;

        [MaxLength(50)]
        public string TrangThai { get; set; }

        // =========================
        // Navigation Properties
        // =========================

        [ForeignKey("MaTaiKhoan")]
        public TaiKhoan TaiKhoan { get; set; }

        [ForeignKey("MaHangKH")]
        public HangKhachHang HangKhachHang { get; set; }

        public ICollection<HoaDon> HoaDons { get; set; }

        public ICollection<VeKhachHang> VeKhachHangs { get; set; }
    }
}