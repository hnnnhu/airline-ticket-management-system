using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AirlineTicketManagementSystem.Models
{
    [Table("NghiPhepNam")]
    public class NghiPhepNam
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int MaNV { get; set; }

        [Required]
        public int Nam { get; set; }

        // Số ngày phép được cấp trong năm (Mặc định 12)
        public int SoNgayPhepToiDa { get; set; } = 12;

        // Tổng số phép đã nghỉ thực tế (Hỗ trợ nghỉ nửa ngày)
        [Column(TypeName = "decimal(5,1)")]
        public decimal SoNgayDaSuDung { get; set; } = 0;

        // Số ngày phép đã được quy ra tiền (Dùng khi nhân viên thôi việc hoặc chốt trả tiền cuối năm)
        [Column(TypeName = "decimal(5,1)")]
        public decimal SoNgayPhepDaThanhToan { get; set; } = 0;

        // Thuộc tính tính toán (Không lưu Database): Quỹ phép còn lại thực tế
        [NotMapped]
        public decimal SoNgayPhepHienTai => SoNgayPhepToiDa - SoNgayDaSuDung - SoNgayPhepDaThanhToan;

        // ======================
        // Navigation Properties
        // ======================
        [ForeignKey("MaNV")]
        public NhanVien NhanVien { get; set; }
    }
}