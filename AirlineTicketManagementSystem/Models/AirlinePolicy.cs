using AirlineTicketManagementSystem.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
// Nhớ using thư mục Enum của bạn
// using AirlineTicketManagementSystem.Enums; 

namespace AirlineTicketManagementSystem.Models
{
    [Table("AirlinePolicy")]
    public class AirlinePolicy
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        [StringLength(50)]
        public string Code { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; }

        // Khóa ngoại liên kết tới bảng Hãng Hàng Không (HangHangKhong)
        public int AirlineId { get; set; }

        [ForeignKey("AirlineId")]
        public virtual HangHangKhong Airline { get; set; }

        public int Category { get; set; } // Lưu kiểu int thay vì Enum để khớp SQL script

        public string Description { get; set; }

        public int Status { get; set; } // 0: Draft, 1: Active, 2: Expired

        public DateTime? ValidFrom { get; set; }
        public DateTime? ValidTo { get; set; }

        public string RuleJson { get; set; }
        public string AppliedRoutesJson { get; set; }
        public string AppliedFareClassesJson { get; set; }

        public int Version { get; set; }
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; }
        public DateTime LastModifiedAt { get; set; }
        public string LastModifiedBy { get; set; }

        // Khai báo mối quan hệ nếu bạn có tạo riêng bảng Audit Log (Không bắt buộc nếu bạn dùng bảng NhatKyHeThong chung)
        // public virtual ICollection<PolicyAuditLog> AuditLogs { get; set; }
    }
}