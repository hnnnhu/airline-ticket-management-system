using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AirlineTicketManagementSystem.Models
{
    [Table("HangHangKhong")]
    public class HangHangKhong
    {
        [Key]
        public int MaHangHangKhong { get; set; }

        [Required]
        [MaxLength(200)]
        public string Ten { get; set; }

        public string MoTa { get; set; }

        [MaxLength(100)]
        public string LoaiHang { get; set; }

        public DateTime NgayBan { get; set; }

        [MaxLength(50)]
        public string TrangThai { get; set; }

        // =========================
        // Navigation Properties
        // =========================

        // Một hãng có nhiều máy bay
        public ICollection<MayBay> MayBays { get; set; }

        // Một hãng có nhiều chuyến bay
        public ICollection<ChuyenBay> ChuyenBays { get; set; }

        // Một hãng có thể áp dụng nhiều khuyến mãi
        public ICollection<ChiTietKhuyenMai> ChiTietKhuyenMais { get; set; }
    }
}