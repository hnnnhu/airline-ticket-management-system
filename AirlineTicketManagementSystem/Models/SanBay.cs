using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AirlineTicketManagementSystem.Models
{
    [Table("SanBay")]
    public class SanBay
    {
        [Key]
        public int MaSanBay { get; set; }

        [Required]
        [MaxLength(200)]
        public string Ten { get; set; }

        [MaxLength(300)]
        public string DiaDiem { get; set; }

        public int SoLuongMayBayToiDa { get; set; }

        public int SoLuongMayBayDuBi { get; set; }

        [MaxLength(100)]
        public string LoaiSanBay { get; set; }
        public string MaIATA { get; set; }

        [MaxLength(50)]
        public string TrangThai { get; set; }

        // =========================
        // Navigation Properties
        // =========================

        // Chuyến bay xuất phát từ sân bay này
        public ICollection<ChuyenBay> ChuyenBayDi { get; set; }

        // Chuyến bay đến sân bay này
        public ICollection<ChuyenBay> ChuyenBayDen { get; set; }
    }
}