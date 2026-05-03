using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AirlineTicketManagementSystem.Models
{
    [Table("MayBay")]
    public class MayBay
    {
        [Key]
        [MaxLength(50)]
        public string SoHieuMayBay { get; set; }

        [Required]
        public int MaHangHangKhong { get; set; }

        public int SoGheThuong { get; set; }

        public int SoGheThuongGia { get; set; }

        public int TongSoGhe { get; set; }

        [MaxLength(50)]
        public string TrangThai { get; set; }

        // =========================
        // Navigation Properties
        // =========================

        [ForeignKey("MaHangHangKhong")]
        public HangHangKhong HangHangKhong { get; set; }

        public ICollection<ChuyenBay> ChuyenBays { get; set; }
    }
}