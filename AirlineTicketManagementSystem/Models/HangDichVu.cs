using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AirlineTicketManagementSystem.Models
{
    [Table("HangDichVu")]
    public class HangDichVu
    {
        [Key]
        public int MaHangDichVu { get; set; }

        [Required]
        [StringLength(100)]
        public string TenHang { get; set; }

        [StringLength(500)]
        public string MoTa { get; set; }

        // ======================
        // Navigation Properties
        // ======================

        public ICollection<Ve> Ves { get; set; }
        public ICollection<ChiTietKhuyenMai> ChiTietKhuyenMais { get; set; }
    }
}