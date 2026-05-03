using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AirlineTicketManagementSystem.Models
{
    [Table("TaiKhoan")]
    public class TaiKhoan
    {
        [Key]
        [Column("MaTaiKhoan")]
        public int MaTK { get; set; }

        [Required]
        [MaxLength(50)]
        [Column("TenDangNhap")]
        public string Username { get; set; }

        [Required]
        [MaxLength(255)]
        [Column("MatKhau")]
        public string Password { get; set; }

        [Column("Email")]
        public string Email { get; set; }

        [Column("MaVaiTro")]
        public int MaVaiTro { get; set; }

        [Column("TrangThai")]
        public bool TrangThai { get; set; }

        [Column("NgayTao")]
        public DateTime NgayTao { get; set; } = DateTime.Now;


        // Navigation
        [ForeignKey("MaVaiTro")]
        public VaiTro VaiTro { get; set; }


        public NhanVien? NhanVien { get; set; }
        public KhachHang? KhachHang { get; set; }
    }
}