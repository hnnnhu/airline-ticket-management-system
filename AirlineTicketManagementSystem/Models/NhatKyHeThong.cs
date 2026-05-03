using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AirlineTicketManagementSystem.Models
{
    public class NhatKyHeThong
    {
        [Key]
        public int Id { get; set; }
        public string TenBang { get; set; }      // Ví dụ: NhanVien, HoaDon
        public string HanhDong { get; set; }    // Ví dụ: Thêm, Sửa, Xóa
        public string NguoiThucHien { get; set; } // Tên đăng nhập hoặc MaTK
        public DateTime ThoiGian { get; set; }  // DateTime.Now
        public string KhoaChinh { get; set; }    // ID của dòng bị tác động
        // Dữ liệu trước khi sửa (JSON)
        public string? GiaTriCu { get; set; }
        public string? GiaTriMoi { get; set; }  // Dữ liệu sau khi sửa (JSON)
    }
}