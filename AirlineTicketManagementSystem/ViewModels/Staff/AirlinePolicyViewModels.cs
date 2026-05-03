using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using AirlineTicketManagementSystem.Enums; // Tham chiếu đến file Enum của bạn

namespace AirlineTicketManagementSystem.ViewModels.AirlinePolicy
{
    // 1. Dùng cho bộ lọc tìm kiếm (Search Panel)
    public class PolicySearchViewModel
    {
        public int? AirlineId { get; set; }
        public PolicyCategory? Category { get; set; }
        public PolicyStatus? Status { get; set; }

        [DataType(DataType.Date)]
        public DateTime? ValidFrom { get; set; }

        [DataType(DataType.Date)]
        public DateTime? ValidTo { get; set; }

        public string Keyword { get; set; }

        // Phân trang
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    // 2. Dùng để hiển thị danh sách (Data Grid Item)
    public class PolicyListItemViewModel
    {
        public Guid Id { get; set; }
        public string Code { get; set; }
        public string Title { get; set; }
        public string AirlineName { get; set; }
        public string CategoryName { get; set; } // Chuỗi hiển thị tên Enum
        public DateTime? ValidFrom { get; set; }
        public DateTime? ValidTo { get; set; }
        public PolicyStatus Status { get; set; }
        public int Version { get; set; }
        public DateTime LastModifiedAt { get; set; }
        public string LastModifiedBy { get; set; }
    }

    // 3. Model hỗ trợ cho cấu hình điều kiện (Dynamic Rule Builder)
    public class RuleConditionViewModel
    {
        [Required]
        public string Field { get; set; } // VD: "Hạng vé"

        [Required]
        public RuleOperator Operator { get; set; } // VD: Equals, GreaterThan

        [Required]
        public string Value { get; set; } // VD: "Business"
    }

    // 4. Dùng cho form Tạo mới / Cập nhật quy định
    public class PolicyCreateUpdateViewModel
    {
        public Guid? Id { get; set; }

        [Required(ErrorMessage = "Mã quy định là bắt buộc")]
        [MaxLength(50)]
        public string Code { get; set; }

        [Required(ErrorMessage = "Tên quy định là bắt buộc")]
        [MaxLength(200)]
        public string Title { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn hãng bay")]
        // Cũ: public Guid AirlineId { get; set; }
        // MỚI SỬA THÀNH:
        public int AirlineId { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn loại quy định")]
        public PolicyCategory Category { get; set; }

        public string Description { get; set; }

        public PolicyStatus Status { get; set; } = PolicyStatus.Draft;

        [DataType(DataType.Date)]
        public DateTime? ValidFrom { get; set; }

        [DataType(DataType.Date)]
        public DateTime? ValidTo { get; set; }

        public List<string> AppliedRoutes { get; set; } = new List<string>();
        public List<string> AppliedFareClasses { get; set; } = new List<string>();

        // Nội dung quy định
        public List<RuleConditionViewModel> RuleConditions { get; set; } = new List<RuleConditionViewModel>();
        public string RuleJson { get; set; }

        // Bắt buộc nhập lý do thay đổi nếu là Update
        public string ChangeReason { get; set; }
    }

    // 5. Model hỗ trợ ghi nhận lịch sử thay đổi (Audit Log)
    public class PolicyAuditLogViewModel
    {
        public Guid Id { get; set; }
        public int Version { get; set; }
        public string ChangedBy { get; set; }
        public DateTime ChangedAt { get; set; }
        public string Reason { get; set; }
        public string ChangesDetail { get; set; } // JSON so sánh hoặc tóm tắt
    }

    // 6. Dùng để xem chi tiết đầy đủ (Drawer View Mode & Versioning)
    public class PolicyDetailViewModel : PolicyCreateUpdateViewModel
    {
        public int CurrentVersion { get; set; }
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; }

        public List<PolicyAuditLogViewModel> AuditLogs { get; set; } = new List<PolicyAuditLogViewModel>();
    }
}