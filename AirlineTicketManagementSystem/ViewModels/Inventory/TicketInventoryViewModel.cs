using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using AirlineTicketManagementSystem.Models;

namespace AirlineTicketManagementSystem.ViewModels.Inventory
{
    /// <summary>
    /// ViewModel tổng thể cho phân hệ Quản lý Kho vé, Chuyến bay và Hãng Hàng Không
    /// Map 100% với TicketInventoryController
    /// </summary>
    public class TicketInventoryViewModel
    {
        // =============================================
        // PHẦN A: PROPERTIES (TRẠNG THÁI GIAO DIỆN CHÍNH)
        // =============================================

        // 1. Quản lý Vé & Tổng quan
        public TicketSummary DashboardSummary { get; set; } = new TicketSummary();
        public TicketFilter Filter { get; set; } = new TicketFilter();
        public PagedResult<TicketListItemViewModel> PagedTickets { get; set; } = new PagedResult<TicketListItemViewModel>();
        public TicketDetailViewModel TicketDetail { get; set; }

        // 2. SLA & Vận hành (Dự phòng cho tương lai)
        public List<BookingRequestViewModel> PendingRequests { get; set; } = new List<BookingRequestViewModel>();
        public List<RefundChangeRequestViewModel> RefundChangeRequests { get; set; } = new List<RefundChangeRequestViewModel>();
        public List<InventoryControlViewModel> InventoryStatus { get; set; } = new List<InventoryControlViewModel>();
        public AnalyticsReportViewModel AnalyticsData { get; set; } = new AnalyticsReportViewModel();

        // 3. Quản lý Hãng bay (Airlines Management)
        public AirlineFilterViewModel AirlineFilter { get; set; } = new AirlineFilterViewModel();
        public PagedResult<AirlineListItemViewModel> PagedAirlines { get; set; } = new PagedResult<AirlineListItemViewModel>();
        public AirlineDetailViewModel AirlineDetail { get; set; }

        // 4. Master Data (Dành cho Dropdowns lọc dữ liệu)
        public List<HangHangKhong> Airlines { get; set; } = new List<HangHangKhong>();
        public List<HangDichVu> ServiceClasses { get; set; } = new List<HangDichVu>();


        // =============================================
        // PHẦN B: ĐỊNH NGHĨA CÁC LỚP (CLASSES DECLARATION)
        // =============================================

        #region 1. DASHBOARD & TICKET DISPLAY MODELS

        public class TicketSummary
        {
            public int TotalTicketsSoldToday { get; set; }
            public decimal TotalRevenueToday { get; set; }
            public double CancellationRate { get; set; }
            public double AverageLoadFactor { get; set; }
            public List<DailyRevenueNode> RevenueChartData { get; set; } = new List<DailyRevenueNode>();
            public Dictionary<string, int> StatusDistribution { get; set; } = new Dictionary<string, int>();
        }

        public class TicketFilter
        {
            public string SearchQuery { get; set; }
            public DateTime? FromDate { get; set; }
            public DateTime? ToDate { get; set; }
            public List<string> SelectedStatuses { get; set; } = new List<string>();
            public int? MaHangHangKhong { get; set; }
            public int? MaHangDichVu { get; set; }
            public string FlightNumber { get; set; }
            public int CurrentPage { get; set; } = 1;
            public int PageSize { get; set; } = 50;
        }

        public class TicketListItemViewModel
        {
            public int MaVeKhachHang { get; set; }
            public string PNR { get; set; }

            public string PassengerName { get; set; }
            public string AirlineName { get; set; }
            public string AirlineLogoUrl { get; set; }
            public string AirlineCode { get; set; }
            public int AirlineId { get; set; } // Liên kết mở Drawer hãng bay (Fix lỗi CS1061)
            public bool IsAirlineSuspended { get; set; }
            public string FlightInfo { get; set; }
            public bool IsFlightCancelled { get; set; }
            public DateTime DepartureTime { get; set; }
            public string SeatNumber { get; set; }
            public string TicketStatus { get; set; }
            public string PaymentStatus { get; set; }
            public decimal TotalPrice { get; set; }
            public DateTime? CreatedAt { get; set; }
        }

        public class TicketDetailViewModel
        {

            public int MaVeKhachHang { get; set; }
            public string PassengerName { get; set; }
            public string ContactInfo { get; set; }
            public int BaggageAllowance { get; set; }
            public string FlightNumber { get; set; }
            public string Route { get; set; }
            public DateTime Departure { get; set; }
            public DateTime Arrival { get; set; }
            public string SeatClass { get; set; }
            public AirlineCardViewModel AirlineCard { get; set; }
            public string PNR { get; set; }
            public decimal BaseFare { get; set; }
            public decimal TaxAndFees { get; set; }
            public decimal DiscountAmount { get; set; }
            public decimal TotalPaid { get; set; }
            public string PaymentMethod { get; set; }
            public List<TimelineActivity> AuditLog { get; set; } = new List<TimelineActivity>();
            public bool CanIssueTicket { get; set; }
            public bool CanCancel { get; set; }
            public bool CanChangeFlight { get; set; }
            public bool CanRefund { get; set; }
        }

        public class AirlineCardViewModel
        {
            public int AirlineId { get; set; }
            public string LogoUrl { get; set; }
            public string AirlineName { get; set; }
            public string IataCode { get; set; }
            public string Country { get; set; }
            public string Status { get; set; }
        }

        public class TimelineActivity
        {
            public DateTime Timestamp { get; set; }
            public string Action { get; set; }
            public string PerformedBy { get; set; }
            public string Notes { get; set; }
        }

        #endregion

        #region 2. SLA & OPERATIONS MODELS

        public class BookingRequestViewModel
        {
            public int RequestId { get; set; }
            public string PNR { get; set; }
            public string CustomerName { get; set; }
            public string FlightNumber { get; set; }
            public DateTime RequestTime { get; set; }
            public string Status { get; set; }
            public int RemainingMinutesSLA { get; set; }
            public bool IsCritical => RemainingMinutesSLA < 15;
        }

        public class RefundChangeRequestViewModel
        {
            public int RequestId { get; set; }
            public string PNR { get; set; }
            public string RequestType { get; set; }
            public decimal FinancialImpact { get; set; }
            public string Reason { get; set; }
            public string ApprovalStatus { get; set; }
            public DateTime RequestedAt { get; set; }
        }

        public class InventoryControlViewModel
        {
            public int MaKhoVe { get; set; }
            public string FlightCode { get; set; }
            public string ServiceClass { get; set; }
            public decimal BasePrice { get; set; }
            public int TotalCapacity { get; set; }
            public int SoldCount { get; set; }
            public double AvailabilityPercentage => TotalCapacity > 0 ? (double)(TotalCapacity - SoldCount) / TotalCapacity * 100 : 0;
            public bool IsLowStock => AvailabilityPercentage < 15;
        }

        public class AnalyticsReportViewModel
        {
            public Dictionary<string, decimal> RevenueByRoute { get; set; } = new Dictionary<string, decimal>();
            public Dictionary<string, double> LoadFactorByFlight { get; set; } = new Dictionary<string, double>();
            public Dictionary<DateTime, int> CancellationTrends { get; set; } = new Dictionary<DateTime, int>();
        }

        #endregion

        #region 3. AIRLINE MANAGEMENT DISPLAY MODELS

        public class AirlineFilterViewModel
        {
            public string SearchQuery { get; set; }
            public string Status { get; set; }
            public string Connectivity { get; set; }
            public int CurrentPage { get; set; } = 1;
            public int PageSize { get; set; } = 20;
        }

        public class AirlineListItemViewModel
        {
            public int AirlineId { get; set; }
            public string LogoUrl { get; set; }
            public string AirlineName { get; set; }
            public string IataCode { get; set; }
            public string Country { get; set; }
            public int TotalFlights { get; set; }
            public int TotalTicketsSold { get; set; }
            public string Status { get; set; }
            public string ConnectivityStatus { get; set; }
            public DateTime? LastSyncTime { get; set; }
            public string CommissionDisplay { get; set; }
            public bool HasPendingAudit { get; set; }
        }

        public class AirlineDetailViewModel
        {
            public int AirlineId { get; set; }
            public int ActiveRoutesCount { get; set; }
            public int TotalFleetSize { get; set; }
            public int TotalTicketsAssociated { get; set; }

            public GeneralInfoViewModel GeneralInfo { get; set; }
            public List<CommercialTermsViewModel> CommercialTermsHistory { get; set; } = new List<CommercialTermsViewModel>();
            public CommercialTermsViewModel ActiveCommercialTerms { get; set; }
            public List<TicketClassMappingViewModel> TicketClassMappings { get; set; } = new List<TicketClassMappingViewModel>();
            public List<FleetViewModel> Fleets { get; set; } = new List<FleetViewModel>();
            public List<RouteViewModel> Routes { get; set; } = new List<RouteViewModel>();
            public FareRuleEngineData FareRules { get; set; } = new FareRuleEngineData();
            public List<AuditLogViewModel> AuditLogs { get; set; } = new List<AuditLogViewModel>();
        }

        public class GeneralInfoViewModel
        {
            public string AirlineName { get; set; }
            public string IataCode { get; set; }
            public string LogoUrl { get; set; }
            public string Country { get; set; }
            public string Email { get; set; }
            public string PhoneNumber { get; set; }
            public string Description { get; set; }
            public string Status { get; set; }
            public string ConnectivityStatus { get; set; }
            public string ApiEndpointUrl { get; set; }
        }

        public class CommercialTermsViewModel
        {
            public int Version { get; set; }
            public DateTime EffectiveDateFrom { get; set; }
            public DateTime? EffectiveDateTo { get; set; }
            public double DomesticCommissionPercentage { get; set; }
            public double InternationalCommissionPercentage { get; set; }
            public string Status { get; set; }
        }

        public class TicketClassMappingViewModel
        {
            public string GlobalClass { get; set; }
            public string AirlineClassName { get; set; }
            public int CarryOnKg { get; set; }
            public int CheckedKg { get; set; }
        }

        public class FleetViewModel
        {
            public string AircraftCode { get; set; }
            public int TotalSeats { get; set; }
            public string Status { get; set; }
        }

        public class RouteViewModel
        {
            public string RouteName { get; set; }
            public int FlightCount { get; set; }
        }

        public class AuditLogViewModel
        {
            public string Action { get; set; }
            public string OldValue { get; set; }
            public string NewValue { get; set; }
            public string PerformedBy { get; set; }
            public DateTime Timestamp { get; set; }
        }

        #endregion

        #region 4. INPUT MODELS (DTOs) FOR CRUD & POST ACTIONS

        /// <summary>
        /// Payload hứng dữ liệu từ Form thêm/sửa thông tin chi tiết hãng bay
        /// Cấu trúc này chứa đủ các Mock Property đang dùng bên UI
        /// </summary>
        public class SaveAirlineInputModel
        {
            public int AirlineId { get; set; } // 0 nếu là tạo mới

            [Required(ErrorMessage = "Tên hãng không được để trống")]
            [StringLength(100)]
            public string AirlineName { get; set; }

            [Required(ErrorMessage = "Mã IATA không được để trống")]
            [StringLength(10)]
            public string IataCode { get; set; }

            public string LogoUrl { get; set; }
            public string Country { get; set; }
            public string Email { get; set; }
            public string PhoneNumber { get; set; }
            public string Description { get; set; }

            [Required]
            public string Status { get; set; } // Hoạt động, Tạm dừng
        }

        /// <summary>
        /// Payload hứng dữ liệu khi bấm nút "Tạo Version mới" cho chính sách thương mại
        /// </summary>
        public class SaveCommercialPolicyInputModel
        {
            [Required]
            public int AirlineId { get; set; }

            [Range(0, 100, ErrorMessage = "Tỷ lệ hoa hồng nội địa phải từ 0 - 100%")]
            public double DomesticCommission { get; set; }

            [Range(0, 100, ErrorMessage = "Tỷ lệ hoa hồng quốc tế phải từ 0 - 100%")]
            public double InternationalCommission { get; set; }
        }

        /// <summary>
        /// Payload hứng dữ liệu khi người dùng lưu Mapping Class
        /// </summary>
        public class SaveClassMappingInputModel
        {
            [Required]
            public int AirlineId { get; set; }
            public List<TicketClassMappingViewModel> Mappings { get; set; } = new List<TicketClassMappingViewModel>();
        }

        /// <summary>
        /// Payload hứng dữ liệu cấu trúc JSON Rule Engine cho Hoàn/Đổi vé
        /// </summary>
        public class SaveFareRulesInputModel
        {
            [Required]
            public int AirlineId { get; set; }

            public FareRuleEngineData Rules { get; set; } = new FareRuleEngineData();
        }

        /// <summary>
        /// Cấu trúc chuẩn để Serialize/Deserialize JSON
        /// </summary>
        public class FareRuleEngineData
        {
            [JsonPropertyName("Refund")]
            public RefundRule Refund { get; set; } = new RefundRule();

            [JsonPropertyName("Reissue")]
            public ReissueRule Reissue { get; set; } = new ReissueRule();

            public class RefundRule
            {
                [JsonPropertyName("IsAllowed")]
                public bool IsAllowed { get; set; }

                [JsonPropertyName("Fee")]
                public decimal Fee { get; set; }

                [JsonPropertyName("TimeLimitCondition")]
                public string TimeLimitCondition { get; set; } // VD: "24h_before"
            }

            public class ReissueRule
            {
                [JsonPropertyName("IsAllowed")]
                public bool IsAllowed { get; set; }

                [JsonPropertyName("Fee")]
                public decimal Fee { get; set; }

                [JsonPropertyName("FareDifferenceApplies")]
                public bool FareDifferenceApplies { get; set; } = true;
            }
        }

        #endregion

        #region 5. SHARED HELPERS

        public class DailyRevenueNode
        {
            public string DateLabel { get; set; }
            public decimal Revenue { get; set; }
        }

        public class PagedResult<T>
        {
            public List<T> Items { get; set; } = new List<T>();
            public int TotalRecords { get; set; }
            public int CurrentPage { get; set; }
            public int PageSize { get; set; }
            public int TotalPages => (int)Math.Ceiling(TotalRecords / (double)(PageSize > 0 ? PageSize : 1));
        }

        #endregion
    }
}