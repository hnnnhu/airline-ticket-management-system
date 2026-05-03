using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AirlineTicketManagementSystem.Models
{
    [Table("PhanQuyen")]
    public class PhanQuyen
    {
        [Key, Column(Order = 0)]
        public int MaVaiTro { get; set; }

        [Key, Column(Order = 1)]
        public int MaChucNang { get; set; }

        // Bổ sung các cột quyền hạn
        public bool Xem { get; set; }
        public bool Them { get; set; }
        public bool Sua { get; set; }
        public bool Xoa { get; set; }

        // Navigation Properties
        [ForeignKey("MaVaiTro")]
        public virtual VaiTro VaiTro { get; set; }

        [ForeignKey("MaChucNang")]
        public virtual ChucNang ChucNang { get; set; }
    }
}