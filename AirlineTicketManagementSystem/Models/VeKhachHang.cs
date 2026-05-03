using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AirlineTicketManagementSystem.Models
{
    [Table("VeKhachHang")]
    public class VeKhachHang
    {
        [Key]
        public int MaVeKhachHang { get; set; }

        [Required]
        public int? MaKhachHang { get; set; }

        [Required]
        public int MaVe { get; set; }

        // số kg hành lý
        public int HanhLy { get; set; }

        [MaxLength(50)]
        public string TrangThai { get; set; }

        // =========================
        // Navigation Properties
        // =========================

        [ForeignKey("MaKhachHang")]
        public KhachHang KhachHang { get; set; }

        [ForeignKey("MaVe")]
        public Ve Ve { get; set; }

        public ICollection<ChiTietHoaDon> ChiTietHoaDons { get; set; }
    }
}