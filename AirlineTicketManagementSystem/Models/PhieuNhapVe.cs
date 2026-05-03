using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AirlineTicketManagementSystem.Models
{
    [Table("PhieuNhapVe")]
    public class PhieuNhapVe
    {
        [Key]
        public int MaPhieuNhap { get; set; }

        [Required]
        public int MaNV { get; set; }

        [Required]
        public DateTime NgayNhap { get; set; }

        [MaxLength(500)]
        public string GhiChu { get; set; }

        [MaxLength(50)]
        public string TrangThai { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TongTien { get; set; }

        // ======================
        // Navigation Properties
        // ======================

        [ForeignKey("MaNV")]
        public NhanVien NhanVien { get; set; }

        public ICollection<ChiTietPhieuNhap> ChiTietPhieuNhaps { get; set; }
    }
}