using System;
using System.Collections.Generic;

namespace AirlineTicketManagementSystem.ViewModels.Staff
{
    #region Khu vực 1 & 2: List, Search, Filter & State

    /// <summary>
    /// ViewModel dùng để nhận request từ UI khi user search, filter, sort (Khu vực 2)
    /// </summary>
    public class CustomerFilterViewModel
    {
        public string SearchTerm { get; set; }
        public List<string> Tiers { get; set; }
        public decimal? MinTotalSpend { get; set; }
        public int? MinOrderCount { get; set; }
        public List<string> Statuses { get; set; }
        public DateTime? CreatedFrom { get; set; }
        public DateTime? CreatedTo { get; set; }
        public string SortBy { get; set; } = "last_activity_desc";
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 12;
    }

    /// <summary>
    /// ViewModel đại diện cho 1 Card trong Grid (Khu vực 1). 
    /// Lấy dữ liệu rút gọn để tăng tốc độ load, tối ưu khả năng scan.
    /// </summary>
    public class CustomerCardViewModel
    {
        public string Id { get; set; }
        public string AvatarUrl { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }

        // Badges & Tags
        public string Status { get; set; }
        public string Tier { get; set; }
        public List<string> Tags { get; set; }

        // Metrics
        public decimal TotalSpend { get; set; }
        public int OrderCount { get; set; }
        public DateTime? LastPurchase { get; set; }
    }

    /// <summary>
    /// Response wrapper trả về cho Grid View bao gồm phân trang
    /// </summary>
    public class CustomerPagedListViewModel
    {
        public List<CustomerCardViewModel> Items { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }
        public int CurrentPage { get; set; }
    }

    #endregion

    #region Khu vực 3: Profile Panel (Right Drawer)

    /// <summary>
    /// ViewModel chi tiết hiển thị trong Right Drawer khi click vào 1 Card.
    /// Kế thừa thẻ cơ bản và bổ sung dữ liệu chi tiết cho các Tabs.
    /// </summary>
    public class CustomerProfileViewModel : CustomerCardViewModel
    {
        // Tab 1: Overview - Thông tin cá nhân cơ bản
        public string Gender { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string IdentityNumber { get; set; }
        public string PassportNumber { get; set; }
        public string Nationality { get; set; }
        public string Address { get; set; }
        public int AccumulatedPoints { get; set; }

        // Tab 2: Orders (Mini List)
        public List<OrderMiniViewModel> Orders { get; set; } = new List<OrderMiniViewModel>();

        // Tab 3: Activity Timeline
        public List<ActivityTimelineViewModel> Activities { get; set; } = new List<ActivityTimelineViewModel>();

        // Tab 4: Notes
        public List<NoteViewModel> Notes { get; set; } = new List<NoteViewModel>();

        // Tab 5: Promotions
        public List<PromotionViewModel> Promotions { get; set; } = new List<PromotionViewModel>();
    }

    #endregion

    #region

    public class CustomerUpdateViewModel
    {
        // Cần thiết để tìm kiếm khách hàng: k.MaKH == model.Id
        public int Id { get; set; }

        public string Ho { get; set; }
        public string Ten { get; set; }
        public string GioiTinh { get; set; }
        public DateTime? NgaySinh { get; set; }
        public string QuocTich { get; set; }
        public string Email { get; set; }

        // Lưu ý: Controller của bạn dùng model.Phone thay vì SoDienThoai
        public string Phone { get; set; }

        // Lưu ý: Controller của bạn dùng model.Address thay vì DiaChi
        public string Address { get; set; }

        // Lưu ý: Controller của bạn dùng model.IdentityNumber thay vì Cccd
        public string IdentityNumber { get; set; }

        // Lưu ý: Controller của bạn dùng model.PassportNumber thay vì Passport
        public string PassportNumber { get; set; }

        // Lưu ý: Controller của bạn dùng model.NgayHetHanGiayTo
        public DateTime? NgayHetHanGiayTo { get; set; }
    }

    #endregion


    #region Các Components phụ trợ cho Tabs

    /// <summary>
    /// Dùng cho list đơn hàng dạng Card List trong Tab Orders
    /// </summary>
    public class OrderMiniViewModel
    {
        public int OrderId { get; set; }
        public string PNR { get; set; }
        public DateTime OrderDate { get; set; }
        public decimal FinalAmount { get; set; }
        public string PaymentMethod { get; set; }
        public string Status { get; set; }
    }

    /// <summary>
    /// Dùng cho Tab Activity (Tracking lịch sử)
    /// </summary>
    public class ActivityTimelineViewModel
    {
        public string ActivityId { get; set; }
        public string ActionType { get; set; }
        public string Description { get; set; }
        public DateTime Timestamp { get; set; }
    }

    /// <summary>
    /// Dùng cho Tab Notes (Ghi chú nội bộ CRM)
    /// </summary>
    public class NoteViewModel
    {
        public string NoteId { get; set; }
        public string Content { get; set; }
        public string CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// Dùng cho Tab Promotions
    /// </summary>
    public class PromotionViewModel
    {
        public string PromotionId { get; set; }
        public string Title { get; set; }
        public string Status { get; set; }
        public DateTime ExpiryDate { get; set; }
    }

    public class CustomerCreateViewModel
    {
        // Không có Id ở đây
        public string Ho { get; set; }
        public string Ten { get; set; }
        public string GioiTinh { get; set; }
        public DateTime? NgaySinh { get; set; }
        public string QuocTich { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string Address { get; set; }
        public string IdentityNumber { get; set; }
        public string PassportNumber { get; set; }
        public DateTime? NgayHetHanGiayTo { get; set; }
    }

    #endregion
}