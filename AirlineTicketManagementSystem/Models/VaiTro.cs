using AirlineTicketManagementSystem.Enums;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AirlineTicketManagementSystem.Models
{
    [Table("VaiTro")]
    public class VaiTro
    {
        [Key]
        public int MaVaiTro { get; set; }

        [Required]
        [MaxLength(100)]
        public string TenVaiTro { get; set; }

        [MaxLength(50)]
        public TrangThaiVaiTro TrangThai { get; set; }

        public string? MoTa { get; set; }

        // ======================
        // Navigation Properties
        // ======================

        public ICollection<TaiKhoan> TaiKhoans { get; set; }

        public ICollection<PhanQuyen> PhanQuyens { get; set; }
    }
}