using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AirlineTicketManagementSystem.Enums;

namespace AirlineTicketManagementSystem.Models
{
    [Table("ChamCong")]
    public class ChamCong
    {
        [Key]
        public int MaChamCong { get; set; }

        [Required]
        public int MaNV { get; set; }

        public int? MaDonNghiPhep { get; set; }

        [Required]
        [Column(TypeName = "date")]
        public DateTime NgayLamViec { get; set; }

        // Thời gian thực tế nhân viên tương tác trên website
        public TimeSpan? GioVao { get; set; }
        public TimeSpan? GioRa { get; set; }

        [Required]
        public TrangThaiChamCong TrangThai { get; set; }

        // ======================
        // KIỂM SOÁT CHẤM CÔNG ONLINE
        // ======================
        [MaxLength(50)]
        public string DiaChiIP { get; set; }

        [MaxLength(255)]
        public string ThietBi { get; set; }

        // ======================
        // LƯU TRỮ LÀM THÊM GIỜ (OT)
        // ======================
        [Column(TypeName = "decimal(5,2)")]
        public decimal SoGioOT { get; set; } = 0;

        [Column(TypeName = "decimal(4,2)")]
        public decimal HeSoOT { get; set; } = 1.0m;

        [MaxLength(255)]
        public string? GhiChu { get; set; }

        // ======================
        // Navigation Properties
        // ======================
        [ForeignKey("MaNV")]
        public NhanVien NhanVien { get; set; }

        [ForeignKey("MaDonNghiPhep")]
        public DonNghiPhep DonNghiPhep { get; set; }
    }
}