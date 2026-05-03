using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AirlineTicketManagementSystem.Models
{
    [Table("ChiTietHoaDon")]
    public class ChiTietHoaDon
    {
        [Key]
        public int MaChiTietHoaDon { get; set; }

        [Required]
        public int MaHoaDon { get; set; }

        [Required]
        public int MaVeKhachHang { get; set; }

        [Required]
        public decimal GiaGoc { get; set; }

        public decimal GiaSauKhuyenMai { get; set; }

        public int? MaKM { get; set; }

        // =========================
        // Navigation Properties
        // =========================

        [ForeignKey("MaHoaDon")]
        public HoaDon HoaDon { get; set; }

        [ForeignKey("MaVeKhachHang")]
        public VeKhachHang VeKhachHang { get; set; }

        [ForeignKey("MaKM")]
        public ChuongTrinhKhuyenMai ChuongTrinhKhuyenMai { get; set; }
    }
}