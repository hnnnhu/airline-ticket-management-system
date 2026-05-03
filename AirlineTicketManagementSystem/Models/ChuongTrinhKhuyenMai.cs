using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AirlineTicketManagementSystem.Models
{
    [Table("ChuongTrinhKhuyenMai")]
    public class ChuongTrinhKhuyenMai
    {
        [Key]
        public int MaKM { get; set; }

        [Required]
        [MaxLength(200)]
        public string Ten { get; set; }

        public string NoiDung { get; set; }

        [Required]
        public DateTime NgayBatDau { get; set; }

        [Required]
        public DateTime NgayKetThuc { get; set; }

        [Required]
        [MaxLength(50)]
        public string TrangThai { get; set; }

        public int? TongGioiHan { get; set; } // Tổng số lần được phép dùng (null nếu không giới hạn)
        public int SoLanDaSuDung { get; set; } = 0;

        // Relationship
        public ICollection<ChiTietKhuyenMai> ChiTietKhuyenMais { get; set; }
    }
}