using AirlineTicketManagementSystem.Models;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AirlineTicketManagementSystem.Enums;

[Table("Ve")]
public class Ve
{
    [Key]
    public int MaVe { get; set; }

    [Required]
    [MaxLength(10)]
    public string SoGhe { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TienThue { get; set; }

    public TrangThaiVe TrangThai { get; set; } = TrangThaiVe.Available;

    [Required]
    public int MaKhoVe { get; set; }

    [ForeignKey("MaKhoVe")]
    public virtual KhoVe KhoVe { get; set; }

    public virtual ICollection<VeKhachHang> VeKhachHangs { get; set; }

    [NotMapped]
    public string TrangThaiDisplay
    {
        get
        {
            return TrangThai switch
            {
                TrangThaiVe.Available => "Còn trống",
                TrangThaiVe.Reserved => "Đã đặt",
                TrangThaiVe.Sold => "Đã bán",
                _ => "Không xác định"
            };
        }
    }
}