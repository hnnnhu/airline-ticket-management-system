using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AirlineTicketManagementSystem.Models
{
    [Table("HangKhachHang")]
    public class HangKhachHang
    {
        [Key]
        public int MaHangKH { get; set; }

        [Required]
        [MaxLength(100)]
        public string TenHang { get; set; }

        // số điểm tối thiểu để đạt hạng
        public int MucDiem { get; set; }

        [MaxLength(50)]
        public string TrangThai { get; set; }

        // ======================
        // Navigation Properties
        // ======================

        // Một hạng có nhiều khách hàng
        public ICollection<KhachHang> KhachHangs { get; set; }

        // Một hạng có thể áp dụng nhiều khuyến mãi
        public ICollection<ChiTietKhuyenMai> ChiTietKhuyenMais { get; set; }
    }
}