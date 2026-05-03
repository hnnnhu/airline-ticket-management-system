using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AirlineTicketManagementSystem.Models
{
    [Table("ChucNang")]
    public class ChucNang
    {
        [Key]
        public int MaChucNang { get; set; }

        [Required]
        [MaxLength(150)]
        public string Ten { get; set; }

        public string? MoTa { get; set; } // Thêm dòng này vào class ChucNang

        // ======================
        // Navigation Property
        // ======================

        public ICollection<PhanQuyen> PhanQuyens { get; set; }
    }
}