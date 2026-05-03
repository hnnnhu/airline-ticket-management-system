using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AirlineTicketManagementSystem.Models
{
    [Table("KhoVe")]
    public class KhoVe
    {
        [Key]
        public int MaKhoVe { get; set; }

        [Required]
        public int MaChuyenBay { get; set; }

        [Required]
        public int MaHangDichVu { get; set; }

        // Thêm giá cơ bản của hạng vé này
        [Column(TypeName = "decimal(18,2)")]
        public decimal GiaVeCoBan { get; set; }

        public int TongVe { get; set; }

        public int VeDaBan { get; set; }

        public DateTime NgayCapNhat { get; set; }



        [MaxLength(50)]
        public string TrangThai { get; set; }

        // =========================
        // Navigation Properties
        // =========================

        [ForeignKey("MaChuyenBay")]
        public ChuyenBay ChuyenBay { get; set; }

        [ForeignKey("MaHangDichVu")] // <--- BẮT BUỘC CÓ DÒNG NÀY để EF không tự đoán tên cột
                                     // 2. Navigation Property (Để EF Join bảng)
        public virtual HangDichVu? HangDichVu { get; set; } = default!;

        public ICollection<Ve> Ves { get; set; }

        public ICollection<ChiTietPhieuNhap> ChiTietPhieuNhaps { get; set; }
    }
}