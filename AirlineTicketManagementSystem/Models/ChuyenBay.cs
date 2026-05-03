using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AirlineTicketManagementSystem.Models
{
    [Table("ChuyenBay")]
    public class ChuyenBay
    {
        [Key]
        public int MaChuyenBay { get; set; }

        [Required]
        public int MaSanBayDi { get; set; }

        [Required]
        public int MaSanBayDen { get; set; }

        [Required]
        public int MaHangHangKhong { get; set; }

        [Required]
        public string SoHieuMayBay { get; set; }

        [Required]
        [MaxLength(200)]
        public string Ten { get; set; }

        public TimeSpan GioBay { get; set; }

        public TimeSpan GioDen { get; set; }

        public DateTime NgayBay { get; set; }

        public double PhanTramHoanTien { get; set; }

        public string TrangThai { get; set; }

        // =========================
        // Navigation Properties
        // =========================

        [ForeignKey("MaSanBayDi")]
        public SanBay SanBayDi { get; set; }

        [ForeignKey("MaSanBayDen")]
        public SanBay SanBayDen { get; set; }

        [ForeignKey("MaHangHangKhong")]
        public HangHangKhong HangHangKhong { get; set; }

        [ForeignKey("SoHieuMayBay")]
        public MayBay MayBay { get; set; }

        // Một chuyến bay có nhiều kho vé
        public ICollection<KhoVe> KhoVes { get; set; }

        // Một chuyến bay có thể có nhiều khuyến mãi
        public ICollection<ChiTietKhuyenMai> ChiTietKhuyenMais { get; set; }
    }
}