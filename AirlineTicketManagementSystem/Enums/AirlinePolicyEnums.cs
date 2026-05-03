using System.ComponentModel.DataAnnotations;

namespace AirlineTicketManagementSystem.Enums
{
    public enum PolicyCategory
    {
        [Display(Name = "Hành lý")]
        Baggage = 1,

        [Display(Name = "Hoàn vé")]
        Refund = 2,

        [Display(Name = "Đổi vé")]
        TicketChange = 3,

        [Display(Name = "Check-in")]
        CheckIn = 4
    }

    public enum PolicyStatus
    {
        [Display(Name = "Nháp")]
        Draft = 0,

        [Display(Name = "Đang áp dụng")]
        Active = 1,

        [Display(Name = "Hết hiệu lực")]
        Expired = 2
    }

    public enum RuleOperator
    {
        [Display(Name = "Bằng (=)")]
        Equals,

        [Display(Name = "Khác (!=)")]
        NotEquals,

        [Display(Name = "Lớn hơn (>)")]
        GreaterThan,

        [Display(Name = "Nhỏ hơn (<)")]
        LessThan,

        [Display(Name = "Bao gồm")]
        Contains
    }
}