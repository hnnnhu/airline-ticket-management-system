using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AirlineTicketManagementSystem.Models
{
    [Table("ChiTietKhuyenMai")]
    public class ChiTietKhuyenMai
    {


        [Key]
        public int Id { get; set; }

        [Required]
        [Column("MaKM")]
        public int MaKM { get; set; }


        [Required]
        public int MaHangDichVu { get; set; }

        [Required]
        public int MaChuyenBay { get; set; }

        [Required]
        public int MaHangHangKhong { get; set; }

        [Required]
        public int MaHangKH { get; set; }

        [Required]
        [Range(0, 100)]
        public double PhanTramKM { get; set; }

        // =========================
        // Navigation Properties
        // =========================

        [ForeignKey("MaKM")]
        public ChuongTrinhKhuyenMai ChuongTrinhKhuyenMai { get; set; }

        [ForeignKey("MaHangDichVu")]
        public HangDichVu HangDichVu { get; set; }

        [ForeignKey("MaChuyenBay")]
        public ChuyenBay ChuyenBay { get; set; }

        [ForeignKey("MaHangHangKhong")]
        public HangHangKhong HangHangKhong { get; set; }

        [ForeignKey("MaHangKH")]
        public HangKhachHang HangKhachHang { get; set; }
    }
}