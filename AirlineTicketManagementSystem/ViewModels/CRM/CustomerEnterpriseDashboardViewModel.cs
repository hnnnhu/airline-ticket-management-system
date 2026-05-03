using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AirlineTicketManagementSystem.ViewModels.Enterprise
{
    // =========================================================================
    // MASTER VIEWMODEL: Dành cho View Dashboard Tổng (#I)
    // =========================================================================
    public class EnterpriseCustomerDashboardVM
    {
        public GlobalFilterVM GlobalFilters { get; set; }
        public ExecutiveKpiVM Row1_KPIs { get; set; }
        public CustomerHealthAnalyticsVM Row2_Health { get; set; }
        public TierSystemOverviewVM Row3_Tiers { get; set; }
        public CrmPipelineVM Row4_Pipeline { get; set; }
        // Row 5 và Customer 360 thường được fetch qua AJAX (API) để tối ưu hiệu năng
    }

    // =========================================================================
    // [GLOBAL FILTER BAR]
    // =========================================================================
    public class GlobalFilterVM
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string SelectedRegion { get; set; } // Quốc tịch / Khu vực
        public string SelectedSalesManager { get; set; }
    }

    // =========================================================================
    // [ROW 1]: EXECUTIVE KPI - TỔNG QUAN (Strategic)
    // =========================================================================
    public class ExecutiveKpiVM
    {
        public KpiItemVM TotalCustomers { get; set; }
        public KpiItemVM ActiveCustomers { get; set; }
        public KpiItemVM NewVsReturning { get; set; }
        public KpiItemVM CustomerLifetimeValue { get; set; } // CLV
        public KpiItemVM ARPU { get; set; } // Average Revenue Per User
        public KpiItemVM ChurnRate { get; set; } // Tỷ lệ rời bỏ
        public KpiItemVM NetRevenue { get; set; }
    }

    public class KpiItemVM
    {
        public string Title { get; set; }
        public string Value { get; set; }
        public double TrendPercentage { get; set; } // So với kỳ trước
        public bool IsTrendUp { get; set; }
        public string BenchmarkStatus { get; set; } // Tốt/Đạt/Kém so với Target
        public bool IsAlert { get; set; } // VD: Churn > 5% -> true
        public string AlertMessage { get; set; }
    }

    // =========================================================================
    // [ROW 2]: CUSTOMER HEALTH + GROWTH ANALYTICS (Analytical)
    // =========================================================================
    public class CustomerHealthAnalyticsVM
    {
        public int OverallHealthScore { get; set; } // 0 - 100

        // Dữ liệu cho Line Chart: Growth vs Retention
        public List<string> ChartLabels { get; set; } // ["T1", "T2", "T3"...]
        public List<int> NewCustomersData { get; set; }
        public List<int> RetainedCustomersData { get; set; }

        public ChurnRiskVM RiskPrediction { get; set; }
        public object EngagementHeatmapData { get; set; } // JSON array cho D3.js/Chart.js
    }

    public class ChurnRiskVM
    {
        public int HighRiskCount { get; set; }
        public int MediumRiskCount { get; set; }
        public int LowRiskCount { get; set; }
    }

    // =========================================================================
    // [ROW 3]: CUSTOMER TIER SYSTEM (Hạng khách hàng) + CRUD
    // =========================================================================
    public class TierSystemOverviewVM
    {
        public List<TierCardVM> TierCards { get; set; }

        // Insight hiển thị nhanh cho Manager
        public string VipRevenueInsight { get; set; } // VD: "20% VIP đang đóng góp 65% doanh thu"
        public string FallingTierInsight { get; set; } // VD: "Có 50 khách hàng rớt từ Gold xuống Silver"
    }

    public class TierCardVM
    {
        public int MaHangKH { get; set; }
        public string TenHang { get; set; } // VIP, Gold, Silver...
        public int CustomerCount { get; set; }
        public double PercentageOfTotal { get; set; } // % tổng khách hàng
        public decimal RevenueContribution { get; set; } // Doanh thu đóng góp
        public decimal AvgCLV { get; set; } // Giá trị trung bình/khách
        public double ChurnRate { get; set; } // Tỷ lệ rời bỏ của hạng này
        public string ColorCode { get; set; } // Mã màu UI
        public int MucDiem { get; set; }
    }

    #region CRUD HẠNG KHÁCH HÀNG (THÊM / SỬA / XÓA)

    public class TierCreateVM
    {
        [Required(ErrorMessage = "Tên hạng không được để trống")]
        [StringLength(100, ErrorMessage = "Tên hạng tối đa 100 ký tự")]
        [Display(Name = "Tên Hạng (Ví dụ: Kim Cương)")]
        public string TenHang { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mức điểm tối thiểu")]
        [Range(0, 1000000, ErrorMessage = "Mức điểm không hợp lệ")]
        [Display(Name = "Điểm tối thiểu để đạt hạng")]
        public int MucDiem { get; set; }

        public string TrangThai { get; set; } = "Hoạt động";
    }

    public class TierUpdateVM : TierCreateVM
    {
        [Required]
        public int MaHangKH { get; set; }
    }

    #endregion

    // =========================================================================
    // [ROW 4]: CRM PIPELINE & ENGAGEMENT (Sales/Conversion)
    // =========================================================================
    public class CrmPipelineVM
    {
        // Funnel
        public int Leads { get; set; }
        public int Qualified { get; set; }
        public int Proposals { get; set; } // Khách đang giữ chỗ (Reserved)
        public int Converted { get; set; } // Đã xuất vé (Sold)
        public double OverallConversionRate { get; set; }

        // Task & Follow-up
        public int TasksToCall { get; set; }
        public int TasksToCare { get; set; }
    }

    // =========================================================================
    // [ROW 5]: OPERATIONAL TABLE (Danh sách hành động)
    // Dùng cho Datatable / AJAX (Bổ sung từ CustomerController hiện tại)
    // =========================================================================
    public class OperationalCustomerRowVM
    {
        public int MaKH { get; set; }
        public string CustomerInfo { get; set; } // Tên + Avatar + Email
        public string Tier { get; set; }
        public decimal CLV { get; set; } // Tổng giá trị vé đã mua
        public DateTime? LastActivity { get; set; }
        public int EngagementScore { get; set; } // Điểm tương tác (0-100)

        // Highlight UI nếu rủi ro cao
        public string RiskLevel { get; set; } // High, Medium, Low

        public string AssignedSales { get; set; }
    }

    // =========================================================================
    // [RIGHT PANEL]: CUSTOMER 360 VIEW (Drill-down Insight)
    // =========================================================================
    public class Customer360PanelVM
    {
        // 1. Overview
        public int MaKH { get; set; }
        public string FullName { get; set; }
        public string AvatarUrl { get; set; }
        public string Tier { get; set; }
        public decimal CLV { get; set; }
        public int HealthScore { get; set; }
        public int DiemTichLuy { get; set; }

        // 2. Timeline (Mua hàng, Tương tác, Hỗ trợ)
        public List<ActivityTimelineVM> Timeline { get; set; }

        // 3. Behavior (RFM)
        public RfmModelVM RFM { get; set; }

        // 4. AI Insight
        public AiInsightVM AiInsight { get; set; }
    }

    public class ActivityTimelineVM
    {
        public DateTime Time { get; set; }
        public string ActionType { get; set; } // Booking, Support, System...
        public string Description { get; set; }
        public string StatusColor { get; set; }
    }

    public class RfmModelVM
    {
        public int RecencyDays { get; set; } // Số ngày từ lần bay cuối
        public int Frequency { get; set; } // Tổng số chuyến bay
        public decimal Monetary { get; set; } // Tổng chi tiêu
        public string Segment { get; set; } // VD: "Champion", "At Risk"
    }

    public class AiInsightVM
    {
        public string ChurnPrediction { get; set; } // VD: "Khách này có khả năng churn trong 14 ngày tới (78%)"
        public string UpsellRecommendation { get; set; } // VD: "Có thể upsell Hành lý ký gửi hoặc Nâng hạng Thương gia"
        public bool IsHighRisk { get; set; }
    }
}