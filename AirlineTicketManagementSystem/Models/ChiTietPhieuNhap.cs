using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AirlineTicketManagementSystem.Models
{
    [Table("ChiTietPhieuNhap")]
    public class ChiTietPhieuNhap
    {
        [Key, Column(Order = 0)]
        public int MaPhieuNhap { get; set; }

        [Key, Column(Order = 1)]
        public int MaKhoVe { get; set; }

        [Required]
        public int SoLuong { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal DonGia { get; set; }

        // Tính toán
        [NotMapped]
        public decimal ThanhTien => SoLuong * DonGia;

        // =========================
        // Navigation Properties
        // =========================

        [ForeignKey("MaPhieuNhap")]
        public PhieuNhapVe PhieuNhapVe { get; set; }

        [ForeignKey("MaKhoVe")]
        public KhoVe KhoVe { get; set; }
    }
}